using DBAS.Vault.Test.Local;
using DBAS.Vault.Test.Properties;
using DBAS.Vault.Test.Tests.Base;

namespace DBAS.Vault.Test.Tests
{
    /// <summary>
    /// The vault's answers from the API hosted in this process: needs no database server and no container.
    /// </summary>
    public class LocalSecretAnswersTest : SecretAnswersTest
    {
        private LocalVault? Vault;

        protected override Uri BaseUri => new(Strings.LocalVault_BaseUrl);

        protected override async Task Start()
        {
            Vault = await LocalVault.Start();
        }

        protected override async Task Stop()
        {
            await Vault!.DisposeAsync();
        }

        protected override HttpMessageHandler CreateHandler()
        {
            return Vault!.CreateHandler();
        }
    }
}
