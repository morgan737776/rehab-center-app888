-- Тестовая миграция одного пациента для выявления ошибок
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- Пробуем мигрировать одного пациента с минимальными полями
INSERT INTO patient.patients (
    id, first_name, last_name, middle_name, date_of_birth, gender, 
    phone, email, address, created_at, is_emk_synced, legal_capacity_status, 
    row_version, is_deleted, snils
)
SELECT 
    "Id", 
    COALESCE("FirstName", 'Unknown'), 
    COALESCE("LastName", 'Unknown'), 
    COALESCE("MiddleName", ''), 
    COALESCE("DateOfBirth", '1900-01-01'::date), 
    COALESCE("Gender", 0), 
    COALESCE("Phone", ''), 
    "Email", 
    COALESCE("Address", ''), 
    COALESCE("CreatedAt", NOW()),
    false, 
    0, 
    '\x00'::bytea, 
    false,
    CASE WHEN "SNILS" IS NULL OR "SNILS" = '' THEN NULL ELSE LEFT("SNILS", 11) END
FROM dblink('old_db',
    'SELECT "Id", "FirstName", "LastName", "MiddleName", "DateOfBirth", "Gender", 
     "SNILS", "Phone", "Email", "Address", "CreatedAt"
     FROM public."Patients"
     LIMIT 1')
    AS t("Id" uuid, "FirstName" text, "LastName" text, "MiddleName" text,
         "DateOfBirth" date, "Gender" int, "SNILS" text, "Phone" text,
         "Email" text, "Address" text, "CreatedAt" timestamptz)
ON CONFLICT (id) DO NOTHING;

SELECT dblink_disconnect('old_db');

SELECT 'Test patient count: ' || COUNT(*)::text FROM patient.patients;

