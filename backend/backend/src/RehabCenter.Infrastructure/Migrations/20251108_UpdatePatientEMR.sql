-- Расширение таблицы Patients дополнительными полями ЭМК
ALTER TABLE "Patients" 
    ADD COLUMN IF NOT EXISTS "RegisteredAddress" text NULL,
    ADD COLUMN IF NOT EXISTS "ActualAddress" text NULL,
    ADD COLUMN IF NOT EXISTS "PassportIssuedBy" text NULL,
    ADD COLUMN IF NOT EXISTS "PassportIssueDate" timestamp with time zone NULL,
    ADD COLUMN IF NOT EXISTS "PassportSubdivisionCode" text NULL,
    ADD COLUMN IF NOT EXISTS "DisabilityGroup" integer NULL,
    ADD COLUMN IF NOT EXISTS "LegalCapacityStatus" integer NOT NULL DEFAULT 0,
    ADD COLUMN IF NOT EXISTS "GuardianFullName" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianRelation" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianPhone" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianPassportSeries" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianPassportNumber" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianDecisionBasis" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianDocumentNumber" text NULL,
    ADD COLUMN IF NOT EXISTS "GuardianDocumentDate" timestamp with time zone NULL;


