using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services");

        // Обязательные поля
        builder.Property(s => s.Code)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(s => s.DurationMinutes)
            .IsRequired();

        // Ограничения длины
        builder.Property(s => s.Description)
            .HasMaxLength(1000);

        builder.Property(s => s.RequiredQualification)
            .HasMaxLength(200);

        builder.Property(s => s.Color)
            .HasMaxLength(7); // HEX цвет, например "#FF5733"

        builder.Property(s => s.ServiceType)
            .IsRequired()
            .HasConversion<int>(); // Сохраняем enum как int

        builder.Property(s => s.IsPaid)
            .IsRequired();

        // Индексы
        builder.HasIndex(s => s.Code)
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(s => s.Category);
        builder.HasIndex(s => s.ServiceType);
        builder.HasIndex(s => s.IsPaid);
        builder.HasIndex(s => s.IsActive);
        builder.HasIndex(s => s.Name);
    }
}

