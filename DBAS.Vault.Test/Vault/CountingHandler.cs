namespace DBAS.Vault.Test.Vault
{
    /// <summary>
    /// Counts the requests that reach the vault, the client library's own retries included.
    /// </summary>
    public class CountingHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
    {
        public int Count { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Count++;
            return base.SendAsync(request, cancellationToken);
        }
    }
}
