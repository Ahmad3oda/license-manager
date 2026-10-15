using System;
using System.IO;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace LicenseManagerBackend.Application.Services
{
    public class LicenseGenerationService : ILicenseGenerationService
    {
        private readonly IReqFileReader _reqFileReader;
        private readonly IFingerprintService _fingerprintService;
        private readonly ILicFileWriter _licFileWriter;
        private readonly ILogger<LicenseGenerationService> _logger;

        public LicenseGenerationService(
            IReqFileReader reqFileReader,
            IFingerprintService fingerprintService,
            ILicFileWriter licFileWriter,
            ILogger<LicenseGenerationService> logger)
        {
            _reqFileReader = reqFileReader;
            _fingerprintService = fingerprintService;
            _licFileWriter = licFileWriter;
            _logger = logger;
        }

        public async Task<byte[]> GenerateLicenseAsync(string contractDataJson, Stream reqFileStream)
        {
            try
            {
                // 1. Read and parse .req file
                var machineInfo = await _reqFileReader.ReadAsync(reqFileStream);
                if (string.IsNullOrWhiteSpace(machineInfo.ProcessorId) || string.IsNullOrWhiteSpace(machineInfo.BaseboardId))
                {
                    throw new ArgumentException("Invalid machine info in .req file.");
                }

                // 2. Generate Fingerprint (K2)
                byte[] fingerprint = _fingerprintService.GenerateMachineFingerprint(machineInfo.ProcessorId, machineInfo.BaseboardId);

                // 4. Generate .lic file content
                using var ms = new MemoryStream();
                await _licFileWriter.WriteAsync(ms, contractDataJson, fingerprint);
                
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate license.");
                throw;
            }
        }
        public async Task<byte[]> GenerateLicenseWithFingerprintAsync(string contractDataJson, byte[] fingerprint)
        {
            try
            {
                using var ms = new MemoryStream();
                await _licFileWriter.WriteAsync(ms, contractDataJson, fingerprint);
                
                return ms.ToArray();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate license with fingerprint.");
                throw;
            }
        }
    }
}

