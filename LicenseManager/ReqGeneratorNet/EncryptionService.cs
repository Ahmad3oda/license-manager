using System;
using System.Security.Cryptography;

namespace ReqGeneratorNet
{
    public class EncryptionService
    {
        private readonly string _publicKeyBase64;

        public EncryptionService(string publicKeyBase64)
        {
            _publicKeyBase64 = publicKeyBase64;
        }

        public byte[] Encrypt(byte[] data)
        {
            try
            {
                using var rsa = RSA.Create();
                // Match the backend RsaCryptoService.cs
                rsa.ImportRSAPublicKey(Convert.FromBase64String(_publicKeyBase64), out _);
                
                // Use RSAEncryptionPadding.OaepSHA256
                return rsa.Encrypt(data, RSAEncryptionPadding.OaepSHA256);
            }
            catch (Exception ex)
            {
                throw new CryptographicException("Encryption failed.", ex);
            }
        }
    }
}
