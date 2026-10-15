using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.FileHandling
{
    public class ReqFileReader : IReqFileReader
    {
        private readonly IRsaCryptoService _rsaCryptoService;

        public ReqFileReader(IRsaCryptoService rsaCryptoService)
        {
            _rsaCryptoService = rsaCryptoService;
        }

        public async Task<MachineInfo> ReadAsync(Stream stream)
        {
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            var encryptedBytes = ms.ToArray();

            var decryptedBytes = _rsaCryptoService.Decrypt(encryptedBytes);
            var jsonOptions = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
            return JsonSerializer.Deserialize<MachineInfo>(decryptedBytes, jsonOptions) 
                   ?? throw new System.InvalidOperationException("Failed to deserialize MachineInfo.");
        }
    }
}

