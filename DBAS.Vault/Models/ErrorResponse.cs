namespace DBAS.Vault.Models
{
    public class ErrorResponseDetail
    {
        public required string code { get; set; }
        public required string message { get; set; }
    }

    /// <summary>
    /// The body of an error in Azure Key Vault's shape.
    /// </summary>
    public class ErrorResponse
    {
        public required ErrorResponseDetail error { get; set; }
    }
}
