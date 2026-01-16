using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности Diagnosis (диагноз пациента)
/// </summary>
public class DiagnosisConfiguration : IEntityTypeConfiguration<Diagnosis>
{
    public void Configure(EntityTypeBuilder<Diagnosis> builder)
    {
        builder.ToTable("Diagnoses");

        // Обязательные поля
        builder.Property(d => d.PatientId)
            .IsRequired();

        builder.Property(d => d.ICD10Code)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(d => d.DiagnosisDate)
            .IsRequired();

        // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
        builder.Property(d => d.IsChronic)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(d => d.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        // Индексы
        builder.HasIndex(d => d.PatientId)
            .HasDatabaseName("IX_Diagnoses_PatientId");

        builder.HasIndex(d => d.ICD10Code)
            .HasDatabaseName("IX_Diagnoses_ICD10Code");

        // Индекс для активных хронических проблем (Problem List)
        builder.HasIndex(d => new { d.PatientId, d.IsChronic, d.IsActive })
            .HasDatabaseName("IX_Diagnoses_PatientId_IsChronic_IsActive")
            .HasFilter("\"is_deleted\" = FALSE AND \"is_chronic\" = TRUE AND \"is_active\" = TRUE");

        builder.HasIndex(d => new { d.IsChronic, d.IsActive })
            .HasDatabaseName("IX_Diagnoses_IsChronic_IsActive")
            .HasFilter("\"is_deleted\" = FALSE AND \"is_chronic\" = TRUE AND \"is_active\" = TRUE");

        // Связи
        builder.HasOne(d => d.Patient)
            .WithMany(p => p.Diagnoses)
            .HasForeignKey(d => d.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.ICD10Reference)
            .WithMany()
            .HasForeignKey(d => d.ICD10ReferenceId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

