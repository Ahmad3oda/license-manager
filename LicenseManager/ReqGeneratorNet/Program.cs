using System;

namespace ReqGeneratorNet
{
    class Program
    {
        private const string PublicKeyBase64 = "MIIBCgKCAQEAtOWnAzvKR9d7WBdYleIw9pO8EIA5CQ88i6P5DrmWsKw0AnHlAvJAv0IwPyJwD1Q3rkk+j1vrp2pDxMmBMXSjsWi6dRfqZGuBaeic0WR3WtVm7/9bjwPD2GE8mWmaKvNyA68KPzDQQ1mrl8hBQ/2BXUqD9rCXe1erD97e8BiFxTu7zXX2dGUqVCWHTGBQmsSbKWUtE0uIN68MFQ03vQ57H5J5Lg6UvNlgNdAmgKODeoEPLLeMNpVCPUMKj1k1C0+zhX2JTGgKjfHbeXrAjMfMBHX4qv3ZQf8Gcp+zanPaUeyM/AMAtOLveowBbDcW6sbLhvLkvmJYNbrGDAbccrdpeQIDAQAB";

        static void Main(string[] args)
        {
            Console.WriteLine("========================================");
            Console.WriteLine("  License Manager - Client Utility");
            Console.WriteLine("========================================");
            Console.WriteLine("1. Generate machine.req");
            Console.WriteLine("2. Read and decrypt license (.lic)");
            Console.Write("\nSelect option [1]: ");
            
            var option = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(option)) option = "1";

            if (option == "1")
            {
                GenerateReq();
            }
            else if (option == "2")
            {
                ReadLic();
            }
            else
            {
                Console.WriteLine("Invalid option.");
            }

            Console.WriteLine("\nPress Enter to exit...");
            Console.ReadLine();
        }

        static void GenerateReq()
        {
            Console.Write("\nEnter output file path [default: machine.req]: ");
            var outputPath = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(outputPath)) outputPath = "machine.req";

            Console.WriteLine("\n[1/3] Reading hardware identifiers...");
            var hardwareProvider = new HardwareInfoProvider();
            
            EncryptionService encryptionService;
            try
            {
                encryptionService = new EncryptionService(PublicKeyBase64);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Failed to initialize encryption: {ex.Message}");
                return;
            }
            
            var writer = new ReqFileWriter(hardwareProvider, encryptionService);

            try
            {
                Console.WriteLine("[2/3] Generating payload...");
                Console.WriteLine("[3/3] Encrypting and saving file...");
                var savedPath = writer.GenerateAndSave(outputPath);
                Console.WriteLine($"\n[SUCCESS] Request file generated successfully at:\n{savedPath}");
                Console.WriteLine("\nPlease upload this file in the License Portal to request your license.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Failed to generate request file: {ex.Message}");
            }
        }

        static void ReadLic()
        {
            Console.Write("\nEnter license file path [default: license.lic]: ");
            var inputPath = Console.ReadLine()?.Trim();
            if (string.IsNullOrEmpty(inputPath)) inputPath = "license.lic";

            Console.WriteLine("\n[1/2] Reading hardware identifiers to generate decryption key...");
            var hardwareProvider = new HardwareInfoProvider();
            var aesCryptoService = new AesCryptoService();
            var reader = new LicFileReader(hardwareProvider, aesCryptoService);

            try
            {
                Console.WriteLine($"[2/2] Reading and decrypting {inputPath}...");
                var decryptedContent = reader.ReadAndDecrypt(inputPath);
                
                Console.WriteLine("\n--- LICENSE CONTENT ---");
                Console.WriteLine(decryptedContent);
                Console.WriteLine("-----------------------");
                Console.WriteLine("\n[SUCCESS] License read successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n[ERROR] Failed to read license file: {ex.Message}");
                Console.WriteLine("Ensure this license was generated for this specific machine.");
            }
        }
    }
}
