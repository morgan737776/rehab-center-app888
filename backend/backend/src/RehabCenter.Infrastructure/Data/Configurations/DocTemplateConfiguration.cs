using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности DocTemplate (шаблоны умных осмотров)
/// </summary>
public class DocTemplateConfiguration : IEntityTypeConfiguration<DocTemplate>
{
    public void Configure(EntityTypeBuilder<DocTemplate> builder)
    {
        builder.ToTable("DocTemplates", "clinical");

        // Уникальный индекс для Code
        builder.HasIndex(t => t.Code)
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        builder.Property(t => t.Code)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(t => t.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(t => t.Description)
            .HasMaxLength(1000);

        builder.Property(t => t.Specialty)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(t => t.VisitStage)
            .IsRequired()
            .HasConversion<int>();

        // JSONB для Schema
        builder.Property(t => t.Schema)
            .IsRequired()
            .HasColumnType("jsonb")
            .HasDefaultValue("{}");

        // Text для PrintTemplate
        builder.Property(t => t.PrintTemplate)
            .IsRequired()
            .HasColumnType("text");

        builder.Property(t => t.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Индексы для быстрого поиска
        builder.HasIndex(t => new { t.Specialty, t.VisitStage, t.IsActive })
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(t => t.IsActive)
            .HasFilter("\"is_deleted\" = false AND \"is_active\" = true");

        // Связи
        builder.HasMany(t => t.Documents)
            .WithOne(d => d.DocTemplate)
            .HasForeignKey(d => d.DocTemplateId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

