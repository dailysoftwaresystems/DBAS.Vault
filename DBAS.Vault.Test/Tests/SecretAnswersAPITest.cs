using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Models;
using DBAS.Vault.Test.Properties;
using DBAS.Vault.Test.Tests.Base;
using System.Data.Common;

namespace DBAS.Vault.Test.Tests
{
    /// <summary>
    /// The vault's answers from the running container, over MySQL.
    /// </summary>
    public class SecretAnswersAPITest : SecretAnswersTest
    {
        private readonly BaseTest Test = new(false);

        protected override Uri BaseUri => Test.GetEnvironment().KeyVaultAPIUrl;

        protected override Task Start()
        {
            return Task.CompletedTask;
        }

        protected override async Task Stop()
        {
            using (Test)
            {
                if (Account == null)
                {
                    return;
                }

                IDatabase db = Test.GetService<IDatabase>();
                using DbCommand cmd = db.CreateCommand(Strings.BaseTest_CleanUpSecretKey);
                cmd.Parameters.Add(db.GetParameter(nameof(Account.AccountId), Account.AccountId!));
                await cmd.ExecuteNonQueryAsync();

                cmd.CommandText = Strings.BaseTest_CleanUpAccount;
                await cmd.ExecuteNonQueryAsync();
            }
        }

        protected override HttpMessageHandler CreateHandler()
        {
            return new HttpClientHandler()
            {
                ServerCertificateCustomValidationCallback = (_, _, _, _) => true
            };
        }
    }
}
