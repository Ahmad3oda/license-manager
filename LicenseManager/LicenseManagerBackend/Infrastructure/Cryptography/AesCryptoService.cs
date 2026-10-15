using System;
using System.Security.Cryptography;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.Cryptography
{
    public class AesCryptoService : IAesCryptoService
    {
        public byte[] Encrypt(byte[] plainText, byte[] key)
        {
            if (key == null || key.Length != 32)
                throw new ArgumentException("Key must be 32 bytes for AES-256.", nameof(key));

            byte[] nonce = new byte[12];
            RandomNumberGenerator.Fill(nonce);
            
            byte[] tag = new byte[16];
            byte[] cipherText = new byte[plainText.Length];

            using (var aes = new AesGcm(key, 16))
            {
                aes.Encrypt(nonce, plainText, cipherText, tag);
            }

            // Envelope: Nonce (12) + CipherText + Tag (16)
            var result = new byte[nonce.Length + cipherText.Length + tag.Length];
            Buffer.BlockCopy(nonce, 0, result, 0, nonce.Length);
            Buffer.BlockCopy(cipherText, 0, result, nonce.Length, cipherText.Length);
            Buffer.BlockCopy(tag, 0, result, nonce.Length + cipherText.Length, tag.Length);

            return result;
        }

        public byte[] Decrypt(byte[] cipherText, byte[] key)
        {
            if (key == null || key.Length != 32)
                throw new ArgumentException("Key must be 32 bytes for AES-256.", nameof(key));

            if (cipherText.Length < 28) // 12 (nonce) + 16 (tag)
                throw new ArgumentException("Invalid cipherText length.");

            var nonce = new byte[12];
            var tag = new byte[16];
            var cipher = new byte[cipherText.Length - 28];

            Buffer.BlockCopy(cipherText, 0, nonce, 0, 12);
            Buffer.BlockCopy(cipherText, 12, cipher, 0, cipher.Length);
            Buffer.BlockCopy(cipherText, 12 + cipher.Length, tag, 0, 16);

            var plainText = new byte[cipher.Length];

            using (var aes = new AesGcm(key, 16))
            {
                aes.Decrypt(nonce, cipher, tag, plainText);
            }

            return plainText;
        }
    }
}
