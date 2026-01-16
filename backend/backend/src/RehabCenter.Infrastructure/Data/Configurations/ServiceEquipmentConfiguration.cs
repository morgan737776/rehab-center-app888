using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class ServiceEquipmentConfiguration : IEntityTypeConfiguration<ServiceEquipment>
{
    public void Configure(EntityTypeBuilder<ServiceEquipment> builder)
    {
        builder.ToTable("ServiceEquipments");

        builder.HasKey(se => se.Id);

        // Индексы
        builder.HasIndex(se => new { se.ServiceId, se.EquipmentId })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(se => se.ServiceId);
        builder.HasIndex(se => se.EquipmentId);
        builder.HasIndex(se => se.IsRequired);

        // Связи
        builder.HasOne(se => se.Service)
            .WithMany(s => s.ServiceEquipments)
            .HasForeignKey(se => se.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(se => se.Equipment)
            .WithMany(e => e.ServiceEquipments)
            .HasForeignKey(se => se.EquipmentId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ограничения
        builder.Property(se => se.Quantity)
            .HasDefaultValue(1);

        builder.Property(se => se.Notes)
            .HasMaxLength(1000);
    }
}

