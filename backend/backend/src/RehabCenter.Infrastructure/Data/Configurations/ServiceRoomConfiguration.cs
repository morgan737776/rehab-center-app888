using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class ServiceRoomConfiguration : IEntityTypeConfiguration<ServiceRoom>
{
    public void Configure(EntityTypeBuilder<ServiceRoom> builder)
    {
        builder.ToTable("ServiceRooms");

        builder.HasKey(sr => sr.Id);

        // Индексы
        builder.HasIndex(sr => new { sr.ServiceId, sr.RoomId })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(sr => sr.ServiceId);
        builder.HasIndex(sr => sr.RoomId);
        builder.HasIndex(sr => sr.IsActive);

        // Связи
        builder.HasOne(sr => sr.Service)
            .WithMany(s => s.ServiceRooms)
            .HasForeignKey(sr => sr.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(sr => sr.Room)
            .WithMany(r => r.ServiceRooms)
            .HasForeignKey(sr => sr.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ограничения
        builder.Property(sr => sr.Notes)
            .HasMaxLength(1000);
    }
}

