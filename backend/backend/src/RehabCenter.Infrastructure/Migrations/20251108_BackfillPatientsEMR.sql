-- Backfill EMR fields for existing patients
-- 1) Normalize empty strings to NULL for selected fields
UPDATE "Patients" SET
  "SNILS" = NULLIF(trim("SNILS"), ''),
  "MedicalPolicy" = NULLIF(trim("MedicalPolicy"), ''),
  "Phone" = NULLIF(trim("Phone"), ''),
  "Email" = NULLIF(trim("Email"), ''),
  "Address" = NULLIF(trim("Address"), ''),
  "PassportSeries" = NULLIF(trim("PassportSeries"), ''),
  "PassportNumber" = NULLIF(trim("PassportNumber"), '')
WHERE TRUE;

-- 2) Fill addresses: if registration/actual are NULL, reuse primary Address
UPDATE "Patients"
SET "RegisteredAddress" = COALESCE("RegisteredAddress", "Address"),
    "ActualAddress" = COALESCE("ActualAddress", "Address")
WHERE "RegisteredAddress" IS NULL OR "ActualAddress" IS NULL;

-- 3) Ensure LegalCapacityStatus is set (0 - Capable)
UPDATE "Patients"
SET "LegalCapacityStatus" = 0
WHERE "LegalCapacityStatus" IS NULL;

-- 4) If LegalCapacityStatus != 1 (not Incapacitated), clear guardian fields
UPDATE "Patients"
SET "GuardianFullName" = NULL,
    "GuardianRelation" = NULL,
    "GuardianPhone" = NULL,
    "GuardianPassportSeries" = NULL,
    "GuardianPassportNumber" = NULL,
    "GuardianDecisionBasis" = NULL,
    "GuardianDocumentNumber" = NULL,
    "GuardianDocumentDate" = NULL
WHERE "LegalCapacityStatus" <> 1;


