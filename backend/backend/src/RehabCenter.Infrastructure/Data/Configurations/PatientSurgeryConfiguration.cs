using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class PatientSurgeryConfiguration : IEntityTypeConfiguration<PatientSurgery>
{
    public void Configure(EntityTypeBuilder<PatientSurgery> builder)
    {
        builder.ToTable("PatientSurgeries");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.SurgeryType)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.MedicalInstitution)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.Surgeon)
            .HasMaxLength(300);

        builder.Property(p => p.Indication)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(p => p.Outcome)
            .HasMaxLength(1000);

        builder.Property(p => p.Complications)
            .HasMaxLength(1000);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Patient)
            .WithMany(p => p.Surgeries)
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Индексы
        builder.HasIndex(p => p.PatientId);
        builder.HasIndex(p => p.SurgeryDate);
    }
}



