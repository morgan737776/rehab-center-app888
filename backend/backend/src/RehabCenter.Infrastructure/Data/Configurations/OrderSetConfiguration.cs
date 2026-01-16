using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности OrderSet
/// ⭐ ПАКЕТНЫЕ НАЗНАЧЕНИЯ (Order Sets v4.1)
/// </summary>
public class OrderSetConfiguration : IEntityTypeConfiguration<OrderSet>
{
    public void Configure(EntityTypeBuilder<OrderSet> builder)
    {
        builder.ToTable("OrderSets", "clinical");

        // Обязательные поля
        builder.Property(os => os.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(os => os.Description)
            .HasMaxLength(1000);

        builder.Property(os => os.Category)
            .HasMaxLength(50);

        builder.Property(os => os.SuggestedICD10Code)
            .HasMaxLength(10);

        builder.Property(os => os.IsGlobal)
            .IsRequired()
            .HasDefaultValue(true);

        // Индексы
        builder.HasIndex(os => os.Category)
            .HasDatabaseName("IX_OrderSets_Category")
            .HasFilter("\"is_deleted\" = FALSE");

        builder.HasIndex(os => os.SuggestedICD10Code)
            .HasDatabaseName("IX_OrderSets_SuggestedICD10Code")
            .HasFilter("\"is_deleted\" = FALSE AND \"suggested_icd10code\" IS NOT NULL");

        builder.HasIndex(os => new { os.IsGlobal, os.CreatedByStaffId })
            .HasDatabaseName("IX_OrderSets_IsGlobal_CreatedByStaffId")
            .HasFilter("\"is_deleted\" = FALSE");

        // Связи
        builder.HasOne(os => os.CreatedByStaff)
            .WithMany()
            .HasForeignKey(os => os.CreatedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasMany(os => os.Items)
            .WithOne(item => item.OrderSet)
            .HasForeignKey(item => item.OrderSetId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

