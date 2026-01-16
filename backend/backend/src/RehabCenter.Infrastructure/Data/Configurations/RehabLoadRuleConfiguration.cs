using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Rehab;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabLoadRule
/// ⭐ РАСЧЕТ НАГРУЗКИ (Workload Balancing v4.1)
/// </summary>
public class RehabLoadRuleConfiguration : IEntityTypeConfiguration<RehabLoadRule>
{
    public void Configure(EntityTypeBuilder<RehabLoadRule> builder)
    {
        builder.ToTable("RehabLoadRules", "rehab");

        // Обязательные поля
        builder.Property(r => r.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(r => r.Description)
            .HasMaxLength(500);

        builder.Property(r => r.ICD10Code)
            .HasMaxLength(10);

        builder.Property(r => r.MaxHoursPerDay)
            .IsRequired()
            .HasDefaultValue(8);

        builder.Property(r => r.MaxConsecutiveHours)
            .IsRequired()
            .HasDefaultValue(3);

        builder.Property(r => r.MinBreakMinutes)
            .IsRequired()
            .HasDefaultValue(30);

        builder.Property(r => r.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(r => r.Priority)
            .IsRequired()
            .HasDefaultValue(0);

        // Индексы
        builder.HasIndex(r => new { r.IsActive, r.Priority })
            .HasDatabaseName("IX_RehabLoadRules_IsActive_Priority")
            .HasFilter("\"is_deleted\" = FALSE AND \"is_active\" = TRUE");

        builder.HasIndex(r => new { r.MaxShrmScore, r.MinShrmScore })
            .HasDatabaseName("IX_RehabLoadRules_ShrmScore")
            .HasFilter("\"is_deleted\" = FALSE AND \"is_active\" = TRUE");

        builder.HasIndex(r => r.ICD10Code)
            .HasDatabaseName("IX_RehabLoadRules_ICD10Code")
            .HasFilter("\"is_deleted\" = FALSE AND \"is_active\" = TRUE AND \"icd10code\" IS NOT NULL");
    }
}

