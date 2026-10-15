using System.IO;
using System.Text.Json;

namespace ReqGeneratorNet
{
    public class ReqFileWriter
    {
        private readonly HardwareInfoProvider _hardwareProvider;
        private readonly EncryptionService _encryptionService;

        public ReqFileWriter(HardwareInfoProvider hardwareProvider, EncryptionService encryptionService)
        {
            _hardwareProvider = hardwareProvider;
            _encryptionService = encryptionService;
        }

        public string GenerateAndSave(string outputPath = "machine.req")
        {
            // 1. Get Hardware Info
            var info = _hardwareProvider.GetMachineInfo();
            
            // 2. Serialize to JSON bytes
            var jsonString = JsonSerializer.Serialize(info);
            var jsonBytes = System.Text.Encoding.UTF8.GetBytes(jsonString);
            
            // 3. Encrypt payload
            var encryptedData = _encryptionService.Encrypt(jsonBytes);
            
            // 4. Save raw encrypted bytes to file
            var absPath = Path.GetFullPath(outputPath);
            File.WriteAllBytes(absPath, encryptedData);
            
            return absPath;
        }
    }
}
