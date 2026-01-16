using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности DiagnosisIcfLink
/// </summary>
public class DiagnosisIcfLinkConfiguration : IEntityTypeConfiguration<DiagnosisIcfLink>
{
    public void Configure(EntityTypeBuilder<DiagnosisIcfLink> builder)
    {
        builder.ToTable("DiagnosisIcfLinks");

        // Обязательные поля
        builder.Property(l => l.ICD10CodeId)
            .IsRequired();

        builder.Property(l => l.ICFCodeId)
            .IsRequired();

        builder.Property(l => l.Strength)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.LinkStrength.Medium);

        builder.Property(l => l.ClinicalContext)
            .HasMaxLength(500);

        // Уникальный индекс на комбинацию ICD10CodeId + ICFCodeId
        builder.HasIndex(l => new { l.ICD10CodeId, l.ICFCodeId })
            .IsUnique()
            .HasDatabaseName("IX_DiagnosisIcfLinks_ICD10CodeId_ICFCodeId");

        builder.HasIndex(l => l.ICD10CodeId)
            .HasDatabaseName("IX_DiagnosisIcfLinks_ICD10CodeId");

        builder.HasIndex(l => l.ICFCodeId)
            .HasDatabaseName("IX_DiagnosisIcfLinks_ICFCodeId");

        builder.HasIndex(l => l.Strength)
            .HasDatabaseName("IX_DiagnosisIcfLinks_Strength");

        builder.HasIndex(l => new { l.ICD10CodeId, l.Strength })
            .HasDatabaseName("IX_DiagnosisIcfLinks_ICD10CodeId_Strength");

        // Связи
        builder.HasOne(l => l.ICD10Code)
            .WithMany()
            .HasForeignKey(l => l.ICD10CodeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(l => l.ICFCode)
            .WithMany()
            .HasForeignKey(l => l.ICFCodeId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}



