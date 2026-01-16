using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Patient с валидацией на уровне БД
/// </summary>
public class PatientConfiguration : IEntityTypeConfiguration<Patient>
{
    public void Configure(EntityTypeBuilder<Patient> builder)
    {
        // Обязательные поля
        builder.Property(p => p.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.DateOfBirth)
            .IsRequired();

        // Ограничения длины для строковых полей
        builder.Property(p => p.MiddleName)
            .HasMaxLength(100);

        builder.Property(p => p.Phone)
            .HasMaxLength(20);

        builder.Property(p => p.Email)
            .HasMaxLength(256);

        builder.Property(p => p.Address)
            .HasMaxLength(500);

        builder.Property(p => p.RegisteredAddress)
            .HasMaxLength(500);

        builder.Property(p => p.ActualAddress)
            .HasMaxLength(500);

        builder.Property(p => p.PassportSeries)
            .HasMaxLength(10);

        builder.Property(p => p.PassportNumber)
            .HasMaxLength(20);

        builder.Property(p => p.PassportIssuedBy)
            .HasMaxLength(500);

        builder.Property(p => p.PassportSubdivisionCode)
            .HasMaxLength(10);

        builder.Property(p => p.SNILS)
            .HasMaxLength(11);

        builder.Property(p => p.MedicalPolicy)
            .HasMaxLength(20);

        builder.Property(p => p.GuardianFullName)
            .HasMaxLength(300);

        builder.Property(p => p.GuardianPhone)
            .HasMaxLength(20);

        // Расширенные персональные данные - ограничения длины
        builder.Property(p => p.Profession)
            .HasMaxLength(200);
        
        builder.Property(p => p.Workplace)
            .HasMaxLength(500);
        
        builder.Property(p => p.WorkPosition)
            .HasMaxLength(200);
        
        builder.Property(p => p.WorkAddress)
            .HasMaxLength(500);
        
        builder.Property(p => p.PhoneSecondary)
            .HasMaxLength(20);
        
        builder.Property(p => p.PhoneWork)
            .HasMaxLength(20);
        
        builder.Property(p => p.EmailSecondary)
            .HasMaxLength(256);
        
        builder.Property(p => p.WhatsApp)
            .HasMaxLength(20);
        
        builder.Property(p => p.Telegram)
            .HasMaxLength(100);
        
        builder.Property(p => p.Viber)
            .HasMaxLength(20);
        
        builder.Property(p => p.HousingConditions)
            .HasMaxLength(500);
        
        builder.Property(p => p.IncomeSources)
            .HasMaxLength(500);
        
        builder.Property(p => p.SocialBenefits)
            .HasMaxLength(1000);
        
        builder.Property(p => p.FreeTreatmentBasis)
            .HasMaxLength(500);
        
        builder.Property(p => p.PrivateInsuranceCompany)
            .HasMaxLength(200);
        
        builder.Property(p => p.AllergiesDetailed)
            .HasMaxLength(2000);
        
        builder.Property(p => p.FoodAllergies)
            .HasMaxLength(500);
        
        builder.Property(p => p.MaterialAllergies)
            .HasMaxLength(500);
        
        builder.Property(p => p.DrugIntolerances)
            .HasMaxLength(1000);
        
        builder.Property(p => p.FamilyMedicalHistory)
            .HasMaxLength(2000);
        
        builder.Property(p => p.GeneticRisks)
            .HasMaxLength(1000);
        
        builder.Property(p => p.MobilityLimitations)
            .HasMaxLength(1000);
        
        builder.Property(p => p.SelfCareLimitations)
            .HasMaxLength(1000);
        
        builder.Property(p => p.CommunicationLimitations)
            .HasMaxLength(1000);
        
        builder.Property(p => p.CognitiveLimitations)
            .HasMaxLength(1000);
        
        builder.Property(p => p.PsychologicalState)
            .HasMaxLength(1000);

        // Конфигурация enum полей
        builder.Property(p => p.Gender)
            .HasConversion<int>();
        
        builder.Property(p => p.DisabilityGroup)
            .HasConversion<int>();
        
        builder.Property(p => p.LegalCapacityStatus)
            .HasConversion<int>();
        
        builder.Property(p => p.SocialStatus)
            .HasConversion<int>();
        
        builder.Property(p => p.EducationLevel)
            .HasConversion<int>();
        
        builder.Property(p => p.MaritalStatus)
            .HasConversion<int>();
        
        builder.Property(p => p.HousingType)
            .HasConversion<int>();
        
        builder.Property(p => p.IncomeLevel)
            .HasConversion<int>();

        // Настройка RowVersion для оптимистичной блокировки
        // В PostgreSQL используется bytea для версионирования
        // Значение устанавливается вручную в сервисе перед сохранением
        // НЕ используем ValueGeneratedOnAdd, чтобы EF Core не игнорировал ручную установку
        builder.Property(p => p.RowVersion)
            .IsRequired()
            .HasColumnType("bytea")
            .IsConcurrencyToken() // Помечаем как токен конкурентности
            .ValueGeneratedNever(); // Явно указываем, что значение НЕ генерируется БД

        // Проверка валидности данных через CHECK constraints
        // Дата рождения должна быть в прошлом и не более 150 лет назад
        builder.HasCheckConstraint(
            "CK_Patient_DateOfBirth",
            @"""date_of_birth"" <= CURRENT_DATE AND ""date_of_birth"" >= CURRENT_DATE - INTERVAL '150 years'");

        // SNILS должен быть 11 цифр, если указан
        builder.HasCheckConstraint(
            "CK_Patient_SNILS",
            @"""snils"" IS NULL OR (LENGTH(""snils"") = 11 AND ""snils"" ~ '^[0-9]+$')");

        // Email должен быть валидным, если указан
        builder.HasCheckConstraint(
            "CK_Patient_Email",
            @"""email"" IS NULL OR ""email"" ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$'");

        // Координаты должны быть в допустимом диапазоне
        builder.HasCheckConstraint(
            "CK_Patient_Latitude",
            @"""address_latitude"" IS NULL OR (""address_latitude"" >= -90 AND ""address_latitude"" <= 90)");

        builder.HasCheckConstraint(
            "CK_Patient_Longitude",
            @"""address_longitude"" IS NULL OR (""address_longitude"" >= -180 AND ""address_longitude"" <= 180)");

        // Дата выдачи паспорта должна быть в прошлом
        builder.HasCheckConstraint(
            "CK_Patient_PassportIssueDate",
            @"""passport_issue_date"" IS NULL OR ""passport_issue_date"" <= CURRENT_DATE");

        // Дата выдачи паспорта не может быть раньше 1900 года
        builder.HasCheckConstraint(
            "CK_Patient_PassportIssueDate_Valid",
            @"""passport_issue_date"" IS NULL OR ""passport_issue_date"" >= DATE '1900-01-01'");
    }
}

