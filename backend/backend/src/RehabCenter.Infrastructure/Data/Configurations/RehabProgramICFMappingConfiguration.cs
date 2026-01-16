using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности RehabProgramICFMapping
/// </summary>
public class RehabProgramICFMappingConfiguration : IEntityTypeConfiguration<RehabProgramICFMapping>
{
    public void Configure(EntityTypeBuilder<RehabProgramICFMapping> builder)
    {
        builder.ToTable("RehabProgramICFMappings");

        // Индексы
        builder.HasIndex(rpim => rpim.RehabProgramId)
            .HasDatabaseName("IX_RehabProgramICFMappings_RehabProgramId");

        builder.HasIndex(rpim => rpim.ICFCodeId)
            .HasDatabaseName("IX_RehabProgramICFMappings_ICFCodeId");

        // Уникальный индекс для предотвращения дублирования
        builder.HasIndex(rpim => new { rpim.RehabProgramId, rpim.ICFCodeId })
            .IsUnique()
            .HasDatabaseName("IX_RehabProgramICFMappings_RehabProgramId_ICFCodeId")
            .HasFilter("\"is_deleted\" = false");

        // Связи
        builder.HasOne(rpim => rpim.RehabProgram)
            .WithMany(p => p.ICFMappings)
            .HasForeignKey(rpim => rpim.RehabProgramId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(rpim => rpim.ICFCode)
            .WithMany()
            .HasForeignKey(rpim => rpim.ICFCodeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Ограничения
        builder.Property(rpim => rpim.IsRequired)
            .HasDefaultValue(false);

        builder.Property(rpim => rpim.Priority)
            .HasDefaultValue(0);

        // Проверка диапазона оценок
        builder.HasCheckConstraint(
            "CK_RehabProgramICFMapping_ScoreRange",
            @"""min_score"" IS NULL OR (""min_score"" >= 0 AND ""min_score"" <= 4)");

        builder.HasCheckConstraint(
            "CK_RehabProgramICFMapping_MaxScoreRange",
            @"""max_score"" IS NULL OR (""max_score"" >= 0 AND ""max_score"" <= 4)");

        builder.HasCheckConstraint(
            "CK_RehabProgramICFMapping_ScoreLogic",
            @"""min_score"" IS NULL OR ""max_score"" IS NULL OR ""min_score"" <= ""max_score""");
    }
}

