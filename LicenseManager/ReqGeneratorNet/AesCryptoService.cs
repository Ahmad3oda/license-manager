using System;
using System.Security.Cryptography;

namespace ReqGeneratorNet
{
    public class AesCryptoService
    {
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
