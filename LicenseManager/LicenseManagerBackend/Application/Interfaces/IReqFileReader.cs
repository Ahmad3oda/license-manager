using System.IO;
using System.Threading.Tasks;

namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IReqFileReader
    {
        Task<MachineInfo> ReadAsync(Stream stream);
    }
}

