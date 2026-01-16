using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Rehab;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class RehabCycleConfiguration : IEntityTypeConfiguration<RehabCycle>
{
    public void Configure(EntityTypeBuilder<RehabCycle> builder)
    {
        builder.ToTable("RehabCycles");

        builder.HasKey(c => c.Id);

        // Связь с RehabilitationCourse
        builder.HasOne(c => c.RehabilitationCourse)
            .WithMany()
            .HasForeignKey(c => c.RehabilitationCourseId)
            .OnDelete(DeleteBehavior.Restrict);

        // Связь с Patient
        builder.HasOne(c => c.Patient)
            .WithMany()
            .HasForeignKey(c => c.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Связь с Encounter
        builder.HasOne(c => c.Encounter)
            .WithMany()
            .HasForeignKey(c => c.EncounterId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь с RehabPlan
        builder.HasOne(c => c.RehabPlan)
            .WithMany()
            .HasForeignKey(c => c.RehabPlanId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь с Staff (ShrmAssessedByStaff)
        builder.HasOne(c => c.ShrmAssessedByStaff)
            .WithMany()
            .HasForeignKey(c => c.ShrmAssessedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь с Staff (IcfProfileCreatedByStaff)
        builder.HasOne(c => c.IcfProfileCreatedByStaff)
            .WithMany()
            .HasForeignKey(c => c.IcfProfileCreatedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Индексы
        builder.HasIndex(c => c.RehabilitationCourseId);
        builder.HasIndex(c => c.PatientId);
        builder.HasIndex(c => c.StartDate);
        builder.HasIndex(c => c.Status);

        // JSONB для IcfProfile
        builder.Property(c => c.IcfProfile)
            .HasColumnType("jsonb");
    }
}

