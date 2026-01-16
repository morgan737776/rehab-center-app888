using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using RehabCenter.Core.Entities;
using System.Linq;

namespace RehabCenter.Infrastructure.Data;

public static class DbInitializer
{
    public static async Task InitializeAsync(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ILoggerFactory? loggerFactory = null,
        string? migrationsPath = null)
    {
        var logger = loggerFactory?.CreateLogger("DbInitializer") ?? 
                     Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        try
        {
            // Проверка подключения к БД
            logger.LogInformation("Проверка подключения к БД...");
            if (!await context.Database.CanConnectAsync())
            {
                logger.LogError("❌ Не удалось подключиться к БД");
                throw new InvalidOperationException("Не удалось подключиться к базе данных");
            }
            logger.LogInformation("✅ Подключение к БД установлено");

            // Проверка кодировки БД
            await EnsureDatabaseEncodingAsync(context, logger);

            // IMPORTANT: EF Core migrations are intentionally DISABLED during modular-monolith schema refactoring.
            // The existing migrations/SQL scripts reference legacy PascalCase public tables (e.g. "RehabilitationCourses")
            // and will break against the new schema-separated + snake_case layout.
            logger.LogInformation("⚠️ Применение EF Core миграций пропущено (Modular Monolith / manual schema mode)");

            // Создание ролей
            logger.LogInformation("Создание ролей...");
            await SeedRolesAsync(roleManager, logger);
            logger.LogInformation("✅ Роли созданы");

            // Создание пользователей по умолчанию
            logger.LogInformation("Создание пользователей по умолчанию...");
            await SeedUsersAsync(userManager, logger);
            logger.LogInformation("✅ Пользователи созданы");

            // Применение SQL миграций (если указан путь) - после создания пользователей
            if (!string.IsNullOrEmpty(migrationsPath))
            {
                // SQL миграции временно отключены для Enterprise-архитектуры
                logger.LogInformation("SQL миграции пропущены (Modular Monolith mode)");
            }

            // Автоматическое исправление кодировки разрешений и ролей после восстановления
            // await FixPermissionsEncodingAsync(context, logger);
            
            // Активация данных для dashboard (если они были помечены как удаленные)
            // await ActivateDashboardDataAsync(context, logger);

            // Генерация тестовых данных аудита для проверки партиционирования
            // Автоматически создается при первом запуске (если тестовых данных еще нет)
            /*
            try
            {
                await SeedFakeAuditDataAsync(context, logger, recordCount: 100);
            }
            catch (Exception seederEx)
            {
                logger.LogWarning(seederEx, "⚠️ Не удалось создать тестовые данные аудита, продолжаем работу");
            }
            */
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Критическая ошибка при инициализации БД: {Message}", ex.Message);
            throw;
        }

        // Seed справочников (опционально - можно загрузить из файлов)
        // await SeedICD10Async(context);
        // await SeedICFAsync(context);

        await context.SaveChangesAsync();

        // Загрузка тестовых данных (только если их еще нет)
        /*
        var hasPatients = await context.Patients.AnyAsync();
        var hasBrigades = await context.MobileBrigades.AnyAsync();
        
        if (!hasPatients)
        {
            await TestDataSeeder.SeedTestDataAsync(context, userManager);
            await context.SaveChangesAsync();
        }

        // Создаем мобильные данные отдельно (если их еще нет)
        if (!hasBrigades || !await context.MobileVisits.AnyAsync())
        {
            var patients = await context.Patients.Where(p => !p.IsDeleted).ToListAsync();
            var courses = await context.RehabilitationCourses.Where(c => !c.IsDeleted).ToListAsync();
            var staff = await context.Staff.Where(s => !s.IsDeleted).ToListAsync();
            var services = await context.Services.Where(s => s.IsActive && !s.IsDeleted).ToListAsync();
            var brigades = await context.MobileBrigades.Where(b => !b.IsDeleted).ToListAsync();
            
            if (patients.Any() && staff.Any() && services.Any())
            {
                await TestDataSeeder.SeedMobileRehabilitationDataAsync(
                    context,
                    brigades,
                    patients,
                    courses,
                    staff,
                    services);
                await context.SaveChangesAsync();
            }
        }
        */
        
        // Исправление кодировки данных кабинетов и оборудования (после создания тестовых данных)
        // Выполняем только если есть сотрудники
        /*
        var hasStaff = await context.Staff.AnyAsync(s => !s.IsDeleted && s.IsActive);
        if (hasStaff)
        {
            try
            {
                logger.LogInformation("Исправление кодировки данных кабинетов и оборудования...");
                await FixEncodingSeeder.FixRoomsAndEquipmentEncodingAsync(context);
                logger.LogInformation("✅ Кодировка данных кабинетов и оборудования исправлена");
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "⚠️ Не удалось исправить кодировку данных кабинетов и оборудования: {Message}", ex.Message);
            }
        }
        else
        {
            logger.LogInformation("⏭️ Пропуск исправления кодировки: нет активных сотрудников");
        }
        */
        logger.LogInformation("⏭️ Пропуск принудительного восстановления оборудования (FixEncodingSeeder отключен)");
    }

    /// <summary>
    /// Генерирует тестовые данные аудита для проверки партиционирования и логики очистки
    /// Создает ~100 записей, распределенных за последние 3 года
    /// </summary>
    public static async Task SeedFakeAuditDataAsync(
        RehabCenterDbContext context,
        ILogger logger,
        int recordCount = 100)
    {
        try
        {
            logger.LogInformation("Генерация тестовых данных аудита ({Count} записей за 3 года)...", recordCount);

            // Проверяем, есть ли уже тестовые данные
            var existingTestData = await context.AuditLogs
                .Where(log => log.Action == "Test.SeedData")
                .AnyAsync();

            if (existingTestData)
            {
                logger.LogInformation("⏭️ Тестовые данные аудита уже существуют, пропуск генерации");
                return;
            }

            var random = new Random();
            var now = DateTime.UtcNow;
            var threeYearsAgo = now.AddYears(-3);
            var actions = new[] { "Create", "Update", "Delete", "View", "Export", "Login", "Logout" };
            var entityTypes = new[] { "Patient", "Staff", "Appointment", "Document", "Course", "EMK" };
            var userIds = new[] { "admin-123", "doctor-456", "nurse-789", "therapist-101", "manager-202" };
            var userNames = new[] { "Администратор", "Иванов И.И.", "Петрова М.С.", "Сидоров А.В.", "Козлова Е.П." };

            var auditLogs = new List<Core.Entities.AuditLog>();

            for (int i = 0; i < recordCount; i++)
            {
                // Распределяем записи равномерно за последние 3 года
                var daysAgo = random.Next(0, 1095); // 3 года = 1095 дней
                var timestamp = threeYearsAgo.AddDays(daysAgo).AddHours(random.Next(0, 24))
                    .AddMinutes(random.Next(0, 60)).AddSeconds(random.Next(0, 60));

                var userId = userIds[random.Next(userIds.Length)];
                var userName = userNames[random.Next(userNames.Length)];
                var action = actions[random.Next(actions.Length)];
                var entityType = entityTypes[random.Next(entityTypes.Length)];

                var auditLog = new Core.Entities.AuditLog
                {
                    Id = Guid.NewGuid(),
                    UserId = userId,
                    UserName = userName,
                    Action = i == 0 ? "Test.SeedData" : $"{action}.{entityType}", // Первая запись помечается как тестовая
                    EntityType = entityType,
                    EntityId = Guid.NewGuid().ToString(),
                    Timestamp = timestamp,
                    IpAddress = $"192.168.1.{random.Next(1, 255)}",
                    ChangesJson = random.Next(0, 3) == 0 ? null : $@"{{""Field"": {{""Old"": ""value1"", ""New"": ""value2""}}}}",
                    CorrelationId = Guid.NewGuid().ToString(),
                    CreatedAt = timestamp,
                    IsDeleted = false
                };

                auditLogs.Add(auditLog);
            }

            // Добавляем записи батчами для производительности
            const int batchSize = 50;
            for (int i = 0; i < auditLogs.Count; i += batchSize)
            {
                var batch = auditLogs.Skip(i).Take(batchSize).ToList();
                context.AuditLogs.AddRange(batch);
                await context.SaveChangesAsync();
            }

            // Статистика
            var oldestRecord = auditLogs.Min(log => log.Timestamp);
            var newestRecord = auditLogs.Max(log => log.Timestamp);
            var recordsInLastYear = auditLogs.Count(log => log.Timestamp >= now.AddYears(-1));
            var recordsOlderThanYear = auditLogs.Count(log => log.Timestamp < now.AddYears(-1));

            logger.LogInformation(
                "✅ Создано {Count} тестовых записей аудита:\n" +
                "   - Период: {Oldest} - {Newest}\n" +
                "   - За последний год: {LastYear}\n" +
                "   - Старше года: {OlderYear}\n" +
                "   - Для архивации (1-5 лет): {ArchiveCount}",
                auditLogs.Count,
                oldestRecord.ToString("yyyy-MM-dd"),
                newestRecord.ToString("yyyy-MM-dd"),
                recordsInLastYear,
                recordsOlderThanYear,
                auditLogs.Count(log => log.Timestamp < now.AddYears(-1) && log.Timestamp >= now.AddYears(-5)));

            logger.LogInformation("💡 Используйте эти данные для проверки:");
            logger.LogInformation("   1. Партиционирование: записи должны попадать в правильные партиции");
            logger.LogInformation("   2. Архивация: записи старше 1 года должны быть помечены для архивации");
            logger.LogInformation("   3. Очистка: записи старше 5 лет должны быть удалены");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ Ошибка при генерации тестовых данных аудита");
            throw;
        }
    }

    /// <summary>
    /// Автоматически исправляет кодировку разрешений и ролей после восстановления из бэкапа
    /// </summary>
    private static async Task FixPermissionsEncodingAsync(RehabCenterDbContext context, ILogger logger)
    {
        try
        {
            logger.LogInformation("Проверка и исправление кодировки разрешений и ролей...");
            
            // Исправление описаний ролей
            await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""AspNetRoles"" 
                SET ""Description"" = 'Администратор системы' 
                WHERE ""NormalizedName"" = 'ADMIN' 
                  AND (""Description"" IS NULL OR ""Description"" != 'Администратор системы');
                  
                UPDATE ""AspNetRoles"" 
                SET ""Description"" = 'Пациент' 
                WHERE ""NormalizedName"" = 'PATIENT' 
                  AND (""Description"" IS NULL OR ""Description"" != 'Пациент');
            ");

            // Исправление разрешений администрирования
            await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""Permissions"" 
                SET ""DisplayName"" = 'Управление ролями', 
                    ""Description"" = 'Управление ролями и разрешениями' 
                WHERE ""Name"" = 'admin.roles' 
                  AND (""DisplayName"" IS NULL OR ""DisplayName"" != 'Управление ролями');
                  
                UPDATE ""Permissions"" 
                SET ""DisplayName"" = 'Управление пользователями', 
                    ""Description"" = 'Полное управление пользователями системы' 
                WHERE ""Name"" = 'admin.users' 
                  AND (""DisplayName"" IS NULL OR ""DisplayName"" != 'Управление пользователями');
                  
                UPDATE ""Permissions"" 
                SET ""DisplayName"" = 'Настройки системы', 
                    ""Description"" = 'Изменение системных настроек' 
                WHERE ""Name"" = 'admin.settings' 
                  AND (""DisplayName"" IS NULL OR ""DisplayName"" != 'Настройки системы');
            ");

            logger.LogInformation("✅ Кодировка разрешений и ролей проверена и исправлена");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "⚠️ Не удалось исправить кодировку разрешений, продолжаем работу");
        }
    }

    /// <summary>
    /// Активация данных для dashboard (если они были помечены как удаленные)
    /// ВАЖНО: Не восстанавливает Equipment, Rooms и другие сущности, которые пользователь явно удалил
    /// </summary>
    private static async Task ActivateDashboardDataAsync(RehabCenterDbContext context, ILogger logger)
    {
        try
        {
            logger.LogInformation("Проверка и активация данных для dashboard...");
            
            // ВАЖНО: НЕ восстанавливаем Equipment, Rooms и другие сущности, которые пользователь явно удалил
            // Активация только для критических данных (пациенты, сотрудники, курсы) при восстановлении из бэкапа
            
            // Активация пациентов (только если это восстановление из бэкапа)
            // Комментируем автоматическую активацию, чтобы не восстанавливать удаленные пользователем данные
            /*
            var patientsActivated = await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""Patients"" 
                SET ""IsDeleted"" = false 
                WHERE ""IsDeleted"" = true;
            ");
            if (patientsActivated > 0)
            {
                logger.LogInformation("Активировано пациентов: {Count}", patientsActivated);
            }

            // Активация сотрудников
            var staffActivated = await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""Staff"" 
                SET ""IsDeleted"" = false, ""IsActive"" = true 
                WHERE ""IsDeleted"" = true OR ""IsActive"" = false;
            ");
            if (staffActivated > 0)
            {
                logger.LogInformation("Активировано сотрудников: {Count}", staffActivated);
            }

            // Активация курсов реабилитации (устанавливаем Status = 1 = Active)
            var coursesActivated = await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""RehabilitationCourses"" 
                SET ""IsDeleted"" = false, ""Status"" = 1 
                WHERE ""IsDeleted"" = true OR (""Status"" != 1 AND ""Status"" IS NOT NULL);
            ");
            if (coursesActivated > 0)
            {
                logger.LogInformation("Активировано курсов: {Count}", coursesActivated);
            }

            // Активация коек
            var bedsActivated = await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""Beds"" 
                SET ""IsDeleted"" = false 
                WHERE ""IsDeleted"" = true;
            ");
            if (bedsActivated > 0)
            {
                logger.LogInformation("Активировано коек: {Count}", bedsActivated);
            }

            // Активация занятости коек
            var bedOccupanciesActivated = await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""BedOccupancies"" 
                SET ""IsDeleted"" = false 
                WHERE ""IsDeleted"" = true AND ""DischargeDate"" IS NULL;
            ");
            if (bedOccupanciesActivated > 0)
            {
                logger.LogInformation("Активировано занятостей коек: {Count}", bedOccupanciesActivated);
            }
            */

            // Проверяем итоговые значения
            var activePatients = await context.Patients.CountAsync(p => !p.IsDeleted);
            var activeStaff = await context.Staff.CountAsync(s => !s.IsDeleted && s.IsActive);
            var activeCourses = await context.RehabilitationCourses.CountAsync(c => !c.IsDeleted && c.Status == Core.Enums.CourseStatus.Active);
            
            logger.LogInformation(
                "✅ Проверка данных завершена. Активные записи: Пациенты={Patients}, Сотрудники={Staff}, Курсы={Courses}",
                activePatients, activeStaff, activeCourses);
            logger.LogInformation("⚠️ Автоматическая активация удаленных данных отключена для сохранения пользовательских удалений");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "⚠️ Ошибка при проверке данных для dashboard: {Message}", ex.Message);
            // Не прерываем выполнение, так как это не критично
        }
    }

    private static async Task EnsureDatabaseEncodingAsync(RehabCenterDbContext context, ILogger logger)
    {
        try
        {
            var connection = context.Database.GetDbConnection();
            var wasOpen = connection.State == System.Data.ConnectionState.Open;
            
            if (!wasOpen)
            {
                await connection.OpenAsync();
            }
            
            try
            {
                using var command = connection.CreateCommand();
                command.CommandText = "SHOW server_encoding;";
                var serverEncoding = (await command.ExecuteScalarAsync())?.ToString();
                
                command.CommandText = "SHOW client_encoding;";
                var clientEncoding = (await command.ExecuteScalarAsync())?.ToString();
                
                if (serverEncoding?.ToUpper() != "UTF8" || clientEncoding?.ToUpper() != "UTF8")
                {
                    logger.LogWarning("⚠️ Кодировка БД не UTF8: server={Server}, client={Client}", serverEncoding, clientEncoding);
                    logger.LogWarning("Рекомендуется пересоздать БД с кодировкой UTF8");
                }
                else
                {
                    logger.LogDebug("✅ Кодировка БД: UTF8");
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    await connection.CloseAsync();
                }
            }
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Не удалось проверить кодировку БД");
        }
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager, ILogger logger)
    {
        var roles = new[]
        {
            new ApplicationRole { Name = "Admin", Description = "Администратор системы" },
            new ApplicationRole { Name = "Doctor", Description = "Врач" },
            new ApplicationRole { Name = "Nurse", Description = "Медицинская сестра" },
            new ApplicationRole { Name = "Therapist", Description = "Физиотерапевт" },
            new ApplicationRole { Name = "Registrar", Description = "Регистратор" },
            new ApplicationRole { Name = "Manager", Description = "Менеджер" },
        };

        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role.Name!))
            {
                var result = await roleManager.CreateAsync(role);
                if (result.Succeeded)
                {
                    logger.LogDebug("Создана роль: {RoleName}", role.Name);
                }
                else
                {
                    logger.LogWarning("Не удалось создать роль {RoleName}: {Errors}", 
                        role.Name, string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    private static async Task SeedUsersAsync(UserManager<ApplicationUser> userManager, ILogger logger)
    {
        // Администратор
        if (await userManager.FindByEmailAsync("admin@rehabcenter.local") == null)
        {
            var admin = new ApplicationUser
            {
                UserName = "admin@rehabcenter.local",
                Email = "admin@rehabcenter.local",
                FirstName = "Администратор",
                LastName = "Системы",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(admin, "Admin123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(admin, "Admin");
                logger.LogDebug("Создан пользователь: admin@rehabcenter.local");
            }
            else
            {
                logger.LogWarning("Не удалось создать администратора: {Errors}", 
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Врач (демо)
        if (await userManager.FindByEmailAsync("doctor@rehabcenter.local") == null)
        {
            var doctor = new ApplicationUser
            {
                UserName = "doctor@rehabcenter.local",
                Email = "doctor@rehabcenter.local",
                FirstName = "Иван",
                LastName = "Иванов",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(doctor, "Doctor123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(doctor, "Doctor");
                logger.LogDebug("Создан пользователь: doctor@rehabcenter.local");
            }
            else
            {
                logger.LogWarning("Не удалось создать врача: {Errors}", 
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }

        // Медсестра (демо)
        if (await userManager.FindByEmailAsync("nurse@rehabcenter.local") == null)
        {
            var nurse = new ApplicationUser
            {
                UserName = "nurse@rehabcenter.local",
                Email = "nurse@rehabcenter.local",
                FirstName = "Мария",
                LastName = "Петрова",
                EmailConfirmed = true,
                IsActive = true
            };

            var result = await userManager.CreateAsync(nurse, "Nurse123!");
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(nurse, "Nurse");
                logger.LogDebug("Создан пользователь: nurse@rehabcenter.local");
            }
            else
            {
                logger.LogWarning("Не удалось создать медсестру: {Errors}", 
                    string.Join(", ", result.Errors.Select(e => e.Description)));
            }
        }
    }
}
















