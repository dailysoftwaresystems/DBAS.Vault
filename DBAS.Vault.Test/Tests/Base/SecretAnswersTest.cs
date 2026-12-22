using Azure;
using Azure.Core.Pipeline;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;
using DBAS.Vault.Helpers;
using DBAS.Vault.Models;
using DBAS.Vault.Test.Properties;
using DBAS.Vault.Test.Vault;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using VaultStrings = DBAS.Vault.Properties.Strings;

namespace DBAS.Vault.Test.Tests.Base
{
    /// <summary>
    /// What the vault answers, compared with Azure Key Vault: the raw answers, and what the Azure client library makes
    /// of them when it is called as DBAS.Base calls it. The same checks run against the API in this process and
    /// against the running container.
    /// </summary>
    public abstract class SecretAnswersTest : IAsyncLifetime
    {
        private const int RepeatedCalls = 3;

        protected Account? Account { get; private set; }

        protected abstract Uri BaseUri { get; }

        protected abstract Task Start();

        protected abstract Task Stop();

        protected abstract HttpMessageHandler CreateHandler();

        public async ValueTask InitializeAsync()
        {
            await Start();

            using HttpClient client = CreateHttpClient();
            using HttpResponseMessage response = await client.PostAsync(Strings.AccountsEndpoint, CreateBody(new { Name = Helper.RandomString() }), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);

            Account = JsonConvert.DeserializeObject<Account>(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        }

        public async ValueTask DisposeAsync()
        {
            await Stop();
            GC.SuppressFinalize(this);
        }

        [Fact]
        public async Task TestReadMissingSecretIsNotFound()
        {
            string name = Helper.RandomString();

            using HttpClient client = CreateHttpClient();
            await AssertSecretNotFound(await client.GetAsync(GetEndpoint(name), TestContext.Current.CancellationToken), name);
        }

        [Fact]
        public async Task TestReadMissingVersionIsNotFound()
        {
            string name = Helper.RandomString();
            await CreateSecret(name, Helper.RandomString());

            using HttpClient client = CreateHttpClient();
            await AssertSecretNotFound(await client.GetAsync(GetEndpoint(name, Guid.NewGuid().ToString()), TestContext.Current.CancellationToken), name);
        }

        [Fact]
        public async Task TestReadDeletedSecretIsNotFound()
        {
            string name = Helper.RandomString();
            KeyVaultSecret secret = await CreateSecret(name, Helper.RandomString());

            using HttpClient client = CreateHttpClient();
            using HttpResponseMessage deleted = await client.DeleteAsync(GetEndpoint(name), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

            await AssertSecretNotFound(await client.GetAsync(GetEndpoint(name), TestContext.Current.CancellationToken), name);
            await AssertSecretNotFound(await client.GetAsync(GetEndpoint(name, secret.Properties.Version), TestContext.Current.CancellationToken), name);
        }

        [Fact]
        public async Task TestDeleteMissingOrDeletedSecretIsNotFound()
        {
            string name = Helper.RandomString();

            using HttpClient client = CreateHttpClient();
            await AssertSecretNotFound(await client.DeleteAsync(GetEndpoint(name), TestContext.Current.CancellationToken), name);

            await CreateSecret(name, Helper.RandomString());
            using HttpResponseMessage deleted = await client.DeleteAsync(GetEndpoint(name), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

            await AssertSecretNotFound(await client.DeleteAsync(GetEndpoint(name), TestContext.Current.CancellationToken), name);
        }

        [Fact]
        public async Task TestClientLibraryReportsMissingSecretAtOnce()
        {
            string name = Helper.RandomString();

            for (int call = 0; call < RepeatedCalls; call++)
            {
                CountingHandler requests = new(CreateHandler());
                RequestFailedException exception = await Assert.ThrowsAsync<RequestFailedException>(() =>
                    CreateSecretClient(requests).GetSecretAsync(name, cancellationToken: TestContext.Current.CancellationToken));

                // The status is what every DBAS.Base from 1.3 on takes for a missing secret, and the library retries a
                // 500 but not a 404.
                Assert.Equal((int)HttpStatusCode.NotFound, exception.Status);
                Assert.Equal(Strings.SecretAnswers_ErrorCode, exception.ErrorCode);
                Assert.Equal(1, requests.Count);
            }
        }

        [Fact]
        public async Task TestClientLibraryReadsWhatItWrote()
        {
            string name = Helper.RandomString();
            string firstValue = Helper.RandomString();
            string lastValue = Helper.RandomString();

            KeyVaultSecret first = await CreateSecret(name, firstValue);
            KeyVaultSecret last = await CreateSecret(name, lastValue);
            Assert.NotEqual(first.Properties.Version, last.Properties.Version);

            KeyVaultSecret actual = await CreateSecretClient(CreateHandler()).GetSecretAsync(name, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(name, actual.Name);
            Assert.Equal(lastValue, actual.Value);
            Assert.Equal(last.Id, actual.Id);
            Assert.True(actual.Properties.Enabled);
            Assert.NotNull(actual.Properties.CreatedOn);
            Assert.NotNull(actual.Properties.UpdatedOn);

            KeyVaultSecret actualFirst = await CreateSecretClient(CreateHandler()).GetSecretAsync(name, first.Properties.Version, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(firstValue, actualFirst.Value);
            Assert.Equal(first.Id, actualFirst.Id);
        }

        [Fact]
        public async Task TestClientLibraryCompletesDelete()
        {
            string name = Helper.RandomString();
            string value = Helper.RandomString();
            await CreateSecret(name, Helper.RandomString());

            CountingHandler requests = new(CreateHandler());
            DeleteSecretOperation operation = await CreateSecretClient(requests).StartDeleteSecretAsync(name, TestContext.Current.CancellationToken);
            DeletedSecret deleted = await operation.WaitForCompletionAsync(TestContext.Current.CancellationToken);

            // No recovery id in the answer: the library takes the delete as final and polls nothing.
            Assert.True(operation.HasCompleted);
            Assert.Equal(name, deleted.Name);
            Assert.Null(deleted.RecoveryId);
            Assert.Equal(1, requests.Count);

            RequestFailedException exception = await Assert.ThrowsAsync<RequestFailedException>(() =>
                CreateSecretClient(CreateHandler()).StartDeleteSecretAsync(name, TestContext.Current.CancellationToken));
            Assert.Equal((int)HttpStatusCode.NotFound, exception.Status);

            // A deleted name can be written again.
            await CreateSecret(name, value);
            KeyVaultSecret actual = await CreateSecretClient(CreateHandler()).GetSecretAsync(name, cancellationToken: TestContext.Current.CancellationToken);
            Assert.Equal(value, actual.Value);
        }

        [Fact]
        public async Task TestUnexpectedErrorStaysServerError()
        {
            using HttpClient client = CreateHttpClient();
            using HttpResponseMessage deleted = await client.DeleteAsync(Strings.AccountsEndpoint, TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);

            // The token is still good, its account is gone: no answer about the secret.
            using HttpResponseMessage response = await client.GetAsync(GetEndpoint(Helper.RandomString()), TestContext.Current.CancellationToken);
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);

            JObject body = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
            Assert.Equal(string.Format(VaultStrings.Service_AccountNotFound, Account!.Name), body.Value<string>(Strings.SecretAnswers_ServerErrorText));
        }

        private static async Task AssertSecretNotFound(HttpResponseMessage response, string name)
        {
            using (response)
            {
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
                Assert.Equal(Strings.SecretAnswers_JsonMediaType, response.Content.Headers.ContentType?.MediaType);
                Assert.Equal(Encoding.UTF8.WebName, response.Content.Headers.ContentType?.CharSet);

                JObject actual = JObject.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
                JObject expected = JObject.FromObject(new
                {
                    error = new
                    {
                        code = Strings.SecretAnswers_ErrorCode,
                        message = string.Format(VaultStrings.Service_SecretNotFound, name)
                    }
                });
                Assert.Equal(expected, actual, JToken.EqualityComparer);
            }
        }

        private static string GetEndpoint(string name, string? version = null)
        {
            return string.Format(Strings.SecretAnswers_ApiVersionedEndpoint, name, version);
        }

        private static StringContent CreateBody(object body)
        {
            return new StringContent(JsonConvert.SerializeObject(body), new MediaTypeHeaderValue(Strings.SecretAnswers_JsonMediaType));
        }

        private HttpClient CreateHttpClient(HttpMessageHandler? handler = null)
        {
            HttpClient client = new(handler ?? CreateHandler())
            {
                BaseAddress = BaseUri
            };

            if (Account != null)
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Account.ClientSecret);
            }

            return client;
        }

        // The client as DBAS.Base's AzureKeyVault builds it: the account's token on every request, and the body put
        // back on the first one, which the library sends empty to be challenged.
        private SecretClient CreateSecretClient(HttpMessageHandler handler, HttpContent? content = null)
        {
            SecretClientOptions options = new()
            {
                Transport = new HttpClientTransport(CreateHttpClient(new VaultClientHandler(content, handler)))
            };

            return new SecretClient(BaseUri, new ClientSecretCredential(Account!.TenantId.ToString(), Account.ClientId.ToString(), Account.ClientSecret), options);
        }

        private async Task<KeyVaultSecret> CreateSecret(string name, string value)
        {
            return await CreateSecretClient(CreateHandler(), CreateBody(new { value })).SetSecretAsync(new KeyVaultSecret(name, value), TestContext.Current.CancellationToken);
        }
    }
}
