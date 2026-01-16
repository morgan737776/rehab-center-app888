-- Migration: Extended Quality Control Module
-- Created: 2025-01-03

-- Quality Indicators Table
CREATE TABLE IF NOT EXISTS "QualityIndicators" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "Name" TEXT NOT NULL,
    "Code" TEXT NOT NULL UNIQUE,
    "Description" TEXT NOT NULL,
    "Category" TEXT NOT NULL,
    "MeasurementUnit" TEXT NOT NULL,
    "CalculationFormula" TEXT NOT NULL DEFAULT '',
    "DataSource" TEXT NOT NULL,
    "TargetValue" DECIMAL(18, 2),
    "MinimumAcceptable" DECIMAL(18, 2),
    "MaximumAcceptable" DECIMAL(18, 2),
    "HigherIsBetter" BOOLEAN NOT NULL DEFAULT TRUE,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "IsAutoCalculated" BOOLEAN NOT NULL DEFAULT FALSE,
    "EvaluationPeriodDays" INTEGER NOT NULL DEFAULT 30,
    "RegulatoryReference" TEXT,
    "QualityStandardId" UUID,
    "ResponsibleStaffId" UUID,
    "CalculationSchedule" TEXT
);

CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_Code" ON "QualityIndicators" ("Code");
CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_Category" ON "QualityIndicators" ("Category");
CREATE INDEX IF NOT EXISTS "IX_QualityIndicators_IsActive" ON "QualityIndicators" ("IsActive");

-- Quality Indicator Thresholds Table
CREATE TABLE IF NOT EXISTS "QualityIndicatorThresholds" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "QualityIndicatorId" UUID NOT NULL,
    "Name" TEXT NOT NULL,
    "MinValue" DECIMAL(18, 2),
    "MaxValue" DECIMAL(18, 2),
    "TargetValue" DECIMAL(18, 2),
    "ValidFrom" TIMESTAMP,
    "ValidTo" TIMESTAMP,
    CONSTRAINT "FK_QualityIndicatorThresholds_QualityIndicators_QualityIndicatorId" 
        FOREIGN KEY ("QualityIndicatorId") REFERENCES "QualityIndicators" ("Id") ON DELETE CASCADE
);

-- Quality Metric Values Table
CREATE TABLE IF NOT EXISTS "QualityMetricValues" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "QualityIndicatorId" UUID NOT NULL,
    "MeasurementDate" TIMESTAMP NOT NULL,
    "PeriodStart" TIMESTAMP NOT NULL,
    "PeriodEnd" TIMESTAMP NOT NULL,
    "Value" DECIMAL(18, 2) NOT NULL,
    "RawDataJson" TEXT,
    "CalculationDetails" TEXT,
    "Status" TEXT NOT NULL DEFAULT 'Calculated',
    "Assessment" TEXT,
    "CalculatedByStaffId" UUID,
    "VerifiedByStaffId" UUID,
    "VerifiedAt" TIMESTAMP,
    "Comments" TEXT,
    CONSTRAINT "FK_QualityMetricValues_QualityIndicators_QualityIndicatorId" 
        FOREIGN KEY ("QualityIndicatorId") REFERENCES "QualityIndicators" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_QualityMetricValues_QualityIndicatorId_MeasurementDate" 
    ON "QualityMetricValues" ("QualityIndicatorId", "MeasurementDate");

-- Quality Incidents Table
CREATE TABLE IF NOT EXISTS "QualityIncidents" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "IncidentNumber" TEXT NOT NULL UNIQUE,
    "Type" TEXT NOT NULL,
    "Title" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Severity" TEXT NOT NULL DEFAULT 'Medium',
    "PatientId" UUID,
    "AppointmentId" UUID,
    "CourseId" UUID,
    "StaffId" UUID,
    "IncidentDate" TIMESTAMP NOT NULL,
    "DetectedAt" TIMESTAMP,
    "RegisteredByStaffId" UUID NOT NULL,
    "Status" TEXT NOT NULL DEFAULT 'New',
    "Resolution" TEXT,
    "ResolvedAt" TIMESTAMP,
    "ResolvedByStaffId" UUID,
    "Category" TEXT,
    "RootCause" TEXT,
    "CorrectiveAction" TEXT,
    "PreventiveAction" TEXT,
    "ImprovementPlanId" UUID,
    "AttachmentsJson" TEXT
);

CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_IncidentNumber" ON "QualityIncidents" ("IncidentNumber");
CREATE INDEX IF NOT EXISTS "IX_QualityIncidents_Status_IncidentDate" 
    ON "QualityIncidents" ("Status", "IncidentDate");

-- Quality Incident Comments Table
CREATE TABLE IF NOT EXISTS "QualityIncidentComments" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "QualityIncidentId" UUID NOT NULL,
    "AuthorStaffId" UUID NOT NULL,
    "Comment" TEXT NOT NULL,
    "IsInternal" BOOLEAN NOT NULL DEFAULT TRUE,
    CONSTRAINT "FK_QualityIncidentComments_QualityIncidents_QualityIncidentId" 
        FOREIGN KEY ("QualityIncidentId") REFERENCES "QualityIncidents" ("Id") ON DELETE CASCADE
);

-- Quality Incident History Table
CREATE TABLE IF NOT EXISTS "QualityIncidentHistories" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "QualityIncidentId" UUID NOT NULL,
    "Action" TEXT NOT NULL,
    "OldValue" TEXT,
    "NewValue" TEXT,
    "Description" TEXT,
    "ChangedByStaffId" UUID NOT NULL,
    "ChangedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    CONSTRAINT "FK_QualityIncidentHistories_QualityIncidents_QualityIncidentId" 
        FOREIGN KEY ("QualityIncidentId") REFERENCES "QualityIncidents" ("Id") ON DELETE CASCADE
);

-- Quality Improvement Plans Table
CREATE TABLE IF NOT EXISTS "QualityImprovementPlans" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "Goal" TEXT NOT NULL,
    "TargetIndicatorId" UUID,
    "TargetValue" DECIMAL(18, 2),
    "StartDate" TIMESTAMP NOT NULL,
    "PlannedEndDate" TIMESTAMP,
    "ActualEndDate" TIMESTAMP,
    "Status" TEXT NOT NULL DEFAULT 'Planning',
    "Progress" DECIMAL(5, 2),
    "ResponsibleStaffId" UUID NOT NULL,
    "CreatedByStaffId" UUID NOT NULL,
    "Budget" DECIMAL(18, 2),
    "ActualCost" DECIMAL(18, 2),
    "Priority" TEXT NOT NULL DEFAULT 'Medium',
    "Results" TEXT,
    "LessonsLearned" TEXT
);

CREATE INDEX IF NOT EXISTS "IX_QualityImprovementPlans_Status_StartDate" 
    ON "QualityImprovementPlans" ("Status", "StartDate");

-- Quality Improvement Actions Table
CREATE TABLE IF NOT EXISTS "QualityImprovementActions" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "ImprovementPlanId" UUID NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Order" INTEGER NOT NULL,
    "Status" TEXT NOT NULL DEFAULT 'NotStarted',
    "PlannedStartDate" TIMESTAMP,
    "PlannedEndDate" TIMESTAMP,
    "ActualStartDate" TIMESTAMP,
    "ActualEndDate" TIMESTAMP,
    "AssignedToStaffId" UUID,
    "Notes" TEXT,
    "Outcome" TEXT,
    CONSTRAINT "FK_QualityImprovementActions_QualityImprovementPlans_ImprovementPlanId" 
        FOREIGN KEY ("ImprovementPlanId") REFERENCES "QualityImprovementPlans" ("Id") ON DELETE CASCADE
);

-- Quality Standards Table
CREATE TABLE IF NOT EXISTS "QualityStandards" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "Code" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "RegulatorySource" TEXT,
    "DocumentReference" TEXT,
    "Version" TEXT NOT NULL DEFAULT '1.0',
    "ValidFrom" TIMESTAMP,
    "ValidTo" TIMESTAMP,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "Scope" TEXT NOT NULL,
    "ApplicableTo" TEXT,
    "RequirementsJson" TEXT,
    "ComplianceCriteria" TEXT,
    "ResponsibleStaffId" UUID
);

CREATE INDEX IF NOT EXISTS "IX_QualityStandards_Code" ON "QualityStandards" ("Code");

-- Compliance Checks Table
CREATE TABLE IF NOT EXISTS "ComplianceChecks" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "QualityStandardId" UUID NOT NULL,
    "Name" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "EntityType" TEXT NOT NULL,
    "EntityId" UUID,
    "CheckDate" TIMESTAMP NOT NULL,
    "CheckedByStaffId" UUID NOT NULL,
    "Result" TEXT NOT NULL DEFAULT 'Pending',
    "Findings" TEXT,
    "Violations" TEXT,
    "Recommendations" TEXT,
    "RequiresAction" BOOLEAN NOT NULL DEFAULT FALSE,
    "ImprovementPlanId" UUID,
    "AttachmentsJson" TEXT,
    CONSTRAINT "FK_ComplianceChecks_QualityStandards_QualityStandardId" 
        FOREIGN KEY ("QualityStandardId") REFERENCES "QualityStandards" ("Id") ON DELETE RESTRICT
);

-- Patient Satisfaction Surveys Table
CREATE TABLE IF NOT EXISTS "PatientSatisfactionSurveys" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "Name" TEXT NOT NULL,
    "Description" TEXT NOT NULL,
    "Type" TEXT NOT NULL,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "Version" INTEGER NOT NULL DEFAULT 1,
    "TriggerEvent" TEXT,
    "DaysAfterEvent" INTEGER
);

-- Survey Questions Table
CREATE TABLE IF NOT EXISTS "SurveyQuestions" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "SurveyId" UUID NOT NULL,
    "Order" INTEGER NOT NULL,
    "QuestionText" TEXT NOT NULL,
    "QuestionType" TEXT NOT NULL DEFAULT 'Rating',
    "IsRequired" BOOLEAN NOT NULL DEFAULT TRUE,
    "OptionsJson" TEXT,
    CONSTRAINT "FK_SurveyQuestions_PatientSatisfactionSurveys_SurveyId" 
        FOREIGN KEY ("SurveyId") REFERENCES "PatientSatisfactionSurveys" ("Id") ON DELETE CASCADE
);

-- Survey Responses Table
CREATE TABLE IF NOT EXISTS "SurveyResponses" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "SurveyId" UUID NOT NULL,
    "PatientId" UUID NOT NULL,
    "AppointmentId" UUID,
    "CourseId" UUID,
    "SubmittedAt" TIMESTAMP NOT NULL,
    "SubmittedBy" TEXT,
    "OverallScore" DECIMAL(5, 2),
    "OverallRating" TEXT,
    "Comments" TEXT,
    "IsAnonymous" BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT "FK_SurveyResponses_PatientSatisfactionSurveys_SurveyId" 
        FOREIGN KEY ("SurveyId") REFERENCES "PatientSatisfactionSurveys" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_SurveyResponses_Patients_PatientId" 
        FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE RESTRICT
);

-- Survey Answers Table
CREATE TABLE IF NOT EXISTS "SurveyAnswers" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT NOW(),
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "ResponseId" UUID NOT NULL,
    "QuestionId" UUID NOT NULL,
    "Answer" TEXT NOT NULL,
    "Score" INTEGER,
    "TextAnswer" TEXT,
    CONSTRAINT "FK_SurveyAnswers_SurveyResponses_ResponseId" 
        FOREIGN KEY ("ResponseId") REFERENCES "SurveyResponses" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_SurveyAnswers_SurveyQuestions_QuestionId" 
        FOREIGN KEY ("QuestionId") REFERENCES "SurveyQuestions" ("Id") ON DELETE RESTRICT
);

-- Foreign Keys for Quality Indicators
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIndicators_QualityStandards_QualityStandardId') THEN
        ALTER TABLE "QualityIndicators" 
            ADD CONSTRAINT "FK_QualityIndicators_QualityStandards_QualityStandardId" 
            FOREIGN KEY ("QualityStandardId") REFERENCES "QualityStandards" ("Id") ON DELETE SET NULL;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIndicators_Staff_ResponsibleStaffId') THEN
        ALTER TABLE "QualityIndicators" 
            ADD CONSTRAINT "FK_QualityIndicators_Staff_ResponsibleStaffId" 
            FOREIGN KEY ("ResponsibleStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Foreign Keys for Quality Metric Values
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityMetricValues_Staff_CalculatedByStaffId') THEN
        ALTER TABLE "QualityMetricValues" 
            ADD CONSTRAINT "FK_QualityMetricValues_Staff_CalculatedByStaffId" 
            FOREIGN KEY ("CalculatedByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityMetricValues_Staff_VerifiedByStaffId') THEN
        ALTER TABLE "QualityMetricValues" 
            ADD CONSTRAINT "FK_QualityMetricValues_Staff_VerifiedByStaffId" 
            FOREIGN KEY ("VerifiedByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Foreign Keys for Quality Incidents
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidents_Patients_PatientId') THEN
        ALTER TABLE "QualityIncidents" 
            ADD CONSTRAINT "FK_QualityIncidents_Patients_PatientId" 
            FOREIGN KEY ("PatientId") REFERENCES "Patients" ("Id") ON DELETE SET NULL;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidents_Staff_RegisteredByStaffId') THEN
        ALTER TABLE "QualityIncidents" 
            ADD CONSTRAINT "FK_QualityIncidents_Staff_RegisteredByStaffId" 
            FOREIGN KEY ("RegisteredByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidents_Staff_ResolvedByStaffId') THEN
        ALTER TABLE "QualityIncidents" 
            ADD CONSTRAINT "FK_QualityIncidents_Staff_ResolvedByStaffId" 
            FOREIGN KEY ("ResolvedByStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidents_QualityImprovementPlans_ImprovementPlanId') THEN
        ALTER TABLE "QualityIncidents" 
            ADD CONSTRAINT "FK_QualityIncidents_QualityImprovementPlans_ImprovementPlanId" 
            FOREIGN KEY ("ImprovementPlanId") REFERENCES "QualityImprovementPlans" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Foreign Keys for Quality Incident Comments
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidentComments_Staff_AuthorStaffId') THEN
        ALTER TABLE "QualityIncidentComments" 
            ADD CONSTRAINT "FK_QualityIncidentComments_Staff_AuthorStaffId" 
            FOREIGN KEY ("AuthorStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
END $$;

-- Foreign Keys for Quality Incident History
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityIncidentHistories_Staff_ChangedByStaffId') THEN
        ALTER TABLE "QualityIncidentHistories" 
            ADD CONSTRAINT "FK_QualityIncidentHistories_Staff_ChangedByStaffId" 
            FOREIGN KEY ("ChangedByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
END $$;

-- Foreign Keys for Quality Improvement Plans
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityImprovementPlans_QualityIndicators_TargetIndicatorId') THEN
        ALTER TABLE "QualityImprovementPlans" 
            ADD CONSTRAINT "FK_QualityImprovementPlans_QualityIndicators_TargetIndicatorId" 
            FOREIGN KEY ("TargetIndicatorId") REFERENCES "QualityIndicators" ("Id") ON DELETE SET NULL;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityImprovementPlans_Staff_ResponsibleStaffId') THEN
        ALTER TABLE "QualityImprovementPlans" 
            ADD CONSTRAINT "FK_QualityImprovementPlans_Staff_ResponsibleStaffId" 
            FOREIGN KEY ("ResponsibleStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityImprovementPlans_Staff_CreatedByStaffId') THEN
        ALTER TABLE "QualityImprovementPlans" 
            ADD CONSTRAINT "FK_QualityImprovementPlans_Staff_CreatedByStaffId" 
            FOREIGN KEY ("CreatedByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
END $$;

-- Foreign Keys for Quality Improvement Actions
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityImprovementActions_Staff_AssignedToStaffId') THEN
        ALTER TABLE "QualityImprovementActions" 
            ADD CONSTRAINT "FK_QualityImprovementActions_Staff_AssignedToStaffId" 
            FOREIGN KEY ("AssignedToStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Foreign Keys for Quality Standards
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_QualityStandards_Staff_ResponsibleStaffId') THEN
        ALTER TABLE "QualityStandards" 
            ADD CONSTRAINT "FK_QualityStandards_Staff_ResponsibleStaffId" 
            FOREIGN KEY ("ResponsibleStaffId") REFERENCES "Staff" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Foreign Keys for Compliance Checks
DO $$ 
BEGIN
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_ComplianceChecks_Staff_CheckedByStaffId') THEN
        ALTER TABLE "ComplianceChecks" 
            ADD CONSTRAINT "FK_ComplianceChecks_Staff_CheckedByStaffId" 
            FOREIGN KEY ("CheckedByStaffId") REFERENCES "Staff" ("Id") ON DELETE RESTRICT;
    END IF;
    
    IF NOT EXISTS (SELECT 1 FROM pg_constraint WHERE conname = 'FK_ComplianceChecks_QualityImprovementPlans_ImprovementPlanId') THEN
        ALTER TABLE "ComplianceChecks" 
            ADD CONSTRAINT "FK_ComplianceChecks_QualityImprovementPlans_ImprovementPlanId" 
            FOREIGN KEY ("ImprovementPlanId") REFERENCES "QualityImprovementPlans" ("Id") ON DELETE SET NULL;
    END IF;
END $$;

-- Comments
COMMENT ON TABLE "QualityIndicators" IS 'Показатели качества медицинских услуг';
COMMENT ON TABLE "QualityMetricValues" IS 'Значения показателей качества за периоды';
COMMENT ON TABLE "QualityIncidents" IS 'Инциденты качества (несоответствия, жалобы)';
COMMENT ON TABLE "QualityImprovementPlans" IS 'Планы улучшения качества';
COMMENT ON TABLE "QualityStandards" IS 'Стандарты качества (нормативы, регламенты)';
COMMENT ON TABLE "ComplianceChecks" IS 'Проверки соответствия стандартам';
COMMENT ON TABLE "PatientSatisfactionSurveys" IS 'Опросы удовлетворенности пациентов';





