-- МОДУЛЬ 5: Создание таблицы PatientConsents для гранулярного управления согласиями
-- Дата: 2025-01-27

CREATE TABLE IF NOT EXISTS public."PatientConsents" (
    "Id" uuid NOT NULL DEFAULT gen_random_uuid(),
    "PatientId" uuid NOT NULL,
    "ConsentType" character varying(50) NOT NULL,
    "Scope" jsonb NOT NULL DEFAULT '{}',
    "ConsentDate" timestamp with time zone NOT NULL,
    "ExpiresAt" timestamp with time zone,
    "IsActive" boolean NOT NULL DEFAULT true,
    "RevokedAt" timestamp with time zone,
    "RevocationReason" character varying(1000),
    "ConsentMethod" character varying(50),
    "IpAddress" character varying(50),
    "UserAgent" character varying(500),
    "DigitalSignature" text,
    "ConsentDocumentVersion" character varying(50),
    "Metadata" jsonb,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
    "UpdatedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone,
    CONSTRAINT "PK_PatientConsents" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PatientConsents_Patients_PatientId" FOREIGN KEY ("PatientId") 
        REFERENCES public."Patients" ("Id") ON DELETE CASCADE
);

-- Индексы
CREATE INDEX IF NOT EXISTS "IX_PatientConsents_PatientId" 
ON public."PatientConsents" ("PatientId") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_PatientConsents_ConsentType" 
ON public."PatientConsents" ("ConsentType") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_PatientConsents_IsActive" 
ON public."PatientConsents" ("IsActive") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_PatientConsents_ConsentDate" 
ON public."PatientConsents" ("ConsentDate") 
WHERE "IsDeleted" = false;

CREATE INDEX IF NOT EXISTS "IX_PatientConsents_ExpiresAt" 
ON public."PatientConsents" ("ExpiresAt") 
WHERE "IsDeleted" = false AND "ExpiresAt" IS NOT NULL;

-- GIN индекс для быстрого поиска по Scope (JSONB)
CREATE INDEX IF NOT EXISTS "IX_PatientConsents_Scope" 
ON public."PatientConsents" USING gin ("Scope") 
WHERE "IsDeleted" = false;

-- Композитный индекс для активных согласий пациента
CREATE INDEX IF NOT EXISTS "IX_PatientConsents_PatientId_IsActive_ConsentType" 
ON public."PatientConsents" ("PatientId", "IsActive", "ConsentType") 
WHERE "IsDeleted" = false;

-- Комментарии
COMMENT ON TABLE public."PatientConsents" IS 'Согласия пациентов на обработку персональных данных (152-ФЗ, GDPR). МОДУЛЬ 5';
COMMENT ON COLUMN public."PatientConsents"."ConsentType" IS 'Тип согласия: MedicalTreatment, DataProcessing, DataSharing, Research, Marketing, EMKIntegration, Insurance';
COMMENT ON COLUMN public."PatientConsents"."Scope" IS 'Scope согласия (JSONB): детализация разрешенных действий (read, write, share, export, etc.)';
COMMENT ON COLUMN public."PatientConsents"."IsActive" IS 'Активно ли согласие (не отозвано и не истекло)';
COMMENT ON COLUMN public."PatientConsents"."ExpiresAt" IS 'Дата истечения согласия (null = бессрочное)';





