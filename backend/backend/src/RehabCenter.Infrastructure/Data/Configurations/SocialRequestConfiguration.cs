using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности SocialRequest
/// </summary>
public class SocialRequestConfiguration : IEntityTypeConfiguration<SocialRequest>
{
    public void Configure(EntityTypeBuilder<SocialRequest> builder)
    {
        builder.ToTable("SocialRequests");

        // Обязательные поля
        builder.Property(s => s.PatientId)
            .IsRequired();

        builder.Property(s => s.CreatedByStaffId)
            .IsRequired();

        builder.Property(s => s.RequestType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(s => s.Priority)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.RequestPriority.Medium);

        builder.Property(s => s.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.RequestStatus.Draft);

        builder.Property(s => s.Description)
            .HasMaxLength(2000);

        builder.Property(s => s.Justification)
            .HasMaxLength(2000);

        builder.Property(s => s.Notes)
            .HasMaxLength(1000);

        // Индексы
        builder.HasIndex(s => s.PatientId)
            .HasDatabaseName("IX_SocialRequests_PatientId");

        builder.HasIndex(s => s.RehabGoalId)
            .HasDatabaseName("IX_SocialRequests_RehabGoalId")
            .HasFilter("\"rehab_goal_id\" IS NOT NULL");

        builder.HasIndex(s => s.EncounterId)
            .HasDatabaseName("IX_SocialRequests_EncounterId")
            .HasFilter("\"encounter_id\" IS NOT NULL");

        builder.HasIndex(s => s.CreatedByStaffId)
            .HasDatabaseName("IX_SocialRequests_CreatedByStaffId");

        builder.HasIndex(s => s.Status)
            .HasDatabaseName("IX_SocialRequests_Status");

        builder.HasIndex(s => new { s.Status, s.Priority })
            .HasDatabaseName("IX_SocialRequests_Status_Priority");

        // Связи
        builder.HasOne(s => s.Patient)
            .WithMany()
            .HasForeignKey(s => s.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.RehabGoal)
            .WithOne(g => g.SocialRequest)
            .HasForeignKey<SocialRequest>(s => s.RehabGoalId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.Encounter)
            .WithMany()
            .HasForeignKey(s => s.EncounterId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(s => s.CreatedByStaff)
            .WithMany()
            .HasForeignKey(s => s.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.ApprovedByStaff)
            .WithMany()
            .HasForeignKey(s => s.ApprovedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}



