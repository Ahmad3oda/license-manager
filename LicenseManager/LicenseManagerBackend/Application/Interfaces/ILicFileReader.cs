using System.IO;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicFileReader
    {
        Task<LicensePayloadDto> ReadAsync(Stream stream, byte[] key);
    }
}


