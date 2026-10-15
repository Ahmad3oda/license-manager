using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.FileHandling
{
    public class ReqFileWriter : IReqFileWriter
    {
        private readonly IRsaCryptoService _rsaCryptoService;

        public ReqFileWriter(IRsaCryptoService rsaCryptoService)
        {
            _rsaCryptoService = rsaCryptoService;
        }

        public async Task WriteAsync(Stream stream, MachineInfo machineInfo)
        {
            var jsonOptions = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
            var jsonBytes = JsonSerializer.SerializeToUtf8Bytes(machineInfo, jsonOptions);

            var encryptedBytes = _rsaCryptoService.Encrypt(jsonBytes);
            
            await stream.WriteAsync(encryptedBytes, 0, encryptedBytes.Length);
        }
    }
}

