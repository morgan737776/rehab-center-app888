using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class PatientTSRConfiguration : IEntityTypeConfiguration<PatientTSR>
{
    public void Configure(EntityTypeBuilder<PatientTSR> builder)
    {
        builder.ToTable("PatientTSRs");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(p => p.Type)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(p => p.SerialNumber)
            .HasMaxLength(100);

        builder.Property(p => p.Manufacturer)
            .HasMaxLength(200);

        builder.Property(p => p.Status)
            .IsRequired()
            .HasMaxLength(100)
            .HasDefaultValue("Исправен");

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Patient)
            .WithMany(p => p.TechnicalRehabilitationAids)
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Индексы
        builder.HasIndex(p => p.PatientId);
        builder.HasIndex(p => p.ExpiryDate);
    }
}



