using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Helpers;
using DBAS.Vault.Test.Properties;
using Microsoft.Data.Sqlite;
using System.Data.Common;
using System.Text.RegularExpressions;
using VaultStrings = DBAS.Vault.Properties.Strings;

namespace DBAS.Vault.Test.Local
{
    /// <summary>
    /// An in-memory SQLite database that runs the vault's own SQL, so the vault's answers are tested without a
    /// MySQL server. Its tables come from the vault's own script; what MySQL alone can prove runs in the PR pipeline.
    /// </summary>
    public class LocalDb : IDatabase
    {
        private const string GuidFormat = "D";

        private readonly string ConnectionString;
        private readonly SqliteConnection Connection;
        private DbTransaction? Transaction;

        public LocalDb(string connectionString)
        {
            ConnectionString = connectionString;
            Connection = new SqliteConnection(connectionString);
            Connection.Open();
        }

        public void CreateTables()
        {
            string script = EnvironmentHelper.ReadResource(VaultStrings.DatabaseScriptFile);
            script = Regex.Replace(script, @"INT NOT NULL AUTO_INCREMENT", "INTEGER PRIMARY KEY AUTOINCREMENT");
            script = Regex.Replace(script, @"\tPRIMARY KEY\(\w+\),\r?\n", string.Empty);
            script = Regex.Replace(script, @"UNIQUE KEY \w+\(", "UNIQUE (");
            // MySQL compares text without case, SQLite with it.
            script = Regex.Replace(script, @"VARCHAR\(\d+\)", "$0 COLLATE NOCASE");

            using DbCommand cmd = CreateCommand(script);
            cmd.ExecuteNonQuery();
        }

        public async Task<DbConnection> OpenConnection(bool mainDb = true)
        {
            SqliteConnection connection = new(ConnectionString);
            await connection.OpenAsync();
            return connection;
        }

        public DbConnection GetConnection()
        {
            return Connection;
        }

        public DbCommand CreateCommand(string query)
        {
            SqliteCommand cmd = Connection.CreateCommand();
            cmd.CommandText = query;
            return cmd;
        }

        public DbParameter GetParameter(string name, object value)
        {
            // MySql.Data writes a Guid in this form.
            return new SqliteParameter(name, value is Guid guid ? guid.ToString(GuidFormat) : value);
        }

        public async Task<int?> GetLastId()
        {
            using DbCommand cmd = CreateCommand(Strings.LocalVault_LastInsertedId);
            return Convert.ToInt32(await cmd.ExecuteScalarAsync());
        }

        public bool HasTransaction()
        {
            return Transaction != null;
        }

        public async Task BeginTransaction()
        {
            Transaction ??= await Connection.BeginTransactionAsync();
        }

        public async Task Commit()
        {
            await Transaction!.CommitAsync();
        }

        public async Task Rollback()
        {
            await Transaction!.RollbackAsync();
        }

        public bool IsHealthy()
        {
            return true;
        }

        public void Dispose()
        {
            Connection.Dispose();
            GC.SuppressFinalize(this);
        }
    }
}
