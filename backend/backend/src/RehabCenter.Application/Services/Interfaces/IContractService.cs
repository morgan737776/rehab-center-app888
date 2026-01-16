using RehabCenter.Application.DTOs.Contracts;
using RehabCenter.Core.Enums;

namespace RehabCenter.Application.Services.Interfaces;

public interface IContractService
{
    Task<ContractDto> CreateContractAsync(CreateContractDto dto);
    Task<ContractDto> UpdateContractAsync(UpdateContractDto dto);
    Task<bool> DeleteContractAsync(Guid id);
    Task<ContractDto?> GetContractByIdAsync(Guid id);
    Task<(List<ContractDto> contracts, int totalCount)> GetContractsAsync(
        ContractType? type = null,
        string? search = null,
        DateTime? startDate = null,
        DateTime? endDate = null,
        int page = 1,
        int pageSize = 100);
    Task<ContractAnalyticsDto> GetAnalyticsAsync(ContractType? type = null, DateTime? startDate = null, DateTime? endDate = null);
}

