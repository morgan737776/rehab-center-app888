using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RehabCenter.Application.DTOs.Contracts;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Enums;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public class ContractsController : ControllerBase
{
    private readonly IContractService _contractService;
    private readonly ILogger<ContractsController> _logger;

    public ContractsController(
        IContractService contractService,
        ILogger<ContractsController> logger)
    {
        _contractService = contractService;
        _logger = logger;
    }

    /// <summary>
    /// Получить список договоров с фильтрацией и пагинацией
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetContracts(
        [FromQuery] ContractType? type = null,
        [FromQuery] string? search = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 100)
    {
        try
        {
            var (contracts, totalCount) = await _contractService.GetContractsAsync(
                type, search, startDate, endDate, page, pageSize);

            return Ok(new
            {
                data = contracts,
                totalCount,
                page,
                pageSize,
                totalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении списка договоров");
            return StatusCode(500, new { message = "Ошибка при получении списка договоров", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить договор по ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetContract(Guid id)
    {
        try
        {
            var contract = await _contractService.GetContractByIdAsync(id);
            if (contract == null)
                return NotFound(new { message = "Договор не найден" });

            return Ok(contract);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении договора {ContractId}", id);
            return StatusCode(500, new { message = "Ошибка при получении договора", error = ex.Message });
        }
    }

    /// <summary>
    /// Создать новый договор
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Billing")]
    public async Task<IActionResult> CreateContract([FromBody] CreateContractDto dto)
    {
        try
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var contract = await _contractService.CreateContractAsync(dto);
            return CreatedAtAction(nameof(GetContract), new { id = contract.Id }, contract);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании договора");
            return StatusCode(500, new { message = "Ошибка при создании договора", error = ex.Message });
        }
    }

    /// <summary>
    /// Обновить договор
    /// </summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Billing")]
    public async Task<IActionResult> UpdateContract(Guid id, [FromBody] UpdateContractDto dto)
    {
        try
        {
            if (id != dto.Id)
                return BadRequest(new { message = "ID в URL не совпадает с ID в теле запроса" });

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var contract = await _contractService.UpdateContractAsync(dto);
            return Ok(contract);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при обновлении договора {ContractId}", id);
            return StatusCode(500, new { message = "Ошибка при обновлении договора", error = ex.Message });
        }
    }

    /// <summary>
    /// Удалить договор (мягкое удаление)
    /// </summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin,Billing")]
    public async Task<IActionResult> DeleteContract(Guid id)
    {
        try
        {
            var result = await _contractService.DeleteContractAsync(id);
            if (!result)
                return NotFound(new { message = "Договор не найден" });

            return Ok(new { message = "Договор успешно удален" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при удалении договора {ContractId}", id);
            return StatusCode(500, new { message = "Ошибка при удалении договора", error = ex.Message });
        }
    }

    /// <summary>
    /// Получить аналитику по договорам
    /// </summary>
    [HttpGet("analytics")]
    public async Task<IActionResult> GetAnalytics(
        [FromQuery] ContractType? type = null,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var analytics = await _contractService.GetAnalyticsAsync(type, startDate, endDate);
            return Ok(analytics);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при получении аналитики по договорам");
            return StatusCode(500, new { message = "Ошибка при получении аналитики", error = ex.Message });
        }
    }
}

