using DBAS.Vault.Properties;

namespace DBAS.Vault.Models
{
    /// <summary>
    /// The secret, or the version of it, does not exist or was deleted. Answered as Azure Key Vault does: 404.
    /// </summary>
    public class SecretNotFoundException(string name) : Exception(string.Format(Strings.Service_SecretNotFound, name))
    {

    }
}
