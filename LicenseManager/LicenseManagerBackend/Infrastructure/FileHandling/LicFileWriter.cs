using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.FileHandling
{
    public class LicFileWriter : ILicFileWriter
    {
        private readonly IAesCryptoService _aesCryptoService;

        public LicFileWriter(IAesCryptoService aesCryptoService)
        {
            _aesCryptoService = aesCryptoService;
        }

        public async Task WriteAsync(Stream stream, string contractDataJson, byte[] key)
        {
            var jsonBytes = Encoding.UTF8.GetBytes(contractDataJson);
            var encryptedBytes = _aesCryptoService.Encrypt(jsonBytes, key);
            
            await stream.WriteAsync(encryptedBytes, 0, encryptedBytes.Length);
        }
    }
}

