using DBAS.Vault.Database;
using DBAS.Vault.Database.Interfaces;
using DBAS.Vault.Initializer;
using DBAS.Vault.Jwt;
using DBAS.Vault.Jwt.Interfaces;
using DBAS.Vault.Models;
using DBAS.Vault.Services;
using DBAS.Vault.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<APIEnvironment>(builder.Configuration.GetSection(nameof(APIEnvironment)));
var env = Initializer.GetAPIEnvironment(builder.Configuration);

Initializer.Initialize(builder.Services, env);
builder.Services.AddSingleton(env);
builder.Services.AddScoped<IDatabase, MySqlDb>();
builder.Services.AddScoped<IEncryption, Encryption>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<ISecretService, SecretService>();

builder.Services.AddVaultApi(env);

var app = builder.Build();

app.UseVaultApi();
app.Run();