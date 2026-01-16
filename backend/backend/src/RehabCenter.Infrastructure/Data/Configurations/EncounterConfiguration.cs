using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Encounter
/// </summary>
public class EncounterConfiguration : IEntityTypeConfiguration<Encounter>
{
    public void Configure(EntityTypeBuilder<Encounter> builder)
    {
        // Схема
        builder.ToTable("Encounters", "clinical");

        // Обязательные поля
        builder.Property(e => e.PatientId)
            .IsRequired();

        builder.Property(e => e.StartTime)
            .IsRequired();

        builder.Property(e => e.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.EncounterStatus.Scheduled);

        builder.Property(e => e.Class)
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.EncounterClass.Ambulatory);

        builder.Property(e => e.ChiefComplaint)
            .HasMaxLength(500);

        // Индексы
        builder.HasIndex(e => e.PatientId)
            .HasDatabaseName("IX_Encounters_PatientId");

        builder.HasIndex(e => e.StaffId)
            .HasDatabaseName("IX_Encounters_StaffId");

        builder.HasIndex(e => e.StartTime)
            .HasDatabaseName("IX_Encounters_StartTime");

        builder.HasIndex(e => new { e.PatientId, e.StartTime })
            .HasDatabaseName("IX_Encounters_PatientId_StartTime");

        builder.HasIndex(e => new { e.Status, e.StartTime })
            .HasDatabaseName("IX_Encounters_Status_StartTime");

        builder.HasIndex(e => e.AppointmentId)
            .HasDatabaseName("IX_Encounters_AppointmentId");

        builder.HasIndex(e => e.BedOccupancyId)
            .HasDatabaseName("IX_Encounters_BedOccupancyId");

        // Связи
        builder.HasOne(e => e.Patient)
            .WithMany(p => p.Encounters)
            .HasForeignKey(e => e.PatientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Staff)
            .WithMany()
            .HasForeignKey(e => e.StaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Appointment)
            .WithMany()
            .HasForeignKey(e => e.AppointmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.BedOccupancy)
            .WithMany()
            .HasForeignKey(e => e.BedOccupancyId)
            .OnDelete(DeleteBehavior.SetNull);

        // Навигационные свойства
        builder.HasMany(e => e.Documents)
            .WithOne(d => d.Encounter)
            .HasForeignKey(d => d.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Orders)
            .WithOne(o => o.Encounter)
            .HasForeignKey(o => o.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Diagnoses)
            .WithOne(d => d.Encounter)
            .HasForeignKey(d => d.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        // RowVersion для optimistic concurrency
        builder.Property(e => e.RowVersion)
            .IsRequired()
            .IsRowVersion();
    }
}

