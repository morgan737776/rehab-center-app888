-- Миграция только пользователей (без транзакции, чтобы сохранить успешные записи)
SELECT dblink_connect('old_db', 'dbname=old_rehabcenter user=postgres password=postgres');

-- Миграция пользователей
INSERT INTO identity.asp_net_users (
    id, email, normalized_email, email_confirmed, password_hash, security_stamp,
    concurrency_stamp, phone_number, phone_number_confirmed,
    two_factor_enabled, lockout_end, lockout_enabled, access_failed_count,
    first_name, last_name, middle_name, created_at, is_active, is_hidden
)
SELECT 
    "Id", 
    "Email", 
    UPPER("Email"),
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

SELECT dblink_disconnect('old_db');

SELECT 'Users migrated: ' || COUNT(*)::text FROM identity.asp_net_users;

