using DBAS.Vault.Helpers;
using MySqlConnector;
using VaultStrings = DBAS.Vault.Properties.Strings;

namespace DBAS.Vault.Test.Tests
{
    /// <summary>
    /// The driver reads the vault's connection string as it is meant. Needs no database.
    /// </summary>
    public class ConnectionStringTest
    {
        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void TestDriverReadsConnectionString(bool mainDb)
        {
            string host = Helper.RandomString();
            uint port = (uint)Helper.RandomInt(1, ushort.MaxValue);
            string user = Helper.RandomString();
            string password = Helper.RandomString();
            string database = mainDb ? string.Format(VaultStrings.MySql_DatabaseNameString, VaultStrings.DatabaseName) : string.Empty;

            MySqlConnectionStringBuilder actual = new(string.Format(VaultStrings.ConnectionString, host, port, user, password, database));

            Assert.Equal(host, actual.Server);
            Assert.Equal(port, actual.Port);
            Assert.Equal(user, actual.UserID);
            Assert.Equal(password, actual.Password);
            Assert.Equal(mainDb ? VaultStrings.DatabaseName : string.Empty, actual.Database);
            Assert.True(actual.AllowPublicKeyRetrieval);
            Assert.Equal(MySqlSslMode.Disabled, actual.SslMode);
        }
    }
}
