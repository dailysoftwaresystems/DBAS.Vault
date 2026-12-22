using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Models;
using DBAS.Vault.Properties;
using MySqlConnector;
using System.Data.Common;

namespace DBAS.Vault.Database
{
    public class MySqlDb : IDatabase
    {
        private readonly APIEnvironment Environment;
        private MySqlConnection Connection;
        private MySqlTransaction Transaction;
        private static readonly SemaphoreSlim Semaphore = new(1);

        public MySqlDb(APIEnvironment env)
        {
            Environment = env;
            Connection = (MySqlConnection)OpenConnection().Result;
        }

        public MySqlDb(APIEnvironment env, bool openConnection)
        {
            Environment = env;

            if (openConnection)
            {
                Connection = (MySqlConnection)OpenConnection().Result;
            }
        }

        public async Task<DbConnection> OpenConnection(bool mainDb = true)
        {

            await Semaphore.WaitAsync();

            try
            {
                string dbString = mainDb ? string.Format(Strings.MySql_DatabaseNameString, Strings.DatabaseName) : string.Empty;

                string connString = string.Format(Strings.ConnectionString, Environment.DatabaseHost, Environment.DatabasePort, Environment.DatabaseUser, Environment.DatabasePassword, dbString);
                var connection = new MySqlConnection(connString);
                await connection.OpenAsync();

                return connection;
            }
            catch (Exception ex)
            {
                var message = string.Format(Strings.MySql_UnableToConnectMessage, Environment.DatabaseHost, Environment.DatabasePort, Enum.GetName(Environment.Environment));
                throw new Exception(message, ex);
            }
            finally
            {
                Semaphore.Release();
            }
        }

        public DbConnection GetConnection()
        {
            return Connection;
        }

        public DbCommand CreateCommand(string query)
        {
            MySqlCommand cmd = Connection.CreateCommand();
            cmd.CommandText = query;
            // The driver refuses a command that does not name its connection's open transaction.
            cmd.Transaction = Transaction;
            return cmd;
        }

        public DbParameter GetParameter(string name, object value)
        {
            return new MySqlParameter(name, value);
        }

        public async Task<int?> GetLastId()
        {
            using DbCommand cmd = CreateCommand(Strings.MySql_GetLastInsertedId);
            var result = await cmd.ExecuteScalarAsync();
            return result == null ? null : Convert.ToInt32(result.ToString());
        }

        public void Dispose()
        {
            try
            {
                Connection?.Dispose();
                Connection = null;
            }
            catch
            {

            }

            GC.SuppressFinalize(this);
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
            if (Environment.Environment == APIEnvironment.EnvironmentName.LocalApp || Environment.Environment == APIEnvironment.EnvironmentName.ProdApp)
            {
                await Transaction?.CommitAsync();
                Transaction = null;
            }
        }

        public async Task Rollback()
        {
            if (Transaction != null)
            {
                await Transaction.RollbackAsync();
                Transaction = null;
            }
        }

        public bool IsHealthy()
        {
            return Connection.Ping();
        }
    }
}
