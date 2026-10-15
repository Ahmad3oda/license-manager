using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace ReqGeneratorNet
{
    public class LicFileReader
    {
        private readonly HardwareInfoProvider _hardwareProvider;
        private readonly AesCryptoService _aesCryptoService;

        public LicFileReader(HardwareInfoProvider hardwareProvider, AesCryptoService aesCryptoService)
        {
            _hardwareProvider = hardwareProvider;
            _aesCryptoService = aesCryptoService;
        }

        public string ReadAndDecrypt(string inputPath)
        {
            // 1. Get Hardware Info
            var hardwareInfo = _hardwareProvider.GetMachineInfo();
            var processorId = hardwareInfo.GetType().GetProperty("processorId")?.GetValue(hardwareInfo, null)?.ToString();
            var baseboardId = hardwareInfo.GetType().GetProperty("baseboardId")?.GetValue(hardwareInfo, null)?.ToString();

            if (string.IsNullOrWhiteSpace(processorId) || string.IsNullOrWhiteSpace(baseboardId))
            {
                throw new Exception("Could not retrieve hardware information to generate decryption key.");
            }

            // 2. Generate Fingerprint (Key)
            string payload = $"{processorId}|{baseboardId}";
            byte[] key = SHA256.HashData(Encoding.UTF8.GetBytes(payload));

            // 3. Read encrypted file
            var absPath = Path.GetFullPath(inputPath);
            if (!File.Exists(absPath))
            {
                throw new FileNotFoundException($"License file not found: {absPath}");
            }
            byte[] encryptedData = File.ReadAllBytes(absPath);

            // 4. Decrypt payload
            byte[] decryptedData = _aesCryptoService.Decrypt(encryptedData, key);

            // 5. Pretty print JSON
            var jsonString = Encoding.UTF8.GetString(decryptedData);
            try
            {
                var parsedJson = JsonDocument.Parse(jsonString);
                return JsonSerializer.Serialize(parsedJson, new JsonSerializerOptions { WriteIndented = true });
            }
            catch
            {
                return jsonString; // Return raw string if JSON parsing fails
            }
        }
    }
}
