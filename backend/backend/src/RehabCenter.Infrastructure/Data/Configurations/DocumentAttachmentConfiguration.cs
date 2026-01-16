using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности DocumentAttachment (вложения к клиническим документам)
/// </summary>
public class DocumentAttachmentConfiguration : IEntityTypeConfiguration<DocumentAttachment>
{
    public void Configure(EntityTypeBuilder<DocumentAttachment> builder)
    {
        builder.ToTable("DocumentAttachments", "clinical");

        builder.Property(a => a.ClinicalDocumentId)
            .IsRequired();

        builder.Property(a => a.FileName)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(a => a.OriginalFileName)
            .HasMaxLength(500);

        builder.Property(a => a.FileType)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.FileSize)
            .IsRequired();

        builder.Property(a => a.StoragePath)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(a => a.Description)
            .HasMaxLength(1000);

        builder.Property(a => a.Category)
            .HasMaxLength(100);

        builder.Property(a => a.UploadedByStaffId)
            .IsRequired();

        builder.Property(a => a.UploadedAt)
            .IsRequired()
            .HasDefaultValueSql("NOW()");

        // Индексы
        builder.HasIndex(a => a.ClinicalDocumentId)
            .HasFilter("\"is_deleted\" = false");

        builder.HasIndex(a => new { a.ClinicalDocumentId, a.Category })
            .HasFilter("\"is_deleted\" = false");

        // Связи
        builder.HasOne(a => a.ClinicalDocument)
            .WithMany(d => d.Attachments)
            .HasForeignKey(a => a.ClinicalDocumentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Staff)
            .WithMany()
            .HasForeignKey(a => a.UploadedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

