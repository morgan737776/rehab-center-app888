-- Smart Rehab Core v4.0 - Создание таблиц для планирования реабилитации
-- Дата: 2025-01-27

-- 1. Обновление таблицы ICFCodes (добавление новых полей)
ALTER TABLE "ICFCodes" 
ADD COLUMN IF NOT EXISTS "Category" VARCHAR(1) DEFAULT '' NOT NULL,
ADD COLUMN IF NOT EXISTS "ParentCode" VARCHAR(50),
ADD COLUMN IF NOT EXISTS "Level" INTEGER DEFAULT 1 NOT NULL,
ADD COLUMN IF NOT EXISTS "IsActive" BOOLEAN DEFAULT true NOT NULL;

-- Индексы для ICFCodes
CREATE INDEX IF NOT EXISTS "IX_ICFCodes_Category" ON "ICFCodes"("Category");
CREATE INDEX IF NOT EXISTS "IX_ICFCodes_ParentCode" ON "ICFCodes"("ParentCode") WHERE "ParentCode" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_ICFCodes_Category_IsActive" ON "ICFCodes"("Category", "IsActive");

-- 2. Обновление таблицы ClinicalOrders (добавление полей для рецептов)
ALTER TABLE clinical."ClinicalOrders"
ADD COLUMN IF NOT EXISTS "RecipeNumber" VARCHAR(50),
ADD COLUMN IF NOT EXISTS "RecipeIssueDate" TIMESTAMP,
ADD COLUMN IF NOT EXISTS "RecipeIssuedByStaffId" UUID;

-- Индекс для рецептов
CREATE INDEX IF NOT EXISTS "IX_ClinicalOrders_RecipeNumber" ON clinical."ClinicalOrders"("RecipeNumber") WHERE "RecipeNumber" IS NOT NULL;

-- Внешний ключ для RecipeIssuedByStaffId
DO $$
BEGIN
    IF NOT EXISTS (
        SELECT 1 FROM pg_constraint 
        WHERE conname = 'FK_ClinicalOrders_RecipeIssuedByStaff_StaffId'
    ) THEN
        ALTER TABLE clinical."ClinicalOrders"
        ADD CONSTRAINT "FK_ClinicalOrders_RecipeIssuedByStaff_StaffId"
        FOREIGN KEY ("RecipeIssuedByStaffId") 
        REFERENCES "Staff"("Id") 
        ON DELETE SET NULL;
    END IF;
END $$;

-- 3. Создание таблицы RehabPlans
CREATE TABLE IF NOT EXISTS "RehabPlans" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "RehabilitationCourseId" UUID NOT NULL,
    "EncounterId" UUID,
    "CreatedByStaffId" UUID NOT NULL,
    "StartDate" TIMESTAMP NOT NULL,
    "PlannedEndDate" TIMESTAMP,
    "EndDate" TIMESTAMP,
    "Status" INTEGER NOT NULL DEFAULT 0,
    "Prognosis" VARCHAR(2000),
    "EffectivenessPercentage" DECIMAL(5,2),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_RehabPlans_RehabilitationCourses_RehabilitationCourseId" 
        FOREIGN KEY ("RehabilitationCourseId") 
        REFERENCES "RehabilitationCourses"("Id") 
        ON DELETE CASCADE,
    CONSTRAINT "FK_RehabPlans_Encounters_EncounterId" 
        FOREIGN KEY ("EncounterId") 
        REFERENCES clinical."Encounters"("Id") 
        ON DELETE SET NULL,
    CONSTRAINT "FK_RehabPlans_Staff_CreatedByStaffId" 
        FOREIGN KEY ("CreatedByStaffId") 
        REFERENCES "Staff"("Id") 
        ON DELETE RESTRICT
);

-- Индексы для RehabPlans
CREATE UNIQUE INDEX IF NOT EXISTS "IX_RehabPlans_RehabilitationCourseId" ON "RehabPlans"("RehabilitationCourseId");
CREATE INDEX IF NOT EXISTS "IX_RehabPlans_EncounterId" ON "RehabPlans"("EncounterId") WHERE "EncounterId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_RehabPlans_CreatedByStaffId" ON "RehabPlans"("CreatedByStaffId");
CREATE INDEX IF NOT EXISTS "IX_RehabPlans_Status" ON "RehabPlans"("Status");
CREATE INDEX IF NOT EXISTS "IX_RehabPlans_Status_StartDate" ON "RehabPlans"("Status", "StartDate");

-- 4. Создание таблицы RehabGoals
CREATE TABLE IF NOT EXISTS "RehabGoals" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "RehabPlanId" UUID NOT NULL,
    "ICFCodeId" UUID NOT NULL,
    "Type" INTEGER NOT NULL DEFAULT 0,
    "InitialValue" INTEGER NOT NULL DEFAULT 0 CHECK ("InitialValue" >= 0 AND "InitialValue" <= 4),
    "TargetValue" INTEGER NOT NULL DEFAULT 0 CHECK ("TargetValue" >= 0 AND "TargetValue" <= 4),
    "CurrentValue" INTEGER CHECK ("CurrentValue" >= 0 AND "CurrentValue" <= 4),
    "Deadline" TIMESTAMP,
    "Description" VARCHAR(1000),
    "IsAchieved" BOOLEAN NOT NULL DEFAULT false,
    "AchievedDate" TIMESTAMP,
    "ProgressMetricId" UUID,
    "SocialRequestId" UUID,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_RehabGoals_RehabPlans_RehabPlanId" 
        FOREIGN KEY ("RehabPlanId") 
        REFERENCES "RehabPlans"("Id") 
        ON DELETE CASCADE,
    CONSTRAINT "FK_RehabGoals_ICFCodes_ICFCodeId" 
        FOREIGN KEY ("ICFCodeId") 
        REFERENCES "ICFCodes"("Id") 
        ON DELETE RESTRICT,
    CONSTRAINT "FK_RehabGoals_ProgressMetrics_ProgressMetricId" 
        FOREIGN KEY ("ProgressMetricId") 
        REFERENCES "ProgressMetrics"("Id") 
        ON DELETE SET NULL
);

-- Индексы для RehabGoals
CREATE INDEX IF NOT EXISTS "IX_RehabGoals_RehabPlanId" ON "RehabGoals"("RehabPlanId");
CREATE INDEX IF NOT EXISTS "IX_RehabGoals_ICFCodeId" ON "RehabGoals"("ICFCodeId");
CREATE INDEX IF NOT EXISTS "IX_RehabGoals_ProgressMetricId" ON "RehabGoals"("ProgressMetricId") WHERE "ProgressMetricId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_RehabGoals_SocialRequestId" ON "RehabGoals"("SocialRequestId") WHERE "SocialRequestId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_RehabGoals_RehabPlanId_IsAchieved" ON "RehabGoals"("RehabPlanId", "IsAchieved");

-- 5. Создание таблицы SocialRequests
CREATE TABLE IF NOT EXISTS "SocialRequests" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "PatientId" UUID NOT NULL,
    "RehabGoalId" UUID,
    "EncounterId" UUID,
    "CreatedByStaffId" UUID NOT NULL,
    "RequestType" INTEGER NOT NULL,
    "Priority" INTEGER NOT NULL DEFAULT 1,
    "Status" INTEGER NOT NULL DEFAULT 0,
    "Description" VARCHAR(2000),
    "Justification" VARCHAR(2000),
    "Notes" VARCHAR(1000),
    "SubmittedAt" TIMESTAMP,
    "ApprovedAt" TIMESTAMP,
    "ApprovedByStaffId" UUID,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_SocialRequests_Patients_PatientId" 
        FOREIGN KEY ("PatientId") 
        REFERENCES "Patients"("Id") 
        ON DELETE RESTRICT,
    CONSTRAINT "FK_SocialRequests_RehabGoals_RehabGoalId" 
        FOREIGN KEY ("RehabGoalId") 
        REFERENCES "RehabGoals"("Id") 
        ON DELETE SET NULL,
    CONSTRAINT "FK_SocialRequests_Encounters_EncounterId" 
        FOREIGN KEY ("EncounterId") 
        REFERENCES clinical."Encounters"("Id") 
        ON DELETE SET NULL,
    CONSTRAINT "FK_SocialRequests_Staff_CreatedByStaffId" 
        FOREIGN KEY ("CreatedByStaffId") 
        REFERENCES "Staff"("Id") 
        ON DELETE RESTRICT,
    CONSTRAINT "FK_SocialRequests_Staff_ApprovedByStaffId" 
        FOREIGN KEY ("ApprovedByStaffId") 
        REFERENCES "Staff"("Id") 
        ON DELETE SET NULL
);

-- Индексы для SocialRequests
CREATE INDEX IF NOT EXISTS "IX_SocialRequests_PatientId" ON "SocialRequests"("PatientId");
CREATE UNIQUE INDEX IF NOT EXISTS "IX_SocialRequests_RehabGoalId" ON "SocialRequests"("RehabGoalId") WHERE "RehabGoalId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_SocialRequests_EncounterId" ON "SocialRequests"("EncounterId") WHERE "EncounterId" IS NOT NULL;
CREATE INDEX IF NOT EXISTS "IX_SocialRequests_CreatedByStaffId" ON "SocialRequests"("CreatedByStaffId");
CREATE INDEX IF NOT EXISTS "IX_SocialRequests_Status" ON "SocialRequests"("Status");
CREATE INDEX IF NOT EXISTS "IX_SocialRequests_Status_Priority" ON "SocialRequests"("Status", "Priority");

-- 6. Создание таблицы DiagnosisIcfLinks
CREATE TABLE IF NOT EXISTS "DiagnosisIcfLinks" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "ICD10CodeId" UUID NOT NULL,
    "ICFCodeId" UUID NOT NULL,
    "Strength" INTEGER NOT NULL DEFAULT 1,
    "ClinicalContext" VARCHAR(500),
    "UsageCount" INTEGER NOT NULL DEFAULT 0,
    "LastUsedAt" TIMESTAMP,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT false,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_DiagnosisIcfLinks_ICD10Codes_ICD10CodeId" 
        FOREIGN KEY ("ICD10CodeId") 
        REFERENCES "ICD10Codes"("Id") 
        ON DELETE RESTRICT,
    CONSTRAINT "FK_DiagnosisIcfLinks_ICFCodes_ICFCodeId" 
        FOREIGN KEY ("ICFCodeId") 
        REFERENCES "ICFCodes"("Id") 
        ON DELETE RESTRICT
);

-- Индексы для DiagnosisIcfLinks
CREATE UNIQUE INDEX IF NOT EXISTS "IX_DiagnosisIcfLinks_ICD10CodeId_ICFCodeId" ON "DiagnosisIcfLinks"("ICD10CodeId", "ICFCodeId");
CREATE INDEX IF NOT EXISTS "IX_DiagnosisIcfLinks_ICD10CodeId" ON "DiagnosisIcfLinks"("ICD10CodeId");
CREATE INDEX IF NOT EXISTS "IX_DiagnosisIcfLinks_ICFCodeId" ON "DiagnosisIcfLinks"("ICFCodeId");
CREATE INDEX IF NOT EXISTS "IX_DiagnosisIcfLinks_Strength" ON "DiagnosisIcfLinks"("Strength");
CREATE INDEX IF NOT EXISTS "IX_DiagnosisIcfLinks_ICD10CodeId_Strength" ON "DiagnosisIcfLinks"("ICD10CodeId", "Strength");

-- Комментарии к таблицам
COMMENT ON TABLE "RehabPlans" IS 'Планы реабилитации - структурированное расширение RehabilitationCourse';
COMMENT ON TABLE "RehabGoals" IS 'Цели реабилитации с использованием МКФ кодов';
COMMENT ON TABLE "SocialRequests" IS 'Социальные заявки на ТСР/услуги (могут создаваться автоматически)';
COMMENT ON TABLE "DiagnosisIcfLinks" IS 'Справочник связей между диагнозами (ICD-10) и кодами МКФ для интеллектуальных подсказок';



