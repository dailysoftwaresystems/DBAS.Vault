using DBAS.Vault.Models;
using DBAS.Vault.Properties;
using Newtonsoft.Json;
using System.Net;

namespace DBAS.Vault.Services
{
    public class CustomMiddleware
    {
        private readonly RequestDelegate _next;

        public CustomMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext httpContext)
        {
            try
            {
                await _next.Invoke(httpContext);
            }
            catch (SecretNotFoundException ex)
            {
                ErrorResponse content = new()
                {
                    error = new ErrorResponseDetail()
                    {
                        code = Strings.Error_SecretNotFoundCode,
                        message = ex.Message
                    }
                };

                httpContext.Response.ContentType = Strings.Error_ContentType;
                httpContext.Response.StatusCode = (int)HttpStatusCode.NotFound;
                await httpContext.Response.WriteAsync(JsonConvert.SerializeObject(content));
            }
            catch (Exception ex)
            {
                var code = HttpStatusCode.InternalServerError;

                var content = new
                {
                    Exception = ex.GetType(),
                    Error = ex.Message,
                    Stack = ex.StackTrace
                };

                var result = JsonConvert.SerializeObject(content);
                httpContext.Response.ContentType = "application/json";
                httpContext.Response.StatusCode = (int)code;
                await httpContext.Response.WriteAsync(result);
            }
        }
    }
}
