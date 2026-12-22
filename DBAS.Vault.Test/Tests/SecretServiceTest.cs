using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Helpers;
using DBAS.Vault.Jwt.Interfaces;
using DBAS.Vault.Models;
using DBAS.Vault.Services.Interfaces;
using DBAS.Vault.Test.Properties;
using DBAS.Vault.Test.Tests.Base;
using System.Data.Common;

namespace DBAS.Vault.Test.Tests
{
    public class SecretServiceTest : BaseTest
    {
        [Fact]
        public async Task TestCreateNewSecretInvalidAccountId()
        {
            var service = GetService<ISecretService>();

            await Assert.ThrowsAsync<InvalidDataException>(() => service.Create(null, null, null));

            var accountName = Helper.RandomString();
            await Assert.ThrowsAsync<InvalidDataException>(() => service.Create(accountName, null, null));
        }

        [Fact]
        public async Task TestCreateNewSecretSuccess()
        {
            var accountService = GetService<IAccountService>();
            var secretService = GetService<ISecretService>();

            string accountName = Helper.RandomString();
            string accountValue = Helper.RandomString();
            string secretName = Helper.RandomString();

            Account account = await accountService.Create(new Account()
            {
                Name = accountName
            });

            var secret = await secretService.Create(account.Name, secretName, new SecretRequest()
            {
                name = secretName,
                value = accountValue
            });

            var actualSecret = await secretService.Get(account.Name, secretName, null);
            Assert.Equal(secret, actualSecret);
        }

        [Fact]
        public async Task TestGetSecretInvalidAccountId()
        {
            var service = GetService<ISecretService>();

            await Assert.ThrowsAsync<InvalidDataException>(() => service.Get(null, null, null));

            var accountName = Helper.RandomString();
            await Assert.ThrowsAsync<InvalidDataException>(() => service.Get(accountName, null, null));
        }

        [Fact]
        public async Task TestDeleteSecretInvalidAccountId()
        {
            var service = GetService<ISecretService>();

            await Assert.ThrowsAsync<InvalidDataException>(() => service.Delete(null, null));

            var accountName = Helper.RandomString();
            await Assert.ThrowsAsync<InvalidDataException>(() => service.Delete(accountName, null));
        }

        [Fact]
        public async Task TestDeleteSecretSuccess()
        {
            var accountService = GetService<IAccountService>();
            var secretService = GetService<ISecretService>();

            string accountName = Helper.RandomString();
            string secretName = Helper.RandomString();
            string secretValue = Helper.RandomString();

            Account account = await accountService.Create(new Account()
            {
                Name = accountName
            });

            var secret = await secretService.Create(account.Name, secretName, new SecretRequest()
            {
                value = secretValue
            });

            await secretService.Delete(account.Name, secretName);

            var db = GetService<IDatabase>();
            using var cmd = db.CreateCommand(Strings.SecretTest_DeletedSecret);
            cmd.Parameters.Add(db.GetParameter(nameof(SecretResponse.name), secret.name));

            var deleted = await cmd.ExecuteScalarAsync();
            Assert.NotNull(deleted);
        }

        [Fact]
        public async Task TestDatabaseOfVersion75IsStillRead()
        {
            string accountName = Helper.RandomString();
            string secretName = Helper.RandomString();
            string secretValue = Helper.RandomString();
            string version = Guid.NewGuid().ToString();
            string storedValue = GetEnvironment().EncryptValues ? GetService<IEncryption>().Encrypt(secretValue) : secretValue;

            // The rows as version 7.5 wrote them: every id in its 36-character text form.
            IDatabase db = GetService<IDatabase>();
            using DbCommand accountRow = db.CreateCommand(Strings.SecretTest_InsertAccountRow);
            accountRow.Parameters.Add(db.GetParameter(nameof(Account.Name), accountName));
            accountRow.Parameters.Add(db.GetParameter(nameof(Account.TenantId), Guid.NewGuid().ToString()));
            accountRow.Parameters.Add(db.GetParameter(nameof(Account.ClientId), Guid.NewGuid().ToString()));
            accountRow.Parameters.Add(db.GetParameter(nameof(Account.ClientSecret), Guid.NewGuid().ToString()));
            await accountRow.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

            using DbCommand secretRow = db.CreateCommand(Strings.SecretTest_InsertSecretRow);
            secretRow.Parameters.Add(db.GetParameter(nameof(Account.Name), accountName));
            secretRow.Parameters.Add(db.GetParameter(nameof(SecretKey.Version), version));
            secretRow.Parameters.Add(db.GetParameter(nameof(SecretKey.Value), storedValue));
            secretRow.Parameters.Add(db.GetParameter(Strings.SecretTest_SecretNameParameter, secretName));
            await secretRow.ExecuteNonQueryAsync(TestContext.Current.CancellationToken);

            ISecretService service = GetService<ISecretService>();
            SecretResponse last = await service.Get(accountName, secretName, null);
            Assert.Equal(secretName, last.name);
            Assert.Equal(secretValue, last.value);
            Assert.EndsWith(version, last.id.ToString());

            SecretResponse byVersion = await service.Get(accountName, secretName, version);
            Assert.Equal(last, byVersion);
        }

        [Fact]
        public async Task TestVersionIsStoredAsVersion75StoredIt()
        {
            string accountName = Helper.RandomString();
            string secretName = Helper.RandomString();

            await GetService<IAccountService>().Create(new Account()
            {
                Name = accountName
            });

            SecretResponse secret = await GetService<ISecretService>().Create(accountName, secretName, new SecretRequest()
            {
                value = Helper.RandomString()
            });

            IDatabase db = GetService<IDatabase>();
            using DbCommand cmd = db.CreateCommand(Strings.SecretTest_VersionText);
            cmd.Parameters.Add(db.GetParameter(nameof(SecretKey.Name), secretName));

            string version = Assert.IsType<string>(await cmd.ExecuteScalarAsync(TestContext.Current.CancellationToken));
            Assert.Equal(Guid.Parse(version).ToString(), version);
            Assert.EndsWith(version, secret.id.ToString());
        }

        [Fact]
        public async Task TestMissingSecretIsNotFound()
        {
            string accountName = Helper.RandomString();
            string secretName = Helper.RandomString();

            await GetService<IAccountService>().Create(new Account()
            {
                Name = accountName
            });

            ISecretService service = GetService<ISecretService>();
            await Assert.ThrowsAsync<SecretNotFoundException>(() => service.Get(accountName, secretName, null));
            await Assert.ThrowsAsync<SecretNotFoundException>(() => service.Get(accountName, secretName, Guid.NewGuid().ToString()));
            await Assert.ThrowsAsync<SecretNotFoundException>(() => service.Delete(accountName, secretName));
        }
    }
}
