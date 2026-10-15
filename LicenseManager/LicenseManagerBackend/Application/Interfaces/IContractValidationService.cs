namespace LicenseManagerBackend.Application.Interfaces
{
    public interface IContractValidationService
    {
        void ValidateContract(string templateSchemaJson, string contractDataJson);
    }
}
