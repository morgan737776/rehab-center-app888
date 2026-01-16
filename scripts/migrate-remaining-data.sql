-- Миграция остальных данных (пациенты, персонал, записи, документы)
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- Миграция пациентов (только основные поля, которые точно есть)
INSERT INTO patient.patients (
    id, first_name, last_name, middle_name, date_of_birth, gender, snils,
    phone, email, address, created_at, is_emk_synced, legal_capacity_status, row_version, is_deleted
)
SELECT 
    "Id", "FirstName", "LastName", COALESCE("MiddleName", ''), 
    COALESCE("DateOfBirth", '1900-01-01'::date), COALESCE("Gender", 0), 
    CASE 
        WHEN "SNILS" IS NULL OR "SNILS" = '' THEN NULL
        WHEN REGEXP_REPLACE("SNILS", '[^0-9]', '', 'g') ~ '^[0-9]{11}$' 
        THEN REGEXP_REPLACE("SNILS", '[^0-9]', '', 'g')
        ELSE NULL 
    END,
    COALESCE("Phone", ''), "Email", "Address", COALESCE("CreatedAt", NOW()),
    false, 0, '\x00'::bytea, false -- row_version (пустой bytea), is_deleted
FROM dblink('old_db',
    'SELECT "Id", "FirstName", "LastName", "MiddleName", "DateOfBirth", "Gender", "SNILS",
     "Phone", "Email", "Address", "CreatedAt"
     FROM public."Patients"')
    AS t("Id" uuid, "FirstName" text, "LastName" text, "MiddleName" text,
         "DateOfBirth" date, "Gender" int, "SNILS" text, "Phone" text,
         "Email" text, "Address" text, "CreatedAt" timestamptz)
ON CONFLICT (id) DO NOTHING;

-- Миграция персонала (с обязательными полями)
INSERT INTO staff.staff (
    id, user_id, first_name, last_name, middle_name, position,
    date_of_birth, gender, phone, email, address,
    hire_date, is_active, exclude_from_schedule, is_deleted, created_at
)
SELECT 
    "Id", "UserId", "FirstName", "LastName", COALESCE("MiddleName", ''), 
    COALESCE("Position", 'Unknown'),
    COALESCE("DateOfBirth", '1900-01-01'::date), COALESCE("Gender", 0),
    COALESCE("Phone", ''), 
    CASE 
        WHEN "Email" IS NOT NULL AND "Email" ~ '^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$' 
             AND "Email" !~ '_deleted_' 
        THEN REGEXP_REPLACE("Email", '_deleted_\d+.*$', '') 
        ELSE NULL 
    END,
    "Address",
    COALESCE("HireDate", NOW()), 
    COALESCE("IsActive", true),
    false, false, COALESCE("CreatedAt", NOW())
FROM dblink('old_db',
    'SELECT "Id", "UserId", "FirstName", "LastName", "MiddleName", "Position",
     "DateOfBirth", "Gender", "Phone", "Email", "Address", "HireDate", "IsActive", "CreatedAt"
     FROM public."Staff"
     WHERE "Email" IS NULL OR ("Email" ~ ''^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,}$'' AND "Email" !~ ''_deleted_'')')
    AS t("Id" uuid, "UserId" uuid, "FirstName" text, "LastName" text, "MiddleName" text,
         "Position" text, "DateOfBirth" date, "Gender" int, "Phone" text,
         "Email" text, "Address" text, "HireDate" timestamptz, "IsActive" boolean, "CreatedAt" timestamptz)
ON CONFLICT (id) DO NOTHING;

SELECT dblink_disconnect('old_db');

-- Проверка результатов
SELECT 'Patients: ' || COUNT(*)::text FROM patient.patients
UNION ALL SELECT 'Staff: ' || COUNT(*)::text FROM staff.staff;

