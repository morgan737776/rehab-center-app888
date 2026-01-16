using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabGoal
/// </summary>
public class RehabGoalConfiguration : IEntityTypeConfiguration<RehabGoal>
{
    public void Configure(EntityTypeBuilder<RehabGoal> builder)
    {
        builder.ToTable("RehabGoals");

        // Обязательные поля
        builder.Property(g => g.RehabPlanId)
            .IsRequired();

        builder.Property(g => g.ICFCodeId)
            .IsRequired();

        builder.Property(g => g.Type)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.GoalType.ShortTerm);

        builder.Property(g => g.InitialValue)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(g => g.TargetValue)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(g => g.Description)
            .HasMaxLength(1000);

        // Индексы
        builder.HasIndex(g => g.RehabPlanId)
            .HasDatabaseName("IX_RehabGoals_RehabPlanId");

        builder.HasIndex(g => g.ICFCodeId)
            .HasDatabaseName("IX_RehabGoals_ICFCodeId");

        builder.HasIndex(g => g.ProgressMetricId)
            .HasDatabaseName("IX_RehabGoals_ProgressMetricId")
            .HasFilter("\"progress_metric_id\" IS NOT NULL");

        builder.HasIndex(g => g.SocialRequestId)
            .HasDatabaseName("IX_RehabGoals_SocialRequestId")
            .HasFilter("\"social_request_id\" IS NOT NULL");

        builder.HasIndex(g => new { g.RehabPlanId, g.IsAchieved })
            .HasDatabaseName("IX_RehabGoals_RehabPlanId_IsAchieved");

        // Связи
        builder.HasOne(g => g.RehabPlan)
            .WithMany(p => p.Goals)
            .HasForeignKey(g => g.RehabPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(g => g.ICFCode)
            .WithMany()
            .HasForeignKey(g => g.ICFCodeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(g => g.ProgressMetric)
            .WithOne()
            .HasForeignKey<RehabGoal>(g => g.ProgressMetricId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(g => g.SocialRequest)
            .WithOne(s => s.RehabGoal)
            .HasForeignKey<RehabGoal>(g => g.SocialRequestId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}



