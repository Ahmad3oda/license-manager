using System.IO;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicenseGenerationService
    {
        Task<byte[]> GenerateLicenseAsync(string contractDataJson, Stream reqFileStream);
        Task<byte[]> GenerateLicenseWithFingerprintAsync(string contractDataJson, byte[] fingerprint);
    }
}
