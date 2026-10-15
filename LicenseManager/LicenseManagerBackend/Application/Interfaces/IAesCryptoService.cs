namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IAesCryptoService
    {
        byte[] Encrypt(byte[] plainText, byte[] key);
        byte[] Decrypt(byte[] cipherText, byte[] key);
    }
}
