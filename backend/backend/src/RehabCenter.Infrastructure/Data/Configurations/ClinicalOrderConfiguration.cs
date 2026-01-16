using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности ClinicalOrder
/// </summary>
public class ClinicalOrderConfiguration : IEntityTypeConfiguration<ClinicalOrder>
{
    public void Configure(EntityTypeBuilder<ClinicalOrder> builder)
    {
        // Схема
        builder.ToTable("ClinicalOrders", "clinical");

        // Обязательные поля
        builder.Property(o => o.EncounterId)
            .IsRequired();

        builder.Property(o => o.StaffId)
            .IsRequired();

        builder.Property(o => o.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(o => o.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.OrderStatus.Ordered);

        builder.Property(o => o.Priority)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.OrderPriority.Routine);

        builder.Property(o => o.Instructions)
            .IsRequired()
            .HasMaxLength(1000);

        // Ограничения длины
        builder.Property(o => o.LabTestCode)
            .HasMaxLength(50);

        builder.Property(o => o.LabTestName)
            .HasMaxLength(200);

        builder.Property(o => o.CancellationReason)
            .HasMaxLength(500);

        builder.Property(o => o.MedicationDetails)
            .HasColumnType("jsonb");

        builder.Property(o => o.Details)
            .HasColumnType("jsonb");

        // Индексы
        builder.HasIndex(o => o.EncounterId)
            .HasDatabaseName("IX_ClinicalOrders_EncounterId");

        builder.HasIndex(o => o.StaffId)
            .HasDatabaseName("IX_ClinicalOrders_StaffId");

        builder.HasIndex(o => o.Status)
            .HasDatabaseName("IX_ClinicalOrders_Status");

        builder.HasIndex(o => new { o.Status, o.StartDate })
            .HasDatabaseName("IX_ClinicalOrders_Status_StartDate");

        builder.HasIndex(o => o.DrugId)
            .HasDatabaseName("IX_ClinicalOrders_DrugId")
            .HasFilter("\"drug_id\" IS NOT NULL");

        builder.HasIndex(o => o.ServiceId)
            .HasDatabaseName("IX_ClinicalOrders_ServiceId")
            .HasFilter("\"service_id\" IS NOT NULL");

        // Связи
        builder.HasOne(o => o.Encounter)
            .WithMany(e => e.Orders)
            .HasForeignKey(o => o.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(o => o.Staff)
            .WithMany()
            .HasForeignKey(o => o.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Drug)
            .WithMany()
            .HasForeignKey(o => o.DrugId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.Service)
            .WithMany()
            .HasForeignKey(o => o.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(o => o.CancelledByStaff)
            .WithMany()
            .HasForeignKey(o => o.CancelledByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // НОВЫЕ ПОЛЯ (Smart Rehab Core v4.0) - рецепт
        builder.Property(o => o.RecipeNumber)
            .HasMaxLength(50);

        builder.HasIndex(o => o.RecipeNumber)
            .HasDatabaseName("IX_ClinicalOrders_RecipeNumber")
            .HasFilter("\"recipe_number\" IS NOT NULL");

        builder.HasOne(o => o.RecipeIssuedByStaff)
            .WithMany()
            .HasForeignKey(o => o.RecipeIssuedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Навигационные свойства
        builder.HasMany(o => o.Executions)
            .WithOne(e => e.Order)
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // RowVersion
        builder.Property(o => o.RowVersion)
            .IsRequired()
            .IsRowVersion();
    }
}

