using System;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Infrastructure.Cryptography
{
    public class FingerprintService : IFingerprintService
    {
        public byte[] GenerateMachineFingerprint(string processorId, string baseboardId)
        {
            if (string.IsNullOrWhiteSpace(processorId))
                throw new ArgumentException("ProcessorId cannot be empty", nameof(processorId));
            if (string.IsNullOrWhiteSpace(baseboardId))
                throw new ArgumentException("BaseboardId cannot be empty", nameof(baseboardId));

            string normalizedProcessorId = NormalizeFingerprint(processorId);
            string normalizedBaseboardId = NormalizeFingerprint(baseboardId);

            string payload = $"{normalizedProcessorId}|{normalizedBaseboardId}";
            byte[] inputBytes = Encoding.UTF8.GetBytes(payload);
            
            return SHA256.HashData(inputBytes);
        }

        private string NormalizeFingerprint(string input)
        {
            if (string.IsNullOrEmpty(input)) return string.Empty;
            
            // Strip whitespace/special characters and enforce uppercase
            return Regex.Replace(input, "[^a-zA-Z0-9]", "").ToUpperInvariant();
        }
    }
}
