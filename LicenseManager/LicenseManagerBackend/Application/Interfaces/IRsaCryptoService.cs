namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IRsaCryptoService
    {
        byte[] Decrypt(byte[] cipherText);
        byte[] Encrypt(byte[] plainText);
    }
}
