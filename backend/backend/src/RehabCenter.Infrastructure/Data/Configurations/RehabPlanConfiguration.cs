using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabPlan
/// </summary>
public class RehabPlanConfiguration : IEntityTypeConfiguration<RehabPlan>
{
    public void Configure(EntityTypeBuilder<RehabPlan> builder)
    {
        builder.ToTable("RehabPlans");

        // Обязательные поля
        builder.Property(p => p.RehabilitationCourseId)
            .IsRequired();

        builder.Property(p => p.CreatedByStaffId)
            .IsRequired();

        builder.Property(p => p.StartDate)
            .IsRequired();

        builder.Property(p => p.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.RehabPlanStatus.Active);

        builder.Property(p => p.Prognosis)
            .HasMaxLength(2000);

        builder.Property(p => p.EffectivenessPercentage)
            .HasPrecision(5, 2);

        // Индексы
        builder.HasIndex(p => p.RehabilitationCourseId)
            .IsUnique()
            .HasDatabaseName("IX_RehabPlans_RehabilitationCourseId");

        builder.HasIndex(p => p.EncounterId)
            .HasDatabaseName("IX_RehabPlans_EncounterId")
            .HasFilter("\"encounter_id\" IS NOT NULL");

        builder.HasIndex(p => p.CreatedByStaffId)
            .HasDatabaseName("IX_RehabPlans_CreatedByStaffId");

        builder.HasIndex(p => p.Status)
            .HasDatabaseName("IX_RehabPlans_Status");

        builder.HasIndex(p => new { p.Status, p.StartDate })
            .HasDatabaseName("IX_RehabPlans_Status_StartDate");

        // Связи
        builder.HasOne(p => p.RehabilitationCourse)
            .WithOne()
            .HasForeignKey<RehabPlan>(p => p.RehabilitationCourseId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Encounter)
            .WithMany()
            .HasForeignKey(p => p.EncounterId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(p => p.CreatedByStaff)
            .WithMany()
            .HasForeignKey(p => p.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Навигационные свойства
        builder.HasMany(p => p.Goals)
            .WithOne(g => g.RehabPlan)
            .HasForeignKey(g => g.RehabPlanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}



