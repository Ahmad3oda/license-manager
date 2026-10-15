using System.IO;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface ILicFileWriter
    {
        Task WriteAsync(Stream stream, string contractDataJson, byte[] key);
    }
}

