using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabProgramService
/// </summary>
public class RehabProgramServiceConfiguration : IEntityTypeConfiguration<RehabProgramService>
{
    public void Configure(EntityTypeBuilder<RehabProgramService> builder)
    {
        builder.ToTable("RehabProgramServices");

        // Индексы
        builder.HasIndex(rps => rps.RehabProgramId)
            .HasDatabaseName("IX_RehabProgramServices_RehabProgramId");

        builder.HasIndex(rps => rps.ServiceId)
            .HasDatabaseName("IX_RehabProgramServices_ServiceId");

        // Уникальный индекс для предотвращения дублирования услуг в одной программе
        builder.HasIndex(rps => new { rps.RehabProgramId, rps.ServiceId })
            .IsUnique()
            .HasDatabaseName("IX_RehabProgramServices_RehabProgramId_ServiceId")
            .HasFilter("\"is_deleted\" = false");

        // Связи
        builder.HasOne(rps => rps.RehabProgram)
            .WithMany()
            .HasForeignKey(rps => rps.RehabProgramId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rps => rps.Service)
            .WithMany()
            .HasForeignKey(rps => rps.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ограничения
        builder.Property(rps => rps.SequenceOrder)
            .HasDefaultValue(0);

        builder.Property(rps => rps.IsRequired)
            .HasDefaultValue(false);
    }
}

