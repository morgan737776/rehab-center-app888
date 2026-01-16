using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности OrderExecution (лист назначений)
/// </summary>
public class OrderExecutionConfiguration : IEntityTypeConfiguration<OrderExecution>
{
    public void Configure(EntityTypeBuilder<OrderExecution> builder)
    {
        // Схема
        builder.ToTable("OrderExecutions", "clinical");

        // Обязательные поля
        builder.Property(e => e.OrderId)
            .IsRequired();

        builder.Property(e => e.ScheduledTime)
            .IsRequired();

        builder.Property(e => e.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.ExecutionStatus.Scheduled);

        builder.Property(e => e.Notes)
            .HasMaxLength(1000);

        builder.Property(e => e.Result)
            .HasColumnType("jsonb");

        // Индексы
        builder.HasIndex(e => e.OrderId)
            .HasDatabaseName("IX_OrderExecutions_OrderId");

        builder.HasIndex(e => e.ScheduledTime)
            .HasDatabaseName("IX_OrderExecutions_ScheduledTime");

        builder.HasIndex(e => new { e.Status, e.ScheduledTime })
            .HasDatabaseName("IX_OrderExecutions_Status_ScheduledTime");

        builder.HasIndex(e => e.ExecutedByStaffId)
            .HasDatabaseName("IX_OrderExecutions_ExecutedByStaffId")
            .HasFilter("\"executed_by_staff_id\" IS NOT NULL");

        // Составной индекс для поиска ожидающих выполнения назначений
        builder.HasIndex(e => new { e.Status, e.ScheduledTime, e.ExecutedByStaffId })
            .HasDatabaseName("IX_OrderExecutions_Pending")
            .HasFilter("\"status\" IN (1, 2)"); // Scheduled, InProgress

        // Связи
        builder.HasOne(e => e.Order)
            .WithMany(o => o.Executions)
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.ExecutedByStaff)
            .WithMany()
            .HasForeignKey(e => e.ExecutedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // RowVersion
        builder.Property(e => e.RowVersion)
            .IsRequired()
            .IsRowVersion();
    }
}

