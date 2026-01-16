using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности ICFCode
/// </summary>
public class ICFCodeConfiguration : IEntityTypeConfiguration<ICFCode>
{
    public void Configure(EntityTypeBuilder<ICFCode> builder)
    {
        builder.ToTable("ICFCodes");

        builder.Property(c => c.Code)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.Description)
            .IsRequired()
            .HasMaxLength(1000);

        // НОВЫЕ ПОЛЯ (Smart Rehab Core v4.0)
        builder.Property(c => c.Category)
            .IsRequired()
            .HasMaxLength(1)
            .HasDefaultValue("");

        builder.Property(c => c.ParentCode)
            .HasMaxLength(50);

        builder.Property(c => c.Level)
            .IsRequired()
            .HasDefaultValue(1);

        builder.Property(c => c.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Индексы
        builder.HasIndex(c => c.Code)
            .IsUnique()
            .HasDatabaseName("IX_ICFCodes_Code");

        builder.HasIndex(c => c.Category)
            .HasDatabaseName("IX_ICFCodes_Category");

        builder.HasIndex(c => c.ParentCode)
            .HasDatabaseName("IX_ICFCodes_ParentCode")
            .HasFilter("\"parent_code\" IS NOT NULL");

        builder.HasIndex(c => new { c.Category, c.IsActive })
            .HasDatabaseName("IX_ICFCodes_Category_IsActive");
    }
}



