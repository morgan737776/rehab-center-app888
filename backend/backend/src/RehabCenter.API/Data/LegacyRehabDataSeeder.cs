using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Marten;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Events.Rehabilitation;
using RehabCenter.Infrastructure.Data;

namespace RehabCenter.API.Data;

/// <summary>
/// Seeder для загрузки устаревших данных курсов реабилитации в Event Sourcing
/// Находит все существующие курсы в rehab.rehabilitation_courses без потока событий в Marten
/// и создает синтетическое CourseStarted событие для каждого курса
/// </summary>
public class LegacyRehabDataSeeder
{
    private readonly RehabCenterDbContext _context;
    private readonly IDocumentStore _documentStore;
    private readonly ILogger<LegacyRehabDataSeeder> _logger;

    public LegacyRehabDataSeeder(
        RehabCenterDbContext context,
        IDocumentStore documentStore,
        ILogger<LegacyRehabDataSeeder> logger)
    {
        _context = context;
        _documentStore = documentStore;
        _logger = logger;
    }

    /// <summary>
    /// Загрузить устаревшие данные в Event Sourcing
    /// </summary>
    public async Task SeedLegacyDataAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Начало загрузки устаревших данных курсов реабилитации в Event Sourcing...");

        try
        {
            // Получаем все существующие курсы реабилитации
            var courses = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
                _context.RehabilitationCourses
                    .AsNoTracking()
                    .Where(c => !c.IsDeleted),
                cancellationToken);

            _logger.LogInformation("Найдено {Count} курсов реабилитации для проверки", courses.Count);

            int migratedCount = 0;
            int skippedCount = 0;

            using var session = _documentStore.LightweightSession();

            foreach (var course in courses)
            {
                try
                {
                    // Проверяем, существует ли поток событий для этого курса
                    var events = await session.Events.FetchStreamAsync(course.Id, token: cancellationToken);
                    
                    if (events.Count > 0)
                    {
                        // Поток событий уже существует, пропускаем
                        skippedCount++;
                        continue;
                    }

                    // Создаем синтетическое событие CourseStarted на основе существующих данных
                    var courseStartedEvent = new CourseStarted(
                        CourseId: course.Id,
                        PatientId: course.PatientId,
                        StartDate: course.StartDate,
                        Goal: course.Goals ?? "Курс реабилитации",
                        RehabProgramId: course.RehabProgramId,
                        ReasonForChange: "Первоначальное преобразование в Event Sourcing",
                        ChangedByStaffId: null);

                    // Начинаем поток событий с этим событием
                    session.Events.StartStream(course.Id, courseStartedEvent);

                    migratedCount++;

                    _logger.LogDebug(
                        "Создан поток событий для курса {CourseId} (Пациент: {PatientId})",
                        course.Id, course.PatientId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, 
                        "Ошибка при создании потока событий для курса {CourseId}: {ErrorMessage}",
                        course.Id, ex.Message);
                }
            }

            // Сохраняем все изменения одним пакетом
            if (migratedCount > 0)
            {
                await session.SaveChangesAsync(cancellationToken);
                _logger.LogInformation(
                    "Загрузка устаревших данных завершена. Мигрировано: {MigratedCount}, Пропущено: {SkippedCount}",
                    migratedCount, skippedCount);
            }
            else
            {
                _logger.LogInformation(
                    "Все курсы уже имеют потоки событий. Пропущено: {SkippedCount}",
                    skippedCount);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при загрузке устаревших данных");
            throw;
        }
    }
}

