using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Staff с валидацией на уровне БД
/// </summary>
public class StaffConfiguration : IEntityTypeConfiguration<Staff>
{
    public void Configure(EntityTypeBuilder<Staff> builder)
    {
        // Обязательные поля
        builder.Property(s => s.FirstName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.LastName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Position)
            .IsRequired()
            .HasMaxLength(100);

        // Ограничения длины для строковых полей
        builder.Property(s => s.MiddleName)
            .HasMaxLength(100);

        builder.Property(s => s.Phone)
            .HasMaxLength(20);

        builder.Property(s => s.Email)
            .HasMaxLength(256);

        builder.Property(s => s.Specialization)
            .HasMaxLength(200);

        builder.Property(s => s.MedicalLicense)
            .HasMaxLength(50);

        // ⭐ OID для интеграции с ЕГИСЗ (ФРМР)
        builder.Property(s => s.FrmrOid)
            .HasMaxLength(100);

        // Проверка валидности данных
        // Email должен быть валидным, если указан
        builder.HasCheckConstraint(
            "CK_Staff_Email",
            @"""email"" IS NULL OR ""email"" ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$'");

        // Дата окончания действия лицензии должна быть в будущем, если указана
        builder.HasCheckConstraint(
            "CK_Staff_LicenseExpiryDate",
            @"""license_expiry_date"" IS NULL OR ""license_expiry_date"" >= CURRENT_DATE");

        // Дата найма должна быть в прошлом, если указана
        builder.HasCheckConstraint(
            "CK_Staff_HireDate",
            @"""hire_date"" IS NULL OR ""hire_date"" <= CURRENT_DATE");

        // Дата увольнения должна быть после даты найма, если указана
        builder.HasCheckConstraint(
            "CK_Staff_TerminationDate",
            @"""termination_date"" IS NULL OR ""hire_date"" IS NULL OR ""termination_date"" >= ""hire_date""");

        // Глобальный фильтр для исключения удаленных сотрудников
        builder.HasQueryFilter(s => !s.IsDeleted);
    }
}

