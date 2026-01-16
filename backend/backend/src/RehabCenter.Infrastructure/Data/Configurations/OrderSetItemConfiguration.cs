using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности OrderSetItem
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSetItemConfiguration : IEntityTypeConfiguration<OrderSetItem>
{
    public void Configure(EntityTypeBuilder<OrderSetItem> builder)
    {
        builder.ToTable("OrderSetItems", "clinical");

        // Обязательные поля
        builder.Property(item => item.OrderSetId)
            .IsRequired();

        builder.Property(item => item.OrderType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(item => item.SortOrder)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(item => item.IsRequired)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(item => item.Priority)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.OrderPriority.Routine);

        builder.Property(item => item.LabTestCode)
            .HasMaxLength(100);

        builder.Property(item => item.LabTestName)
            .HasMaxLength(200);

        builder.Property(item => item.Instructions)
            .HasMaxLength(500);

        builder.Property(item => item.DefaultStartDateOffset)
            .HasMaxLength(50);

        builder.Property(item => item.MedicationDetails)
            .HasMaxLength(1000);

        // Индексы
        builder.HasIndex(item => item.OrderSetId)
            .HasDatabaseName("IX_OrderSetItems_OrderSetId")
            .HasFilter("\"is_deleted\" = FALSE");

        builder.HasIndex(item => new { item.OrderSetId, item.SortOrder })
            .HasDatabaseName("IX_OrderSetItems_SortOrder")
            .HasFilter("\"is_deleted\" = FALSE");

        // Связи
        builder.HasOne(item => item.OrderSet)
            .WithMany(os => os.Items)
            .HasForeignKey(item => item.OrderSetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(item => item.Drug)
            .WithMany()
            .HasForeignKey(item => item.DrugId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(item => item.Service)
            .WithMany()
            .HasForeignKey(item => item.ServiceId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

