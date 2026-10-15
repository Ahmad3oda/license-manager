namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IFingerprintService
    {
        byte[] GenerateMachineFingerprint(string processorId, string baseboardId);
    }
}
