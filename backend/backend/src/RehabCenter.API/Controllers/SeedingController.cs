using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RehabCenter.API.Data;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Controllers;

/// <summary>
/// Контроллер для создания тестовых данных
/// V4.0: Clinical Data Seeding для демонстрации возможностей системы
/// </summary>
[ApiController]
[Route("api/seed")]
// Временно убираем авторизацию для автоматического запуска
// [Authorize(Roles = "Admin,Doctor")]
public class SeedingController : ControllerBase
{
    private readonly ClinicalDataSeeder _clinicalDataSeeder;
    private readonly SmartTemplatesSeeder _smartTemplatesSeeder;
    private readonly SmartAssessmentsSeeder _smartAssessmentsSeeder;
    private readonly WorkplaceTestDataSeeder _workplaceTestDataSeeder;
    private readonly ServicesSeeder _servicesSeeder;
    private readonly RehabCenterDbContext _context;
    private readonly ILogger<SeedingController> _logger;

    public SeedingController(
        ClinicalDataSeeder clinicalDataSeeder,
        SmartTemplatesSeeder smartTemplatesSeeder,
        SmartAssessmentsSeeder smartAssessmentsSeeder,
        WorkplaceTestDataSeeder workplaceTestDataSeeder,
        ServicesSeeder servicesSeeder,
        RehabCenterDbContext context,
        ILogger<SeedingController> logger)
    {
        _clinicalDataSeeder = clinicalDataSeeder;
        _smartTemplatesSeeder = smartTemplatesSeeder;
        _smartAssessmentsSeeder = smartAssessmentsSeeder;
        _workplaceTestDataSeeder = workplaceTestDataSeeder;
        _servicesSeeder = servicesSeeder;
        _context = context;
        _logger = logger;
    }
    
    /// <summary>
    /// Создать шаблоны умных осмотров
    /// POST /api/seed/smart-templates
    /// </summary>
    [HttpPost("smart-templates")]
    [ProducesResponseType(200)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> SeedSmartTemplatesAsync([FromQuery] bool force = false, CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Запуск создания шаблонов умных осмотров... (force: {Force})", force);
            
            if (force)
            {
                // Принудительное создание: удаляем все существующие шаблоны и создаем заново
                var existingTemplates = await _context.DocTemplates
                    .Where(t => !t.IsDeleted)
                    .ToListAsync(cancellationToken);
                
                if (existingTemplates.Any())
                {
                    _logger.LogInformation("Удаление {Count} существующих шаблонов...", existingTemplates.Count);
                    _context.DocTemplates.RemoveRange(existingTemplates);
                    await _context.SaveChangesAsync(cancellationToken);
                    
                    // Очищаем кэш контекста, чтобы избежать проблем с отслеживанием
                    _context.ChangeTracker.Clear();
                }
            }
            
            await _smartTemplatesSeeder.SeedAsync(cancellationToken);
            
            // Проверяем итоговое количество
            var totalCount = await _context.DocTemplates
                .Where(t => !t.IsDeleted)
                .CountAsync(cancellationToken);
            
            _logger.LogInformation("✅ Шаблоны умных осмотров успешно созданы! Всего в базе: {TotalCount}", totalCount);
            return Ok(new { 
                message = "Шаблоны умных осмотров успешно созданы",
                totalCount = totalCount
            });
        }
        catch (Microsoft.EntityFrameworkCore.DbUpdateException dbEx) when (dbEx.InnerException?.Message?.Contains("duplicate key") == true || dbEx.InnerException?.Message?.Contains("UQ_DocTemplates_Code") == true)
        {
            _logger.LogWarning(dbEx, "Шаблоны уже существуют в базе данных. Используйте параметр ?force=true для пересоздания.");
            return StatusCode(409, new { 
                error = "Шаблоны уже существуют в базе данных",
                message = "Используйте параметр ?force=true для удаления существующих шаблонов и создания новых",
                suggestion = "POST /api/seed/smart-templates?force=true"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании шаблонов умных осмотров");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Создать тестовые умные осмотры на существующих пациентах
    /// POST /api/seed/smart-assessments
    /// </summary>
    [HttpPost("smart-assessments")]
    [ProducesResponseType(200)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> SeedSmartAssessmentsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Запуск создания тестовых умных осмотров...");
            await _smartAssessmentsSeeder.SeedTestAssessmentsAsync(cancellationToken);
            _logger.LogInformation("✅ Тестовые умные осмотры успешно созданы!");
            return Ok(new { message = "Тестовые умные осмотры успешно созданы" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании тестовых умных осмотров");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    /// <summary>
    /// Создать сценарий "Инсульт и реабилитация"
    /// POST /api/seed/clinical-demo
    /// </summary>
    [HttpPost("clinical-demo")]
    [ProducesResponseType(200)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> SeedClinicalDemoAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Запуск создания клинических демо-данных...");

            await _clinicalDataSeeder.SeedStrokeRehabilitationScenarioAsync(cancellationToken);

            return Ok(new
            {
                success = true,
                message = "Клинические демо-данные успешно созданы!",
                scenario = "Инсульт и реабилитация",
                description = "Создан полный сценарий: пациент Смирнов А.П., 14 дней реабилитации, входящая/исходящая оценка, SOAP-дневники, витальные показатели, клинические назначения, автоматически сгенерированный выписной эпикриз"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании клинических демо-данных");
            return StatusCode(500, new
            {
                success = false,
                message = "Ошибка при создании клинических демо-данных",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Создать тестовые данные для "Мой кабинет" врача Криворотько М.С.
    /// POST /api/seed/workplace-test-data
    /// </summary>
    [HttpPost("workplace-test-data")]
    [ProducesResponseType(200)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> SeedWorkplaceTestDataAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Запуск создания тестовых данных для 'Мой кабинет'...");
            await _workplaceTestDataSeeder.SeedWorkplaceTestDataAsync(cancellationToken);
            _logger.LogInformation("✅ Тестовые данные для 'Мой кабинет' успешно созданы!");
            return Ok(new 
            { 
                success = true,
                message = "Тестовые данные для 'Мой кабинет' успешно созданы",
                doctor = "Криворотько Михаил Сергеевич",
                email = "KrivorotkoMS@social.mos.ru",
                description = "Созданы приемы, документы, уведомления и другие данные для проверки функционала 'Мой кабинет'"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании тестовых данных для 'Мой кабинет'");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Ошибка при создании тестовых данных для 'Мой кабинет'",
                error = ex.Message 
            });
        }
    }

    /// <summary>
    /// Создать услуги и связи с сотрудниками, кабинетами и оборудованием
    /// POST /api/seed/services
    /// </summary>
    [HttpPost("services")]
    [ProducesResponseType(200)]
    [ProducesResponseType(500)]
    public async Task<IActionResult> SeedServicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            _logger.LogInformation("Запуск создания услуг и связей...");
            await _servicesSeeder.SeedAsync();
            _logger.LogInformation("✅ Услуги и связи успешно созданы!");
            return Ok(new 
            { 
                success = true,
                message = "Услуги и связи успешно созданы",
                description = "Созданы услуги с кодами, цветами, категориями и привязками к сотрудникам, кабинетам и оборудованию"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при создании услуг и связей");
            return StatusCode(500, new 
            { 
                success = false,
                message = "Ошибка при создании услуг и связей",
                error = ex.Message 
            });
        }
    }
}

