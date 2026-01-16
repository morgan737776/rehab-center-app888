using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности DrugInteraction (Взаимодействия лекарств)
/// </summary>
public class DrugInteractionConfiguration : IEntityTypeConfiguration<DrugInteraction>
{
    public void Configure(EntityTypeBuilder<DrugInteraction> builder)
    {
        // Таблица в схеме public
        builder.ToTable("DrugInteractions");

        // Обязательные поля
        builder.Property(di => di.Drug1Id)
            .IsRequired();

        builder.Property(di => di.Drug2Id)
            .IsRequired();

        builder.Property(di => di.InteractionType)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("drug-drug");

        builder.Property(di => di.SeverityLevel)
            .IsRequired()
            .HasMaxLength(20)
            .HasDefaultValue("Moderate");

        builder.Property(di => di.Description)
            .IsRequired()
            .HasMaxLength(2000);

        // Связи
        builder.HasOne(di => di.Drug1)
            .WithMany()
            .HasForeignKey(di => di.Drug1Id)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(di => di.Drug2)
            .WithMany()
            .HasForeignKey(di => di.Drug2Id)
            .OnDelete(DeleteBehavior.Cascade);

        // Уникальное ограничение: одна запись взаимодействия для пары лекарств
        builder.HasIndex(di => new { di.Drug1Id, di.Drug2Id })
            .IsUnique()
            .HasDatabaseName("UQ_DrugInteractions_Drug1_Drug2");

        // Индексы
        builder.HasIndex(di => di.Drug1Id)
            .HasDatabaseName("IX_DrugInteractions_Drug1Id");

        builder.HasIndex(di => di.Drug2Id)
            .HasDatabaseName("IX_DrugInteractions_Drug2Id");

        builder.HasIndex(di => new { di.Drug1Id, di.Drug2Id })
            .HasDatabaseName("IX_DrugInteractions_Drug1Id_Drug2Id");

        builder.HasIndex(di => di.SeverityLevel)
            .HasDatabaseName("IX_DrugInteractions_SeverityLevel");

        builder.HasIndex(di => di.InteractionType)
            .HasDatabaseName("IX_DrugInteractions_InteractionType");

        // Значения по умолчанию
        builder.Property(di => di.RequiresMonitoring)
            .HasDefaultValue(false);

        builder.Property(di => di.CanBeTakenTogetherWithAdjustment)
            .HasDefaultValue(false);
    }
}

