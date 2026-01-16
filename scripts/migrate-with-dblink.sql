-- Миграция всех данных из old_rehabcenter в rehabcenter используя dblink
-- Выполнить: docker exec -i rehabcenter-db psql -U postgres -d rehabcenter < migrate-with-dblink.sql

BEGIN;

-- Подключаемся к старой БД
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- 1. Миграция пользователей (AspNetUsers)
INSERT INTO identity.asp_net_users (
    id, email, normalized_email, email_confirmed, password_hash, security_stamp,
    concurrency_stamp, phone_number, phone_number_confirmed,
    two_factor_enabled, lockout_end, lockout_enabled, access_failed_count,
    first_name, last_name, middle_name, created_at, is_active, is_hidden
)
SELECT 
    "Id", 
    "Email", 
    UPPER("Email"), -- normalized_email
    COALESCE("EmailConfirmed", false), 
    "PasswordHash", 
    "SecurityStamp",
    "ConcurrencyStamp", 
    "PhoneNumber", 
    COALESCE("PhoneNumberConfirmed", false),
    COALESCE("TwoFactorEnabled", false), 
    "LockoutEnd", 
    COALESCE("LockoutEnabled", false), 
    COALESCE("AccessFailedCount", 0),
    "FirstName", 
    "LastName", 
    COALESCE("MiddleName", ''), 
    COALESCE("CreatedAt", NOW()), 
    COALESCE("IsActive", true),
    false
FROM dblink('old_db', 
    'SELECT "Id", "Email", "EmailConfirmed", "PasswordHash", "SecurityStamp",
     "ConcurrencyStamp", "PhoneNumber", "PhoneNumberConfirmed", "TwoFactorEnabled",
     "LockoutEnd", "LockoutEnabled", "AccessFailedCount", "FirstName", "LastName",
     "MiddleName", "CreatedAt", "IsActive"
     FROM public."AspNetUsers"')
    AS t("Id" uuid, "Email" text, "EmailConfirmed" boolean, "PasswordHash" text,
         "SecurityStamp" text, "ConcurrencyStamp" text, "PhoneNumber" text,
         "PhoneNumberConfirmed" boolean, "TwoFactorEnabled" boolean, 
         "LockoutEnd" timestamptz, "LockoutEnabled" boolean, "AccessFailedCount" int,
         "FirstName" text, "LastName" text, "MiddleName" text, "CreatedAt" timestamptz, 
         "IsActive" boolean)
ON CONFLICT (id) DO UPDATE SET
    email = EXCLUDED.email,
    email_confirmed = EXCLUDED.email_confirmed,
    password_hash = EXCLUDED.password_hash;

-- 2. Миграция ролей (AspNetRoles)
INSERT INTO identity.asp_net_roles (id, name, normalized_name, concurrency_stamp, created_at, description)
SELECT "Id", "Name", "NormalizedName", "ConcurrencyStamp", "CreatedAt", "Description"
FROM dblink('old_db',
    'SELECT "Id", "Name", "NormalizedName", "ConcurrencyStamp", "CreatedAt", "Description"
     FROM public."AspNetRoles"')
    AS t("Id" uuid, "Name" text, "NormalizedName" text, "ConcurrencyStamp" text,
         "CreatedAt" timestamptz, "Description" text)
ON CONFLICT (id) DO NOTHING;

-- 3. Миграция связей пользователей и ролей
INSERT INTO identity.asp_net_user_roles (user_id, role_id)
SELECT "UserId", "RoleId"
FROM dblink('old_db',
    'SELECT "UserId", "RoleId" FROM public."AspNetUserRoles"')
    AS t("UserId" uuid, "RoleId" uuid)
ON CONFLICT (user_id, role_id) DO NOTHING;

-- 4. Миграция персонала (Staff) - проверяем структуру и мигрируем основные поля
-- Сначала проверим какие колонки есть в старой таблице
INSERT INTO staff.staff (
    id, user_id, first_name, last_name, middle_name, position, department, created_at
)
SELECT 
    "Id", "UserId", "FirstName", "LastName", COALESCE("MiddleName", ''), 
    "Position", "Department", COALESCE("CreatedAt", NOW())
FROM dblink('old_db',
    'SELECT "Id", "UserId", "FirstName", "LastName", "MiddleName", "Position", "Department", "CreatedAt"
     FROM public."Staff"')
    AS t("Id" uuid, "UserId" uuid, "FirstName" text, "LastName" text, "MiddleName" text,
         "Position" text, "Department" text, "CreatedAt" timestamptz)
ON CONFLICT (id) DO UPDATE SET
    first_name = EXCLUDED.first_name,
    last_name = EXCLUDED.last_name;

-- 5. Миграция пациентов (Patients) - основные поля
INSERT INTO patient.patients (
    id, first_name, last_name, middle_name, date_of_birth, gender, snils,
    phone_number, email, address, created_at
)
SELECT 
    "Id", "FirstName", "LastName", COALESCE("MiddleName", ''), "DateOfBirth", "Gender", "SNILS",
    "PhoneNumber", "Email", "Address", COALESCE("CreatedAt", NOW())
FROM dblink('old_db',
    'SELECT "Id", "FirstName", "LastName", "MiddleName", "DateOfBirth", "Gender", "SNILS",
     "PhoneNumber", "Email", "Address", "CreatedAt"
     FROM public."Patients"')
    AS t("Id" uuid, "FirstName" text, "LastName" text, "MiddleName" text,
         "DateOfBirth" date, "Gender" int, "SNILS" text, "PhoneNumber" text,
         "Email" text, "Address" text, "CreatedAt" timestamptz)
ON CONFLICT (id) DO UPDATE SET
    first_name = EXCLUDED.first_name,
    last_name = EXCLUDED.last_name;

-- Отключаемся от старой БД
SELECT dblink_disconnect('old_db');

COMMIT;

-- Проверка результатов
SELECT 'Users' as entity, COUNT(*)::text as count FROM identity.asp_net_users
UNION ALL SELECT 'Roles', COUNT(*)::text FROM identity.asp_net_roles
UNION ALL SELECT 'UserRoles', COUNT(*)::text FROM identity.asp_net_user_roles
UNION ALL SELECT 'Staff', COUNT(*)::text FROM staff.staff
UNION ALL SELECT 'Patients', COUNT(*)::text FROM patient.patients;

