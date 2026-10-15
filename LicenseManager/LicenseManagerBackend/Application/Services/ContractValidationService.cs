using System;
using System.Collections.Generic;
using System.Text.Json;
using LicenseManagerBackend.Application.Interfaces;

namespace LicenseManagerBackend.Application.Services
{
    public class ContractValidationService : IContractValidationService
    {
        public void ValidateContract(string templateSchemaJson, string contractDataJson)
        {
            if (string.IsNullOrWhiteSpace(templateSchemaJson) || templateSchemaJson == "[]")
                return; // No schema, anything is valid

            using var schemaDoc = JsonDocument.Parse(templateSchemaJson);
            using var contractDoc = JsonDocument.Parse(contractDataJson);

            var schemaArray = schemaDoc.RootElement;
            if (schemaArray.ValueKind != JsonValueKind.Array)
            {
                throw new ArgumentException("TemplateSchema must be a JSON array.");
            }

            var contractObj = contractDoc.RootElement;
            if (contractObj.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("ContractData must be a JSON object.");
            }

            var errors = new List<string>();

            foreach (var rule in schemaArray.EnumerateArray())
            {
                if (!rule.TryGetProperty("key", out var keyProp) || keyProp.ValueKind != JsonValueKind.String)
                {
                    continue; // Malformed schema rule
                }

                var key = keyProp.GetString();
                if (string.IsNullOrWhiteSpace(key)) continue;

                if (!rule.TryGetProperty("type", out var typeProp) || typeProp.ValueKind != JsonValueKind.String)
                {
                    continue; // Malformed schema rule
                }

                var type = typeProp.GetString()?.ToLower();

                if (!contractObj.TryGetProperty(key, out var valueProp) || valueProp.ValueKind == JsonValueKind.Null)
                {
                    errors.Add($"Missing required field: '{key}'.");
                    continue;
                }

                bool isTypeValid = type switch
                {
                    "string" => valueProp.ValueKind == JsonValueKind.String,
                    "number" => valueProp.ValueKind == JsonValueKind.Number,
                    "boolean" => valueProp.ValueKind == JsonValueKind.True || valueProp.ValueKind == JsonValueKind.False,
                    "array" => valueProp.ValueKind == JsonValueKind.Array,
                    "object" => valueProp.ValueKind == JsonValueKind.Object,
                    "date" => valueProp.ValueKind == JsonValueKind.String && DateTime.TryParse(valueProp.GetString(), out _),
                    _ => true // Unknown type, skip validation or fail? Let's skip for flexibility
                };

                if (!isTypeValid)
                {
                    errors.Add($"Field '{key}' has invalid type. Expected {type}.");
                }
            }

            if (errors.Count > 0)
            {
                throw new ArgumentException($"Contract validation failed: {string.Join(" ", errors)}");
            }
        }
    }
}
