using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Initializer;
using DBAS.Vault.Jwt;
using DBAS.Vault.Jwt.Interfaces;
using DBAS.Vault.Models;
using DBAS.Vault.Services;
using DBAS.Vault.Services.Interfaces;
using DBAS.Vault.Test.Properties;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace DBAS.Vault.Test.Local
{
    /// <summary>
    /// The vault's API hosted in the test process, over a <see cref="LocalDb"/>.
    /// </summary>
    public sealed class LocalVault : IAsyncDisposable
    {
        private readonly WebApplication App;
        private readonly LocalDb Database;

        private LocalVault(WebApplication app, LocalDb database)
        {
            App = app;
            Database = database;
        }

        public static APIEnvironment GetEnvironment()
        {
            return new APIEnvironment()
            {
                Environment = APIEnvironment.EnvironmentName.LocalApp,
                EncryptValues = true,
                Secret = Strings.LocalVault_Secret,
                JWTIssuer = Strings.LocalVault_JwtIssuer,
                JWTAudience = Strings.LocalVault_JwtAudience,
                KeyVaultAPIUrl = new Uri(Strings.LocalVault_BaseUrl),
                ValidateIssuerSigningKey = true,
                Version = typeof(VaultApi).Assembly.GetName().Version
            };
        }

        public static async Task<LocalVault> Start()
        {
            string connectionString = string.Format(Strings.LocalVault_ConnectionString, Guid.NewGuid());
            // An in-memory database lives as long as one connection to it is open.
            LocalDb database = new(connectionString);
            database.CreateTables();

            APIEnvironment environment = GetEnvironment();
            WebApplicationBuilder builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions()
            {
                ApplicationName = typeof(VaultApi).Assembly.GetName().Name
            });

            builder.WebHost.UseTestServer();
            builder.Services.AddHttpContextAccessor();
            builder.Services.AddSingleton(environment);
            builder.Services.AddScoped<IDatabase>(_ => new LocalDb(connectionString));
            builder.Services.AddScoped<IEncryption, Encryption>();
            builder.Services.AddScoped<IAccountService, AccountService>();
            builder.Services.AddScoped<ISecretService, SecretService>();
            builder.Services.AddVaultApi(environment);

            WebApplication app = builder.Build();
            app.UseVaultApi();
            await app.StartAsync();

            return new LocalVault(app, database);
        }

        public HttpMessageHandler CreateHandler()
        {
            return App.GetTestServer().CreateHandler();
        }

        public async ValueTask DisposeAsync()
        {
            await App.DisposeAsync();
            Database.Dispose();
        }
    }
}
