using RehabCenter.Core.Enums;
using System.ComponentModel.DataAnnotations;

namespace RehabCenter.Application.DTOs.Contracts;

/// <summary>
/// DTO для обновления договора
/// </summary>
public class UpdateContractDto : CreateContractDto
{
    [Required]
    public Guid Id { get; set; }
}

