-- V4.0: Structured Clinical Data - ClinicalObservations and RehabScaleAssessments
-- Дата: 2025-01-27

-- Создание таблицы ClinicalObservations
CREATE TABLE IF NOT EXISTS "ClinicalObservations" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "EncounterId" UUID NOT NULL,
    "Category" VARCHAR(50) NOT NULL,
    "Code" VARCHAR(100) NOT NULL,
    "DisplayName" VARCHAR(200),
    "Value" JSONB NOT NULL DEFAULT '{}',
    "EffectiveDateTime" TIMESTAMP NOT NULL,
    "PerformerId" UUID NOT NULL,
    "Status" VARCHAR(50) DEFAULT 'final',
    "Interpretation" VARCHAR(50),
    "ReferenceRange" JSONB,
    "Metadata" JSONB,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "DeletedBy" UUID,
    CONSTRAINT "FK_ClinicalObservations_Encounters" FOREIGN KEY ("EncounterId") REFERENCES "Encounters"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ClinicalObservations_Staff" FOREIGN KEY ("PerformerId") REFERENCES "Staff"("Id") ON DELETE RESTRICT
);

-- Индексы для ClinicalObservations
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_EncounterId" ON "ClinicalObservations"("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_PerformerId" ON "ClinicalObservations"("PerformerId");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_Category" ON "ClinicalObservations"("Category");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_Code" ON "ClinicalObservations"("Code");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_EffectiveDateTime" ON "ClinicalObservations"("EffectiveDateTime");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_IsDeleted" ON "ClinicalObservations"("IsDeleted");

-- GIN индекс для JSONB полей
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_Value" ON "ClinicalObservations" USING GIN ("Value");
CREATE INDEX IF NOT EXISTS "IX_ClinicalObservations_ReferenceRange" ON "ClinicalObservations" USING GIN ("ReferenceRange");

-- Создание таблицы RehabScaleAssessments
CREATE TABLE IF NOT EXISTS "RehabScaleAssessments" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "EncounterId" UUID NOT NULL,
    "ScaleType" VARCHAR(50) NOT NULL,
    "TotalScore" INTEGER NOT NULL,
    "MaxScore" INTEGER,
    "Details" JSONB NOT NULL DEFAULT '{}',
    "Interpretation" VARCHAR(200),
    "AssessmentDate" TIMESTAMP NOT NULL,
    "AssessorId" UUID NOT NULL,
    "Comments" VARCHAR(1000),
    "PreviousAssessmentId" UUID,
    "ScoreChange" INTEGER,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedBy" UUID,
    "UpdatedBy" UUID,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "DeletedBy" UUID,
    CONSTRAINT "FK_RehabScaleAssessments_Encounters" FOREIGN KEY ("EncounterId") REFERENCES "Encounters"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_RehabScaleAssessments_Staff" FOREIGN KEY ("AssessorId") REFERENCES "Staff"("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_RehabScaleAssessments_Previous" FOREIGN KEY ("PreviousAssessmentId") REFERENCES "RehabScaleAssessments"("Id") ON DELETE SET NULL
);

-- Индексы для RehabScaleAssessments
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_EncounterId" ON "RehabScaleAssessments"("EncounterId");
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_AssessorId" ON "RehabScaleAssessments"("AssessorId");
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_ScaleType" ON "RehabScaleAssessments"("ScaleType");
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_AssessmentDate" ON "RehabScaleAssessments"("AssessmentDate");
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_PreviousAssessmentId" ON "RehabScaleAssessments"("PreviousAssessmentId");
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_IsDeleted" ON "RehabScaleAssessments"("IsDeleted");

-- GIN индекс для JSONB поля Details
CREATE INDEX IF NOT EXISTS "IX_RehabScaleAssessments_Details" ON "RehabScaleAssessments" USING GIN ("Details");

-- Добавление поля Details в ClinicalOrders (если еще не существует)
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'ClinicalOrders' AND column_name = 'Details'
    ) THEN
        ALTER TABLE "ClinicalOrders" ADD COLUMN "Details" JSONB;
    END IF;
END $$;

-- Добавление поля TemplateType в ClinicalDocuments (если еще не существует)
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM information_schema.columns 
        WHERE table_name = 'ClinicalDocuments' AND column_name = 'TemplateType'
    ) THEN
        ALTER TABLE "ClinicalDocuments" ADD COLUMN "TemplateType" VARCHAR(50);
    END IF;
END $$;

-- Комментарии к таблицам
COMMENT ON TABLE "ClinicalObservations" IS 'V4.0: Клинические наблюдения (аналог FHIR Observation) для структурированных данных';
COMMENT ON TABLE "RehabScaleAssessments" IS 'V4.0: Оценки по шкалам реабилитации (Barthel, Rankin, Rivermead, и т.д.)';
COMMENT ON COLUMN "ClinicalOrders"."Details" IS 'V4.0: Детальные назначения для всех типов (лекарства, ЛФК, диета)';
COMMENT ON COLUMN "ClinicalDocuments"."TemplateType" IS 'V4.0: Тип шаблона для Smart Templates (InitialAssessment, ProgressNote, DischargeSummary)';







