using System;
using System.Security.Cryptography;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace LicenseManagerBackend.Infrastructure.Cryptography
{
    public class RsaCryptoService : IRsaCryptoService
    {
        private readonly string _privateKeyBase64;
        private readonly string _publicKeyBase64;
        private readonly ILogger<RsaCryptoService> _logger;

        public RsaCryptoService(IConfiguration configuration, ILogger<RsaCryptoService> logger)
        {
            _logger = logger;
            _privateKeyBase64 = configuration["CryptoSettings:RsaPrivateKeyBase64"] 
                ?? throw new InvalidOperationException("RSA Private Key not configured.");
            _publicKeyBase64 = configuration["CryptoSettings:RsaPublicKeyBase64"] 
                ?? throw new InvalidOperationException("RSA Public Key not configured.");
        }

        public byte[] Decrypt(byte[] cipherText)
        {
            try
            {
                using var rsa = RSA.Create();
                rsa.ImportRSAPrivateKey(Convert.FromBase64String(_privateKeyBase64), out _);
                return rsa.Decrypt(cipherText, RSAEncryptionPadding.OaepSHA256);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RSA Decryption failed.");
                throw new CryptographicException("Decryption failed.", ex);
            }
        }

        public byte[] Encrypt(byte[] plainText)
        {
            try
            {
                using var rsa = RSA.Create();
                rsa.ImportRSAPublicKey(Convert.FromBase64String(_publicKeyBase64), out _);
                return rsa.Encrypt(plainText, RSAEncryptionPadding.OaepSHA256);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "RSA Encryption failed.");
                throw new CryptographicException("Encryption failed.", ex);
            }
        }
    }
}
