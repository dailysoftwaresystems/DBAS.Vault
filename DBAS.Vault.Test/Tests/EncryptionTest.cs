using DBAS.Vault.Jwt;
using DBAS.Vault.Test.Local;
using DBAS.Vault.Test.Properties;

namespace DBAS.Vault.Test.Tests
{
    /// <summary>
    /// What version 7.5 wrote - the values in the database, the tokens the accounts hold - is still read.
    /// </summary>
    public class EncryptionTest
    {
        [Fact]
        public void TestValueOfVersion75IsStillRead()
        {
            Encryption encryption = new(LocalVault.GetEnvironment());

            Assert.Equal(Strings.Encryption_Version75Value, encryption.Decrypt(Strings.Encryption_Version75ValueEncrypted));
            Assert.Equal(Strings.Encryption_Version75ValueEncrypted, encryption.Encrypt(Strings.Encryption_Version75Value));
        }

        [Fact]
        public void TestTokenOfVersion75IsStillGood()
        {
            Encryption encryption = new(LocalVault.GetEnvironment());

            Assert.True(encryption.IsTokenValid(Strings.Encryption_Version75Token));
            Assert.False(encryption.IsTokenValid(Strings.Encryption_AccountName));
        }
    }
}
