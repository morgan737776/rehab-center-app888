using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Drug (Справочник лекарств)
/// </summary>
public class DrugConfiguration : IEntityTypeConfiguration<Drug>
{
    public void Configure(EntityTypeBuilder<Drug> builder)
    {
        // Таблица в схеме public
        builder.ToTable("Drugs");

        // Обязательные поля
        builder.Property(d => d.Name)
            .IsRequired()
            .HasMaxLength(500);

        // Индексы
        builder.HasIndex(d => d.Name)
            .HasDatabaseName("IX_Drugs_Name");

        builder.HasIndex(d => d.InternationalName)
            .HasDatabaseName("IX_Drugs_InternationalName");

        builder.HasIndex(d => d.ATC)
            .HasDatabaseName("IX_Drugs_ATC");

        builder.HasIndex(d => d.IsActive)
            .HasDatabaseName("IX_Drugs_IsActive");

        builder.HasIndex(d => d.DrugClass)
            .HasDatabaseName("IX_Drugs_DrugClass")
            .HasFilter("\"drug_class\" IS NOT NULL");

        // Значения по умолчанию
        builder.Property(d => d.IsActive)
            .HasDefaultValue(true);

        builder.Property(d => d.IsPrescriptionRequired)
            .HasDefaultValue(false);
    }
}

