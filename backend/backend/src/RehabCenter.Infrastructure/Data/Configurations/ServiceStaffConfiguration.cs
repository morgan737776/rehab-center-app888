using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class ServiceStaffConfiguration : IEntityTypeConfiguration<ServiceStaff>
{
    public void Configure(EntityTypeBuilder<ServiceStaff> builder)
    {
        builder.ToTable("ServiceStaffs");

        builder.HasKey(ss => ss.Id);

        // Индексы
        builder.HasIndex(ss => new { ss.ServiceId, ss.StaffId })
            .IsUnique()
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(ss => ss.ServiceId);
        builder.HasIndex(ss => ss.StaffId);
        builder.HasIndex(ss => ss.IsActive);

        // Связи
        builder.HasOne(ss => ss.Service)
            .WithMany(s => s.ServiceStaffs)
            .HasForeignKey(ss => ss.ServiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ss => ss.Staff)
            .WithMany(s => s.ServiceStaffs)
            .HasForeignKey(ss => ss.StaffId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ограничения
        builder.Property(ss => ss.Notes)
            .HasMaxLength(1000);
    }
}

