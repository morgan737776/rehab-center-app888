using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности EncounterDiagnosis
/// </summary>
public class EncounterDiagnosisConfiguration : IEntityTypeConfiguration<EncounterDiagnosis>
{
    public void Configure(EntityTypeBuilder<EncounterDiagnosis> builder)
    {
        // Схема
        builder.ToTable("EncounterDiagnoses", "clinical");

        // Обязательные поля
        builder.Property(d => d.EncounterId)
            .IsRequired();

        builder.Property(d => d.ICD10Code)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(d => d.Description)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(d => d.Type)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(d => d.Status)
            .IsRequired()
            .HasConversion<int>()
            .HasDefaultValue(Core.Enums.DiagnosisStatus.Preliminary);

        builder.Property(d => d.DiagnosedDate)
            .IsRequired();

        // Индексы
        builder.HasIndex(d => d.EncounterId)
            .HasDatabaseName("IX_EncounterDiagnoses_EncounterId");

        builder.HasIndex(d => d.ICD10Code)
            .HasDatabaseName("IX_EncounterDiagnoses_ICD10Code");

        builder.HasIndex(d => new { d.EncounterId, d.IsPrimary })
            .HasDatabaseName("IX_EncounterDiagnoses_EncounterId_IsPrimary")
            .HasFilter("\"is_primary\" = true");

        builder.HasIndex(d => new { d.Type, d.Status })
            .HasDatabaseName("IX_EncounterDiagnoses_Type_Status");

        // Уникальный индекс: только один основной диагноз на Encounter
        builder.HasIndex(d => new { d.EncounterId, d.IsPrimary })
            .IsUnique()
            .HasFilter("\"is_primary\" = true")
            .HasDatabaseName("IX_EncounterDiagnoses_UniquePrimary");

        // Связи
        builder.HasOne(d => d.Encounter)
            .WithMany(e => e.Diagnoses)
            .HasForeignKey(d => d.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        // Связь с ICD10Code по коду (Code - не первичный ключ, но есть индекс)
        // Связь устанавливается на уровне приложения, не через FK в БД
        // т.к. ICD10Code.Code может быть не уникальным или не иметь FK
        // Явно игнорируем навигационное свойство ICD10, чтобы EF Core не пытался создать ICD10Id
        builder.Ignore(d => d.ICD10);

        builder.HasOne(d => d.DiagnosedByStaff)
            .WithMany()
            .HasForeignKey(d => d.DiagnosedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // ⭐ ПРОБЛЕМНЫЙ СПИСОК (Problem List Management v4.1)
        // Связь с хронической проблемой из списка проблем пациента
        builder.HasOne(d => d.ParentDiagnosis)
            .WithMany()
            .HasForeignKey(d => d.ParentDiagnosisId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Property(d => d.AddToProblemList)
            .IsRequired()
            .HasDefaultValue(false);

        builder.HasIndex(d => d.ParentDiagnosisId)
            .HasDatabaseName("IX_EncounterDiagnoses_ParentDiagnosisId")
            .HasFilter("\"parent_diagnosis_id\" IS NOT NULL");

        builder.HasIndex(d => d.AddToProblemList)
            .HasDatabaseName("IX_EncounterDiagnoses_AddToProblemList")
            .HasFilter("\"add_to_problem_list\" = true");

        // RowVersion - для PostgreSQL используем bytea с генерацией по умолчанию
        // IsRowVersion() работает только для SQL Server, для PostgreSQL нужен другой подход
        builder.Property(d => d.RowVersion)
            .HasColumnType("bytea")
            .HasDefaultValueSql("gen_random_bytes(8)")
            .ValueGeneratedOnAdd()
            .IsRequired()
            .IsConcurrencyToken();
    }
}

