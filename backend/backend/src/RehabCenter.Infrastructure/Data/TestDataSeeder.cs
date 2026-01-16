using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Enums;
using System.Text.Json;
using System.Linq;

namespace RehabCenter.Infrastructure.Data;

public static partial class TestDataSeeder
{
    private static DateTime UtcDate(int year, int month, int day) => DateTime.SpecifyKind(new DateTime(year, month, day), DateTimeKind.Utc);
    private static DateTime UtcDateTime(DateTime dateTime) => DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);

    public static async Task SeedTestDataAsync(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        bool force = false)
    {
        // Проверяем, есть ли уже тестовые данные (если не форсируем)
        if (!force && await context.Patients.AnyAsync())
        {
            return; // Данные уже есть
        }

        var random = new Random();

        // Получаем пользователей для связывания со Staff
        var adminUser = await userManager.FindByEmailAsync("admin@rehabcenter.local");
        var doctorUser = await userManager.FindByEmailAsync("doctor@rehabcenter.local");
        var nurseUser = await userManager.FindByEmailAsync("nurse@rehabcenter.local");

        // 1. Создаем персонал
        var staffList = new List<Staff>();
        
        // При форсированном создании сначала удаляем все существующие Staff через SQL, чтобы избежать конфликтов
        if (force)
        {
            // Используем soft delete вместо hard delete, чтобы не нарушать внешние ключи
            await context.Database.ExecuteSqlRawAsync(@"
                UPDATE ""Staff"" 
                SET ""IsDeleted"" = true, ""DeletedAt"" = NOW() 
                WHERE ""IsDeleted"" = false;
            ");
            await context.SaveChangesAsync();
        }
        
        // Проверяем существующие Staff с UserId и обновляем их или создаем новые
        // Ищем по всем записям, включая удаленные (soft-deleted) - ВСЕГДА, даже при force
        Staff? existingAdminStaff = null;
        Staff? existingDoctorStaff = null;
        Staff? existingNurseStaff = null;
        
        // ВСЕГДА проверяем существующие записи, чтобы избежать дубликатов
        if (adminUser != null)
        {
            existingAdminStaff = await context.Staff
                .IgnoreQueryFilters() // Игнорируем фильтр IsDeleted
                .FirstOrDefaultAsync(s => s.UserId == adminUser.Id);
        }
        if (doctorUser != null)
        {
            existingDoctorStaff = await context.Staff
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.UserId == doctorUser.Id);
        }
        if (nurseUser != null)
        {
            existingNurseStaff = await context.Staff
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.UserId == nurseUser.Id);
        }
        
        Staff? adminStaff = null;
        Staff? doctorStaff = null;
        Staff? nurseStaff = null;

        // Создаем или обновляем администратора
        if (existingAdminStaff == null)
        {
            adminStaff = new Staff
            {
                FirstName = "Администратор",
                LastName = "Системы",
                DateOfBirth = UtcDate(1980, 1, 15),
                Gender = Gender.Male,
                Phone = "+7 (999) 123-45-67",
                Email = "admin@rehabcenter.local",
                Position = "Администратор",
                HireDate = UtcDate(2020, 1, 1),
                IsActive = true,
                UserId = adminUser?.Id
            };
            staffList.Add(adminStaff);
        }
        else
        {
            adminStaff = existingAdminStaff;
            // Обновляем существующую запись
            existingAdminStaff.FirstName = "Администратор";
            existingAdminStaff.LastName = "Системы";
            existingAdminStaff.IsActive = true;
            existingAdminStaff.IsDeleted = false;
        }

        // Создаем или обновляем врача
        if (existingDoctorStaff == null)
        {
            doctorStaff = new Staff
            {
                FirstName = "Иван",
                LastName = "Иванов",
                MiddleName = "Петрович",
                DateOfBirth = UtcDate(1975, 5, 20),
                Gender = Gender.Male,
                Phone = "+7 (999) 234-56-78",
                Email = "doctor@rehabcenter.local",
                Position = "Врач-реабилитолог",
                Specialization = "Неврологическая реабилитация",
                MedicalLicense = "Л-12345",
                LicenseExpiryDate = UtcDate(2026, 12, 31),
                HireDate = UtcDate(2021, 3, 1),
                IsActive = true,
                UserId = doctorUser?.Id
            };
            staffList.Add(doctorStaff);
        }
        else
        {
            doctorStaff = existingDoctorStaff;
            existingDoctorStaff.FirstName = "Иван";
            existingDoctorStaff.LastName = "Иванов";
            existingDoctorStaff.MiddleName = "Петрович";
            existingDoctorStaff.IsActive = true;
            existingDoctorStaff.IsDeleted = false;
        }

        // Создаем или обновляем медсестру
        if (existingNurseStaff == null)
        {
            nurseStaff = new Staff
            {
                FirstName = "Мария",
                LastName = "Петрова",
                MiddleName = "Ивановна",
                DateOfBirth = UtcDate(1990, 8, 10),
                Gender = Gender.Female,
                Phone = "+7 (999) 345-67-89",
                Email = "nurse@rehabcenter.local",
                Position = "Медицинская сестра",
                Specialization = "Сестринское дело",
                HireDate = UtcDate(2022, 6, 1),
                IsActive = true,
                UserId = nurseUser?.Id
            };
            staffList.Add(nurseStaff);
        }
        else
        {
            nurseStaff = existingNurseStaff;
            existingNurseStaff.FirstName = "Мария";
            existingNurseStaff.LastName = "Петрова";
            existingNurseStaff.MiddleName = "Ивановна";
            existingNurseStaff.IsActive = true;
            existingNurseStaff.IsDeleted = false;
        }

        // Дополнительный персонал
        var additionalStaff = new[]
        {
            new { FirstName = "Анна", LastName = "Смирнова", Position = "Физиотерапевт", Gender = Gender.Female },
            new { FirstName = "Дмитрий", LastName = "Соколов", Position = "Врач ЛФК", Gender = Gender.Male },
            new { FirstName = "Елена", LastName = "Кузнецова", Position = "Медицинская сестра", Gender = Gender.Female },
            new { FirstName = "Сергей", LastName = "Попов", Position = "Регистратор", Gender = Gender.Male },
        };

        foreach (var s in additionalStaff)
        {
            staffList.Add(new Staff
            {
                FirstName = s.FirstName,
                LastName = s.LastName,
                DateOfBirth = UtcDate(random.Next(1970, 1995), random.Next(1, 13), random.Next(1, 28)),
                Gender = s.Gender,
                Phone = $"+7 (999) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                Email = $"{s.FirstName.ToLower()}.{s.LastName.ToLower()}@rehabcenter.local",
                Position = s.Position,
                HireDate = UtcDate(2020 + random.Next(0, 4), random.Next(1, 13), random.Next(1, 28)),
                IsActive = true,
                UserId = null // Всегда null для дополнительных сотрудников
            });
        }

        // Сохраняем новые Staff записи
        if (staffList.Any())
        {
            context.Staff.AddRange(staffList);
            await context.SaveChangesAsync();
        }
        
        // Сохраняем обновления существующих Staff (если не форсируем)
        if (!force)
        {
            await context.SaveChangesAsync();
        }

        // 2. Создаем программы реабилитации
        var programs = new[]
        {
            new RehabProgram { Name = "Неврологическая реабилитация", Description = "Реабилитация после инсульта, ЧМТ", Type = "Неврология", IsActive = true },
            new RehabProgram { Name = "Ортопедическая реабилитация", Description = "Реабилитация после травм опорно-двигательного аппарата", Type = "Ортопедия", IsActive = true },
            new RehabProgram { Name = "Кардиологическая реабилитация", Description = "Реабилитация после инфаркта, операций на сердце", Type = "Кардиология", IsActive = true },
            new RehabProgram { Name = "Реабилитация пожилых", Description = "Гериатрическая реабилитация", Type = "Гериатрия", IsActive = true },
            new RehabProgram { Name = "Реабилитация детей", Description = "Детская реабилитация", Type = "Педиатрия", IsActive = true },
        };

        context.RehabPrograms.AddRange(programs);
        await context.SaveChangesAsync();

        // 3. Создаем МКБ-10 коды
        var icd10Codes = new[]
        {
            new ICD10Code { Code = "I64", Description = "Инсульт, не уточненный как кровоизлияние или инфаркт" },
            new ICD10Code { Code = "I63", Description = "Инфаркт мозга" },
            new ICD10Code { Code = "S72.0", Description = "Перелом шейки бедра" },
            new ICD10Code { Code = "M54.5", Description = "Боль в нижней части спины" },
            new ICD10Code { Code = "I25.1", Description = "Атеросклеротическая болезнь сердца" },
            new ICD10Code { Code = "G93.1", Description = "Аномальная реакция на травму головного мозга" },
            new ICD10Code { Code = "M25.5", Description = "Боль в суставе" },
            new ICD10Code { Code = "S06.0", Description = "Сотрясение головного мозга" },
        };

        context.ICD10Codes.AddRange(icd10Codes);
        await context.SaveChangesAsync();

        // 4. Создаем палаты и койки
        var wards = new[]
        {
            new Ward { Name = "Палата №1", Description = "Одноместная палата", Capacity = 1, Floor = "2", Building = "Главный корпус", IsActive = true },
            new Ward { Name = "Палата №2", Description = "Двухместная палата", Capacity = 2, Floor = "2", Building = "Главный корпус", IsActive = true },
            new Ward { Name = "Палата №3", Description = "Трехместная палата", Capacity = 3, Floor = "2", Building = "Главный корпус", IsActive = true },
            new Ward { Name = "Палата VIP", Description = "Комфортабельная одноместная палата", Capacity = 1, Floor = "3", Building = "Главный корпус", IsActive = true },
        };

        context.Wards.AddRange(wards);
        await context.SaveChangesAsync();

        var beds = new List<Bed>();
        foreach (var ward in wards)
        {
            for (int i = 1; i <= ward.Capacity; i++)
            {
                beds.Add(new Bed
                {
                    WardId = ward.Id,
                    BedNumber = $"{ward.Name.Replace("Палата ", "")}-{i}",
                    Status = BedStatus.Available,
                });
            }
        }
        context.Beds.AddRange(beds);
        await context.SaveChangesAsync();

        // 5. Создаем услуги
        var services = new[]
        {
            new Service { Code = "LFK_INDIVIDUAL", Name = "Лечебная физкультура", Category = RehabCenter.Core.Enums.ServiceCategory.Rehab, Description = "Индивидуальные занятия ЛФК", DurationMinutes = 45, Price = 1500, Color = "#FF9800", IsActive = true },
            new Service { Code = "MASSAGE_CLASSIC", Name = "Массаж классический", Category = RehabCenter.Core.Enums.ServiceCategory.Procedure, Description = "Общий классический массаж", DurationMinutes = 60, Price = 2000, Color = "#9C27B0", IsActive = true },
            new Service { Code = "PHYSIO_ELECTROPHORESIS", Name = "Физиотерапия (электрофорез)", Category = RehabCenter.Core.Enums.ServiceCategory.Procedure, Description = "Процедура электрофореза", DurationMinutes = 30, Price = 800, Color = "#2196F3", IsActive = true },
            new Service { Code = "LFK_GYM", Name = "Занятие на тренажерах", Category = RehabCenter.Core.Enums.ServiceCategory.Rehab, Description = "Тренировка на силовых тренажерах", DurationMinutes = 60, Price = 1200, Color = "#FF9800", IsActive = true },
            new Service { Code = "CONSULT_REHAB_DOCTOR", Name = "Консультация врача", Category = RehabCenter.Core.Enums.ServiceCategory.Consultation, Description = "Консультация врача-реабилитолога", DurationMinutes = 30, Price = 2500, Color = "#4CAF50", IsActive = true },
            new Service { Code = "MECHANOTHERAPY", Name = "Механотерапия", Category = RehabCenter.Core.Enums.ServiceCategory.Rehab, Description = "Занятия на механотерапевтических аппаратах", DurationMinutes = 45, Price = 1800, Color = "#FF9800", IsActive = true },
            new Service { Code = "TERRENKUR", Name = "Терренкур", Category = RehabCenter.Core.Enums.ServiceCategory.Rehab, Description = "Дозированная ходьба", DurationMinutes = 60, Price = 1000, Color = "#FF9800", IsActive = true },
            new Service { Code = "ACUPUNCTURE", Name = "Иглорефлексотерапия", Category = RehabCenter.Core.Enums.ServiceCategory.Procedure, Description = "Сеанс иглоукалывания", DurationMinutes = 40, Price = 2200, Color = "#2196F3", IsActive = true },
        };

        context.Services.AddRange(services);
        await context.SaveChangesAsync();

        // 6. Создаем ресурсы
        var resources = new[]
        {
            new Resource { Name = "Кабинет ЛФК №1", ResourceType = RehabCenter.Core.Enums.ResourceType.Room, Capacity = 5, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус А, 1 этаж", Description = "Зал для групповых занятий", IsActive = true },
            new Resource { Name = "Кабинет ЛФК №2", ResourceType = RehabCenter.Core.Enums.ResourceType.Room, Capacity = 3, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус А, 1 этаж", Description = "Зал для индивидуальных занятий", IsActive = true },
            new Resource { Name = "Тренажерный зал", ResourceType = RehabCenter.Core.Enums.ResourceType.Room, Capacity = 10, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус Б, 1 этаж", Description = "Зал с силовыми тренажерами", IsActive = true },
            new Resource { Name = "Кабинет массажа №1", ResourceType = RehabCenter.Core.Enums.ResourceType.Room, Capacity = 1, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус А, 2 этаж", Description = "Кабинет для массажа", IsActive = true },
            new Resource { Name = "Физиотерапевтический кабинет", ResourceType = RehabCenter.Core.Enums.ResourceType.Room, Capacity = 3, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус А, 2 этаж", Description = "Кабинет физиотерапии", IsActive = true },
            new Resource { Name = "Вертикализатор", ResourceType = RehabCenter.Core.Enums.ResourceType.Equipment, Capacity = 1, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Корпус А, 1 этаж", Description = "Аппарат для вертикализации", IsActive = true },
            new Resource { Name = "Беговая дорожка", ResourceType = RehabCenter.Core.Enums.ResourceType.Equipment, Capacity = 1, AvailabilityStatus = RehabCenter.Core.Enums.ResourceAvailabilityStatus.Available, Location = "Тренажерный зал", Description = "Механотерапевтический тренажер", IsActive = true },
        };

        context.Resources.AddRange(resources);
        await context.SaveChangesAsync();

        // 7. Создаем пациентов
        var patients = new List<Patient>();
        var firstNames = new[] { "Александр", "Дмитрий", "Иван", "Михаил", "Андрей", "Сергей", "Анна", "Мария", "Елена", "Ольга", "Татьяна", "Наталья" };
        var lastNames = new[] { "Иванов", "Петров", "Сидоров", "Козлов", "Смирнов", "Попов", "Соколов", "Лебедев", "Новиков", "Морозов", "Волков", "Алексеев" };
        var middleNames = new[] { "Иванович", "Петрович", "Сергеевич", "Дмитриевич", "Александрович", "Михайлович", "Ивановна", "Петровна", "Сергеевна", "Дмитриевна" };

        for (int i = 0; i < 15; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];
            var middleName = middleNames[random.Next(middleNames.Length)];
            var gender = i % 3 == 0 ? Gender.Female : Gender.Male;
            var birthYear = random.Next(1940, 2000);

            var patient = new Patient
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = middleName,
                DateOfBirth = UtcDate(birthYear, random.Next(1, 13), random.Next(1, 28)),
                Gender = gender,
                Phone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}@example.com",
                Address = $"г. Москва, ул. Примерная, д. {random.Next(1, 100)}, кв. {random.Next(1, 200)}",
                SNILS = $"{random.Next(100, 999)}-{random.Next(100, 999)}-{random.Next(100, 999)} {random.Next(10, 99)}",
                MedicalPolicy = $"{random.Next(1000, 9999)} {random.Next(1000000, 9999999)}",
                BloodType = new[] { "O(I)", "A(II)", "B(III)", "AB(IV)" }[random.Next(4)],
                Height = 150 + random.NextDouble() * 50,
                Weight = 50 + random.NextDouble() * 80,
                MedicalHistory = "Хронические заболевания, требующие реабилитации",
                Allergies = i % 3 == 0 ? "Пыльца растений, некоторые медикаменты" : null,
                ChronicDiseases = new[] { "Гипертония", "Сахарный диабет 2 типа", "Остеохондроз", "Артрит" }[random.Next(4)],
                CurrentMedications = "Гипотензивные препараты",
                EmergencyContactName = $"{lastNames[random.Next(lastNames.Length)]} {firstNames[random.Next(firstNames.Length)]}",
                EmergencyContactPhone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                EmergencyContactRelation = new[] { "Супруг(а)", "Сын", "Дочь", "Родитель" }[random.Next(4)],
            };

            patients.Add(patient);
        }

        context.Patients.AddRange(patients);
        await context.SaveChangesAsync();

        // 8. Создаем диагнозы для пациентов
        var diagnoses = new List<Diagnosis>();
        foreach (var patient in patients.Take(10))
        {
            var icdCode = icd10Codes[random.Next(icd10Codes.Length)];
            diagnoses.Add(new Diagnosis
            {
                PatientId = patient.Id,
                ICD10Code = icdCode.Code,
                ICD10Description = icdCode.Description,
                ICD10ReferenceId = icdCode.Id,
                DiagnosisType = "Основной",
                DiagnosisDate = UtcDateTime(DateTime.UtcNow.AddDays(-random.Next(30, 365))),
                Notes = "Установлен при поступлении"
            });
        }

        context.Diagnoses.AddRange(diagnoses);
        await context.SaveChangesAsync();

        // 9. Создаем курсы реабилитации
        var courses = new List<RehabilitationCourse>();
        var formTypes = Enum.GetValues<RehabFormType>();
        var statuses = Enum.GetValues<CourseStatus>();

        foreach (var patient in patients.Take(12))
        {
            var program = programs[random.Next(programs.Length)];
            var formType = formTypes[random.Next(formTypes.Length)];
            var startDate = UtcDateTime(DateTime.UtcNow.AddDays(-random.Next(10, 180)));
            var status = statuses[random.Next(statuses.Length)];

            var course = new RehabilitationCourse
            {
                PatientId = patient.Id,
                RehabProgramId = program.Id,
                FormType = formType,
                StartDate = startDate,
                PlannedEndDate = UtcDateTime(startDate.AddDays(14 + random.Next(0, 21))),
                EndDate = status == CourseStatus.Completed ? UtcDateTime(startDate.AddDays(14 + random.Next(0, 21))) : null,
                Status = status,
                Diagnosis = diagnoses.FirstOrDefault(d => d.PatientId == patient.Id)?.ICD10Description ?? "Не указано",
                TreatmentPlan = "Индивидуальный план реабилитации",
                Goals = "Восстановление двигательных функций, снижение болевого синдрома",
                OutcomeNotes = status == CourseStatus.Completed ? "Курс успешно завершен, достигнуты поставленные цели" : null,
                Recommendations = status == CourseStatus.Completed ? "Продолжить поддерживающую терапию, контроль через 3 месяца" : null,
            };

            courses.Add(course);
        }

        context.RehabilitationCourses.AddRange(courses);
        await context.SaveChangesAsync();

        // 10. Создаем метрики прогресса
        var metrics = new List<ProgressMetric>();
        // Получаем Staff для метрик
        var allStaff = await context.Staff.Where(s => s.IsActive && !s.IsDeleted).ToListAsync();
        var doctorStaffForMetrics = allStaff.FirstOrDefault(s => s.Position.Contains("Врач")) ?? allStaff.FirstOrDefault();
        var nurseStaffForMetrics = allStaff.FirstOrDefault(s => s.Position.Contains("сестра")) ?? allStaff.FirstOrDefault();
        var doctorStaffId = doctorStaffForMetrics?.Id ?? Guid.Empty;
        var nurseStaffId = nurseStaffForMetrics?.Id ?? Guid.Empty;

        foreach (var course in courses.Take(8))
        {
            // Базовое измерение
            var baselineDate = course.StartDate;
            metrics.Add(new ProgressMetric
            {
                PatientId = course.PatientId,
                CourseId = course.Id,
                MeasurementDate = UtcDateTime(baselineDate),
                MetricType = "Baseline",
                VASScore = 7 + random.NextDouble() * 2,
                BarthelIndex = 40 + random.Next(0, 30),
                SixMinuteWalkDistance = 100 + random.Next(0, 200),
                IsBaseline = true,
                MeasuredByStaffId = doctorStaffId,
                Notes = "Исходное состояние"
            });

            // Промежуточные измерения
            if (course.Status == CourseStatus.Active || course.Status == CourseStatus.Completed)
            {
                for (int i = 1; i <= 3; i++)
                {
                    metrics.Add(new ProgressMetric
                    {
                        PatientId = course.PatientId,
                        CourseId = course.Id,
                        MeasurementDate = UtcDateTime(baselineDate.AddDays(7 * i)),
                        MetricType = "Progress",
                        VASScore = 7 + random.NextDouble() * 2 - i * 0.5,
                        BarthelIndex = 40 + random.Next(0, 30) + i * 5,
                        SixMinuteWalkDistance = 100 + random.Next(0, 200) + i * 50,
                        MeasuredByStaffId = i % 2 == 0 ? doctorStaffId : nurseStaffId,
                        Notes = $"Измерение на {i * 7} день"
                    });
                }
            }

            // Итоговое измерение
            if (course.Status == CourseStatus.Completed && course.EndDate.HasValue)
            {
                metrics.Add(new ProgressMetric
                {
                    PatientId = course.PatientId,
                    CourseId = course.Id,
                    MeasurementDate = UtcDateTime(course.EndDate.Value),
                    MetricType = "Endline",
                    VASScore = 3 + random.NextDouble() * 2,
                    BarthelIndex = 70 + random.Next(0, 25),
                    SixMinuteWalkDistance = 300 + random.Next(0, 200),
                    IsEndline = true,
                    MeasuredByStaffId = doctorStaffId,
                    Notes = "Итоговое состояние после курса реабилитации"
                });
            }
        }

        context.ProgressMetrics.AddRange(metrics);
        await context.SaveChangesAsync();

        // 11. Создаем назначения
        var appointments = new List<Appointment>();
        var appointmentStatuses = Enum.GetValues<AppointmentStatus>();

        // Загружаем пациентов для получения имен
        var courseIds = courses.Take(10).Select(c => c.Id).ToList();
        var coursesWithPatients = await context.RehabilitationCourses
            .Include(c => c.Patient)
            .Where(c => courseIds.Contains(c.Id))
            .ToListAsync();

        foreach (var course in coursesWithPatients)
        {
            for (int i = 0; i < 5; i++)
            {
                var service = services[random.Next(services.Length)];
                var staff = staffList[random.Next(2, staffList.Count)]; // Не берем админа
                var resource = resources[random.Next(resources.Length)];
                var scheduledDate = UtcDateTime(course.StartDate.AddDays(i * 2 + random.Next(0, 2)));

                appointments.Add(new Appointment
                {
                    PatientId = course.PatientId,
                    CourseId = course.Id,
                    ServiceId = service.Id,
                    StaffId = staff.Id,
                    ResourceId = resource.Id,
                    FormType = course.FormType,
                    ScheduledDateTime = scheduledDate,
                    DurationMinutes = service.DurationMinutes,
                    Status = scheduledDate < DateTime.UtcNow ? 
                        (random.Next(3) == 0 ? AppointmentStatus.Completed : AppointmentStatus.Scheduled) :
                        AppointmentStatus.Scheduled,
                    Notes = $"Назначение для {course.Patient.FirstName} {course.Patient.LastName}",
                });
            }
        }

        context.Appointments.AddRange(appointments);
        await context.SaveChangesAsync();

        // 12. Создаем журналы процедур для завершенных назначений
        var procedureLogs = new List<ProcedureLog>();
        foreach (var appointment in appointments.Where(a => a.Status == AppointmentStatus.Completed && a.ScheduledDateTime < DateTime.UtcNow).Take(15))
        {
            var completedStaff = staffList[random.Next(2, staffList.Count)];
            procedureLogs.Add(new ProcedureLog
            {
                AppointmentId = appointment.Id,
                CompletedDateTime = UtcDateTime(appointment.ScheduledDateTime.AddMinutes(random.Next(0, 30))),
                ActualDurationMinutes = appointment.DurationMinutes + random.Next(-10, 15),
                Observations = "Пациент хорошо перенес процедуру, активность хорошая",
                PatientResponse = "Положительная реакция, улучшение самочувствия",
                SessionMetricsJson = "{\"effort\":\"moderate\",\"pain_reduction\":2}",
                Recommendations = "Продолжить курс процедур",
                NextActions = "Следующая процедура через 2 дня",
                CompletedByStaffId = completedStaff.Id,
            });
        }

        context.ProcedureLogs.AddRange(procedureLogs);
        await context.SaveChangesAsync();

        // 13. Заселяем некоторых пациентов
        var occupiedBeds = beds.Where(b => b.Status == BedStatus.Available).Take(5).ToList();
        var patientsToAdmit = patients.Take(5).ToList();

        for (int i = 0; i < Math.Min(occupiedBeds.Count, patientsToAdmit.Count); i++)
        {
            var bed = occupiedBeds[i];
            var patient = patientsToAdmit[i];

            var occupancy = new BedOccupancy
            {
                BedId = bed.Id,
                PatientId = patient.Id,
                AdmissionDate = UtcDateTime(DateTime.UtcNow.AddDays(-random.Next(1, 30))),
                PlannedDischargeDate = UtcDateTime(DateTime.UtcNow.AddDays(random.Next(5, 20))),
                AdmissionReason = "Плановая госпитализация для прохождения курса реабилитации",
            };

            bed.Status = BedStatus.Occupied;
            context.BedOccupancies.Add(occupancy);
        }

        await context.SaveChangesAsync();

        // 14. Создаем мобильные бригады
        var brigades = new List<MobileBrigade>();
        for (int i = 1; i <= 2; i++)
        {
            var leader = staffList.FirstOrDefault(s => s.Position.Contains("Врач") || s.Position.Contains("Физиотерапевт"));
            if (leader != null)
            {
                brigades.Add(new MobileBrigade
                {
                    Name = $"Мобильная бригада №{i}",
                    LeaderId = leader.Id,
                    VehicleNumber = $"А{random.Next(100, 999)}БВ{random.Next(10, 99)}",
                    TeamMembersJson = System.Text.Json.JsonSerializer.Serialize(new[] { leader.Id, staffList[random.Next(staffList.Count)].Id }),
                    IsActive = true,
                });
            }
        }

        context.MobileBrigades.AddRange(brigades);
        await context.SaveChangesAsync();

        // 15. Создаем документы
        var documents = new List<Document>();
        foreach (var patient in patients.Take(5))
        {
            documents.Add(new Document
            {
                FileName = $"medical_report_{patient.Id}.pdf",
                OriginalFileName = $"Медицинское заключение {patient.LastName}.pdf",
                FilePath = $"/uploads/documents/medical_report_{patient.Id}.pdf",
                MimeType = "application/pdf",
                FileSizeBytes = 1024 * 1024 * random.Next(1, 5),
                Category = "Медицинские документы",
                Description = "Медицинское заключение",
                PatientId = patient.Id,
                AccessLevel = "Doctor",
                UploadedByUserId = doctorUser?.Id ?? adminUser?.Id ?? Guid.NewGuid(),
                Version = 1,
            });
        }

        context.Documents.AddRange(documents);
        await context.SaveChangesAsync();

        // 16. Создаем уведомления
        var notifications = new List<Notification>();
        var allUsers = await context.Users.ToListAsync();
        
        foreach (var user in allUsers.Take(3))
        {
            notifications.Add(new Notification
            {
                UserId = user.Id,
                Title = "Новые назначения на сегодня",
                Message = "У вас запланированы процедуры для пациентов",
                Type = "Appointment",
                IsRead = false,
            });
        }

        context.Notifications.AddRange(notifications);
        await context.SaveChangesAsync();

        // 17. Создаем шаблоны документов
        await SeedDocumentTemplatesAsync(context);
        await context.SaveChangesAsync();

        // 18. Создаем тестовые данные для мобильной реабилитации
        await SeedMobileRehabilitationDataAsync(context, brigades, patients, courses, staffList, services.ToList(), random);
        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Создание тестовых данных для мобильной формы реабилитации
    /// </summary>
    public static async Task SeedMobileRehabilitationDataAsync(
        RehabCenterDbContext context,
        List<MobileBrigade> existingBrigades,
        List<Patient> existingPatients,
        List<RehabilitationCourse> existingCourses,
        List<Staff> existingStaff,
        List<Service> existingServices,
        Random? random = null)
    {
        random ??= new Random();

        // 1. Обновляем существующие бригады и добавляем участников
        var brigades = await context.MobileBrigades
            .Where(b => b.IsActive && !b.IsDeleted)
            .ToListAsync();

        if (!brigades.Any())
        {
            // Если нет бригад, создаем новые
            var leader = existingStaff.FirstOrDefault(s => s.Position.Contains("Врач") || s.Position.Contains("Физиотерапевт"));
            if (leader != null)
            {
                for (int i = 1; i <= 3; i++)
                {
                    var brigade = new MobileBrigade
                    {
                        Name = $"Мобильная бригада №{i}",
                        LeaderId = leader.Id,
                        VehicleNumber = $"А{random.Next(100, 999)}БВ{random.Next(10, 99)}",
                        VehicleType = new[] { "Легковой автомобиль", "Микроавтобус", "Газель" }[random.Next(3)],
                        IsActive = true,
                        GPSTrackingEnabled = true,
                        TrackingIntervalSeconds = 60,
                        AutoSyncWithEMK = true,
                        CurrentLatitude = 55.7558 + (random.NextDouble() - 0.5) * 0.1, // Москва ±0.1
                        CurrentLongitude = 37.6173 + (random.NextDouble() - 0.5) * 0.1,
                        LastLocationUpdate = UtcDateTime(DateTime.UtcNow.AddMinutes(-random.Next(5, 60)))
                    };
                    context.MobileBrigades.Add(brigade);
                    brigades.Add(brigade);
                }
                await context.SaveChangesAsync();
            }
        }

        // Добавляем участников бригад
        foreach (var brigade in brigades)
        {
            var existingMembers = await context.MobileBrigadeMembers
                .Where(m => m.MobileBrigadeId == brigade.Id && !m.IsDeleted)
                .CountAsync();

            if (existingMembers == 0)
            {
                var roles = new[] { "Врач", "Медицинская сестра", "Реабилитолог", "Водитель" };
                var staffForBrigade = existingStaff
                    .Where(s => s.Id != brigade.LeaderId)
                    .OrderBy(x => random.Next())
                    .Take(roles.Length - 1)
                    .ToList();

                for (int i = 0; i < staffForBrigade.Count && i < roles.Length - 1; i++)
                {
                    context.MobileBrigadeMembers.Add(new MobileBrigadeMember
                    {
                        MobileBrigadeId = brigade.Id,
                        StaffId = staffForBrigade[i].Id,
                        Role = roles[i + 1], // Первая роль - врач-лидер
                        IsActive = true,
                        StartDate = UtcDateTime(DateTime.UtcNow.AddDays(-random.Next(30, 180)))
                    });
                }
            }
        }
        await context.SaveChangesAsync();

        // 2. Создаем мобильные курсы реабилитации
        var mobileCourses = await context.RehabilitationCourses
            .Where(c => c.FormType == RehabFormType.Mobile && !c.IsDeleted)
            .ToListAsync();

        var patientsForMobile = existingPatients
            .Where(p => !mobileCourses.Any(c => c.PatientId == p.Id))
            .OrderBy(x => random.Next())
            .Take(5)
            .ToList();

        var programs = await context.RehabPrograms.Where(p => p.IsActive).ToListAsync();
        
        foreach (var patient in patientsForMobile)
        {
            var program = programs[random.Next(programs.Count)];
            var brigade = brigades[random.Next(brigades.Count)];
            var startDate = UtcDateTime(DateTime.UtcNow.AddDays(-random.Next(1, 30)));
            var status = random.Next(3) switch
            {
                0 => CourseStatus.Planned,
                1 => CourseStatus.Active,
                _ => CourseStatus.Completed
            };

            var course = new RehabilitationCourse
            {
                PatientId = patient.Id,
                RehabProgramId = program.Id,
                FormType = RehabFormType.Mobile,
                StartDate = startDate,
                PlannedEndDate = UtcDateTime(startDate.AddDays(14 + random.Next(0, 14))),
                EndDate = status == CourseStatus.Completed ? UtcDateTime(startDate.AddDays(14 + random.Next(0, 14))) : null,
                Status = status,
                AssignedMobileBrigadeId = brigade.Id,
                Diagnosis = "Реабилитация на дому",
                TreatmentPlan = "Комплексная реабилитация с выездом мобильной бригады",
                Goals = "Восстановление двигательных функций, обучение навыкам самообслуживания"
            };
            context.RehabilitationCourses.Add(course);
            mobileCourses.Add(course);
        }
        await context.SaveChangesAsync();

        // 3. Создаем мобильные визиты (выезды)
        var existingVisits = await context.MobileVisits.Where(v => !v.IsDeleted).CountAsync();
        
        if (existingVisits == 0)
        {
            var visits = new List<MobileVisit>();
            var visitStatuses = Enum.GetValues<MobileVisitStatus>();
            
            // Координаты Москвы для генерации адресов
            var moscowLat = 55.7558;
            var moscowLon = 37.6173;

            foreach (var course in mobileCourses.Take(3))
            {
                var brigade = brigades[random.Next(brigades.Count)];
                var patient = existingPatients.First(p => p.Id == course.PatientId);
                
                // Создаем 3-5 визитов на курс
                for (int i = 0; i < random.Next(3, 6); i++)
                {
                    var scheduledDate = UtcDateTime(course.StartDate.AddDays(i * 3 + random.Next(0, 2)));
                    var statusIndex = scheduledDate < DateTime.UtcNow ? random.Next(visitStatuses.Length) : 0;
                    var status = visitStatuses[statusIndex];
                    
                    // Генерируем координаты в радиусе ~10 км от центра
                    var lat = moscowLat + (random.NextDouble() - 0.5) * 0.15;
                    var lon = moscowLon + (random.NextDouble() - 0.5) * 0.15;

                    var visit = new MobileVisit
                    {
                        MobileBrigadeId = brigade.Id,
                        PatientId = patient.Id,
                        RehabilitationCourseId = course.Id,
                        ScheduledDateTime = scheduledDate,
                        Address = patient.Address ?? $"г. Москва, ул. Тестовая, д. {random.Next(1, 100)}, кв. {random.Next(1, 50)}",
                        Latitude = patient.AddressLatitude ?? lat,
                        Longitude = patient.AddressLongitude ?? lon,
                        Status = status,
                        DistanceKm = status == MobileVisitStatus.Completed ? random.Next(5, 50) + random.NextDouble() : null,
                        EstimatedDurationMinutes = random.Next(20, 90),
                        ActualDurationMinutes = status == MobileVisitStatus.Completed ? random.Next(25, 95) : null,
                        ActualStartTime = status != MobileVisitStatus.Scheduled && status != MobileVisitStatus.Cancelled
                            ? UtcDateTime(scheduledDate.AddMinutes(random.Next(-10, 10)))
                            : null,
                        ActualEndTime = status == MobileVisitStatus.Completed
                            ? UtcDateTime((scheduledDate.AddMinutes(random.Next(30, 120))))
                            : null,
                        Notes = $"Визит #{i + 1} для проведения реабилитационных процедур на дому"
                    };

                    visits.Add(visit);
                    context.MobileVisits.Add(visit);
                }
            }

            // Создаем дополнительные визиты для других пациентов (без курса)
            for (int i = 0; i < 5; i++)
            {
                var patient = existingPatients[random.Next(existingPatients.Count)];
                var brigade = brigades[random.Next(brigades.Count)];
                var scheduledDate = UtcDateTime(DateTime.UtcNow.AddDays(random.Next(-7, 14)));
                var lat = moscowLat + (random.NextDouble() - 0.5) * 0.15;
                var lon = moscowLon + (random.NextDouble() - 0.5) * 0.15;

                var visit = new MobileVisit
                {
                    MobileBrigadeId = brigade.Id,
                    PatientId = patient.Id,
                    ScheduledDateTime = scheduledDate,
                    Address = patient.Address ?? $"г. Москва, ул. Тестовая, д. {random.Next(1, 100)}",
                    Latitude = patient.AddressLatitude ?? lat,
                    Longitude = patient.AddressLongitude ?? lon,
                    Status = scheduledDate < DateTime.UtcNow 
                        ? (random.Next(2) == 0 ? MobileVisitStatus.Completed : MobileVisitStatus.Scheduled)
                        : MobileVisitStatus.Scheduled,
                    DistanceKm = random.Next(10, 40) + random.NextDouble(),
                    EstimatedDurationMinutes = random.Next(25, 75),
                    ActualDurationMinutes = random.Next(30, 80),
                    Notes = "Разовый выезд мобильной бригады"
                };
                context.MobileVisits.Add(visit);
            }

            await context.SaveChangesAsync();

            // 4. Создаем отчеты о визитах для завершенных визитов

            var completedVisitsWithBrigades = await context.MobileVisits
                .Include(v => v.MobileBrigade)
                    .ThenInclude(b => b.Leader)
                .Where(v => v.Status == MobileVisitStatus.Completed && !v.IsDeleted)
                .Take(5)
                .ToListAsync();

            foreach (var visit in completedVisitsWithBrigades)
            {
                var report = new VisitReport
                {
                    VisitId = visit.Id,
                    ReportDate = UtcDateTime(visit.ActualEndTime ?? visit.ScheduledDateTime),
                    ReportText = $"Проведены реабилитационные процедуры: Лечебная физкультура, массаж, консультация врача. Состояние пациента стабильное. Рекомендовано продолжить реабилитацию, контроль через 3 дня.",
                    Recommendations = "Продолжить реабилитацию, контроль через 3 дня",
                    StaffSignature = $"Подпись врача: {visit.MobileBrigade.Leader.FirstName} {visit.MobileBrigade.Leader.LastName}",
                    PatientSignature = "Подпись пациента получена",
                    StaffSignatureDate = UtcDateTime(visit.ActualEndTime ?? visit.ScheduledDateTime),
                    PatientSignatureDate = UtcDateTime(visit.ActualEndTime ?? visit.ScheduledDateTime),
                    SyncedToEMK = random.Next(2) == 0,
                    SyncedToEMKDate = random.Next(2) == 0 ? UtcDateTime(DateTime.UtcNow.AddHours(-random.Next(1, 24))) : null
                };
                context.VisitReports.Add(report);

                // Добавляем услуги, оказанные во время визита
                var visitServices = existingServices
                    .OrderBy(x => random.Next())
                    .Take(random.Next(2, 4))
                    .ToList();

                foreach (var service in visitServices)
                {
                    context.VisitServices.Add(new VisitService
                    {
                        VisitId = visit.Id,
                        ServiceId = service.Id,
                        DurationMinutes = service.DurationMinutes,
                        Notes = $"Выполнено: {service.Name}"
                    });
                }
            }

            await context.SaveChangesAsync();

            // 5. Создаем оптимизированные маршруты
            var brigadesForRoutes = brigades.Take(2).ToList();
            foreach (var brigade in brigadesForRoutes)
            {
                var routeDate = UtcDateTime(DateTime.UtcNow.AddDays(random.Next(0, 7)));
                var routeDateStart = new DateTime(routeDate.Year, routeDate.Month, routeDate.Day, 0, 0, 0, DateTimeKind.Utc);
                var routeDateEnd = routeDateStart.AddDays(1);
                
                var routeVisits = await context.MobileVisits
                    .Where(v => v.MobileBrigadeId == brigade.Id && 
                               !v.IsDeleted &&
                               v.ScheduledDateTime >= routeDateStart &&
                               v.ScheduledDateTime < routeDateEnd &&
                               v.Status == MobileVisitStatus.Scheduled)
                    .Take(5)
                    .ToListAsync();

                if (routeVisits.Any())
                {
                    var routeOptimization = new RouteOptimization
                    {
                        MobileBrigadeId = brigade.Id,
                        OptimizationDate = routeDate,
                        ScheduledDate = routeDate,
                        VisitIdsJson = System.Text.Json.JsonSerializer.Serialize(routeVisits.Select(v => v.Id.ToString())),
                        OptimizedRouteJson = System.Text.Json.JsonSerializer.Serialize(routeVisits.Select(v => new
                        {
                            VisitId = v.Id,
                            PatientName = $"{existingPatients.First(p => p.Id == v.PatientId).LastName} {existingPatients.First(p => p.Id == v.PatientId).FirstName}",
                            Address = v.Address,
                            Latitude = v.Latitude,
                            Longitude = v.Longitude,
                            ScheduledTime = v.ScheduledDateTime
                        })),
                        TotalDistanceKm = (double)routeVisits.Sum(v => v.DistanceKm ?? random.Next(10, 50) + random.NextDouble()),
                        TotalDurationMinutes = routeVisits.Sum(v => v.EstimatedDurationMinutes ?? random.Next(30, 90)),
                        EstimatedCost = routeVisits.Count * 500,
                        AlgorithmUsed = "NearestNeighbor",
                        Status = RouteOptimizationStatus.Optimized, // Используем Optimized вместо Completed
                        VisitsCount = routeVisits.Count,
                        OptimizedVisitsCount = routeVisits.Count
                    };
                    context.RouteOptimizations.Add(routeOptimization);
                }
            }

            await context.SaveChangesAsync();

            // 6. Создаем GPS точки трекинга для активных бригад
            foreach (var brigade in brigades.Where(b => b.GPSTrackingEnabled))
            {
                var today = DateTime.UtcNow.Date;
                for (int i = 0; i < 10; i++)
                {
                    var timestamp = UtcDateTime(today.AddHours(8).AddMinutes(i * 15));
                    context.GPSTrackingPoints.Add(new GPSTrackingPoint
                    {
                        MobileBrigadeId = brigade.Id,
                        Latitude = (brigade.CurrentLatitude ?? moscowLat) + (random.NextDouble() - 0.5) * 0.01,
                        Longitude = (brigade.CurrentLongitude ?? moscowLon) + (random.NextDouble() - 0.5) * 0.01,
                        Timestamp = timestamp,
                        SpeedKmh = random.Next(30, 80),
                        Heading = random.Next(0, 360),
                        AccuracyMeters = random.Next(5, 20),
                        IsActive = true
                    });
                }
            }

            await context.SaveChangesAsync();
        }
    }

    public static async Task SeedDocumentTemplatesAsync(RehabCenterDbContext context)
    {
        if (await context.DocumentTemplates.AnyAsync())
        {
            return; // Шаблоны уже есть
        }

        var templates = new List<DocumentTemplate>();

        // 1. Справка о состоянии здоровья
        templates.Add(new DocumentTemplate
        {
            Name = "Справка о состоянии здоровья",
            Category = "Справка",
            Description = "Медицинская справка о текущем состоянии здоровья пациента",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Справка о состоянии здоровья</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
        .header h1 { font-size: 18px; font-weight: bold; margin-bottom: 10px; }
        .content { margin: 20px 0; }
        .footer { margin-top: 40px; }
        .signature { margin-top: 30px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>СПРАВКА</h1>
        <p>о состоянии здоровья</p>
    </div>
    <div class=""content"">
        <p>Выдана: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
        <p>Полис ОМС: <strong>{{PatientPolicy}}</strong></p>
        <br>
        <p>Дана для предъявления по месту требования.</p>
        <p>Настоящей справкой подтверждается, что пациент находится на реабилитационном лечении в нашем центре.</p>
        <p>Состояние здоровья: <strong>{{HealthStatus}}</strong></p>
        <p>Дата выдачи справки: <strong>{{GeneratedDate}}</strong></p>
    </div>
    <div class=""footer"">
        <div class=""signature"">
            <p>Главный врач: _________________</p>
            <p>Дата: {{GeneratedDate}}</p>
            <p>Печать учреждения</p>
        </div>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "HealthStatus", label = "Состояние здоровья", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 2. Выписка из курса реабилитации
        templates.Add(new DocumentTemplate
        {
            Name = "Выписка из курса реабилитации",
            Category = "Выписка",
            Description = "Выписка о прохождении курса реабилитации с указанием результатов",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Выписка из курса реабилитации</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .section { margin: 20px 0; }
        table { width: 100%; border-collapse: collapse; margin: 15px 0; }
        table th, table td { border: 1px solid #000; padding: 8px; text-align: left; }
        table th { background-color: #f0f0f0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ВЫПИСКА ИЗ ИСТОРИИ БОЛЕЗНИ</h1>
        <p>Курс реабилитации №{{CourseId}}</p>
    </div>
    <div class=""section"">
        <h3>Пациент:</h3>
        <p>ФИО: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>Адрес: <strong>{{PatientAddress}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
        <p>Полис ОМС: <strong>{{PatientPolicy}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Курс реабилитации:</h3>
        <p>Программа: <strong>{{ProgramName}}</strong></p>
        <p>Дата начала: <strong>{{CourseStartDate}}</strong></p>
        <p>Дата окончания: <strong>{{CourseEndDate}}</strong></p>
        <p>Статус: <strong>{{CourseStatus}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Проведённые процедуры:</h3>
        <p>{{ProceduresList}}</p>
    </div>
    <div class=""section"">
        <h3>Результаты:</h3>
        <p>{{Results}}</p>
    </div>
    <div class=""section"">
        <h3>Рекомендации:</h3>
        <p>{{Recommendations}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Лечащий врач: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "ProceduresList", label = "Список процедур", type = "textarea", required = true },
                new { name = "Results", label = "Результаты лечения", type = "textarea", required = true },
                new { name = "Recommendations", label = "Рекомендации", type = "textarea", required = false }
            }),
            AutoGenerate = true,
            TriggerEvent = "course_completed"
        });

        // 3. Направление на процедуру
        templates.Add(new DocumentTemplate
        {
            Name = "Направление на процедуру",
            Category = "Направление",
            Description = "Направление пациента на конкретную процедуру реабилитации",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Направление на процедуру</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
        .content { margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>НАПРАВЛЕНИЕ</h1>
        <p>на процедуру реабилитации</p>
    </div>
    <div class=""content"">
        <p>Пациент: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>Дата направления: <strong>{{DirectionDate}}</strong></p>
        <br>
        <p>Направляется на процедуру:</p>
        <p><strong>{{ProcedureName}}</strong></p>
        <p>Дата и время: <strong>{{ProcedureDateTime}}</strong></p>
        <p>Кабинет: <strong>{{RoomNumber}}</strong></p>
        <p>Врач/Специалист: <strong>{{SpecialistName}}</strong></p>
        <br>
        <p>Показания: <strong>{{Indications}}</strong></p>
        <p>Противопоказания: <strong>{{Contraindications}}</strong></p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Направивший врач: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "DirectionDate", label = "Дата направления", type = "date", required = true },
                new { name = "ProcedureName", label = "Название процедуры", type = "text", required = true },
                new { name = "ProcedureDateTime", label = "Дата и время процедуры", type = "datetime-local", required = true },
                new { name = "RoomNumber", label = "Номер кабинета", type = "text", required = true },
                new { name = "SpecialistName", label = "ФИО специалиста", type = "text", required = true },
                new { name = "Indications", label = "Показания", type = "textarea", required = true },
                new { name = "Contraindications", label = "Противопоказания", type = "textarea", required = false }
            }),
            AutoGenerate = false
        });

        // 4. Заключение врача
        templates.Add(new DocumentTemplate
        {
            Name = "Заключение врача",
            Category = "Заключение",
            Description = "Врачебное заключение о состоянии пациента и плане лечения",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Заключение врача</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .section { margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ЗАКЛЮЧЕНИЕ ВРАЧА</h1>
    </div>
    <div class=""section"">
        <h3>Пациент:</h3>
        <p>ФИО: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Жалобы:</h3>
        <p>{{Complaints}}</p>
    </div>
    <div class=""section"">
        <h3>Анамнез:</h3>
        <p>{{Anamnesis}}</p>
    </div>
    <div class=""section"">
        <h3>Объективное обследование:</h3>
        <p>{{Examination}}</p>
    </div>
    <div class=""section"">
        <h3>Диагноз:</h3>
        <p><strong>{{Diagnosis}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10Code}}</strong></p>
    </div>
    <div class=""section"">
        <h3>План лечения:</h3>
        <p>{{TreatmentPlan}}</p>
    </div>
    <div class=""section"">
        <h3>Рекомендации:</h3>
        <p>{{Recommendations}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Врач: <strong>{{DoctorName}}</strong></p>
        <p>Специальность: <strong>{{Specialty}}</strong></p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Подпись: _________________</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "Complaints", label = "Жалобы пациента", type = "textarea", required = true },
                new { name = "Anamnesis", label = "Анамнез", type = "textarea", required = true },
                new { name = "Examination", label = "Объективное обследование", type = "textarea", required = true },
                new { name = "Diagnosis", label = "Диагноз", type = "text", required = true },
                new { name = "ICD10Code", label = "Код МКБ-10", type = "text", required = false },
                new { name = "TreatmentPlan", label = "План лечения", type = "textarea", required = true },
                new { name = "Recommendations", label = "Рекомендации", type = "textarea", required = false },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true },
                new { name = "Specialty", label = "Специальность", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 5. Отчёт о результатах реабилитации
        templates.Add(new DocumentTemplate
        {
            Name = "Отчёт о результатах реабилитации",
            Category = "Отчёт",
            Description = "Подробный отчёт о результатах курса реабилитации с метриками прогресса",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Отчёт о результатах реабилитации</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .section { margin: 20px 0; }
        table { width: 100%; border-collapse: collapse; margin: 15px 0; }
        table th, table td { border: 1px solid #000; padding: 8px; text-align: left; }
        table th { background-color: #f0f0f0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ОТЧЁТ О РЕЗУЛЬТАТАХ РЕАБИЛИТАЦИИ</h1>
        <p>Курс реабилитации №{{CourseId}}</p>
    </div>
    <div class=""section"">
        <h3>Пациент:</h3>
        <p>ФИО: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Программа реабилитации:</h3>
        <p>Название: <strong>{{ProgramName}}</strong></p>
        <p>Период: с <strong>{{CourseStartDate}}</strong> по <strong>{{CourseEndDate}}</strong></p>
        <p>Количество дней: <strong>{{DurationDays}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Метрики прогресса:</h3>
        <table>
            <thead>
                <tr>
                    <th>Метрика</th>
                    <th>До лечения</th>
                    <th>После лечения</th>
                    <th>Изменение</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td>VAS (боли)</td>
                    <td>{{VASBefore}}</td>
                    <td>{{VASAfter}}</td>
                    <td>{{VASChange}}</td>
                </tr>
                <tr>
                    <td>6MWT (метры)</td>
                    <td>{{6MWTBefore}}</td>
                    <td>{{6MWTAfter}}</td>
                    <td>{{6MWTChange}}</td>
                </tr>
                <tr>
                    <td>Индекс Бартел</td>
                    <td>{{BarthelBefore}}</td>
                    <td>{{BarthelAfter}}</td>
                    <td>{{BarthelChange}}</td>
                </tr>
            </tbody>
        </table>
    </div>
    <div class=""section"">
        <h3>Выполненные процедуры:</h3>
        <p>{{ProceduresCount}} процедур</p>
        <p>Посещаемость: <strong>{{AttendanceRate}}%</strong></p>
    </div>
    <div class=""section"">
        <h3>Эффективность:</h3>
        <p>{{Effectiveness}}</p>
    </div>
    <div class=""section"">
        <h3>Выводы:</h3>
        <p>{{Conclusions}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Лечащий врач: <strong>{{DoctorName}}</strong></p>
        <p>Дата составления: {{GeneratedDate}}</p>
        <p>Подпись: _________________</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "VASBefore", label = "VAS до лечения", type = "number", required = false },
                new { name = "VASAfter", label = "VAS после лечения", type = "number", required = false },
                new { name = "6MWTBefore", label = "6MWT до (метры)", type = "number", required = false },
                new { name = "6MWTAfter", label = "6MWT после (метры)", type = "number", required = false },
                new { name = "BarthelBefore", label = "Индекс Бартел до", type = "number", required = false },
                new { name = "BarthelAfter", label = "Индекс Бартел после", type = "number", required = false },
                new { name = "ProceduresCount", label = "Количество процедур", type = "number", required = false },
                new { name = "AttendanceRate", label = "Посещаемость (%)", type = "number", required = false },
                new { name = "Effectiveness", label = "Эффективность лечения", type = "textarea", required = true },
                new { name = "Conclusions", label = "Выводы", type = "textarea", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true }
            }),
            AutoGenerate = true,
            TriggerEvent = "course_completed"
        });

        // 6. Согласие на лечение
        templates.Add(new DocumentTemplate
        {
            Name = "Информированное добровольное согласие на лечение",
            Category = "Согласие",
            Description = "Информированное добровольное согласие пациента на медицинское вмешательство",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Информированное согласие</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
        .content { margin: 20px 0; text-align: justify; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ИНФОРМИРОВАННОЕ ДОБРОВОЛЬНОЕ СОГЛАСИЕ</h1>
        <p>на медицинское вмешательство</p>
    </div>
    <div class=""content"">
        <p>Я, <strong>{{PatientName}}</strong>, дата рождения <strong>{{PatientBirthDate}}</strong>,</p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong>,</p>
        <p>Полис ОМС: <strong>{{PatientPolicy}}</strong>,</p>
        <br>
        <p>даю информированное добровольное согласие на проведение следующих медицинских вмешательств:</p>
        <p><strong>{{TreatmentDescription}}</strong></p>
        <br>
        <p>Мне разъяснены:</p>
        <ul>
            <li>Характер и методы медицинского вмешательства</li>
            <li>Цель, возможные риски и последствия</li>
            <li>Возможные альтернативные методы лечения</li>
            <li>Результаты медицинского вмешательства</li>
        </ul>
        <br>
        <p>Я подтверждаю, что:</p>
        <ul>
            <li>Мне предоставлена информация о предстоящем лечении в полном объёме</li>
            <li>У меня была возможность задать вопросы и получить ответы</li>
            <li>Я понимаю цели и методы лечения</li>
            <li>Я даю согласие добровольно</li>
        </ul>
        <br>
        <p>Дата: <strong>{{ConsentDate}}</strong></p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Подпись пациента: _________________</p>
        <p>Расшифровка подписи: {{PatientName}}</p>
        <br>
        <p>Врач: <strong>{{DoctorName}}</strong></p>
        <p>Подпись врача: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "TreatmentDescription", label = "Описание лечения", type = "textarea", required = true },
                new { name = "ConsentDate", label = "Дата согласия", type = "date", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 7. Рецепт
        templates.Add(new DocumentTemplate
        {
            Name = "Рецепт",
            Category = "Рецепт",
            Description = "Рецепт на лекарственные препараты",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Рецепт</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border: 2px solid #000; padding: 10px; }
        table { width: 100%; border-collapse: collapse; margin: 15px 0; }
        table th, table td { border: 1px solid #000; padding: 8px; text-align: left; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>РЕЦЕПТ</h1>
    </div>
    <div>
        <p>Пациент: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>Дата выписки: <strong>{{PrescriptionDate}}</strong></p>
    </div>
    <table>
        <thead>
            <tr>
                <th>№</th>
                <th>Название препарата</th>
                <th>Дозировка</th>
                <th>Количество</th>
                <th>Способ применения</th>
            </tr>
        </thead>
        <tbody>
            {{MedicationsList}}
        </tbody>
    </table>
    <div style=""margin-top: 20px;"">
        <p>Врач: <strong>{{DoctorName}}</strong></p>
        <p>Лицензия: <strong>{{LicenseNumber}}</strong></p>
        <p>Подпись: _________________</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "PrescriptionDate", label = "Дата выписки", type = "date", required = true },
                new { name = "MedicationsList", label = "Список препаратов (HTML таблица)", type = "textarea", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true },
                new { name = "LicenseNumber", label = "Номер лицензии", type = "text", required = false }
            }),
            AutoGenerate = false
        });

        // 8. Больничный лист
        templates.Add(new DocumentTemplate
        {
            Name = "Листок нетрудоспособности (Больничный лист)",
            Category = "Больничный лист",
            Description = "Листок нетрудоспособности для работы",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Листок нетрудоспособности</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border: 2px solid #000; padding: 10px; }
        table { width: 100%; border-collapse: collapse; margin: 15px 0; }
        table th, table td { border: 1px solid #000; padding: 8px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ЛИСТОК НЕТРУДОСПОСОБНОСТИ</h1>
    </div>
    <table>
        <tr>
            <td><strong>ФИО:</strong></td>
            <td>{{PatientName}}</td>
        </tr>
        <tr>
            <td><strong>Дата рождения:</strong></td>
            <td>{{PatientBirthDate}}</td>
        </tr>
        <tr>
            <td><strong>Место работы:</strong></td>
            <td>{{Workplace}}</td>
        </tr>
        <tr>
            <td><strong>Диагноз:</strong></td>
            <td>{{Diagnosis}} ({{ICD10Code}})</td>
        </tr>
        <tr>
            <td><strong>Дата начала нетрудоспособности:</strong></td>
            <td>{{SickLeaveStartDate}}</td>
        </tr>
        <tr>
            <td><strong>Дата окончания:</strong></td>
            <td>{{SickLeaveEndDate}}</td>
        </tr>
        <tr>
            <td><strong>Количество дней:</strong></td>
            <td>{{SickLeaveDays}}</td>
        </tr>
    </table>
    <div style=""margin-top: 30px;"">
        <p>Врач: <strong>{{DoctorName}}</strong></p>
        <p>Подпись: _________________</p>
        <p>Печать медицинского учреждения</p>
        <p>Дата выдачи: {{GeneratedDate}}</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "Workplace", label = "Место работы", type = "text", required = true },
                new { name = "Diagnosis", label = "Диагноз", type = "text", required = true },
                new { name = "ICD10Code", label = "Код МКБ-10", type = "text", required = true },
                new { name = "SickLeaveStartDate", label = "Дата начала нетрудоспособности", type = "date", required = true },
                new { name = "SickLeaveEndDate", label = "Дата окончания", type = "date", required = true },
                new { name = "SickLeaveDays", label = "Количество дней", type = "number", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 9. Эпикриз
        templates.Add(new DocumentTemplate
        {
            Name = "Эпикриз",
            Category = "Эпикриз",
            Description = "Эпикриз - итоговое заключение о состоянии пациента после лечения",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Эпикриз</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .section { margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ЭПИКРИЗ</h1>
    </div>
    <div class=""section"">
        <h3>Пациент:</h3>
        <p>ФИО: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Диагноз при поступлении:</h3>
        <p><strong>{{DiagnosisOnAdmission}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10CodeOnAdmission}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Диагноз при выписке:</h3>
        <p><strong>{{DiagnosisOnDischarge}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10CodeOnDischarge}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Проведённое лечение:</h3>
        <p>{{TreatmentPerformed}}</p>
    </div>
    <div class=""section"">
        <h3>Динамика состояния:</h3>
        <p>{{ConditionDynamics}}</p>
    </div>
    <div class=""section"">
        <h3>Результаты лечения:</h3>
        <p>{{TreatmentResults}}</p>
    </div>
    <div class=""section"">
        <h3>Рекомендации при выписке:</h3>
        <p>{{DischargeRecommendations}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Лечащий врач: <strong>{{DoctorName}}</strong></p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Подпись: _________________</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "DiagnosisOnAdmission", label = "Диагноз при поступлении", type = "text", required = true },
                new { name = "ICD10CodeOnAdmission", label = "Код МКБ-10 при поступлении", type = "text", required = false },
                new { name = "DiagnosisOnDischarge", label = "Диагноз при выписке", type = "text", required = true },
                new { name = "ICD10CodeOnDischarge", label = "Код МКБ-10 при выписке", type = "text", required = false },
                new { name = "TreatmentPerformed", label = "Проведённое лечение", type = "textarea", required = true },
                new { name = "ConditionDynamics", label = "Динамика состояния", type = "textarea", required = true },
                new { name = "TreatmentResults", label = "Результаты лечения", type = "textarea", required = true },
                new { name = "DischargeRecommendations", label = "Рекомендации при выписке", type = "textarea", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 10. Договор на оказание услуг
        templates.Add(new DocumentTemplate
        {
            Name = "Договор на оказание медицинских услуг",
            Category = "Договор",
            Description = "Договор на оказание платных медицинских услуг реабилитации",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Договор на оказание услуг</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
        .content { margin: 20px 0; text-align: justify; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ДОГОВОР</h1>
        <p>на оказание платных медицинских услуг</p>
        <p>№ {{ContractNumber}} от {{ContractDate}}</p>
    </div>
    <div class=""content"">
        <p><strong>ИСПОЛНИТЕЛЬ:</strong> Реабилитационный центр ""{{CenterName}}"",</p>
        <p>Адрес: {{CenterAddress}},</p>
        <p>ИНН: {{CenterINN}}, ОГРН: {{CenterOGRN}},</p>
        <p>в лице {{DirectorName}}, действующего на основании Устава,</p>
        <br>
        <p><strong>ЗАКАЗЧИК:</strong> {{PatientName}},</p>
        <p>Дата рождения: {{PatientBirthDate}},</p>
        <p>Паспорт: {{PatientPassport}},</p>
        <p>Адрес: {{PatientAddress}},</p>
        <p>Телефон: {{PatientPhone}},</p>
        <br>
        <p>заключили настоящий договор о нижеследующем:</p>
        <br>
        <h3>1. ПРЕДМЕТ ДОГОВОРА</h3>
        <p>Исполнитель обязуется оказать Заказчику следующие медицинские услуги:</p>
        <p><strong>{{ServicesDescription}}</strong></p>
        <br>
        <h3>2. СТОИМОСТЬ УСЛУГ</h3>
        <p>Общая стоимость услуг составляет: <strong>{{TotalAmount}} рублей</strong></p>
        <p>Оплата производится: {{PaymentTerms}}</p>
        <br>
        <h3>3. СРОКИ ОКАЗАНИЯ УСЛУГ</h3>
        <p>Срок оказания услуг: с <strong>{{ServiceStartDate}}</strong> по <strong>{{ServiceEndDate}}</strong></p>
        <br>
        <h3>4. ПРАВА И ОБЯЗАННОСТИ СТОРОН</h3>
        <p>Заказчик имеет право на получение качественных медицинских услуг в соответствии с условиями договора.</p>
        <p>Исполнитель обязуется оказать услуги в соответствии с медицинскими стандартами и требованиями.</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Исполнитель: _________________ {{DirectorName}}</p>
        <p>Заказчик: _________________ {{PatientName}}</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "ContractNumber", label = "Номер договора", type = "text", required = true },
                new { name = "ContractDate", label = "Дата договора", type = "date", required = true },
                new { name = "CenterName", label = "Название центра", type = "text", required = true },
                new { name = "CenterAddress", label = "Адрес центра", type = "text", required = true },
                new { name = "CenterINN", label = "ИНН центра", type = "text", required = false },
                new { name = "CenterOGRN", label = "ОГРН центра", type = "text", required = false },
                new { name = "DirectorName", label = "ФИО директора", type = "text", required = true },
                new { name = "PatientPassport", label = "Паспорт пациента", type = "text", required = true },
                new { name = "PatientPhone", label = "Телефон пациента", type = "text", required = true },
                new { name = "ServicesDescription", label = "Описание услуг", type = "textarea", required = true },
                new { name = "TotalAmount", label = "Общая стоимость (руб.)", type = "number", required = true },
                new { name = "PaymentTerms", label = "Условия оплаты", type = "text", required = true },
                new { name = "ServiceStartDate", label = "Дата начала услуг", type = "date", required = true },
                new { name = "ServiceEndDate", label = "Дата окончания услуг", type = "date", required = true }
            }),
            AutoGenerate = false
        });

        // 11. Протокол процедуры
        templates.Add(new DocumentTemplate
        {
            Name = "Протокол процедуры",
            Category = "Протокол",
            Description = "Протокол проведения процедуры реабилитации",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Протокол процедуры</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        table { width: 100%; border-collapse: collapse; margin: 15px 0; }
        table th, table td { border: 1px solid #000; padding: 8px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>ПРОТОКОЛ ПРОЦЕДУРЫ</h1>
    </div>
    <table>
        <tr>
            <td><strong>Пациент:</strong></td>
            <td>{{PatientName}}</td>
        </tr>
        <tr>
            <td><strong>Дата рождения:</strong></td>
            <td>{{PatientBirthDate}}</td>
        </tr>
        <tr>
            <td><strong>Название процедуры:</strong></td>
            <td>{{ProcedureName}}</td>
        </tr>
        <tr>
            <td><strong>Дата и время:</strong></td>
            <td>{{ProcedureDateTime}}</td>
        </tr>
        <tr>
            <td><strong>Длительность:</strong></td>
            <td>{{Duration}} минут</td>
        </tr>
        <tr>
            <td><strong>Параметры процедуры:</strong></td>
            <td>{{ProcedureParameters}}</td>
        </tr>
    </table>
    <div style=""margin: 20px 0;"">
        <h3>Описание проведения:</h3>
        <p>{{ProcedureDescription}}</p>
    </div>
    <div style=""margin: 20px 0;"">
        <h3>Реакция пациента:</h3>
        <p>{{PatientReaction}}</p>
    </div>
    <div style=""margin: 20px 0;"">
        <h3>Результат:</h3>
        <p>{{ProcedureResult}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Специалист: <strong>{{SpecialistName}}</strong></p>
        <p>Подпись: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "ProcedureName", label = "Название процедуры", type = "text", required = true },
                new { name = "ProcedureDateTime", label = "Дата и время процедуры", type = "datetime-local", required = true },
                new { name = "Duration", label = "Длительность (минуты)", type = "number", required = true },
                new { name = "ProcedureParameters", label = "Параметры процедуры", type = "text", required = false },
                new { name = "ProcedureDescription", label = "Описание проведения", type = "textarea", required = true },
                new { name = "PatientReaction", label = "Реакция пациента", type = "textarea", required = false },
                new { name = "ProcedureResult", label = "Результат", type = "textarea", required = true },
                new { name = "SpecialistName", label = "ФИО специалиста", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 12. Направление к специалисту
        templates.Add(new DocumentTemplate
        {
            Name = "Направление к специалисту",
            Category = "Направление",
            Description = "Направление пациента на консультацию к специалисту",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Направление к специалисту</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>НАПРАВЛЕНИЕ</h1>
        <p>к специалисту</p>
    </div>
    <div>
        <p>Пациент: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
        <br>
        <p>Направляется на консультацию к специалисту:</p>
        <p><strong>{{SpecialistType}}</strong> - <strong>{{SpecialistName}}</strong></p>
        <p>Дата и время: <strong>{{AppointmentDateTime}}</strong></p>
        <p>Кабинет: <strong>{{RoomNumber}}</strong></p>
        <br>
        <p>Повод для направления: <strong>{{Reason}}</strong></p>
        <br>
        <p>Предварительный диагноз: <strong>{{PreliminaryDiagnosis}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10Code}}</strong></p>
        <br>
        <p>Данные обследования: {{ExaminationData}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Направивший врач: <strong>{{ReferringDoctor}}</strong></p>
        <p>Подпись: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Печать</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "SpecialistType", label = "Тип специалиста", type = "text", required = true },
                new { name = "SpecialistName", label = "ФИО специалиста", type = "text", required = true },
                new { name = "AppointmentDateTime", label = "Дата и время приёма", type = "datetime-local", required = true },
                new { name = "RoomNumber", label = "Номер кабинета", type = "text", required = true },
                new { name = "Reason", label = "Повод для направления", type = "textarea", required = true },
                new { name = "PreliminaryDiagnosis", label = "Предварительный диагноз", type = "text", required = true },
                new { name = "ICD10Code", label = "Код МКБ-10", type = "text", required = false },
                new { name = "ExaminationData", label = "Данные обследования", type = "textarea", required = false },
                new { name = "ReferringDoctor", label = "ФИО направившего врача", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 13. Справка для работы/учебы
        templates.Add(new DocumentTemplate
        {
            Name = "Справка для предъявления по месту работы/учебы",
            Category = "Справка",
            Description = "Справка о прохождении лечения для работодателя или учебного заведения",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Справка</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>СПРАВКА</h1>
    </div>
    <div>
        <p>Дана <strong>{{PatientName}}</strong>,</p>
        <p>дата рождения: <strong>{{PatientBirthDate}}</strong>,</p>
        <p>в том, что {{PatientGender}} находил{{PatientGenderEnding}}ся на лечении/реабилитации</p>
        <p>в Реабилитационном центре с <strong>{{TreatmentStartDate}}</strong> по <strong>{{TreatmentEndDate}}</strong></p>
        <br>
        <p>Диагноз: <strong>{{Diagnosis}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10Code}}</strong></p>
        <br>
        <p>Проведено: {{TreatmentDescription}}</p>
        <br>
        <p>Состояние: {{CurrentCondition}}</p>
        <br>
        <p>Справка выдана для предъявления по месту {{PurposePlace}}.</p>
        <br>
        <p>Дата выдачи: <strong>{{GeneratedDate}}</strong></p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Главный врач: _________________</p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Печать медицинского учреждения</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "PatientGender", label = "Пол пациента (он/она)", type = "text", required = true },
                new { name = "PatientGenderEnding", label = "Окончание (ся/ась)", type = "text", required = true },
                new { name = "TreatmentStartDate", label = "Дата начала лечения", type = "date", required = true },
                new { name = "TreatmentEndDate", label = "Дата окончания лечения", type = "date", required = true },
                new { name = "Diagnosis", label = "Диагноз", type = "text", required = true },
                new { name = "ICD10Code", label = "Код МКБ-10", type = "text", required = false },
                new { name = "TreatmentDescription", label = "Описание лечения", type = "textarea", required = true },
                new { name = "CurrentCondition", label = "Текущее состояние", type = "textarea", required = true },
                new { name = "PurposePlace", label = "Место предъявления (работы/учебы)", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 14. Справка для получения инвалидности
        templates.Add(new DocumentTemplate
        {
            Name = "Справка для МСЭ (медико-социальной экспертизы)",
            Category = "Справка",
            Description = "Медицинская справка для направления на медико-социальную экспертизу",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Справка для МСЭ</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; border-bottom: 2px solid #000; padding-bottom: 10px; }
        .section { margin: 20px 0; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>НАПРАВЛЕНИЕ НА МЕДИКО-СОЦИАЛЬНУЮ ЭКСПЕРТИЗУ</h1>
    </div>
    <div class=""section"">
        <h3>Пациент:</h3>
        <p>ФИО: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
        <p>Полис ОМС: <strong>{{PatientPolicy}}</strong></p>
        <p>Адрес: <strong>{{PatientAddress}}</strong></p>
    </div>
    <div class=""section"">
        <h3>Диагноз:</h3>
        <p>Основной: <strong>{{MainDiagnosis}}</strong> ({{MainICD10Code}})</p>
        <p>Сопутствующие: {{Comorbidities}}</p>
    </div>
    <div class=""section"">
        <h3>Анамнез заболевания:</h3>
        <p>{{DiseaseHistory}}</p>
    </div>
    <div class=""section"">
        <h3>Проведённое лечение и реабилитация:</h3>
        <p>{{TreatmentHistory}}</p>
    </div>
    <div class=""section"">
        <h3>Функциональные нарушения:</h3>
        <p>{{FunctionalImpairments}}</p>
    </div>
    <div class=""section"">
        <h3>Ограничения жизнедеятельности:</h3>
        <p>{{ActivityLimitations}}</p>
    </div>
    <div class=""section"">
        <h3>Прогноз:</h3>
        <p>{{Prognosis}}</p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Лечащий врач: <strong>{{DoctorName}}</strong></p>
        <p>Специальность: <strong>{{Specialty}}</strong></p>
        <p>Дата: {{GeneratedDate}}</p>
        <p>Подпись: _________________</p>
        <p>Печать медицинского учреждения</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "MainDiagnosis", label = "Основной диагноз", type = "text", required = true },
                new { name = "MainICD10Code", label = "Код МКБ-10 основного", type = "text", required = true },
                new { name = "Comorbidities", label = "Сопутствующие заболевания", type = "textarea", required = false },
                new { name = "DiseaseHistory", label = "Анамнез заболевания", type = "textarea", required = true },
                new { name = "TreatmentHistory", label = "Проведённое лечение", type = "textarea", required = true },
                new { name = "FunctionalImpairments", label = "Функциональные нарушения", type = "textarea", required = true },
                new { name = "ActivityLimitations", label = "Ограничения жизнедеятельности", type = "textarea", required = true },
                new { name = "Prognosis", label = "Прогноз", type = "textarea", required = true },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true },
                new { name = "Specialty", label = "Специальность", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        // 15. Справка для санаторно-курортного лечения
        templates.Add(new DocumentTemplate
        {
            Name = "Справка для получения санаторно-курортного лечения",
            Category = "Справка",
            Description = "Справка о показаниях для санаторно-курортного лечения",
            TemplateContent = @"<!DOCTYPE html>
<html>
<head>
    <meta charset=""utf-8"">
    <title>Справка для санаторно-курортного лечения</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; line-height: 1.6; }
        .header { text-align: center; margin-bottom: 30px; }
    </style>
</head>
<body>
    <div class=""header"">
        <h1>СПРАВКА</h1>
        <p>для получения санаторно-курортного лечения</p>
    </div>
    <div>
        <p>Пациент: <strong>{{PatientName}}</strong></p>
        <p>Дата рождения: <strong>{{PatientBirthDate}}</strong></p>
        <p>СНИЛС: <strong>{{PatientSNILS}}</strong></p>
        <br>
        <p>Диагноз: <strong>{{Diagnosis}}</strong></p>
        <p>Код МКБ-10: <strong>{{ICD10Code}}</strong></p>
        <br>
        <p>Показания для санаторно-курортного лечения:</p>
        <p>{{Indications}}</p>
        <br>
        <p>Рекомендуемый профиль санатория: <strong>{{SanatoriumProfile}}</strong></p>
        <br>
        <p>Противопоказания: {{Contraindications}}</p>
        <br>
        <p>Справка действительна в течение 6 месяцев с даты выдачи.</p>
        <br>
        <p>Дата выдачи: <strong>{{GeneratedDate}}</strong></p>
    </div>
    <div style=""margin-top: 40px;"">
        <p>Врач: <strong>{{DoctorName}}</strong></p>
        <p>Подпись: _________________</p>
        <p>Печать медицинского учреждения</p>
    </div>
</body>
</html>",
            TemplateType = "HTML",
            IsActive = true,
            FieldsJson = JsonSerializer.Serialize(new[]
            {
                new { name = "Diagnosis", label = "Диагноз", type = "text", required = true },
                new { name = "ICD10Code", label = "Код МКБ-10", type = "text", required = false },
                new { name = "Indications", label = "Показания", type = "textarea", required = true },
                new { name = "SanatoriumProfile", label = "Рекомендуемый профиль санатория", type = "text", required = true },
                new { name = "Contraindications", label = "Противопоказания", type = "textarea", required = false },
                new { name = "DoctorName", label = "ФИО врача", type = "text", required = true }
            }),
            AutoGenerate = false
        });

        context.DocumentTemplates.AddRange(templates);
    }

    /// <summary>
    /// Создание расширенного набора тестовых данных:
    /// - Больше пациентов (50+)
    /// - Больше сотрудников (20+)
    /// - Процедуры на ноябрь (200+)
    /// - Стационар на месяц
    /// - Социальный мониторинг на месяц
    /// - Мессенджер с переписками
    /// - Оборудование
    /// </summary>
    public static async Task SeedExtendedTestDataAsync(
        RehabCenterDbContext context,
        UserManager<ApplicationUser> userManager,
        bool skipBaseData = false)
    {
        var random = new Random();
        var now = DateTime.UtcNow;
        var novemberStart = UtcDate(2025, 11, 1);
        var novemberEnd = UtcDate(2025, 11, 30);

        // Получаем существующие данные
        var existingPatients = await context.Patients.Where(p => !p.IsDeleted).ToListAsync();
        var existingStaff = await context.Staff.Where(s => !s.IsDeleted && s.IsActive).ToListAsync();
        var existingServices = await context.Services.Where(s => s.IsActive && !s.IsDeleted).ToListAsync();
        var existingResources = await context.Resources.Where(r => r.IsActive && !r.IsDeleted).ToListAsync();
        var existingBeds = await context.Beds.Where(b => !b.IsDeleted).ToListAsync();
        var existingBrigades = await context.MobileBrigades.Where(b => !b.IsDeleted && b.IsActive).ToListAsync();
        var allUsers = await context.Users.ToListAsync();

        // 1. Дополнительные пациенты (до 50+)
        var firstNames = new[] { "Александр", "Дмитрий", "Иван", "Михаил", "Андрей", "Сергей", "Анна", "Мария", "Елена", "Ольга", "Татьяна", "Наталья", "Виктор", "Павел", "Николай", "Екатерина", "Юлия", "Светлана", "Ирина", "Людмила" };
        var lastNames = new[] { "Иванов", "Петров", "Сидоров", "Козлов", "Смирнов", "Попов", "Соколов", "Лебедев", "Новиков", "Морозов", "Волков", "Алексеев", "Леонов", "Семенов", "Егоров", "Павлов", "Козлов", "Степанов", "Николаев", "Орлов" };
        var middleNames = new[] { "Иванович", "Петрович", "Сергеевич", "Дмитриевич", "Александрович", "Михайлович", "Ивановна", "Петровна", "Сергеевна", "Дмитриевна" };

        var newPatients = new List<Patient>();
        // Если базовые данные уже созданы, добавляем до 50 пациентов всего
        var targetPatientCount = 50;
        var patientsToAdd = skipBaseData ? Math.Max(0, targetPatientCount - existingPatients.Count) : 0;

        for (int i = 0; i < patientsToAdd && i < 40; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];
            var middleName = middleNames[random.Next(middleNames.Length)];
            var gender = i % 2 == 0 ? Gender.Male : Gender.Female;
            var birthYear = random.Next(1940, 2000);

            var patient = new Patient
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = middleName,
                DateOfBirth = UtcDate(birthYear, random.Next(1, 13), random.Next(1, 28)),
                Gender = gender,
                Phone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}{i}@example.com",
                Address = $"г. Москва, ул. {lastNames[random.Next(lastNames.Length)]}а, д. {random.Next(1, 200)}, кв. {random.Next(1, 300)}",
                AddressLatitude = 55.7558 + (random.NextDouble() - 0.5) * 0.15,
                AddressLongitude = 37.6173 + (random.NextDouble() - 0.5) * 0.15,
                SNILS = $"{random.Next(100, 999)}-{random.Next(100, 999)}-{random.Next(100, 999)} {random.Next(10, 99)}",
                MedicalPolicy = $"{random.Next(1000, 9999)} {random.Next(1000000, 9999999)}",
                BloodType = new[] { "O(I)", "A(II)", "B(III)", "AB(IV)" }[random.Next(4)],
                Height = 150 + random.NextDouble() * 50,
                Weight = 50 + random.NextDouble() * 80,
                MedicalHistory = "Хронические заболевания, требующие реабилитации",
                Allergies = i % 4 == 0 ? "Пыльца растений, некоторые медикаменты" : null,
                ChronicDiseases = new[] { "Гипертония", "Сахарный диабет 2 типа", "Остеохондроз", "Артрит", "Бронхиальная астма" }[random.Next(5)],
                CurrentMedications = "Гипотензивные препараты",
                EmergencyContactName = $"{lastNames[random.Next(lastNames.Length)]} {firstNames[random.Next(firstNames.Length)]}",
                EmergencyContactPhone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                EmergencyContactRelation = new[] { "Супруг(а)", "Сын", "Дочь", "Родитель", "Брат", "Сестра" }[random.Next(6)],
            };

            newPatients.Add(patient);
        }

        context.Patients.AddRange(newPatients);
        await context.SaveChangesAsync();

        var allPatients = await context.Patients.Where(p => !p.IsDeleted).ToListAsync();

        // 2. Дополнительные сотрудники (до 20+)
        var positions = new[] { "Врач-реабилитолог", "Врач ЛФК", "Физиотерапевт", "Медицинская сестра", "Массажист", "Регистратор", "Администратор", "Водитель", "Реабилитолог", "Логопед", "Психолог" };
        var specializations = new[] { "Неврологическая реабилитация", "Ортопедическая реабилитация", "Кардиологическая реабилитация", "Сестринское дело", "Массаж", "ЛФК", "Физиотерапия" };

        var newStaff = new List<Staff>();
        // Если базовые данные уже созданы, добавляем до 20 сотрудников всего
        var targetStaffCount = 20;
        var staffToAdd = skipBaseData ? Math.Max(0, targetStaffCount - existingStaff.Count) : 0;

        for (int i = 0; i < staffToAdd && i < 15; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];
            var position = positions[random.Next(positions.Length)];
            var gender = i % 2 == 0 ? Gender.Male : Gender.Female;

            var staff = new Staff
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = middleNames[random.Next(middleNames.Length)],
                DateOfBirth = UtcDate(random.Next(1970, 1995), random.Next(1, 13), random.Next(1, 28)),
                Gender = gender,
                Phone = $"+7 (999) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                Email = $"{firstName.ToLower()}.{lastName.ToLower()}{i}@rehabcenter.local",
                Position = position,
                Specialization = position.Contains("Врач") || position.Contains("Физиотерапевт") ? specializations[random.Next(specializations.Length)] : null,
                HireDate = UtcDate(2020 + random.Next(0, 5), random.Next(1, 13), random.Next(1, 28)),
                IsActive = true,
                UserId = null // Не связываем с пользователями, чтобы избежать конфликтов
            };

            newStaff.Add(staff);
        }

        context.Staff.AddRange(newStaff);
        await context.SaveChangesAsync();

        var allStaff = await context.Staff.Where(s => !s.IsDeleted && s.IsActive).ToListAsync();

        // 3. Дополнительное оборудование (Resources)
        var equipmentNames = new[] { "Вертикализатор", "Беговая дорожка", "Велотренажер", "Эллипсоид", "Тренажер для рук", "Массажный стол", "Ультразвуковой аппарат", "Лазерный аппарат", "Магнитный аппарат", "Аппарат для электрофореза", "Кабинет УЗИ", "Кабинет рентгенографии", "Кабинет для ингаляций" };

        var newResources = new List<Resource>();
        var targetResourceCount = 25;
        var resourcesToAdd = Math.Max(0, targetResourceCount - existingResources.Count);

        for (int i = 0; i < resourcesToAdd && i < 20; i++)
        {
            var name = equipmentNames[random.Next(equipmentNames.Length)];
            var isRoom = name.Contains("Кабинет");
            var resourceType = isRoom ? ResourceType.Room : ResourceType.Equipment;

            var resource = new Resource
            {
                Name = name,
                ResourceType = resourceType,
                Capacity = isRoom ? random.Next(1, 6) : 1,
                AvailabilityStatus = ResourceAvailabilityStatus.Available,
                Location = $"Корпус {(char)('А' + random.Next(3))}, {random.Next(1, 4)} этаж",
                Description = $"Ресурс для реабилитации: {name}",
                IsActive = true
            };

            newResources.Add(resource);
        }

        context.Resources.AddRange(newResources);
        await context.SaveChangesAsync();

        var allResources = await context.Resources.Where(r => r.IsActive && !r.IsDeleted).ToListAsync();

        // 4. Расписание на ноябрь (200+ назначений)
        var novemberAppointments = new List<Appointment>();

        // Генерируем назначения на каждый день ноября
        for (int day = 1; day <= 30; day++)
        {
            var date = novemberStart.AddDays(day - 1);
            var appointmentsPerDay = random.Next(5, 12); // 5-12 назначений в день

            for (int app = 0; app < appointmentsPerDay; app++)
            {
                var hour = 8 + random.Next(0, 10); // С 8:00 до 18:00
                var minute = random.Next(0, 2) * 30; // 00 или 30
                var scheduledDateTime = UtcDateTime(date.AddHours(hour).AddMinutes(minute));

                var patient = allPatients[random.Next(allPatients.Count)];
                var service = existingServices[random.Next(existingServices.Count)];
                var staff = allStaff[random.Next(allStaff.Count)];
                var resource = allResources[random.Next(allResources.Count)];

                var status = scheduledDateTime < now 
                    ? (random.Next(5) switch { 0 => AppointmentStatus.Cancelled, 1 => AppointmentStatus.NoShow, _ => AppointmentStatus.Completed })
                    : AppointmentStatus.Scheduled;

                var appointment = new Appointment
                {
                    PatientId = patient.Id,
                    ServiceId = service.Id,
                    StaffId = staff.Id,
                    ResourceId = resource.Id,
                    FormType = RehabFormType.Inpatient,
                    ScheduledDateTime = scheduledDateTime,
                    DurationMinutes = service.DurationMinutes,
                    Status = status,
                    Notes = $"Назначение на {date:dd.MM.yyyy} в {hour:00}:{minute:00}"
                };

                if (status == AppointmentStatus.Completed && scheduledDateTime < now)
                {
                    appointment.ActualStartTime = UtcDateTime(scheduledDateTime.AddMinutes(random.Next(-10, 10)));
                    appointment.ActualEndTime = UtcDateTime(scheduledDateTime.AddMinutes(service.DurationMinutes + random.Next(-5, 15)));
                }

                novemberAppointments.Add(appointment);
            }
        }

        context.Appointments.AddRange(novemberAppointments);
        await context.SaveChangesAsync();

        // 4.1. Создаем связи AppointmentResource для назначений с ресурсами
        var appointmentResources = new List<AppointmentResource>();
        var staffResources = allResources.Where(r => r.ResourceType == ResourceType.Staff).ToList();
        var roomResources = allResources.Where(r => r.ResourceType == ResourceType.Room).ToList();
        var equipmentResources = allResources.Where(r => r.ResourceType == ResourceType.Equipment).ToList();

        foreach (var appointment in novemberAppointments)
        {
            // Для каждого назначения создаем связи с ресурсами
            // Основной ресурс (комната или оборудование)
            var primaryResource = appointment.ResourceId.HasValue 
                ? allResources.FirstOrDefault(r => r.Id == appointment.ResourceId.Value)
                : (roomResources.Any() ? roomResources[random.Next(roomResources.Count)] : null);

            if (primaryResource != null)
            {
                appointmentResources.Add(new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = primaryResource.Id,
                    Role = "Primary",
                    StartTime = appointment.ScheduledDateTime,
                    EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                    Notes = "Основной ресурс для назначения"
                });
            }

            // Дополнительное оборудование (30% назначений)
            if (equipmentResources.Any() && random.Next(10) < 3)
            {
                var equipment = equipmentResources[random.Next(equipmentResources.Count)];
                appointmentResources.Add(new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = equipment.Id,
                    Role = "Secondary",
                    StartTime = appointment.ScheduledDateTime.AddMinutes(5), // Начинается через 5 минут
                    EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes - 5),
                    Notes = "Дополнительное оборудование"
                });
            }

            // Сотрудник как ресурс (если есть Staff ресурсы)
            if (staffResources.Any() && random.Next(10) < 5)
            {
                var staffResource = staffResources[random.Next(staffResources.Count)];
                appointmentResources.Add(new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = staffResource.Id,
                    Role = "Primary",
                    StartTime = appointment.ScheduledDateTime,
                    EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                    Notes = "Сотрудник-ресурс"
                });
            }
        }

        context.AppointmentResources.AddRange(appointmentResources);
        await context.SaveChangesAsync();

        // 4.2. Добавляем дополнительные тестовые данные для текущего месяца и будущих дат
        var currentDate = DateTime.UtcNow.Date;
        var currentMonthStart = new DateTime(currentDate.Year, currentDate.Month, 1);
        var currentMonthEnd = currentMonthStart.AddMonths(1).AddDays(-1);
        var nextMonthStart = currentMonthStart.AddMonths(1);
        var nextMonthEnd = nextMonthStart.AddMonths(1).AddDays(-1);

        var additionalAppointments = new List<Appointment>();
        var additionalAppointmentResources = new List<AppointmentResource>();

        // Назначения на текущий месяц (если не ноябрь)
        if (currentDate.Month != 11 || currentDate.Year != 2025)
        {
            for (int day = 0; day <= (currentMonthEnd - currentDate).Days; day++)
            {
                var date = currentDate.AddDays(day);
                if (date > currentMonthEnd) break;

                var appointmentsPerDay = random.Next(3, 8);
                for (int app = 0; app < appointmentsPerDay; app++)
                {
                    var hour = 8 + random.Next(0, 10);
                    var minute = random.Next(0, 2) * 30;
                    var scheduledDateTime = UtcDateTime(date.AddHours(hour).AddMinutes(minute));

                    if (scheduledDateTime < now)
                    {
                        scheduledDateTime = UtcDateTime(now.AddDays(random.Next(1, 7)).AddHours(hour).AddMinutes(minute));
                    }

                    var patient = allPatients[random.Next(allPatients.Count)];
                    var service = existingServices[random.Next(existingServices.Count)];
                    var staff = allStaff[random.Next(allStaff.Count)];
                    var resource = allResources[random.Next(allResources.Count)];

                    var status = scheduledDateTime < now
                        ? (random.Next(5) switch { 0 => AppointmentStatus.Cancelled, 1 => AppointmentStatus.NoShow, _ => AppointmentStatus.Completed })
                        : AppointmentStatus.Scheduled;

                    var appointment = new Appointment
                    {
                        PatientId = patient.Id,
                        ServiceId = service.Id,
                        StaffId = staff.Id,
                        ResourceId = resource.Id,
                        FormType = RehabFormType.Inpatient,
                        ScheduledDateTime = scheduledDateTime,
                        DurationMinutes = service.DurationMinutes,
                        Status = status,
                        Notes = $"Назначение на {date:dd.MM.yyyy} в {hour:00}:{minute:00}"
                    };

                    if (status == AppointmentStatus.Completed && scheduledDateTime < now)
                    {
                        appointment.ActualStartTime = UtcDateTime(scheduledDateTime.AddMinutes(random.Next(-10, 10)));
                        appointment.ActualEndTime = UtcDateTime(scheduledDateTime.AddMinutes(service.DurationMinutes + random.Next(-5, 15)));
                    }

                    additionalAppointments.Add(appointment);
                }
            }
        }

        // Назначения на следующий месяц
        for (int day = 0; day < 30; day++)
        {
            var date = nextMonthStart.AddDays(day);
            if (date > nextMonthEnd) break;

            var appointmentsPerDay = random.Next(4, 10);
            for (int app = 0; app < appointmentsPerDay; app++)
            {
                var hour = 8 + random.Next(0, 10);
                var minute = random.Next(0, 2) * 30;
                var scheduledDateTime = UtcDateTime(date.AddHours(hour).AddMinutes(minute));

                var patient = allPatients[random.Next(allPatients.Count)];
                var service = existingServices[random.Next(existingServices.Count)];
                var staff = allStaff[random.Next(allStaff.Count)];
                var resource = allResources[random.Next(allResources.Count)];

                var appointment = new Appointment
                {
                    PatientId = patient.Id,
                    ServiceId = service.Id,
                    StaffId = staff.Id,
                    ResourceId = resource.Id,
                    FormType = RehabFormType.Inpatient,
                    ScheduledDateTime = scheduledDateTime,
                    DurationMinutes = service.DurationMinutes,
                    Status = AppointmentStatus.Scheduled,
                    Notes = $"Назначение на {date:dd.MM.yyyy} в {hour:00}:{minute:00}"
                };

                additionalAppointments.Add(appointment);
            }
        }

        context.Appointments.AddRange(additionalAppointments);
        await context.SaveChangesAsync();

        // Создаем связи AppointmentResource для дополнительных назначений
        foreach (var appointment in additionalAppointments)
        {
            var primaryResource = appointment.ResourceId.HasValue
                ? allResources.FirstOrDefault(r => r.Id == appointment.ResourceId.Value)
                : (roomResources.Any() ? roomResources[random.Next(roomResources.Count)] : null);

            if (primaryResource != null)
            {
                additionalAppointmentResources.Add(new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = primaryResource.Id,
                    Role = "Primary",
                    StartTime = appointment.ScheduledDateTime,
                    EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes),
                    Notes = "Основной ресурс для назначения"
                });
            }

            // Дополнительное оборудование (40% назначений)
            if (equipmentResources.Any() && random.Next(10) < 4)
            {
                var equipment = equipmentResources[random.Next(equipmentResources.Count)];
                additionalAppointmentResources.Add(new AppointmentResource
                {
                    AppointmentId = appointment.Id,
                    ResourceId = equipment.Id,
                    Role = "Secondary",
                    StartTime = appointment.ScheduledDateTime.AddMinutes(5),
                    EndTime = appointment.ScheduledDateTime.AddMinutes(appointment.DurationMinutes - 5),
                    Notes = "Дополнительное оборудование"
                });
            }
        }

        context.AppointmentResources.AddRange(additionalAppointmentResources);
        await context.SaveChangesAsync();

        // 5. Процедуры (ProcedureLogs) для завершенных назначений
        var completedAppointments = novemberAppointments.Where(a => a.Status == AppointmentStatus.Completed).Take(100).ToList();
        var procedureLogs = new List<ProcedureLog>();

        foreach (var appointment in completedAppointments)
        {
            var completedStaff = allStaff[random.Next(allStaff.Count)];
            procedureLogs.Add(new ProcedureLog
            {
                AppointmentId = appointment.Id,
                CompletedDateTime = appointment.ActualEndTime ?? appointment.ScheduledDateTime,
                ActualDurationMinutes = appointment.DurationMinutes + random.Next(-10, 15),
                Observations = "Пациент хорошо перенес процедуру, активность хорошая, самочувствие улучшилось",
                PatientResponse = "Положительная реакция, улучшение самочувствия, снижение болевого синдрома",
                SessionMetricsJson = JsonSerializer.Serialize(new { effort = "moderate", pain_reduction = random.Next(1, 4), satisfaction = random.Next(4, 6) }),
                Recommendations = "Продолжить курс процедур, увеличить нагрузку постепенно",
                NextActions = "Следующая процедура через 1-2 дня",
                CompletedByStaffId = completedStaff.Id,
            });
        }

        context.ProcedureLogs.AddRange(procedureLogs);
        await context.SaveChangesAsync();

        // 6. Стационар на месяц (госпитализации)
        var availableBeds = await context.Beds.Where(b => b.Status == BedStatus.Available && !b.IsDeleted).ToListAsync();
        var bedOccupancies = new List<BedOccupancy>();
        var patientsForHospitalization = allPatients.OrderBy(x => random.Next()).Take(Math.Min(availableBeds.Count, 15)).ToList();

        foreach (var patient in patientsForHospitalization)
        {
            var bed = availableBeds[random.Next(availableBeds.Count)];
            var admissionDate = novemberStart.AddDays(random.Next(0, 15));
            var plannedDischarge = admissionDate.AddDays(random.Next(7, 21));

            bedOccupancies.Add(new BedOccupancy
            {
                BedId = bed.Id,
                PatientId = patient.Id,
                AdmissionDate = UtcDateTime(admissionDate),
                PlannedDischargeDate = UtcDateTime(plannedDischarge),
                AdmissionReason = "Плановая госпитализация для прохождения курса реабилитации",
            });

            bed.Status = BedStatus.Occupied;
            availableBeds.Remove(bed);
            if (!availableBeds.Any()) break;
        }

        context.BedOccupancies.AddRange(bedOccupancies);
        await context.SaveChangesAsync();

        // 7. Социальный мониторинг на месяц
        // 7.1. Звонки (CallRecords) - 60+ звонков за ноябрь
        var operators = allStaff.Where(s => s.Position.Contains("Регистратор") || s.Position.Contains("Администратор") || s.Position.Contains("Медицинская сестра")).ToList();
        if (!operators.Any()) operators = allStaff.Take(3).ToList();

        var callRecords = new List<CallRecord>();
        var callStatuses = Enum.GetValues<CallRecordStatus>();

        for (int i = 0; i < 60; i++)
        {
            var callDate = novemberStart.AddDays(random.Next(0, 30)).AddHours(random.Next(8, 18)).AddMinutes(random.Next(0, 60));
            var callerFirstName = firstNames[random.Next(firstNames.Length)];
            var callerLastName = lastNames[random.Next(lastNames.Length)];
            var operatorStaff = operators[random.Next(operators.Count)];
            var status = callDate < now ? callStatuses[random.Next(callStatuses.Length)] : CallRecordStatus.New;

            var callRecord = new CallRecord
            {
                CallNumber = $"CALL-{callDate:yyyyMMdd}-{random.Next(1000, 9999)}",
                FirstName = callerFirstName,
                LastName = callerLastName,
                MiddleName = middleNames[random.Next(middleNames.Length)],
                DateOfBirth = random.Next(3) == 0 ? UtcDate(random.Next(1940, 2000), random.Next(1, 13), random.Next(1, 28)) : null,
                Gender = random.Next(2) == 0 ? Gender.Male : Gender.Female,
                Phone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                Email = random.Next(3) == 0 ? $"{callerFirstName.ToLower()}.{callerLastName.ToLower()}@example.com" : null,
                Address = random.Next(2) == 0 ? $"г. Москва, ул. {lastNames[random.Next(lastNames.Length)]}а, д. {random.Next(1, 200)}" : null,
                AddressLatitude = random.Next(2) == 0 ? (double?)(55.7558 + (random.NextDouble() - 0.5) * 0.15) : null,
                AddressLongitude = random.Next(2) == 0 ? (double?)(37.6173 + (random.NextDouble() - 0.5) * 0.15) : null,
                DisabilityInfo = random.Next(3) == 0 ? "Инвалидность 2 группы" : null,
                DiseaseInfo = new[] { "Инсульт", "ЧМТ", "Перелом шейки бедра", "Остеохондроз", "Артрит" }[random.Next(5)],
                ICD10Code = random.Next(2) == 0 ? new[] { "I64", "I63", "S72.0", "M54.5", "M25.5" }[random.Next(5)] : null,
                Status = status,
                OperatorId = operatorStaff.Id,
                Notes = $"Обращение по поводу реабилитации. {callerFirstName} {callerLastName} желает пройти курс реабилитации.",
                PatientId = random.Next(5) == 0 ? allPatients[random.Next(allPatients.Count)].Id : null,
                CallDateTime = UtcDateTime(callDate)
            };

            callRecords.Add(callRecord);
        }

        context.CallRecords.AddRange(callRecords);
        await context.SaveChangesAsync();

        // 7.2. Комиссии (CommitteeAppointments) - 40+ записей на ноябрь
        var committeeAppointments = new List<CommitteeAppointment>();
        var committeeTypes = Enum.GetValues<CommitteeType>();
        var committeeFloors = Enum.GetValues<CommitteeFloor>();
        var committeeStatuses = Enum.GetValues<CommitteeAppointmentStatus>();

        var callsForCommittees = callRecords.Where(c => c.Status != CallRecordStatus.Cancelled && c.Status != CallRecordStatus.Blacklisted).OrderBy(x => random.Next()).Take(40).ToList();

        foreach (var callRecord in callsForCommittees)
        {
            var committeeDate = callRecord.CallDateTime.AddDays(random.Next(1, 7));
            if (committeeDate > novemberEnd) committeeDate = novemberStart.AddDays(random.Next(1, 30));
            var committeeHour = 9 + random.Next(0, 7); // С 9:00 до 16:00
            var scheduledDateTime = UtcDateTime(committeeDate.Date.AddHours(committeeHour).AddMinutes(random.Next(0, 2) * 30));

            var committeeType = committeeTypes[random.Next(committeeTypes.Length)];
            var floor = committeeFloors[random.Next(committeeFloors.Length)];
            var status = scheduledDateTime < now ? committeeStatuses[random.Next(committeeStatuses.Length)] : CommitteeAppointmentStatus.Scheduled;

            var committeeAppointment = new CommitteeAppointment
            {
                CommitteeType = committeeType,
                Floor = floor,
                ScheduledDateTime = scheduledDateTime,
                ActualStartDateTime = status == CommitteeAppointmentStatus.InProgress || status == CommitteeAppointmentStatus.Completed ? UtcDateTime(scheduledDateTime.AddMinutes(random.Next(-5, 5))) : null,
                ActualEndDateTime = status == CommitteeAppointmentStatus.Completed ? UtcDateTime(scheduledDateTime.AddMinutes(random.Next(30, 90))) : null,
                Status = status,
                CallRecordId = callRecord.Id,
                PatientId = callRecord.PatientId,
                IsPassed = status == CommitteeAppointmentStatus.Completed ? (random.Next(3) > 0) : null,
                ResultNotes = status == CommitteeAppointmentStatus.Completed ? (random.Next(3) > 0 ? "Комиссия пройдена успешно. Рекомендовано назначить курс реабилитации." : "Комиссия не пройдена. Недостаточно показаний для реабилитации.") : null,
                ResultDate = status == CommitteeAppointmentStatus.Completed ? UtcDateTime(scheduledDateTime.AddMinutes(random.Next(30, 90))) : null
            };

            committeeAppointments.Add(committeeAppointment);

            // Добавляем членов комиссии
            var committeeMembers = allStaff.Where(s => s.Position.Contains("Врач") || s.Position.Contains("Реабилитолог")).OrderBy(x => random.Next()).Take(3).ToList();
            if (committeeMembers.Count < 3) committeeMembers = allStaff.OrderBy(x => random.Next()).Take(3).ToList();

            var roles = new[] { "Председатель", "Член комиссии", "Секретарь" };
            for (int i = 0; i < committeeMembers.Count && i < roles.Length; i++)
            {
                context.Set<CommitteeMember>().Add(new CommitteeMember
                {
                    CommitteeAppointmentId = committeeAppointment.Id,
                    StaffId = committeeMembers[i].Id,
                    Role = roles[i],
                    IsPresent = status == CommitteeAppointmentStatus.Completed || status == CommitteeAppointmentStatus.InProgress,
                    Notes = status == CommitteeAppointmentStatus.Completed ? "Присутствовал на комиссии" : null
                });
            }
        }

        context.CommitteeAppointments.AddRange(committeeAppointments);
        await context.SaveChangesAsync();

        // 7.3. Лист ожидания (WaitingListEntries) - 25+ записей
        var waitingListEntries = new List<WaitingListEntry>();
        var priorities = Enum.GetValues<WaitingListPriority>();

        var callsForWaitingList = callRecords.Where(c => c.Status == CallRecordStatus.New || c.Status == CallRecordStatus.ScreeningAssigned).OrderBy(x => random.Next()).Take(25).ToList();

        foreach (var callRecord in callsForWaitingList)
        {
            var priority = priorities[random.Next(priorities.Length)];
            var preferredDate = novemberStart.AddDays(random.Next(1, 30));

            var waitingListEntry = new WaitingListEntry
            {
                CommitteeType = committeeTypes[random.Next(committeeTypes.Length)],
                Floor = committeeFloors[random.Next(committeeFloors.Length)],
                Priority = priority,
                CallRecordId = callRecord.Id,
                PatientId = callRecord.PatientId,
                AddedDate = UtcDateTime(callRecord.CallDateTime),
                PreferredDate = UtcDateTime(preferredDate),
                PreferredTimeRange = random.Next(2) == 0 ? "Утро (9:00-12:00)" : "День (12:00-15:00)",
                IsActive = random.Next(4) > 0,
                Notes = $"Добавлен в лист ожидания с приоритетом {priority}"
            };

            waitingListEntries.Add(waitingListEntry);
        }

        context.WaitingListEntries.AddRange(waitingListEntries);
        await context.SaveChangesAsync();

        // 7.4. Черный список (Blacklists) - 5 записей
        var blacklists = new List<Blacklist>();
        var adminStaff = allStaff.FirstOrDefault(s => s.Position.Contains("Администратор")) ?? allStaff[0];

        for (int i = 0; i < 5; i++)
        {
            var firstName = firstNames[random.Next(firstNames.Length)];
            var lastName = lastNames[random.Next(lastNames.Length)];

            var blacklist = new Blacklist
            {
                FirstName = firstName,
                LastName = lastName,
                MiddleName = middleNames[random.Next(middleNames.Length)],
                Phone = $"+7 (9{random.Next(10, 99)}) {random.Next(100, 999)}-{random.Next(10, 99)}-{random.Next(10, 99)}",
                SNILS = random.Next(2) == 0 ? $"{random.Next(100, 999)}-{random.Next(100, 999)}-{random.Next(100, 999)} {random.Next(10, 99)}" : null,
                Reason = new[] { "Грубое поведение", "Неоднократные неявки", "Нарушение правил центра", "Агрессивное поведение" }[random.Next(4)],
                AddedDate = UtcDateTime(novemberStart.AddDays(random.Next(0, 30))),
                AddedByStaffId = adminStaff.Id,
                CallRecordId = random.Next(3) == 0 ? callRecords[random.Next(callRecords.Count)].Id : null,
                Notes = random.Next(2) == 0 ? "Добавлен в черный список по причине: Грубое поведение при обращении" : "Добавлен в черный список по причине: Неоднократные нарушения правил",
                IsActive = true
            };

            blacklists.Add(blacklist);
        }

        context.Blacklists.AddRange(blacklists);
        await context.SaveChangesAsync();

        // 8. Мессенджер - беседы и переписка
        if (allUsers.Count >= 3)
        {
            var conversations = new List<Conversation>();

            // 8.1. Приватные беседы (5 бесед)
            for (int i = 0; i < 5 && i < allUsers.Count / 2; i++)
            {
                var user1 = allUsers[random.Next(allUsers.Count)];
                var user2 = allUsers.Where(u => u.Id != user1.Id).OrderBy(x => random.Next()).FirstOrDefault();
                if (user2 == null) continue;

                var conversation = new Conversation
                {
                    Name = string.Empty,
                    Type = ConversationType.Private,
                    CreatedById = user1.Id,
                    LastMessageAt = UtcDateTime(now.AddHours(-random.Next(1, 72)))
                };

                conversations.Add(conversation);
                context.Conversations.Add(conversation);
                await context.SaveChangesAsync();

                // Участники
                context.ConversationParticipants.Add(new ConversationParticipant
                {
                    ConversationId = conversation.Id,
                    UserId = user1.Id,
                    Role = ParticipantRole.Member,
                    JoinedAt = UtcDateTime(now.AddDays(-random.Next(1, 30))),
                    IsActive = true,
                    NotificationsEnabled = true
                });

                context.ConversationParticipants.Add(new ConversationParticipant
                {
                    ConversationId = conversation.Id,
                    UserId = user2.Id,
                    Role = ParticipantRole.Member,
                    JoinedAt = UtcDateTime(now.AddDays(-random.Next(1, 30))),
                    IsActive = true,
                    NotificationsEnabled = true
                });

                await context.SaveChangesAsync();

                // Сообщения (10-20 сообщений на беседу)
                var messageCount = random.Next(10, 21);
                var messages = new List<Message>();
                for (int j = 0; j < messageCount; j++)
                {
                    var sender = random.Next(2) == 0 ? user1 : user2;
                    var messageTime = conversation.LastMessageAt.Value.AddMinutes(-messageCount * 5 + j * 5);

                    var messageTexts = new[]
                    {
                        "Добрый день! Как дела?",
                        "Все хорошо, спасибо!",
                        "Когда будет следующая процедура?",
                        "Завтра в 10:00",
                        "Отлично, спасибо за информацию",
                        "Пожалуйста!",
                        "Как самочувствие пациента?",
                        "Стабильное, улучшение есть",
                        "Хорошо, продолжаем курс",
                        "Согласен, продолжу наблюдение"
                    };

                    var message = new Message
                    {
                        ConversationId = conversation.Id,
                        SenderId = sender.Id,
                        Content = messageTexts[random.Next(messageTexts.Length)],
                        Type = MessageType.Text,
                        SentAt = UtcDateTime(messageTime)
                    };

                    messages.Add(message);
                    context.Messages.Add(message);
                }

                conversation.LastMessagePreview = messages.LastOrDefault()?.Content ?? "";
                conversation.LastMessageAt = messages.LastOrDefault()?.SentAt;
            }

            await context.SaveChangesAsync();

            // 8.2. Групповые беседы (3 беседы)
            for (int i = 0; i < 3 && allUsers.Count >= 4; i++)
            {
                var creator = allUsers[random.Next(allUsers.Count)];
                var participants = allUsers.Where(u => u.Id != creator.Id).OrderBy(x => random.Next()).Take(random.Next(3, 6)).ToList();

                var groupNames = new[] { "Врачи отделения", "Медсестры", "Администрация", "Рабочая группа", "Комиссия" };
                var groupName = groupNames[random.Next(groupNames.Length)];

                var conversation = new Conversation
                {
                    Name = groupName,
                    Type = ConversationType.Group,
                    Description = $"Групповая беседа для {groupName.ToLower()}",
                    CreatedById = creator.Id,
                    LastMessageAt = UtcDateTime(now.AddHours(-random.Next(1, 48)))
                };

                conversations.Add(conversation);
                context.Conversations.Add(conversation);
                await context.SaveChangesAsync();

                // Участники
                foreach (var participant in participants.Prepend(creator))
                {
                    context.ConversationParticipants.Add(new ConversationParticipant
                    {
                        ConversationId = conversation.Id,
                        UserId = participant.Id,
                        Role = participant.Id == creator.Id ? ParticipantRole.Admin : ParticipantRole.Member,
                        JoinedAt = UtcDateTime(now.AddDays(-random.Next(1, 30))),
                        IsActive = true,
                        NotificationsEnabled = true
                    });
                }

                await context.SaveChangesAsync();

                // Сообщения (15-30 сообщений)
                var messageCount = random.Next(15, 31);
                var groupMessages = new List<Message>();
                for (int j = 0; j < messageCount; j++)
                {
                    var sender = participants.Prepend(creator).OrderBy(x => random.Next()).First();
                    var messageTime = conversation.LastMessageAt.Value.AddMinutes(-messageCount * 3 + j * 3);

                    var groupMessageTexts = new[]
                    {
                        "Доброе утро всем!",
                        "Привет! Какие планы на сегодня?",
                        "У нас запланированы процедуры для 5 пациентов",
                        "Хорошо, я подготовлю кабинет",
                        "Напоминаю о собрании в 15:00",
                        "Спасибо за напоминание",
                        "Обновление расписания на завтра",
                        "Понял, принял к сведению",
                        "Есть вопросы по новому пациенту",
                        "Давайте обсудим на собрании"
                    };

                    var message = new Message
                    {
                        ConversationId = conversation.Id,
                        SenderId = sender.Id,
                        Content = groupMessageTexts[random.Next(groupMessageTexts.Length)],
                        Type = MessageType.Text,
                        SentAt = UtcDateTime(messageTime)
                    };

                    groupMessages.Add(message);
                    context.Messages.Add(message);
                }

                conversation.LastMessagePreview = groupMessages.LastOrDefault()?.Content ?? "";
                conversation.LastMessageAt = groupMessages.LastOrDefault()?.SentAt;
            }

            await context.SaveChangesAsync();
        }

        // 9. Дополнительные курсы реабилитации для новых пациентов
        var programs = await context.RehabPrograms.Where(p => p.IsActive).ToListAsync();
        var newCourses = new List<RehabilitationCourse>();
        var formTypes = Enum.GetValues<RehabFormType>();
        var courseStatuses = Enum.GetValues<CourseStatus>();

        var patientsForCourses = newPatients.OrderBy(x => random.Next()).Take(15).ToList();

        foreach (var patient in patientsForCourses)
        {
            var program = programs[random.Next(programs.Count)];
            var formType = formTypes[random.Next(formTypes.Length)];
            var startDate = novemberStart.AddDays(random.Next(0, 20));
            var status = courseStatuses[random.Next(courseStatuses.Length)];

            var course = new RehabilitationCourse
            {
                PatientId = patient.Id,
                RehabProgramId = program.Id,
                FormType = formType,
                StartDate = UtcDateTime(startDate),
                PlannedEndDate = UtcDateTime(startDate.AddDays(14 + random.Next(0, 21))),
                EndDate = status == CourseStatus.Completed ? UtcDateTime(startDate.AddDays(14 + random.Next(0, 21))) : null,
                Status = status,
                Diagnosis = "Реабилитация после лечения",
                TreatmentPlan = "Индивидуальный план реабилитации",
                Goals = "Восстановление двигательных функций, снижение болевого синдрома",
                OutcomeNotes = status == CourseStatus.Completed ? "Курс успешно завершен, достигнуты поставленные цели" : null,
                Recommendations = status == CourseStatus.Completed ? "Продолжить поддерживающую терапию, контроль через 3 месяца" : null,
            };

            if (formType == RehabFormType.Mobile && existingBrigades.Any())
            {
                course.AssignedMobileBrigadeId = existingBrigades[random.Next(existingBrigades.Count)].Id;
            }

            newCourses.Add(course);
        }

        context.RehabilitationCourses.AddRange(newCourses);
        await context.SaveChangesAsync();
    }
}

