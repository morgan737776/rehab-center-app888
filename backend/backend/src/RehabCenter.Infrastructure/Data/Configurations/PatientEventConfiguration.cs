using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class PatientEventConfiguration : IEntityTypeConfiguration<PatientEvent>
{
    public void Configure(EntityTypeBuilder<PatientEvent> builder)
    {
        builder.ToTable("PatientEvents");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.Description)
            .IsRequired()
            .HasMaxLength(2000);

        builder.Property(p => p.Location)
            .HasMaxLength(500);

        builder.Property(p => p.Consequences)
            .HasMaxLength(2000);

        builder.Property(p => p.ActionsTaken)
            .HasMaxLength(2000);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Patient)
            .WithMany(p => p.Events)
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Индексы
        builder.HasIndex(p => p.PatientId);
        builder.HasIndex(p => p.EventDate);
        builder.HasIndex(p => p.EventType);
    }
}



