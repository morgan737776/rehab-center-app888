using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация EF Core для BreakGlassAccess (Экстренный доступ)
/// </summary>
public class BreakGlassAccessConfiguration : IEntityTypeConfiguration<BreakGlassAccess>
{
    public void Configure(EntityTypeBuilder<BreakGlassAccess> builder)
    {
        builder.ToTable("BreakGlassAccesses");

        builder.HasKey(b => b.Id);

        // Связь с пользователем, запросившим доступ
        builder.HasOne(b => b.User)
            .WithMany()
            .HasForeignKey(b => b.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        // Связь с пользователем, отозвавшим доступ (опциональная)
        builder.HasOne(b => b.RevokedByUser)
            .WithMany()
            .HasForeignKey(b => b.RevokedByUserId)
            .OnDelete(DeleteBehavior.SetNull);

        // Индексы для быстрого поиска
        builder.HasIndex(b => new { b.UserId, b.ResourceId, b.ResourceType, b.IsActive });
        builder.HasIndex(b => new { b.ResourceId, b.ResourceType, b.IsActive });
        builder.HasIndex(b => b.AccessToken).IsUnique();
        builder.HasIndex(b => b.ExpiresAt);
        builder.HasIndex(b => b.StartTime);

        // Мягкое удаление
        builder.HasQueryFilter(b => !b.IsDeleted);

        // Ограничения
        builder.Property(b => b.ResourceType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(b => b.Reason)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(b => b.AccessToken)
            .IsRequired()
            .HasMaxLength(512);
    }
}

