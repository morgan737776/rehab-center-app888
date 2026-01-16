using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using RehabCenter.Application.Services.Interfaces;
using RehabCenter.Core.Entities;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы со справочником МКФ
/// </summary>
[ApiController]
[Route("api/icf-codes")]
[Authorize]
public class IcfCodesController : ControllerBase
{
    private readonly IIcfService _icfService;
    private readonly ILogger<IcfCodesController> _logger;

    public IcfCodesController(
        IIcfService icfService,
        ILogger<IcfCodesController> logger)
    {
        _icfService = icfService;
        _logger = logger;
    }

    /// <summary>
    /// Поиск кодов МКФ по ключевым словам
    /// </summary>
    [HttpGet("search")]
    [ProducesResponseType(typeof(List<ICFCode>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest(new { error = "Query parameter 'q' is required" });

        var codes = await _icfService.SearchCodesAsync(q, cancellationToken);
        return Ok(codes);
    }

    /// <summary>
    /// Получить код МКФ по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ICFCode), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var code = await _icfService.GetCodeByIdAsync(id, cancellationToken);
        if (code == null)
            return NotFound(new { error = "ICF code not found", id });

        return Ok(code);
    }

    /// <summary>
    /// Получить код МКФ по коду (например, "d450")
    /// </summary>
    [HttpGet("code/{code}")]
    [ProducesResponseType(typeof(ICFCode), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByCode(string code, CancellationToken cancellationToken = default)
    {
        var icfCode = await _icfService.GetCodeByCodeAsync(code, cancellationToken);
        if (icfCode == null)
            return NotFound(new { error = "ICF code not found", code });

        return Ok(icfCode);
    }

    /// <summary>
    /// Получить дерево МКФ (иерархия)
    /// </summary>
    [HttpGet("tree")]
    [ProducesResponseType(typeof(List<ICFCode>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTree([FromQuery] string? category = null, CancellationToken cancellationToken = default)
    {
        var codes = await _icfService.GetTreeAsync(category, cancellationToken);
        return Ok(codes);
    }

    /// <summary>
    /// Получить все коды МКФ для домена (b, s, d, e)
    /// </summary>
    [HttpGet("domain/{domain}")]
    [ProducesResponseType(typeof(List<ICFCode>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetByDomain(string domain, CancellationToken cancellationToken = default)
    {
        var codes = await _icfService.GetCodesByDomainAsync(domain, cancellationToken);
        return Ok(codes);
    }
}

