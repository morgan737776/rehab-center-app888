using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.ComponentModel.DataAnnotations;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using System.Security.Claims;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для работы с умными фразами (Smart Phrases)
/// Позволяет врачам создавать свои фразы-клише для быстрого ввода в клинических документах
/// </summary>
[ApiController]
[Route("api/clinical/smart-phrases")]
[Authorize]
public class SmartPhrasesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SmartPhrasesController> _logger;

    public SmartPhrasesController(
        RehabCenterDbContext context,
        ILogger<SmartPhrasesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    /// <summary>
    /// Получить все умные фразы для текущего пользователя (включая глобальные)
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<SmartPhraseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetAll([FromQuery] string? category = null)
    {
        var userId = GetCurrentUserId();
        
        var query = _context.SmartPhrases
            .AsNoTracking()
            .Where(sp => !sp.IsDeleted && (sp.UserId == userId || sp.IsGlobal));

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(sp => sp.Category == category);
        }

        var phrases = await query
            .OrderByDescending(sp => sp.IsGlobal) // Глобальные сначала
            .ThenByDescending(sp => sp.UsageCount) // Популярные сначала
            .ThenBy(sp => sp.ShortCode)
            .Select(sp => new SmartPhraseDto
            {
                Id = sp.Id,
                ShortCode = sp.ShortCode,
                FullText = sp.FullText,
                Category = sp.Category,
                Description = sp.Description,
                IsGlobal = sp.IsGlobal,
                UsageCount = sp.UsageCount,
                LastUsedAt = sp.LastUsedAt,
                CreatedAt = sp.CreatedAt
            })
            .ToListAsync();

        return Ok(phrases);
    }

    /// <summary>
    /// Получить умную фразу по ID
    /// </summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(SmartPhraseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetById(Guid id)
    {
        var userId = GetCurrentUserId();
        
        var phrase = await _context.SmartPhrases
            .AsNoTracking()
            .Where(sp => sp.Id == id 
                && !sp.IsDeleted 
                && (sp.UserId == userId || sp.IsGlobal))
            .Select(sp => new SmartPhraseDto
            {
                Id = sp.Id,
                ShortCode = sp.ShortCode,
                FullText = sp.FullText,
                Category = sp.Category,
                Description = sp.Description,
                IsGlobal = sp.IsGlobal,
                UsageCount = sp.UsageCount,
                LastUsedAt = sp.LastUsedAt,
                CreatedAt = sp.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (phrase == null)
            return NotFound(new { message = "Умная фраза не найдена" });

        return Ok(phrase);
    }

    /// <summary>
    /// Найти умную фразу по короткому коду
    /// </summary>
    [HttpGet("by-code/{shortCode}")]
    [ProducesResponseType(typeof(SmartPhraseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetByShortCode(string shortCode)
    {
        var userId = GetCurrentUserId();
        
        // Сначала ищем пользовательскую фразу, затем глобальную
        var phrase = await _context.SmartPhrases
            .AsNoTracking()
            .Where(sp => !sp.IsDeleted 
                && sp.ShortCode == shortCode
                && (sp.UserId == userId || sp.IsGlobal))
            .OrderByDescending(sp => sp.UserId == userId) // Пользовательская фраза имеет приоритет
            .Select(sp => new SmartPhraseDto
            {
                Id = sp.Id,
                ShortCode = sp.ShortCode,
                FullText = sp.FullText,
                Category = sp.Category,
                Description = sp.Description,
                IsGlobal = sp.IsGlobal,
                UsageCount = sp.UsageCount,
                LastUsedAt = sp.LastUsedAt,
                CreatedAt = sp.CreatedAt
            })
            .FirstOrDefaultAsync();

        if (phrase == null)
            return NotFound(new { message = $"Умная фраза с кодом '{shortCode}' не найдена" });

        // Увеличиваем счетчик использования
        var phraseEntity = await _context.SmartPhrases
            .FirstOrDefaultAsync(sp => sp.Id == phrase.Id);

        if (phraseEntity != null)
        {
            phraseEntity.UsageCount++;
            phraseEntity.LastUsedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return Ok(phrase);
    }

    /// <summary>
    /// Создать новую умную фразу
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SmartPhraseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Create([FromBody] CreateSmartPhraseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = GetCurrentUserId();

        // Проверяем, не существует ли уже фраза с таким кодом для этого пользователя
        var existingPhrase = await _context.SmartPhrases
            .FirstOrDefaultAsync(sp => !sp.IsDeleted 
                && sp.ShortCode == dto.ShortCode
                && sp.UserId == userId);

        if (existingPhrase != null)
        {
            return BadRequest(new { message = $"Умная фраза с кодом '{dto.ShortCode}' уже существует" });
        }

        var phrase = new SmartPhrase
        {
            UserId = userId,
            ShortCode = dto.ShortCode,
            FullText = dto.FullText,
            Category = dto.Category,
            Description = dto.Description,
            IsGlobal = false, // Только администраторы могут создавать глобальные фразы
            UsageCount = 0,
            CreatedAt = DateTime.UtcNow
        };

        _context.SmartPhrases.Add(phrase);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Smart phrase '{ShortCode}' created by user {UserId}", dto.ShortCode, userId);

        var result = new SmartPhraseDto
        {
            Id = phrase.Id,
            ShortCode = phrase.ShortCode,
            FullText = phrase.FullText,
            Category = phrase.Category,
            Description = phrase.Description,
            IsGlobal = phrase.IsGlobal,
            UsageCount = phrase.UsageCount,
            LastUsedAt = phrase.LastUsedAt,
            CreatedAt = phrase.CreatedAt
        };

        return CreatedAtAction(nameof(GetById), new { id = phrase.Id }, result);
    }

    /// <summary>
    /// Обновить умную фразу
    /// </summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(SmartPhraseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSmartPhraseDto dto)
    {
        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        var userId = GetCurrentUserId();

        var phrase = await _context.SmartPhrases
            .FirstOrDefaultAsync(sp => sp.Id == id && !sp.IsDeleted && sp.UserId == userId);

        if (phrase == null)
            return NotFound(new { message = "Умная фраза не найдена или у вас нет прав на её редактирование" });

        // Проверяем, не занят ли новый код другим пользователем
        if (dto.ShortCode != phrase.ShortCode)
        {
            var existingPhrase = await _context.SmartPhrases
                .FirstOrDefaultAsync(sp => !sp.IsDeleted 
                    && sp.ShortCode == dto.ShortCode
                    && sp.UserId == userId
                    && sp.Id != id);

            if (existingPhrase != null)
            {
                return BadRequest(new { message = $"Умная фраза с кодом '{dto.ShortCode}' уже существует" });
            }
        }

        phrase.ShortCode = dto.ShortCode;
        phrase.FullText = dto.FullText;
        phrase.Category = dto.Category;
        phrase.Description = dto.Description;
        phrase.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Smart phrase {PhraseId} updated by user {UserId}", id, userId);

        var result = new SmartPhraseDto
        {
            Id = phrase.Id,
            ShortCode = phrase.ShortCode,
            FullText = phrase.FullText,
            Category = phrase.Category,
            Description = phrase.Description,
            IsGlobal = phrase.IsGlobal,
            UsageCount = phrase.UsageCount,
            LastUsedAt = phrase.LastUsedAt,
            CreatedAt = phrase.CreatedAt
        };

        return Ok(result);
    }

    /// <summary>
    /// Удалить умную фразу
    /// </summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var userId = GetCurrentUserId();

        var phrase = await _context.SmartPhrases
            .FirstOrDefaultAsync(sp => sp.Id == id && !sp.IsDeleted && sp.UserId == userId);

        if (phrase == null)
            return NotFound(new { message = "Умная фраза не найдена или у вас нет прав на её удаление" });

        phrase.IsDeleted = true;
        phrase.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Smart phrase {PhraseId} deleted by user {UserId}", id, userId);

        return Ok(new { message = "Умная фраза удалена" });
    }

    /// <summary>
    /// Получить категории умных фраз
    /// </summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(IEnumerable<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCategories()
    {
        var userId = GetCurrentUserId();

        var categories = await _context.SmartPhrases
            .AsNoTracking()
            .Where(sp => !sp.IsDeleted 
                && (sp.UserId == userId || sp.IsGlobal)
                && !string.IsNullOrEmpty(sp.Category))
            .Select(sp => sp.Category!)
            .Distinct()
            .OrderBy(c => c)
            .ToListAsync();

        return Ok(categories);
    }

    private Guid GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("sub")?.Value;
        
        if (Guid.TryParse(userIdClaim, out var userId))
            return userId;

        throw new UnauthorizedAccessException("User ID not found in token");
    }
}

/// <summary>
/// DTO для умной фразы
/// </summary>
public class SmartPhraseDto
{
    public Guid Id { get; set; }
    public string ShortCode { get; set; } = string.Empty;
    public string FullText { get; set; } = string.Empty;
    public string? Category { get; set; }
    public string? Description { get; set; }
    public bool IsGlobal { get; set; }
    public int UsageCount { get; set; }
    public DateTime? LastUsedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// DTO для создания умной фразы
/// </summary>
public class CreateSmartPhraseDto
{
    [Required]
    [MaxLength(50)]
    public string ShortCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string FullText { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}

/// <summary>
/// DTO для обновления умной фразы
/// </summary>
public class UpdateSmartPhraseDto
{
    [Required]
    [MaxLength(50)]
    public string ShortCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(2000)]
    public string FullText { get; set; } = string.Empty;

    [MaxLength(50)]
    public string? Category { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
}

