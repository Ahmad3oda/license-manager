using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.FileHandling
{
    public class LicFileReader : ILicFileReader
    {
        private readonly IAesCryptoService _aesCryptoService;

        public LicFileReader(IAesCryptoService aesCryptoService)
        {
            _aesCryptoService = aesCryptoService;
        }

        public async Task<LicensePayloadDto> ReadAsync(Stream stream, byte[] key)
        {
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var encryptedBytes = ms.ToArray();

            var decryptedBytes = _aesCryptoService.Decrypt(encryptedBytes, key);
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<LicensePayloadDto>(decryptedBytes, jsonOptions)
                   ?? throw new System.InvalidOperationException("Failed to deserialize LicensePayloadDto.");
        }
    }
}


