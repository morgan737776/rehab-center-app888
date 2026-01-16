-- ============================================
-- МИГРАЦИЯ: Добавление управления списком проблем (Problem List Management)
-- Дата: 2025-01-27
-- Версия: RehabCenter v4.1
-- ============================================

-- 1. Добавление связи между EncounterDiagnosis и PatientDiagnosis
ALTER TABLE "clinical"."EncounterDiagnoses" 
ADD COLUMN IF NOT EXISTS "ParentDiagnosisId" UUID;

-- Индекс для быстрого поиска
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_ParentDiagnosisId" 
ON "clinical"."EncounterDiagnoses"("ParentDiagnosisId")
WHERE "ParentDiagnosisId" IS NOT NULL;

-- Внешний ключ (если нужно)
-- ALTER TABLE "clinical"."EncounterDiagnoses"
-- ADD CONSTRAINT "FK_EncounterDiagnoses_Diagnoses_ParentDiagnosisId"
-- FOREIGN KEY ("ParentDiagnosisId") REFERENCES "Diagnoses"("Id")
-- ON DELETE SET NULL;

-- 2. Добавление флага для добавления в список проблем
ALTER TABLE "clinical"."EncounterDiagnoses" 
ADD COLUMN IF NOT EXISTS "AddToProblemList" BOOLEAN NOT NULL DEFAULT FALSE;

-- Индекс для фильтрации
CREATE INDEX IF NOT EXISTS "IX_EncounterDiagnoses_AddToProblemList" 
ON "clinical"."EncounterDiagnoses"("AddToProblemList")
WHERE "AddToProblemList" = TRUE;

-- 3. Расширение таблицы Diagnoses для поддержки списка проблем
ALTER TABLE "Diagnoses" 
ADD COLUMN IF NOT EXISTS "IsChronic" BOOLEAN NOT NULL DEFAULT FALSE;

ALTER TABLE "Diagnoses" 
ADD COLUMN IF NOT EXISTS "IsActive" BOOLEAN NOT NULL DEFAULT TRUE;

ALTER TABLE "Diagnoses" 
ADD COLUMN IF NOT EXISTS "ResolvedDate" TIMESTAMP WITH TIME ZONE;

-- Индексы для активных хронических проблем
CREATE INDEX IF NOT EXISTS "IX_Diagnoses_PatientId_IsChronic_IsActive" 
ON "Diagnoses"("PatientId", "IsChronic", "IsActive")
WHERE "IsDeleted" = FALSE AND "IsChronic" = TRUE AND "IsActive" = TRUE;

CREATE INDEX IF NOT EXISTS "IX_Diagnoses_IsChronic_IsActive" 
ON "Diagnoses"("IsChronic", "IsActive")
WHERE "IsDeleted" = FALSE AND "IsChronic" = TRUE AND "IsActive" = TRUE;

-- Комментарии
COMMENT ON COLUMN "clinical"."EncounterDiagnoses"."ParentDiagnosisId" IS 'Связь с хронической проблемой из списка проблем пациента (Problem List)';
COMMENT ON COLUMN "clinical"."EncounterDiagnoses"."AddToProblemList" IS 'Флаг: добавить ли этот диагноз в список хронических проблем пациента';
COMMENT ON COLUMN "Diagnoses"."IsChronic" IS 'Является ли диагноз хронической проблемой (входит в Problem List)';
COMMENT ON COLUMN "Diagnoses"."IsActive" IS 'Активна ли проблема (не разрешена)';
COMMENT ON COLUMN "Diagnoses"."ResolvedDate" IS 'Дата разрешения проблемы (если IsActive = false)';

