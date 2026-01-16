using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class PatientHospitalizationConfiguration : IEntityTypeConfiguration<PatientHospitalization>
{
    public void Configure(EntityTypeBuilder<PatientHospitalization> builder)
    {
        builder.ToTable("PatientHospitalizations");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.MedicalInstitution)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.Department)
            .HasMaxLength(200);

        builder.Property(p => p.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(p => p.AdmissionDiagnosis)
            .HasMaxLength(1000);

        builder.Property(p => p.DischargeDiagnosis)
            .HasMaxLength(1000);

        builder.Property(p => p.Treatment)
            .HasMaxLength(2000);

        builder.Property(p => p.Outcome)
            .HasMaxLength(1000);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Patient)
            .WithMany(p => p.Hospitalizations)
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Индексы
        builder.HasIndex(p => p.PatientId);
        builder.HasIndex(p => p.AdmissionDate);
    }
}



