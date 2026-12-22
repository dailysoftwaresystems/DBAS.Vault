using Asp.Versioning;
using DBAS.Vault.Jwt;
using DBAS.Vault.Models;
using DBAS.Vault.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace DBAS.Vault.Initializer
{
    /// <summary>
    /// The HTTP side of the vault: what the API needs from the container and its request pipeline. It reaches no
    /// database, so the tests can host the same API over another <see cref="Database.Interfaces.IDatabase"/>.
    /// </summary>
    public static class VaultApi
    {
        public static void AddVaultApi(this IServiceCollection services, APIEnvironment env)
        {
            services.AddHealthChecks().AddCheck(nameof(HealthCheck), new HealthCheck(env), HealthStatus.Unhealthy, [nameof(HealthCheck)]);

            services.AddControllers().AddNewtonsoftJson(options =>
            {
                options.SerializerSettings.ContractResolver = new DefaultContractResolver();
                options.SerializerSettings.Formatting = Formatting.None;
                options.SerializerSettings.ReferenceLoopHandling = ReferenceLoopHandling.Ignore;
                options.SerializerSettings.MaxDepth = null;
                options.SerializerSettings.NullValueHandling = NullValueHandling.Ignore;
            });
            services.AddEndpointsApiExplorer();
            services.AddApiVersioning(v =>
            {
                v.DefaultApiVersion = new ApiVersion(env.Version.Major, env.Version.Minor);
                v.AssumeDefaultVersionWhenUnspecified = true;
                v.ReportApiVersions = true;
            });
            services.AddRouting(options => options.LowercaseUrls = true);

            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
                options.RequireAuthenticatedSignIn = env.ValidateIssuerSigningKey;
            })
            .AddJwtBearer(o =>
            {
                o.RequireHttpsMetadata = false;
                o.SaveToken = false;
                o.TokenValidationParameters = Encryption.GetTokenValidationParameters(env);
            });
            services.AddAuthorization();
            services.AddResponseCompression();
        }

        public static void UseVaultApi(this WebApplication app)
        {
            app.UseMiddleware<CustomMiddleware>();

            app.UseStaticFiles();
            app.UseRouting();
            app.UseAuthorization();

            app.MapHealthChecks("/health");

            app.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
                endpoints.MapControllerRoute("default", "{controller}/{action}");
            });

            app.UseHttpsRedirection();
            app.UseResponseCompression();
        }
    }
}
