using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabProgramDiagnosisMapping
/// </summary>
public class RehabProgramDiagnosisMappingConfiguration : IEntityTypeConfiguration<RehabProgramDiagnosisMapping>
{
    public void Configure(EntityTypeBuilder<RehabProgramDiagnosisMapping> builder)
    {
        builder.ToTable("RehabProgramDiagnosisMappings");

        // Индексы
        builder.HasIndex(rpdm => rpdm.RehabProgramId)
            .HasDatabaseName("IX_RehabProgramDiagnosisMappings_RehabProgramId");

        builder.HasIndex(rpdm => rpdm.ICD10Code)
            .HasDatabaseName("IX_RehabProgramDiagnosisMappings_ICD10Code");

        // Составной индекс для поиска программ по диагнозу
        builder.HasIndex(rpdm => new { rpdm.ICD10Code, rpdm.Type })
            .HasDatabaseName("IX_RehabProgramDiagnosisMappings_ICD10Code_Type");

        // Уникальный индекс для предотвращения дублирования (программа + код + тип)
        builder.HasIndex(rpdm => new { rpdm.RehabProgramId, rpdm.ICD10Code, rpdm.Type })
            .IsUnique()
            .HasDatabaseName("IX_RehabProgramDiagnosisMappings_Unique")
            .HasFilter("\"is_deleted\" = false");

        // Связи
        builder.HasOne(rpdm => rpdm.RehabProgram)
            .WithMany(p => p.DiagnosisMappings)
            .HasForeignKey(rpdm => rpdm.RehabProgramId)
            .OnDelete(DeleteBehavior.Cascade);

        // Конвертация enum
        builder.Property(rpdm => rpdm.Type)
            .HasConversion<int>();

        // Ограничения
        builder.Property(rpdm => rpdm.ICD10Code)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(rpdm => rpdm.Priority)
            .HasDefaultValue(0);
    }
}

