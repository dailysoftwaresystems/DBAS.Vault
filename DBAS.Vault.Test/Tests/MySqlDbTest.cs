using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Helpers;
using DBAS.Vault.Models;
using DBAS.Vault.Services.Interfaces;
using DBAS.Vault.Test.Properties;
using DBAS.Vault.Test.Tests.Base;
using System.Data.Common;
using VaultStrings = DBAS.Vault.Properties.Strings;

namespace DBAS.Vault.Test.Tests
{
    /// <summary>
    /// What depends on the MySQL driver.
    /// </summary>
    public class MySqlDbTest : BaseTest
    {
        [Fact]
        public async Task TestCommandsRunInTheTransaction()
        {
            IDatabase db = GetService<IDatabase>();
            Assert.True(db.IsHealthy());
            Assert.True(db.HasTransaction());

            Account account = await GetService<IAccountService>().Create(new Account()
            {
                Name = Helper.RandomString()
            });
            Assert.Equal(account.AccountId, await db.GetLastId());

            using DbConnection other = await db.OpenConnection();
            using DbCommand otherCommand = other.CreateCommand();
            Assert.False(await Exists(db, otherCommand, account));

            await db.Rollback();
            Assert.False(db.HasTransaction());

            using DbCommand command = db.CreateCommand(string.Empty);
            Assert.False(await Exists(db, command, account));
        }

        [Fact]
        public async Task TestIdsAreStoredAsText()
        {
            Account account = await GetService<IAccountService>().Create(new Account()
            {
                Name = Helper.RandomString()
            });

            IDatabase db = GetService<IDatabase>();
            using DbCommand cmd = db.CreateCommand(Strings.MySqlDbTest_AccountIds);
            cmd.Parameters.Add(db.GetParameter(nameof(Account.AccountId), account.AccountId!));

            using DbDataReader reader = await cmd.ExecuteReaderAsync(TestContext.Current.CancellationToken);
            Assert.True(await reader.ReadAsync(TestContext.Current.CancellationToken));
            Assert.Equal(account.TenantId.ToString(), reader.GetValue(0));
            Assert.Equal(account.ClientId.ToString(), reader.GetValue(1));
        }

        [Fact]
        public async Task TestTextAndNullValuesAreReadBack()
        {
            string accountName = Helper.RandomString();
            await GetService<IAccountService>().Create(new Account()
            {
                Name = accountName
            });

            ISecretService service = GetService<ISecretService>();

            foreach (string? value in new[] { Strings.MySqlDbTest_UnicodeValue, null })
            {
                string secretName = Helper.RandomString();
                await service.Create(accountName, secretName, new SecretRequest()
                {
                    value = value!
                });

                SecretResponse actual = await service.Get(accountName, secretName, null);
                Assert.Equal(value, actual.value);
            }
        }

        private static async Task<bool> Exists(IDatabase db, DbCommand cmd, Account account)
        {
            cmd.CommandText = VaultStrings.AccountService_Get;
            cmd.Parameters.Add(db.GetParameter(nameof(Account.AccountId), account.AccountId!));

            return await cmd.ExecuteScalarAsync() != null;
        }
    }
}
