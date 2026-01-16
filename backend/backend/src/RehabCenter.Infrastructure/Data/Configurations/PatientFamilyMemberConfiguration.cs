using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class PatientFamilyMemberConfiguration : IEntityTypeConfiguration<PatientFamilyMember>
{
    public void Configure(EntityTypeBuilder<PatientFamilyMember> builder)
    {
        builder.ToTable("PatientFamilyMembers");

        builder.HasKey(p => p.Id);

        builder.Property(p => p.FullName)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(p => p.Relation)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(p => p.Phone)
            .HasMaxLength(20);

        builder.Property(p => p.Email)
            .HasMaxLength(256);

        builder.Property(p => p.Address)
            .HasMaxLength(500);

        builder.Property(p => p.HealthStatus)
            .HasMaxLength(1000);

        builder.Property(p => p.Notes)
            .HasMaxLength(2000);

        builder.HasOne(p => p.Patient)
            .WithMany(p => p.FamilyMembers)
            .HasForeignKey(p => p.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Индекс для быстрого поиска по пациенту
        builder.HasIndex(p => p.PatientId);
    }
}



