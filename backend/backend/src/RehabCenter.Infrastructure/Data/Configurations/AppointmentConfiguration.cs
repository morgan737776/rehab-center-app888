using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Appointment с валидацией на уровне БД
/// </summary>
public class AppointmentConfiguration : IEntityTypeConfiguration<Appointment>
{
    public void Configure(EntityTypeBuilder<Appointment> builder)
    {
        // Обязательные поля
        builder.Property(a => a.ScheduledDateTime)
            .IsRequired();

        builder.Property(a => a.Status)
            .IsRequired();

        // Ограничения длины для строковых полей
        builder.Property(a => a.Notes)
            .HasMaxLength(5000);

        // Проверка валидности данных
        // Запланированное время должно быть в будущем при создании (но может быть изменено)
        // В реальности это может быть проверено на уровне приложения

        // Фактическое время окончания должно быть после времени начала, если указано
        builder.HasCheckConstraint(
            "CK_Appointment_ActualEndTime",
            @"""actual_end_time"" IS NULL OR ""actual_start_time"" IS NULL OR ""actual_end_time"" >= ""actual_start_time""");

        // Фактическое время начала должно быть после запланированного времени (или равным ему)
        builder.HasCheckConstraint(
            "CK_Appointment_ActualStartTime",
            @"""actual_start_time"" IS NULL OR ""actual_start_time"" >= ""scheduled_date_time""");

        // Длительность должна быть положительной
        builder.HasCheckConstraint(
            "CK_Appointment_DurationMinutes",
            @"""duration_minutes"" > 0");
    }
}

