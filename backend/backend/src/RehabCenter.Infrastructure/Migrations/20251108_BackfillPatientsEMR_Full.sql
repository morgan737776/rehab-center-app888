-- Populate all EMR-related fields for demo purposes

-- Base contacts and documents
UPDATE "Patients"
SET
  "RegisteredAddress" = COALESCE("RegisteredAddress", 'г. Москва, ул. Демонстрационная, д. ' || (10 + (floor(random()*90))::int)),
  "ActualAddress"     = COALESCE("ActualAddress",     'г. Москва, ул. Демонстрационная, д. ' || (100 + (floor(random()*90))::int) || ', кв. ' || (1 + (floor(random()*200))::int)),
  "PassportSeries"    = COALESCE("PassportSeries", lpad((4000 + floor(random()*5999))::int::text, 4, '0')),
  "PassportNumber"    = COALESCE("PassportNumber", lpad((100000 + floor(random()*900000))::int::text, 6, '0')),
  "PassportIssuedBy"  = COALESCE("PassportIssuedBy", 'ОВД №' || (100 + floor(random()*900))::int),
  "PassportIssueDate" = COALESCE("PassportIssueDate", "DateOfBirth" + ((18 + floor(random()*20))::text || ' years')::interval + (floor(random()*365))::int * interval '1 day'),
  "PassportSubdivisionCode" = COALESCE("PassportSubdivisionCode", '770-' || lpad((floor(random()*999))::int::text, 3, '0')),
  "SNILS"            = COALESCE("SNILS",
                        lpad((floor(random()*999))::int::text,3,'0') || '-' ||
                        lpad((floor(random()*999))::int::text,3,'0') || '-' ||
                        lpad((floor(random()*999))::int::text,3,'0') || ' ' ||
                        lpad((floor(random()*99))::int::text,2,'0')),
  "MedicalPolicy"     = COALESCE("MedicalPolicy",
                        lpad((floor(random()*9999))::int::text,4,'0') || ' ' ||
                        lpad((floor(random()*999999))::int::text,6,'0')),
  "BloodType"         = COALESCE("BloodType",
                        CASE (floor(random()*8))::int
                          WHEN 0 THEN 'I+' WHEN 1 THEN 'I-' WHEN 2 THEN 'II+' WHEN 3 THEN 'II-'
                          WHEN 4 THEN 'III+' WHEN 5 THEN 'III-' WHEN 6 THEN 'IV+' ELSE 'IV-'
                        END),
  "Height"            = COALESCE("Height", 160 + floor(random()*35)),
  "Weight"            = COALESCE("Weight", 50 + floor(random()*40)),
  "MedicalHistory"    = COALESCE("MedicalHistory", 'Автогенерация: жалоб не предъявляет.'),
  "Allergies"         = COALESCE("Allergies", 'нет'),
  "Contraindications" = COALESCE("Contraindications", 'нет'),
  "ChronicDiseases"   = COALESCE("ChronicDiseases", 'нет'),
  "CurrentMedications"= COALESCE("CurrentMedications", 'нет'),
  "EmergencyContactName" = COALESCE("EmergencyContactName", 'Контакт ' || "LastName" || ' ' || "FirstName"),
  "EmergencyContactPhone"= COALESCE("EmergencyContactPhone", '+7-900-' || lpad((floor(random()*9999))::int::text,4,'0') || '-' || lpad((floor(random()*99))::int::text,2,'0')),
  "EmergencyContactRelation" = COALESCE("EmergencyContactRelation", 'родственник'),
  "DisabilityGroup"   = COALESCE("DisabilityGroup", (1 + floor(random()*4))::int),
  "LegalCapacityStatus" = COALESCE("LegalCapacityStatus", 0);

-- Assign incapacitated status to ~20% of patients
UPDATE "Patients"
SET "LegalCapacityStatus" = 1
WHERE random() < 0.2;

-- Fill guardian data for incapacitated only
UPDATE "Patients"
SET
  "GuardianFullName"      = COALESCE("GuardianFullName", 'Опекун ' || "LastName" || ' ' || "FirstName"),
  "GuardianRelation"      = COALESCE("GuardianRelation", 'родитель'),
  "GuardianPhone"         = COALESCE("GuardianPhone", '+7-901-' || lpad((floor(random()*9999))::int::text,4,'0') || '-' || lpad((floor(random()*99))::int::text,2,'0')),
  "GuardianPassportSeries"= COALESCE("GuardianPassportSeries", lpad((4000 + floor(random()*5999))::int::text, 4, '0')),
  "GuardianPassportNumber"= COALESCE("GuardianPassportNumber", lpad((100000 + floor(random()*900000))::int::text, 6, '0')),
  "GuardianDecisionBasis" = COALESCE("GuardianDecisionBasis", 'Решение суда №' || (10 + floor(random()*90))::int || '-О'),
  "GuardianDocumentNumber"= COALESCE("GuardianDocumentNumber", (10 + floor(random()*90))::int || '-О'),
  "GuardianDocumentDate"  = COALESCE("GuardianDocumentDate", now() - (floor(random()*365))::int * interval '1 day')
WHERE "LegalCapacityStatus" = 1;

-- Ensure guardian data cleared for capable patients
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


