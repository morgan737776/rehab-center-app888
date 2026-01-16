using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;
using RehabCenter.Core.Entities.Clinical;

namespace RehabCenter.Infrastructure.Data.Configurations;

/// <summary>
/// Конфигурация для сущности ClinicalDocument
/// Включает оптимизированные индексы для JSONB и полнотекстового поиска
/// 
/// ПРИМЕЧАНИЕ: Таблица ClinicalDocuments партиционирована по годам (ExaminationDate) для оптимизации:
/// - Быстрый поиск по датам (partition pruning)
/// - Эффективное удаление старых данных (drop partition вместо DELETE)
/// - Улучшенная производительность запросов по времени
/// 
/// Партиции создаются автоматически через SQL миграцию (PartitionClinicalDocumentsByYear.sql).
/// EF Core не поддерживает партиции напрямую, поэтому партиционирование управляется через SQL скрипты.
/// </summary>
public class ClinicalDocumentConfiguration : IEntityTypeConfiguration<ClinicalDocument>
{
    public void Configure(EntityTypeBuilder<ClinicalDocument> builder)
    {
        // Схема
        // ПРИМЕЧАНИЕ: Таблица может быть партиционирована по ExaminationDate
        // Партиции создаются через SQL миграцию, EF Core работает с таблицей как обычно
        builder.ToTable("ClinicalDocuments", "clinical");

        // Обязательные поля
        builder.Property(d => d.EncounterId)
            .IsRequired();

        builder.Property(d => d.StaffId)
            .IsRequired();

        builder.Property(d => d.Title)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(d => d.DocumentType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(d => d.StructuredData)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(d => d.ExaminationDate)
            .IsRequired();

        // Ограничения длины
        builder.Property(d => d.PrimaryDiagnosisICD10)
            .HasMaxLength(10);

        builder.Property(d => d.PrimaryDiagnosisDescription)
            .HasMaxLength(500);

        builder.Property(d => d.DigitalSignature)
            .HasMaxLength(512);

        // TemplateType для Smart Templates
        builder.Property(d => d.TemplateType)
            .HasMaxLength(50);

        // Индексы для обычных колонок (для быстрой фильтрации и аналитики)
        builder.HasIndex(d => d.EncounterId)
            .HasDatabaseName("IX_ClinicalDocuments_EncounterId");

        builder.HasIndex(d => d.StaffId)
            .HasDatabaseName("IX_ClinicalDocuments_StaffId");

        builder.HasIndex(d => d.ExaminationDate)
            .HasDatabaseName("IX_ClinicalDocuments_ExaminationDate");

        builder.HasIndex(d => d.PrimaryDiagnosisICD10)
            .HasDatabaseName("IX_ClinicalDocuments_PrimaryDiagnosisICD10")
            .HasFilter("\"primary_diagnosis_icd10\" IS NOT NULL");

        builder.HasIndex(d => new { d.ExaminationDate, d.PrimaryDiagnosisICD10 })
            .HasDatabaseName("IX_ClinicalDocuments_ExaminationDate_Diagnosis");

        builder.HasIndex(d => new { d.BloodPressureSystolic, d.HeartRate, d.Temperature })
            .HasDatabaseName("IX_ClinicalDocuments_VitalSigns")
            .HasFilter("\"blood_pressure_systolic\" IS NOT NULL");

        builder.HasIndex(d => d.IsSigned)
            .HasDatabaseName("IX_ClinicalDocuments_IsSigned");

        builder.HasIndex(d => new { d.IsCurrentVersion, d.EncounterId })
            .HasDatabaseName("IX_ClinicalDocuments_CurrentVersion_Encounter");

        // JSONB индекс (GIN) для поиска по структурированным данным
        builder.HasIndex(d => d.StructuredData)
            .HasMethod("gin")
            .HasOperators("jsonb_path_ops")
            .HasDatabaseName("IX_ClinicalDocuments_StructuredData_gin");

        // Полнотекстовый поиск (GIN) по текстовому содержимому
        // Примечание: Индекс создается через SQL миграцию, так как EF Core не поддерживает напрямую

        // Связи
        builder.HasOne(d => d.Encounter)
            .WithMany(e => e.Documents)
            .HasForeignKey(d => d.EncounterId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(d => d.Staff)
            .WithMany()
            .HasForeignKey(d => d.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(d => d.Template)
            .WithMany()
            .HasForeignKey(d => d.TemplateId)
            .OnDelete(DeleteBehavior.SetNull);

        // V4.0: Связь с шаблоном умных осмотров
        builder.HasOne(d => d.DocTemplate)
            .WithMany(t => t.Documents)
            .HasForeignKey(d => d.DocTemplateId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(d => d.SignedByStaff)
            .WithMany()
            .HasForeignKey(d => d.SignedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Версионирование
        builder.HasOne(d => d.PreviousVersion)
            .WithMany(d => d.Versions)
            .HasForeignKey(d => d.PreviousVersionId)
            .OnDelete(DeleteBehavior.Restrict);

        // RowVersion для optimistic concurrency
        // Для PostgreSQL используем bytea с генерацией по умолчанию
        // IsRowVersion() работает только для SQL Server, для PostgreSQL нужен другой подход
        builder.Property(d => d.RowVersion)
            .HasColumnType("bytea")
            .HasDefaultValueSql("gen_random_bytes(8)")
            .ValueGeneratedOnAdd()
            .IsRequired()
            .IsConcurrencyToken();

        // Исключаем Embedding из маппинга, если колонка не существует в БД
        // Embedding используется для векторного поиска (pgvector), но колонка может отсутствовать
        // Если нужно использовать Embedding, примените миграцию AddVectorColumnToClinicalDocuments.sql
        builder.Ignore(d => d.Embedding);
    }
}

