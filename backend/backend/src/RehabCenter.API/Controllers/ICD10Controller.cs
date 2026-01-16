using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/icd10")]
public class ICD10Controller : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;

    public ICD10Controller(
        RehabCenterDbContext context,
        ICacheService cache,
        IConfiguration configuration)
    {
        _context = context;
        _cache = cache;
        _configuration = configuration;
    }

    [HttpGet("search")]
    [AllowAnonymous] // Публичный доступ к справочнику МКБ-10 для поиска диагнозов
    public async Task<IActionResult> Search([FromQuery] string? query, [FromQuery] int limit = 20)
    {
        var q = query?.Trim().ToLower();
        var cacheKey = $"icd10:search:{q ?? "all"}:limit:{limit}";
        
        // Проверяем кэш
        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }
        
        if (string.IsNullOrEmpty(q))
        {
            var codes = await _context.ICD10Codes
                .Where(c => !c.IsDeleted)
                .OrderBy(c => c.Code)
                .Take(limit)
                .Select(c => new { c.Id, c.Code, c.Description })
                .ToListAsync();

            // Кэшируем результат
            var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
            await _cache.SetAsync(cacheKey, codes, TimeSpan.FromMinutes(ttlMinutes));

            return Ok(codes);
        }

        var results = await _context.ICD10Codes
            .Where(c => !c.IsDeleted && 
                (c.Code.ToLower().Contains(q) || c.Description.ToLower().Contains(q)))
            .OrderBy(c => c.Code)
            .Take(limit)
            .Select(c => new { c.Id, c.Code, c.Description })
            .ToListAsync();

        // Кэшируем результаты поиска на меньшее время (5 минут)
        await _cache.SetAsync(cacheKey, results, TimeSpan.FromMinutes(5));

        return Ok(results);
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var cacheKey = "icd10:all";
        var cached = await _cache.GetAsync<object>(cacheKey);
        if (cached != null)
        {
            return Ok(cached);
        }

        var codes = await _context.ICD10Codes
            .AsNoTracking() // Добавляем AsNoTracking для read-only запросов
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.Code)
            .Select(c => new { c.Id, c.Code, c.Description })
            .ToListAsync();

        // Кэшируем результат на длительное время (справочник)
        var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
        await _cache.SetAsync(cacheKey, codes, TimeSpan.FromMinutes(ttlMinutes));

        return Ok(codes);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var code = await _context.ICD10Codes
            .Where(c => c.Id == id && !c.IsDeleted)
            .Select(c => new { c.Id, c.Code, c.Description })
            .FirstOrDefaultAsync();

        if (code == null)
            return NotFound();

        return Ok(code);
    }
}

