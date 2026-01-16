using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using RehabCenter.Core.Entities;
using RehabCenter.Infrastructure.Data;
using RehabCenter.Application.Services.Interfaces;

namespace RehabCenter.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "AdminOnly")]
public class DictionariesController : ControllerBase
{
    private readonly RehabCenterDbContext _context;
    private readonly ICacheService _cache;
    private readonly IConfiguration _configuration;

    public DictionariesController(
        RehabCenterDbContext context,
        ICacheService cache,
        IConfiguration configuration)
    {
        _context = context;
        _cache = cache;
        _configuration = configuration;
    }

    // ICD10 Codes
    [HttpGet("icd10")]
    public async Task<IActionResult> GetICD10Codes([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        // Кэш только для запросов без поиска (полный список)
        var cacheKey = string.IsNullOrEmpty(search) 
            ? $"dictionaries:icd10:page:{page}:size:{pageSize}"
            : null;
        
        if (cacheKey != null)
        {
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }
        }

        var query = _context.ICD10Codes.Where(c => !c.IsDeleted).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(c => c.Code.ToLower().Contains(searchLower) || c.Description.ToLower().Contains(searchLower));
        }

        var total = await query.CountAsync();
        var codes = await query
            .OrderBy(c => c.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.Code,
                name = c.Description,
                description = c.Description,
                isActive = !c.IsDeleted,
            })
            .ToListAsync();

        var result = new { items = codes, total, page, pageSize };
        
        // Кэшируем только полные списки (без поиска) с тегами для групповой инвалидации
        if (cacheKey != null)
        {
            var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
            await _cache.SetWithTagsAsync(
                cacheKey, 
                result, 
                new[] { "dictionaries", "icd10" }, 
                TimeSpan.FromMinutes(ttlMinutes));
        }

        return Ok(result);
    }

    [HttpPost("icd10")]
    public async Task<IActionResult> CreateICD10Code([FromBody] CreateICD10Dto dto)
    {
        var existing = await _context.ICD10Codes
            .FirstOrDefaultAsync(c => c.Code == dto.Code && !c.IsDeleted);
        
        if (existing != null)
            return BadRequest(new { message = "Код уже существует" });

        var code = new ICD10Code
        {
            Code = dto.Code,
            Description = dto.Description ?? dto.Name ?? string.Empty,
        };

        _context.ICD10Codes.Add(code);
        await _context.SaveChangesAsync();

        // Инвалидируем кэш по тегам
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icd10" });

        return CreatedAtAction(nameof(GetICD10Codes), new { id = code.Id }, new
        {
            code.Id,
            code.Code,
            name = code.Description,
            description = code.Description,
            isActive = true,
        });
    }

    [HttpPut("icd10/{id}")]
    public async Task<IActionResult> UpdateICD10Code(Guid id, [FromBody] UpdateICD10Dto dto)
    {
        var code = await _context.ICD10Codes.FindAsync(id);
        if (code == null || code.IsDeleted)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.Code)) code.Code = dto.Code;
        if (!string.IsNullOrEmpty(dto.Description)) code.Description = dto.Description;
        else if (!string.IsNullOrEmpty(dto.Name)) code.Description = dto.Name;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш
        // Инвалидируем кэш по тегам (более эффективно, чем по паттерну)
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icd10" });

        return Ok(new
        {
            code.Id,
            code.Code,
            name = code.Description,
            description = code.Description,
            isActive = !code.IsDeleted,
        });
    }

    [HttpDelete("icd10/{id}")]
    public async Task<IActionResult> DeleteICD10Code(Guid id)
    {
        var code = await _context.ICD10Codes.FindAsync(id);
        if (code == null || code.IsDeleted)
            return NotFound();

        code.IsDeleted = true;
        code.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Инвалидируем кэш по тегам
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icd10" });

        return Ok(new { message = "Код удален" });
    }

    // ICF Codes
    [HttpGet("icf")]
    public async Task<IActionResult> GetICFCodes([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        // Кэш только для запросов без поиска
        var cacheKey = string.IsNullOrEmpty(search) 
            ? $"dictionaries:icf:page:{page}:size:{pageSize}"
            : null;
        
        if (cacheKey != null)
        {
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }
        }

        var query = _context.ICFCodes.Where(c => !c.IsDeleted).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(c => c.Code.ToLower().Contains(searchLower) || c.Description.ToLower().Contains(searchLower));
        }

        var total = await query.CountAsync();
        var codes = await query
            .OrderBy(c => c.Code)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new
            {
                c.Id,
                c.Code,
                name = c.Description,
                description = c.Description,
                isActive = !c.IsDeleted,
            })
            .ToListAsync();

        var result = new { items = codes, total, page, pageSize };
        
        // Кэшируем только полные списки (без поиска) с тегами для групповой инвалидации
        if (cacheKey != null)
        {
            var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
            await _cache.SetWithTagsAsync(
                cacheKey, 
                result, 
                new[] { "dictionaries", "icf" }, 
                TimeSpan.FromMinutes(ttlMinutes));
        }

        return Ok(result);
    }

    [HttpPost("icf")]
    public async Task<IActionResult> CreateICFCode([FromBody] CreateICFDto dto)
    {
        var existing = await _context.ICFCodes
            .FirstOrDefaultAsync(c => c.Code == dto.Code && !c.IsDeleted);
        
        if (existing != null)
            return BadRequest(new { message = "Код уже существует" });

        var code = new ICFCode
        {
            Code = dto.Code,
            Description = dto.Description ?? dto.Name ?? string.Empty,
        };

        _context.ICFCodes.Add(code);
        await _context.SaveChangesAsync();

        // Инвалидируем кэш по тегам
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icf" });

        return CreatedAtAction(nameof(GetICFCodes), new { id = code.Id }, new
        {
            code.Id,
            code.Code,
            name = code.Description,
            description = code.Description,
            isActive = true,
        });
    }

    [HttpPut("icf/{id}")]
    public async Task<IActionResult> UpdateICFCode(Guid id, [FromBody] UpdateICFDto dto)
    {
        var code = await _context.ICFCodes.FindAsync(id);
        if (code == null || code.IsDeleted)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.Code)) code.Code = dto.Code;
        if (!string.IsNullOrEmpty(dto.Description)) code.Description = dto.Description;
        else if (!string.IsNullOrEmpty(dto.Name)) code.Description = dto.Name;

        await _context.SaveChangesAsync();

        // Инвалидируем кэш по тегам
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icf" });

        return Ok(new
        {
            code.Id,
            code.Code,
            name = code.Description,
            description = code.Description,
            isActive = !code.IsDeleted,
        });
    }

    [HttpDelete("icf/{id}")]
    public async Task<IActionResult> DeleteICFCode(Guid id)
    {
        var code = await _context.ICFCodes.FindAsync(id);
        if (code == null || code.IsDeleted)
            return NotFound();

        code.IsDeleted = true;
        code.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        // Инвалидируем кэш по тегам
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icf" });

        return Ok(new { message = "Код удален" });
    }

    // Import ICF from CSV file
    [HttpPost("icf/import-csv")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportICFFromCSV([FromForm] IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "CSV файл не предоставлен" });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Файл должен быть CSV формата" });

        var imported = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<string>();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            
            // Пропускаем заголовок, если есть
            var firstLine = await reader.ReadLineAsync();
            if (firstLine != null && firstLine.Contains("Code", StringComparison.OrdinalIgnoreCase))
            {
                // Это заголовок, пропускаем
            }
            else
            {
                // Возвращаемся к началу
                reader.DiscardBufferedData();
                reader.BaseStream.Seek(0, SeekOrigin.Begin);
            }

            var batchSize = 500;
            var batch = new List<ICFCode>();
            var rowNumber = 0;

            // Загружаем существующие коды в память для быстрой проверки
            var allExisting = await _context.ICFCodes
                .Where(c => !c.IsDeleted)
                .ToDictionaryAsync(c => c.Code, c => c);

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(',');
                if (parts.Length < 2)
                {
                    // Пробуем разделитель точка с запятой
                    parts = line.Split(';');
                }

                if (parts.Length < 2)
                {
                    skipped++;
                    continue;
                }

                var code = parts[0]?.Trim().Trim('"');
                var name = parts.Length > 1 ? parts[1]?.Trim().Trim('"') : "";

                // Пропускаем заголовки
                if (string.IsNullOrWhiteSpace(code) || 
                    code.Equals("Code", StringComparison.OrdinalIgnoreCase) ||
                    code.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                {
                    skipped++;
                    continue;
                }

                // Валидация
                if (code.Length > 20)
                {
                    errors.Add($"Строка {rowNumber}: Код слишком длинный: {code}");
                    skipped++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(name))
                {
                    name = code; // Используем код как описание, если описание пустое
                }

                // Проверяем существование
                if (allExisting.TryGetValue(code, out var existing))
                {
                    // Обновляем существующую запись
                    if (existing.Description != name)
                    {
                        existing.Description = name;
                        existing.UpdatedAt = DateTime.UtcNow;
                        existing.IsDeleted = false;
                        existing.DeletedAt = null;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
                else
                {
                    // Добавляем новую запись
                    batch.Add(new ICFCode
                    {
                        Code = code,
                        Description = name,
                    });
                    imported++;
                }

                // Сохраняем батч
                if (batch.Count >= batchSize)
                {
                    _context.ICFCodes.AddRange(batch);
                    await _context.SaveChangesAsync();
                    batch.Clear();
                }
            }

            // Сохраняем оставшиеся записи
            if (batch.Count > 0)
            {
                _context.ICFCodes.AddRange(batch);
                await _context.SaveChangesAsync();
            }

            // Сохраняем все обновления
            if (updated > 0)
            {
                await _context.SaveChangesAsync();
            }

            // Инвалидируем кэш
            await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icf" });

            return Ok(new
            {
                message = "Импорт МКФ завершен",
                imported,
                updated,
                skipped,
                errors = errors.Take(10).ToList(),
                totalErrors = errors.Count,
                total = imported + updated
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при импорте CSV: {ex.Message}" });
        }
    }

    // Rehab Programs
    [HttpGet("programs")]
    public async Task<IActionResult> GetPrograms([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var query = _context.RehabPrograms.Where(p => !p.IsDeleted).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(p => 
                p.Name.ToLower().Contains(searchLower) || 
                (p.Description != null && p.Description.ToLower().Contains(searchLower)) ||
                p.Type.ToLower().Contains(searchLower));
        }

        var total = await query.CountAsync();
        var programs = await query
            .OrderBy(p => p.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new
            {
                p.Id,
                code = p.Type,
                name = p.Name,
                description = p.Description ?? string.Empty,
                type = p.Type,
                isActive = p.IsActive && !p.IsDeleted,
                coursesCount = p.RehabilitationCourses.Count(c => !c.IsDeleted),
            })
            .ToListAsync();

        return Ok(new { items = programs, total, page, pageSize });
    }

    [HttpPost("programs")]
    public async Task<IActionResult> CreateProgram([FromBody] CreateProgramDto dto)
    {
        var program = new RehabProgram
        {
            Name = dto.Name,
            Description = dto.Description,
            Type = dto.Type ?? "Стандартная",
            IsActive = dto.IsActive ?? true,
        };

        _context.RehabPrograms.Add(program);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPrograms), new { id = program.Id }, new
        {
            program.Id,
            code = program.Type,
            name = program.Name,
            description = program.Description ?? string.Empty,
            type = program.Type,
            isActive = program.IsActive,
            coursesCount = 0,
        });
    }

    [HttpPut("programs/{id}")]
    public async Task<IActionResult> UpdateProgram(Guid id, [FromBody] UpdateProgramDto dto)
    {
        var program = await _context.RehabPrograms.FindAsync(id);
        if (program == null || program.IsDeleted)
            return NotFound();

        if (!string.IsNullOrEmpty(dto.Name)) program.Name = dto.Name;
        if (dto.Description != null) program.Description = dto.Description;
        if (!string.IsNullOrEmpty(dto.Type)) program.Type = dto.Type;
        if (dto.IsActive.HasValue) program.IsActive = dto.IsActive.Value;

        await _context.SaveChangesAsync();

        return Ok(new
        {
            program.Id,
            code = program.Type,
            name = program.Name,
            description = program.Description ?? string.Empty,
            type = program.Type,
            isActive = program.IsActive,
            coursesCount = await _context.RehabilitationCourses.CountAsync(c => c.RehabProgramId == id && !c.IsDeleted),
        });
    }

    [HttpDelete("programs/{id}")]
    public async Task<IActionResult> DeleteProgram(Guid id)
    {
        var program = await _context.RehabPrograms.FindAsync(id);
        if (program == null || program.IsDeleted)
            return NotFound();

        // Проверяем, используется ли программа
        var hasCourses = await _context.RehabilitationCourses.AnyAsync(c => c.RehabProgramId == id && !c.IsDeleted);
        if (hasCourses)
            return BadRequest(new { message = "Программа используется в курсах реабилитации и не может быть удалена" });

        program.IsDeleted = true;
        program.DeletedAt = DateTime.UtcNow;
        program.IsActive = false;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Программа удалена" });
    }

    // Import Rehab Programs from CSV file
    [HttpPost("programs/import-csv")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportProgramsFromCSV([FromForm] IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "CSV файл не предоставлен" });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Файл должен быть CSV формата" });

        var imported = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<string>();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            
            // Пропускаем заголовок, если есть
            var firstLine = await reader.ReadLineAsync();
            if (firstLine != null && firstLine.Contains("Name", StringComparison.OrdinalIgnoreCase))
            {
                // Это заголовок, пропускаем
            }
            else
            {
                // Возвращаемся к началу
                reader.DiscardBufferedData();
                reader.BaseStream.Seek(0, SeekOrigin.Begin);
            }

            var batchSize = 500;
            var batch = new List<RehabProgram>();
            var rowNumber = 0;

            // Загружаем существующие программы в память для быстрой проверки
            var allExisting = await _context.RehabPrograms
                .Where(p => !p.IsDeleted)
                .ToDictionaryAsync(p => p.Name, p => p);

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(',');
                if (parts.Length < 1)
                {
                    // Пробуем разделитель точка с запятой
                    parts = line.Split(';');
                }

                if (parts.Length < 1)
                {
                    skipped++;
                    continue;
                }

                var name = parts[0]?.Trim().Trim('"');
                if (string.IsNullOrWhiteSpace(name))
                {
                    skipped++;
                    continue;
                }

                // Пропускаем заголовки
                if (name.Equals("Name", StringComparison.OrdinalIgnoreCase) ||
                    name.StartsWith("#", StringComparison.OrdinalIgnoreCase))
                {
                    skipped++;
                    continue;
                }

                var description = parts.Length > 1 ? parts[1]?.Trim().Trim('"') : null;
                var type = parts.Length > 2 ? parts[2]?.Trim().Trim('"') : "Стандартная";
                var isActiveStr = parts.Length > 3 ? parts[3]?.Trim().Trim('"') : "true";
                var isActive = isActiveStr.Equals("true", StringComparison.OrdinalIgnoreCase) || 
                              isActiveStr.Equals("1", StringComparison.OrdinalIgnoreCase) ||
                              string.IsNullOrWhiteSpace(isActiveStr);

                // Проверяем существование
                if (allExisting.TryGetValue(name, out var existing))
                {
                    // Обновляем существующую запись
                    var hasChanges = false;
                    if (existing.Description != description)
                    {
                        existing.Description = description;
                        hasChanges = true;
                    }
                    if (existing.Type != type)
                    {
                        existing.Type = type;
                        hasChanges = true;
                    }
                    if (existing.IsActive != isActive)
                    {
                        existing.IsActive = isActive;
                        hasChanges = true;
                    }
                    
                    if (hasChanges)
                    {
                        existing.UpdatedAt = DateTime.UtcNow;
                        existing.IsDeleted = false;
                        existing.DeletedAt = null;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
                else
                {
                    // Добавляем новую запись
                    batch.Add(new RehabProgram
                    {
                        Name = name,
                        Description = description,
                        Type = type,
                        IsActive = isActive,
                    });
                    imported++;
                }

                // Сохраняем батч
                if (batch.Count >= batchSize)
                {
                    _context.RehabPrograms.AddRange(batch);
                    await _context.SaveChangesAsync();
                    batch.Clear();
                }
            }

            // Сохраняем оставшиеся записи
            if (batch.Count > 0)
            {
                _context.RehabPrograms.AddRange(batch);
                await _context.SaveChangesAsync();
            }

            // Сохраняем все обновления
            if (updated > 0)
            {
                await _context.SaveChangesAsync();
            }

            // Инвалидируем кэш
            await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "programs" });

            return Ok(new
            {
                message = "Импорт программ реабилитации завершен",
                imported,
                updated,
                skipped,
                errors = errors.Take(10).ToList(),
                totalErrors = errors.Count,
                total = imported + updated
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при импорте CSV: {ex.Message}" });
        }
    }

    // Bulk import
    [HttpPost("icd10/bulk")]
    public async Task<IActionResult> BulkImportICD10([FromBody] BulkImportICD10Dto dto)
    {
        var imported = 0;
        var updated = 0;
        var skipped = 0;

        // Используем батч-вставку для оптимизации
        var batchSize = 1000;
        var batch = new List<ICD10Code>();

        foreach (var item in dto.Items)
        {
            if (string.IsNullOrWhiteSpace(item.Code))
            {
                skipped++;
                continue;
            }

            var existing = await _context.ICD10Codes
                .FirstOrDefaultAsync(c => c.Code == item.Code && !c.IsDeleted);
            
            if (existing != null)
            {
                // Обновляем существующую запись
                var newDescription = item.Description ?? item.Name ?? string.Empty;
                if (existing.Description != newDescription)
                {
                    existing.Description = newDescription;
                    existing.UpdatedAt = DateTime.UtcNow;
                    existing.IsDeleted = false;
                    existing.DeletedAt = null;
                    updated++;
                }
                else
            {
                skipped++;
                }
                continue;
            }

            batch.Add(new ICD10Code
            {
                Code = item.Code.Trim(),
                Description = (item.Description ?? item.Name ?? string.Empty).Trim(),
            });
            imported++;

            // Сохраняем батч
            if (batch.Count >= batchSize)
            {
                _context.ICD10Codes.AddRange(batch);
                await _context.SaveChangesAsync();
                batch.Clear();
            }
        }

        // Сохраняем оставшиеся записи
        if (batch.Count > 0)
        {
            _context.ICD10Codes.AddRange(batch);
        await _context.SaveChangesAsync();
        }

        // Инвалидируем кэш
        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icd10" });

        return Ok(new 
        { 
            message = $"Импорт завершен",
            imported,
            updated,
            skipped,
            total = imported + updated
        });
    }

    // Import from CSV file
    [HttpPost("icd10/import-csv")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportICD10FromCSV([FromForm] IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "CSV файл не предоставлен" });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Файл должен быть CSV формата" });

        var imported = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<string>();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            
            // Пропускаем первые 4 строки (заголовки)
            for (int i = 0; i < 4; i++)
            {
                await reader.ReadLineAsync();
            }

            var batchSize = 500;
            var batch = new List<ICD10Code>();
            var existingCodes = new Dictionary<string, ICD10Code>();
            var rowNumber = 4;

            // Загружаем существующие коды в память для быстрой проверки
            var allExisting = await _context.ICD10Codes
                .Where(c => !c.IsDeleted)
                .ToDictionaryAsync(c => c.Code, c => c);

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(';');
                if (parts.Length < 2)
                {
                    skipped++;
                    continue;
                }

                var code = parts[0]?.Trim();
                var description = parts.Length > 1 ? parts[1]?.Trim() : "";
                var parentCode = parts.Length > 2 ? parts[2]?.Trim() : "";

                // Пропускаем заголовки (если остались)
                if (string.IsNullOrWhiteSpace(code) || 
                    code.StartsWith("Международная", StringComparison.OrdinalIgnoreCase) ||
                    code.StartsWith("Сайт:", StringComparison.OrdinalIgnoreCase) ||
                    code.StartsWith("Код диагноза", StringComparison.OrdinalIgnoreCase))
                {
                    skipped++;
                    continue;
                }

                // Валидация
                if (code.Length > 20)
                {
                    errors.Add($"Строка {rowNumber}: Код слишком длинный: {code}");
                    skipped++;
                    continue;
                }

                if (string.IsNullOrWhiteSpace(description))
                {
                    description = code; // Используем код как описание, если описание пустое
                }

                // Проверяем существование
                if (allExisting.TryGetValue(code, out var existing))
                {
                    // Обновляем существующую запись
                    if (existing.Description != description)
                    {
                        existing.Description = description;
                        existing.UpdatedAt = DateTime.UtcNow;
                        existing.IsDeleted = false;
                        existing.DeletedAt = null;
                        updated++;
                    }
                    else
                    {
                        skipped++;
                    }
                }
                else
                {
                    // Добавляем новую запись
                    batch.Add(new ICD10Code
                    {
                        Code = code,
                        Description = description,
                    });
                    imported++;
                }

                // Сохраняем батч
                if (batch.Count >= batchSize)
                {
                    _context.ICD10Codes.AddRange(batch);
                    await _context.SaveChangesAsync();
                    batch.Clear();
                }
            }

            // Сохраняем оставшиеся записи
            if (batch.Count > 0)
            {
                _context.ICD10Codes.AddRange(batch);
                await _context.SaveChangesAsync();
            }

            // Сохраняем все обновления
            if (updated > 0)
            {
                await _context.SaveChangesAsync();
            }

            // Инвалидируем кэш
            await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "icd10" });

            return Ok(new
            {
                message = "Импорт CSV завершен",
                imported,
                updated,
                skipped,
                errors = errors.Take(10).ToList(), // Показываем только первые 10 ошибок
                totalErrors = errors.Count,
                total = imported + updated
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при импорте CSV: {ex.Message}" });
        }
    }

    // Drugs (Лекарства)
    [HttpGet("drugs")]
    public async Task<IActionResult> GetDrugs([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var cacheKey = string.IsNullOrEmpty(search) 
            ? $"dictionaries:drugs:page:{page}:size:{pageSize}"
            : null;
        
        if (cacheKey != null)
        {
            var cached = await _cache.GetAsync<object>(cacheKey);
            if (cached != null)
            {
                return Ok(cached);
            }
        }

        var query = _context.Drugs.Where(d => !d.IsDeleted).AsQueryable();

        if (!string.IsNullOrEmpty(search))
        {
            var searchLower = search.ToLower();
            query = query.Where(d => 
                d.Name.ToLower().Contains(searchLower) ||
                (d.InternationalName != null && d.InternationalName.ToLower().Contains(searchLower)) ||
                (d.TradeName != null && d.TradeName.ToLower().Contains(searchLower)) ||
                (d.ActiveIngredient != null && d.ActiveIngredient.ToLower().Contains(searchLower)) ||
                (d.ATC != null && d.ATC.ToLower().Contains(searchLower)));
        }

        var total = await query.CountAsync();
        var drugs = await query
            .OrderBy(d => d.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(d => new
            {
                d.Id,
                name = d.Name,
                internationalName = d.InternationalName,
                tradeName = d.TradeName,
                manufacturer = d.Manufacturer,
                activeIngredient = d.ActiveIngredient,
                drugClass = d.DrugClass,
                atc = d.ATC,
                dosageForm = d.DosageForm,
                isPrescriptionRequired = d.IsPrescriptionRequired,
                isActive = d.IsActive && !d.IsDeleted,
            })
            .ToListAsync();

        var result = new { items = drugs, total, page, pageSize };
        
        if (cacheKey != null)
        {
            var ttlMinutes = _configuration.GetValue<int>("Cache:DictionaryTTLMinutes", 60);
            await _cache.SetWithTagsAsync(
                cacheKey, 
                result, 
                new[] { "dictionaries", "drugs" }, 
                TimeSpan.FromMinutes(ttlMinutes));
        }

        return Ok(result);
    }

    [HttpGet("drugs/{id}")]
    public async Task<IActionResult> GetDrug(Guid id)
    {
        var drug = await _context.Drugs
            .FirstOrDefaultAsync(d => d.Id == id && !d.IsDeleted);
        
        if (drug == null)
            return NotFound();

        return Ok(new
        {
            drug.Id,
            name = drug.Name,
            internationalName = drug.InternationalName,
            tradeName = drug.TradeName,
            manufacturer = drug.Manufacturer,
            activeIngredient = drug.ActiveIngredient,
            drugClass = drug.DrugClass,
            atc = drug.ATC,
            description = drug.Description,
            indications = drug.Indications,
            contraindications = drug.Contraindications,
            sideEffects = drug.SideEffects,
            dosageForm = drug.DosageForm,
            isPrescriptionRequired = drug.IsPrescriptionRequired,
            isActive = drug.IsActive,
        });
    }

    [HttpPost("drugs")]
    public async Task<IActionResult> CreateDrug([FromBody] CreateDrugDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            return BadRequest(new { message = "Название препарата обязательно" });

        var drug = new Drug
        {
            Name = dto.Name.Trim(),
            InternationalName = dto.InternationalName?.Trim(),
            TradeName = dto.TradeName?.Trim(),
            Manufacturer = dto.Manufacturer?.Trim(),
            ActiveIngredient = dto.ActiveIngredient?.Trim(),
            DrugClass = dto.DrugClass?.Trim(),
            ATC = dto.ATC?.Trim(),
            Description = dto.Description?.Trim(),
            Indications = dto.Indications?.Trim(),
            Contraindications = dto.Contraindications?.Trim(),
            SideEffects = dto.SideEffects?.Trim(),
            DosageForm = dto.DosageForm?.Trim(),
            IsPrescriptionRequired = dto.IsPrescriptionRequired ?? false,
            IsActive = dto.IsActive ?? true,
        };

        _context.Drugs.Add(drug);
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs" });

        return CreatedAtAction(nameof(GetDrug), new { id = drug.Id }, new
        {
            drug.Id,
            name = drug.Name,
            internationalName = drug.InternationalName,
            tradeName = drug.TradeName,
            manufacturer = drug.Manufacturer,
            activeIngredient = drug.ActiveIngredient,
            drugClass = drug.DrugClass,
            atc = drug.ATC,
            dosageForm = drug.DosageForm,
            isPrescriptionRequired = drug.IsPrescriptionRequired,
            isActive = drug.IsActive,
        });
    }

    [HttpPut("drugs/{id}")]
    public async Task<IActionResult> UpdateDrug(Guid id, [FromBody] UpdateDrugDto dto)
    {
        var drug = await _context.Drugs.FindAsync(id);
        if (drug == null || drug.IsDeleted)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.Name)) drug.Name = dto.Name.Trim();
        if (dto.InternationalName != null) drug.InternationalName = dto.InternationalName.Trim();
        if (dto.TradeName != null) drug.TradeName = dto.TradeName.Trim();
        if (dto.Manufacturer != null) drug.Manufacturer = dto.Manufacturer.Trim();
        if (dto.ActiveIngredient != null) drug.ActiveIngredient = dto.ActiveIngredient.Trim();
        if (dto.DrugClass != null) drug.DrugClass = dto.DrugClass.Trim();
        if (dto.ATC != null) drug.ATC = dto.ATC.Trim();
        if (dto.Description != null) drug.Description = dto.Description.Trim();
        if (dto.Indications != null) drug.Indications = dto.Indications.Trim();
        if (dto.Contraindications != null) drug.Contraindications = dto.Contraindications.Trim();
        if (dto.SideEffects != null) drug.SideEffects = dto.SideEffects.Trim();
        if (dto.DosageForm != null) drug.DosageForm = dto.DosageForm.Trim();
        if (dto.IsPrescriptionRequired.HasValue) drug.IsPrescriptionRequired = dto.IsPrescriptionRequired.Value;
        if (dto.IsActive.HasValue) drug.IsActive = dto.IsActive.Value;

        drug.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs" });

        return Ok(new
        {
            drug.Id,
            name = drug.Name,
            internationalName = drug.InternationalName,
            tradeName = drug.TradeName,
            manufacturer = drug.Manufacturer,
            activeIngredient = drug.ActiveIngredient,
            drugClass = drug.DrugClass,
            atc = drug.ATC,
            dosageForm = drug.DosageForm,
            isPrescriptionRequired = drug.IsPrescriptionRequired,
            isActive = drug.IsActive,
        });
    }

    [HttpDelete("drugs/{id}")]
    public async Task<IActionResult> DeleteDrug(Guid id)
    {
        var drug = await _context.Drugs.FindAsync(id);
        if (drug == null || drug.IsDeleted)
            return NotFound();

        drug.IsDeleted = true;
        drug.DeletedAt = DateTime.UtcNow;
        drug.IsActive = false;
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs" });

        return Ok(new { message = "Препарат удален" });
    }

    // Drug Interactions (Взаимодействия лекарств)
    [HttpGet("drugs/{drugId}/interactions")]
    public async Task<IActionResult> GetDrugInteractions(Guid drugId, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var interactions = await _context.DrugInteractions
            .Where(di => (di.Drug1Id == drugId || di.Drug2Id == drugId) && !di.IsDeleted)
            .Include(di => di.Drug1)
            .Include(di => di.Drug2)
            .OrderBy(di => di.SeverityLevel)
            .ThenBy(di => di.Drug1.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(di => new
            {
                di.Id,
                drug1Id = di.Drug1Id,
                drug1Name = di.Drug1.Name,
                drug2Id = di.Drug2Id,
                drug2Name = di.Drug2.Name,
                interactionType = di.InteractionType,
                severityLevel = di.SeverityLevel,
                description = di.Description,
                clinicalSignificance = di.ClinicalSignificance,
                recommendations = di.Recommendations,
                requiresMonitoring = di.RequiresMonitoring,
                canBeTakenTogetherWithAdjustment = di.CanBeTakenTogetherWithAdjustment,
                source = di.Source,
                lastUpdated = di.LastUpdated,
            })
            .ToListAsync();

        var total = await _context.DrugInteractions
            .CountAsync(di => (di.Drug1Id == drugId || di.Drug2Id == drugId) && !di.IsDeleted);

        return Ok(new { items = interactions, total, page, pageSize });
    }

    [HttpPost("drugs/interactions")]
    public async Task<IActionResult> CreateDrugInteraction([FromBody] CreateDrugInteractionDto dto)
    {
        if (dto.Drug1Id == dto.Drug2Id)
            return BadRequest(new { message = "Лекарства должны быть разными" });

        var drug1 = await _context.Drugs.FindAsync(dto.Drug1Id);
        var drug2 = await _context.Drugs.FindAsync(dto.Drug2Id);

        if (drug1 == null || drug1.IsDeleted || drug2 == null || drug2.IsDeleted)
            return NotFound(new { message = "Одно или оба лекарства не найдены" });

        // Проверяем, не существует ли уже такое взаимодействие
        var existing = await _context.DrugInteractions
            .FirstOrDefaultAsync(di => 
                ((di.Drug1Id == dto.Drug1Id && di.Drug2Id == dto.Drug2Id) ||
                 (di.Drug1Id == dto.Drug2Id && di.Drug2Id == dto.Drug1Id)) &&
                !di.IsDeleted);

        if (existing != null)
            return BadRequest(new { message = "Взаимодействие между этими лекарствами уже существует" });

        var interaction = new DrugInteraction
        {
            Drug1Id = dto.Drug1Id,
            Drug2Id = dto.Drug2Id,
            InteractionType = dto.InteractionType ?? "Unknown",
            SeverityLevel = dto.SeverityLevel ?? "Moderate",
            Description = dto.Description?.Trim() ?? string.Empty,
            ClinicalSignificance = dto.ClinicalSignificance?.Trim(),
            Recommendations = dto.Recommendations?.Trim(),
            RequiresMonitoring = dto.RequiresMonitoring ?? false,
            CanBeTakenTogetherWithAdjustment = dto.CanBeTakenTogetherWithAdjustment ?? false,
            Source = dto.Source?.Trim() ?? "Manual",
            LastUpdated = DateTime.UtcNow,
        };

        _context.DrugInteractions.Add(interaction);
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs", "drug-interactions" });

        return CreatedAtAction(nameof(GetDrugInteractions), new { drugId = dto.Drug1Id }, new
        {
            interaction.Id,
            drug1Id = interaction.Drug1Id,
            drug1Name = drug1.Name,
            drug2Id = interaction.Drug2Id,
            drug2Name = drug2.Name,
            interactionType = interaction.InteractionType,
            severityLevel = interaction.SeverityLevel,
            description = interaction.Description,
        });
    }

    [HttpPut("drugs/interactions/{id}")]
    public async Task<IActionResult> UpdateDrugInteraction(Guid id, [FromBody] UpdateDrugInteractionDto dto)
    {
        var interaction = await _context.DrugInteractions
            .Include(di => di.Drug1)
            .Include(di => di.Drug2)
            .FirstOrDefaultAsync(di => di.Id == id && !di.IsDeleted);

        if (interaction == null)
            return NotFound();

        if (!string.IsNullOrWhiteSpace(dto.InteractionType)) interaction.InteractionType = dto.InteractionType;
        if (!string.IsNullOrWhiteSpace(dto.SeverityLevel)) interaction.SeverityLevel = dto.SeverityLevel;
        if (dto.Description != null) interaction.Description = dto.Description.Trim();
        if (dto.ClinicalSignificance != null) interaction.ClinicalSignificance = dto.ClinicalSignificance.Trim();
        if (dto.Recommendations != null) interaction.Recommendations = dto.Recommendations.Trim();
        if (dto.RequiresMonitoring.HasValue) interaction.RequiresMonitoring = dto.RequiresMonitoring.Value;
        if (dto.CanBeTakenTogetherWithAdjustment.HasValue) interaction.CanBeTakenTogetherWithAdjustment = dto.CanBeTakenTogetherWithAdjustment.Value;
        if (dto.Source != null) interaction.Source = dto.Source.Trim();
        
        interaction.LastUpdated = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs", "drug-interactions" });

        return Ok(new
        {
            interaction.Id,
            drug1Id = interaction.Drug1Id,
            drug1Name = interaction.Drug1.Name,
            drug2Id = interaction.Drug2Id,
            drug2Name = interaction.Drug2.Name,
            interactionType = interaction.InteractionType,
            severityLevel = interaction.SeverityLevel,
            description = interaction.Description,
        });
    }

    [HttpDelete("drugs/interactions/{id}")]
    public async Task<IActionResult> DeleteDrugInteraction(Guid id)
    {
        var interaction = await _context.DrugInteractions.FindAsync(id);
        if (interaction == null || interaction.IsDeleted)
            return NotFound();

        interaction.IsDeleted = true;
        interaction.DeletedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs", "drug-interactions" });

        return Ok(new { message = "Взаимодействие удалено" });
    }

    // Bulk import drugs from CSV
    [HttpPost("drugs/import-csv")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> ImportDrugsFromCSV([FromForm] IFormFile? file)
    {
        if (file == null || file.Length == 0)
            return BadRequest(new { message = "CSV файл не предоставлен" });

        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Файл должен быть CSV формата" });

        var imported = 0;
        var updated = 0;
        var skipped = 0;
        var errors = new List<string>();

        try
        {
            using var reader = new StreamReader(file.OpenReadStream(), System.Text.Encoding.UTF8);
            
            // Пропускаем заголовок, если есть
            var firstLine = await reader.ReadLineAsync();
            if (firstLine != null && firstLine.Contains("Название", StringComparison.OrdinalIgnoreCase))
            {
                // Это заголовок, пропускаем
            }
            else
            {
                // Возвращаемся к началу
                reader.DiscardBufferedData();
                reader.BaseStream.Seek(0, SeekOrigin.Begin);
            }

            var batchSize = 500;
            var batch = new List<Drug>();
            var rowNumber = 0;

            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNumber++;
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                var parts = line.Split(';');
                if (parts.Length < 1)
                {
                    skipped++;
                    continue;
                }

                var name = parts[0]?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                {
                    skipped++;
                    continue;
                }

                // Проверяем, существует ли уже препарат
                var existing = await _context.Drugs
                    .FirstOrDefaultAsync(d => d.Name == name && !d.IsDeleted);

                if (existing != null)
                {
                    // Обновляем существующий
                    if (parts.Length > 1 && !string.IsNullOrWhiteSpace(parts[1]))
                        existing.InternationalName = parts[1].Trim();
                    if (parts.Length > 2 && !string.IsNullOrWhiteSpace(parts[2]))
                        existing.TradeName = parts[2].Trim();
                    if (parts.Length > 3 && !string.IsNullOrWhiteSpace(parts[3]))
                        existing.Manufacturer = parts[3].Trim();
                    if (parts.Length > 4 && !string.IsNullOrWhiteSpace(parts[4]))
                        existing.ActiveIngredient = parts[4].Trim();
                    if (parts.Length > 5 && !string.IsNullOrWhiteSpace(parts[5]))
                        existing.DrugClass = parts[5].Trim();
                    if (parts.Length > 6 && !string.IsNullOrWhiteSpace(parts[6]))
                        existing.ATC = parts[6].Trim();
                    if (parts.Length > 7 && !string.IsNullOrWhiteSpace(parts[7]))
                        existing.DosageForm = parts[7].Trim();
                    
                    existing.UpdatedAt = DateTime.UtcNow;
                    updated++;
                }
                else
                {
                    // Создаем новый
                    batch.Add(new Drug
                    {
                        Name = name,
                        InternationalName = parts.Length > 1 ? parts[1]?.Trim() : null,
                        TradeName = parts.Length > 2 ? parts[2]?.Trim() : null,
                        Manufacturer = parts.Length > 3 ? parts[3]?.Trim() : null,
                        ActiveIngredient = parts.Length > 4 ? parts[4]?.Trim() : null,
                        DrugClass = parts.Length > 5 ? parts[5]?.Trim() : null,
                        ATC = parts.Length > 6 ? parts[6]?.Trim() : null,
                        DosageForm = parts.Length > 7 ? parts[7]?.Trim() : null,
                        IsActive = true,
                        IsPrescriptionRequired = false,
                    });
                    imported++;
                }

                // Сохраняем батч
                if (batch.Count >= batchSize)
                {
                    _context.Drugs.AddRange(batch);
                    await _context.SaveChangesAsync();
                    batch.Clear();
                }
            }

            // Сохраняем оставшиеся записи
            if (batch.Count > 0)
            {
                _context.Drugs.AddRange(batch);
                await _context.SaveChangesAsync();
            }

            // Сохраняем все обновления
            if (updated > 0)
            {
                await _context.SaveChangesAsync();
            }

            await _cache.InvalidateByTagsAsync(new[] { "dictionaries", "drugs" });

            return Ok(new
            {
                message = "Импорт лекарств завершен",
                imported,
                updated,
                skipped,
                errors = errors.Take(10).ToList(),
                totalErrors = errors.Count,
                total = imported + updated
            });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Ошибка при импорте CSV: {ex.Message}" });
        }
    }
}

public class CreateICD10Dto
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Name { get; set; }
}

public class UpdateICD10Dto
{
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Name { get; set; }
}

public class CreateICFDto
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Name { get; set; }
}

public class UpdateICFDto
{
    public string? Code { get; set; }
    public string? Description { get; set; }
    public string? Name { get; set; }
}

public class CreateProgramDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Type { get; set; }
    public bool? IsActive { get; set; }
}

public class UpdateProgramDto
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Type { get; set; }
    public bool? IsActive { get; set; }
}

public class BulkImportICD10Dto
{
    public List<BulkImportICD10ItemDto> Items { get; set; } = new();
}

public class BulkImportICD10ItemDto
{
    public string Code { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Name { get; set; }
}

public class CreateDrugDto
{
    public string Name { get; set; } = string.Empty;
    public string? InternationalName { get; set; }
    public string? TradeName { get; set; }
    public string? Manufacturer { get; set; }
    public string? ActiveIngredient { get; set; }
    public string? DrugClass { get; set; }
    public string? ATC { get; set; }
    public string? Description { get; set; }
    public string? Indications { get; set; }
    public string? Contraindications { get; set; }
    public string? SideEffects { get; set; }
    public string? DosageForm { get; set; }
    public bool? IsPrescriptionRequired { get; set; }
    public bool? IsActive { get; set; }
}

public class UpdateDrugDto
{
    public string? Name { get; set; }
    public string? InternationalName { get; set; }
    public string? TradeName { get; set; }
    public string? Manufacturer { get; set; }
    public string? ActiveIngredient { get; set; }
    public string? DrugClass { get; set; }
    public string? ATC { get; set; }
    public string? Description { get; set; }
    public string? Indications { get; set; }
    public string? Contraindications { get; set; }
    public string? SideEffects { get; set; }
    public string? DosageForm { get; set; }
    public bool? IsPrescriptionRequired { get; set; }
    public bool? IsActive { get; set; }
}

public class CreateDrugInteractionDto
{
    public Guid Drug1Id { get; set; }
    public Guid Drug2Id { get; set; }
    public string? InteractionType { get; set; }
    public string? SeverityLevel { get; set; }
    public string? Description { get; set; }
    public string? ClinicalSignificance { get; set; }
    public string? Recommendations { get; set; }
    public bool? RequiresMonitoring { get; set; }
    public bool? CanBeTakenTogetherWithAdjustment { get; set; }
    public string? Source { get; set; }
}

public class UpdateDrugInteractionDto
{
    public string? InteractionType { get; set; }
    public string? SeverityLevel { get; set; }
    public string? Description { get; set; }
    public string? ClinicalSignificance { get; set; }
    public string? Recommendations { get; set; }
    public bool? RequiresMonitoring { get; set; }
    public bool? CanBeTakenTogetherWithAdjustment { get; set; }
    public string? Source { get; set; }
}


