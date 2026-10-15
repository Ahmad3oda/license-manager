using System.IO;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IReqFileWriter
    {
        Task WriteAsync(Stream stream, MachineInfo machineInfo);
    }
}

