using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LicenseManagerBackend.Application.Interfaces;
using LicenseManagerBackend.Domain.Entities;
using LicenseManagerBackend.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerBackend.Application.Services
{
    public class ContractTemplateService : IContractTemplateService
    {
        private readonly IContractTemplateRepository _repository;
        private readonly IGenericRepository<Contract> _contractRepository;
        private readonly IProductRepository _productRepository;

        public ContractTemplateService(
            IContractTemplateRepository repository,
            IGenericRepository<Contract> contractRepository,
            IProductRepository productRepository)
        {
            _repository = repository;
            _contractRepository = contractRepository;
            _productRepository = productRepository;
        }

        public async Task<IEnumerable<ContractTemplateResponseDto>> GetAllAsync(long? productId = null)
        {
            var query = await _repository.GetAllAsync();
            if (productId.HasValue)
            {
                query = query.Where(t => t.ProductId == productId.Value);
            }

            var list = query.ToList();
            var dtos = new List<ContractTemplateResponseDto>();
            foreach (var t in list)
            {
                var p = await _productRepository.GetByIdAsync(t.ProductId);
                var usage = (await _contractRepository.FindAsync(c => c.TemplateId == t.Id)).Count();
                dtos.Add(new ContractTemplateResponseDto(t.Id, t.TemplateName, t.ProductId, p?.ProductName ?? "Unknown", t.TemplateSchema, t.CreatedAt, usage));
            }
            return dtos;
        }

        public async Task<PagedResponseDto<ContractTemplateResponseDto>> GetPagedAsync(ContractTemplatePagedRequest request)
        {
            var result = await _repository.GetPagedAsync(request);
            var dtos = new List<ContractTemplateResponseDto>();

            foreach (var t in result.Items)
            {
                var p = await _productRepository.GetByIdAsync(t.ProductId);
                var usage = (await _contractRepository.FindAsync(c => c.TemplateId == t.Id)).Count();
                dtos.Add(new ContractTemplateResponseDto(t.Id, t.TemplateName, t.ProductId, p?.ProductName ?? "Unknown", t.TemplateSchema, t.CreatedAt, usage));
            }

            return new PagedResponseDto<ContractTemplateResponseDto>
            {
                Page = request.Page,
                PageSize = request.PageSize,
                TotalCount = result.TotalCount,
                Items = dtos
            };
        }

        public async Task<ContractTemplateResponseDto?> GetByIdAsync(long id)
        {
            var t = await _repository.GetByIdAsync(id);
            if (t == null) return null;

            var p = await _productRepository.GetByIdAsync(t.ProductId);
            var usage = (await _contractRepository.FindAsync(c => c.TemplateId == t.Id)).Count();
            return new ContractTemplateResponseDto(t.Id, t.TemplateName, t.ProductId, p?.ProductName ?? "Unknown", t.TemplateSchema, t.CreatedAt, usage);
        }

        public async Task<ContractTemplateResponseDto> CreateAsync(CreateContractTemplateRequestDto dto)
        {
            dto.TemplateSchema = SanitizeAndValidateTemplateSchema(dto.TemplateSchema);

            var p = await _productRepository.GetByIdAsync(dto.ProductId);
            if (p == null) throw new KeyNotFoundException("Product not found.");
            
            var template = await _repository.FirstOrDefaultAsync(t => t.TemplateName == dto.TemplateName);
            if (template != null) throw new InvalidOperationException("Template name already exists.");
            
            var t = new ContractTemplate
            {
                TemplateName = dto.TemplateName,
                ProductId = dto.ProductId,
                TemplateSchema = dto.TemplateSchema,
                CreatedAt = DateTime.UtcNow
            };

            await _repository.AddAsync(t);
            await _repository.SaveChangesAsync();

            return new ContractTemplateResponseDto(t.Id, t.TemplateName, t.ProductId, p.ProductName, t.TemplateSchema, t.CreatedAt, 0);
        }

        public async Task<ContractTemplateResponseDto> UpdateAsync(long id, UpdateContractTemplateRequestDto dto)
        {
            dto.TemplateSchema = SanitizeAndValidateTemplateSchema(dto.TemplateSchema);

            var t = await _repository.GetByIdAsync(id);
            if (t == null) throw new KeyNotFoundException("Contract Template not found.");

            var template = await _repository.FirstOrDefaultAsync(x => x.TemplateName == dto.TemplateName && x.Id != id);
            if (template != null) throw new InvalidOperationException("Template name already exists.");
            
            t.TemplateName = dto.TemplateName;
            t.TemplateSchema = dto.TemplateSchema;

            _repository.Update(t);
            await _repository.SaveChangesAsync();

            var p = await _productRepository.GetByIdAsync(t.ProductId);
            var usage = (await _contractRepository.FindAsync(c => c.TemplateId == t.Id)).Count();
            return new ContractTemplateResponseDto(t.Id, t.TemplateName, t.ProductId, p?.ProductName ?? "Unknown", t.TemplateSchema, t.CreatedAt, usage);
        }

        public async Task DeleteAsync(long id)
        {
            var t = await _repository.GetByIdAsync(id);
            if (t == null) throw new KeyNotFoundException("Contract Template not found.");

            var usage = (await _contractRepository.FindAsync(c => c.TemplateId == t.Id)).Count();
            if (usage > 0)
            {
                throw new InvalidOperationException("Cannot delete a template that is in use by one or more contracts.");
            }

            _repository.Delete(t);
            await _repository.SaveChangesAsync();
        }

        private string SanitizeAndValidateTemplateSchema(string schema)
        {
            if (string.IsNullOrWhiteSpace(schema))
                throw new InvalidOperationException("Template must have at least one field.");

            if (schema.Length > 10000)
                throw new InvalidOperationException("Template schema size exceeds the 10,000 character limit.");

            try
            {
                var jsonNode = System.Text.Json.Nodes.JsonNode.Parse(schema);
                if (jsonNode is not System.Text.Json.Nodes.JsonArray jsonArray || jsonArray.Count == 0)
                {
                    throw new InvalidOperationException("Template must have at least one field.");
                }

                if (jsonArray.Count > 50)
                {
                    throw new InvalidOperationException("Template cannot exceed 50 fields.");
                }

                var keys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var element in jsonArray)
                {
                    if (element is System.Text.Json.Nodes.JsonObject obj && obj.TryGetPropertyValue("key", out var keyNode) && keyNode != null)
                    {
                        var key = keyNode.GetValue<string>();
                        if (!string.IsNullOrWhiteSpace(key))
                        {
                            key = key.Replace("\r", "").Replace("\n", "").Trim();
                            if (key.Length > 100)
                            {
                                throw new InvalidOperationException($"Field name '{key}' exceeds the 100 character limit.");
                            }
                            
                            obj["key"] = key;
                            
                            var validTypes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "string", "number", "boolean", "date" };
                            if (obj.TryGetPropertyValue("type", out var typeNode) && typeNode != null)
                            {
                                var typeVal = typeNode.GetValue<string>();
                                if (string.IsNullOrWhiteSpace(typeVal) || !validTypes.Contains(typeVal.Trim()))
                                {
                                    throw new InvalidOperationException($"Invalid field type '{typeVal}' for key '{key}'. Valid types are: string, number, boolean, date.");
                                }
                                obj["type"] = typeVal.Trim().ToLower(); // Sanitize the type as well
                            }
                            else
                            {
                                throw new InvalidOperationException($"Field '{key}' is missing a 'type' property.");
                            }

                            if (!keys.Add(key))
                            {
                                throw new InvalidOperationException($"Duplicate field name '{key}' is not allowed.");
                            }
                        }
                    }
                }
                
                return jsonArray.ToJsonString();
            }
            catch (System.Text.Json.JsonException)
            {
                throw new InvalidOperationException("Invalid template schema format.");
            }
        }
    }
}



