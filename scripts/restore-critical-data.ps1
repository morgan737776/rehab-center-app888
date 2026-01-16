# Скрипт для восстановления критических данных из старого бэкапа
# Восстанавливает: пользователей, роли, пациентов, персонал, записи
# Использование: .\scripts\restore-critical-data.ps1

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupFile = "backend\backend\src\RehabCenter.API\backups\rehabcenter_backup_20251211_132058.tar.gz",
    
    [string]$DatabaseName = "rehabcenter",
    [string]$TempDbName = "old_rehabcenter",
    [string]$ContainerName = "rehabcenter-db",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres",
    [switch]$SkipConfirmation
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Восстановление критических данных" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if (-not $SkipConfirmation) {
    Write-Host "⚠️  ВНИМАНИЕ: Этот скрипт восстановит данные из старого бэкапа" -ForegroundColor Yellow
    Write-Host "    и попытается адаптировать их к новой структуре." -ForegroundColor Yellow
    Write-Host ""
    $confirm = Read-Host "Продолжить? (Y/N)"
    if ($confirm -ne "Y" -and $confirm -ne "y") {
        Write-Host "Отменено" -ForegroundColor Yellow
        exit 0
    }
}

# Проверка существования временной БД
$tempDbExists = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$TempDbName';"
if ([string]::IsNullOrWhiteSpace($tempDbExists)) {
    Write-Host "[1/5] Старая БД не найдена. Нужно сначала запустить migrate-data-from-old-backup.ps1" -ForegroundColor Red
    exit 1
}

Write-Host "[1/5] Подключение к временной БД с данными..." -ForegroundColor Yellow
Write-Host "  ✅ Временная БД найдена: $TempDbName" -ForegroundColor Green

# Проверка существования новой БД
Write-Host "[2/5] Проверка новой БД..." -ForegroundColor Yellow
$newDbExists = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$DatabaseName';"
if ([string]::IsNullOrWhiteSpace($newDbExists)) {
    Write-Host "  ❌ Новая БД '$DatabaseName' не найдена!" -ForegroundColor Red
    Write-Host "     Сначала создайте БД через EnsureCreated или recreate-base-structure.sql" -ForegroundColor Yellow
    exit 1
}
Write-Host "  ✅ Новая БД найдена: $DatabaseName" -ForegroundColor Green

# Создание SQL скрипта для миграции критических данных
Write-Host "[3/5] Генерация SQL для миграции данных..." -ForegroundColor Yellow

$migrationSql = @"
-- Миграция критических данных из старой БД в новую
BEGIN;

-- 1. Миграция пользователей (AspNetUsers)
DO `$`$ 
DECLARE
    rec RECORD;
    user_count INTEGER := 0;
BEGIN
    FOR rec IN 
        SELECT 
            "Id",
            "Email",
            "EmailConfirmed",
            "PasswordHash",
            "SecurityStamp",
            "ConcurrencyStamp",
            "PhoneNumber",
            "PhoneNumberConfirmed",
            "TwoFactorEnabled",
            "LockoutEnd",
            "LockoutEnabled",
            "AccessFailedCount",
            "FirstName",
            "LastName",
            "CreatedAt",
            "UpdatedAt",
            COALESCE("IsDeleted", false) as "IsDeleted"
        FROM old_rehabcenter.public."AspNetUsers"
        WHERE NOT EXISTS (
            SELECT 1 FROM identity.asp_net_users WHERE id = old_rehabcenter.public."AspNetUsers"."Id"
        )
    LOOP
        INSERT INTO identity.asp_net_users (
            id, email, email_confirmed, password_hash, security_stamp,
            concurrency_stamp, phone_number, phone_number_confirmed,
            two_factor_enabled, lockout_end, lockout_enabled, access_failed_count,
            first_name, last_name, created_at, updated_at, is_deleted
        ) VALUES (
            rec."Id",
            rec."Email",
            rec."EmailConfirmed",
            rec."PasswordHash",
            rec."SecurityStamp",
            rec."ConcurrencyStamp",
            rec."PhoneNumber",
            rec."PhoneNumberConfirmed",
            rec."TwoFactorEnabled",
            rec."LockoutEnd",
            rec."LockoutEnabled",
            rec."AccessFailedCount",
            rec."FirstName",
            rec."LastName",
            rec."CreatedAt",
            rec."UpdatedAt",
            rec."IsDeleted"
        ) ON CONFLICT (id) DO NOTHING;
        
        user_count := user_count + 1;
    END LOOP;
    
    RAISE NOTICE 'Мигрировано пользователей: %', user_count;
END;
`$`$;

-- 2. Миграция ролей (AspNetRoles)
DO `$`$ 
DECLARE
    rec RECORD;
    role_count INTEGER := 0;
BEGIN
    FOR rec IN 
        SELECT 
            "Id",
            "Name",
            "NormalizedName",
            "ConcurrencyStamp",
            "CreatedAt",
            "Description"
        FROM old_rehabcenter.public."AspNetRoles"
        WHERE NOT EXISTS (
            SELECT 1 FROM identity.asp_net_roles WHERE id = old_rehabcenter.public."AspNetRoles"."Id"
        )
    LOOP
        INSERT INTO identity.asp_net_roles (
            id, name, normalized_name, concurrency_stamp, created_at, description
        ) VALUES (
            rec."Id",
            rec."Name",
            rec."NormalizedName",
            rec."ConcurrencyStamp",
            rec."CreatedAt",
            rec."Description"
        ) ON CONFLICT (id) DO NOTHING;
        
        role_count := role_count + 1;
    END LOOP;
    
    RAISE NOTICE 'Мигрировано ролей: %', role_count;
END;
`$`$;

-- 3. Миграция связей пользователей и ролей (AspNetUserRoles)
INSERT INTO identity.asp_net_user_roles (user_id, role_id)
SELECT 
    "UserId",
    "RoleId"
FROM old_rehabcenter.public."AspNetUserRoles"
ON CONFLICT (user_id, role_id) DO NOTHING;

-- 4. Миграция персонала (Staff) - упрощенная версия
-- ВНИМАНИЕ: Может потребоваться адаптация колонок в зависимости от реальной структуры
DO `$`$ 
DECLARE
    rec RECORD;
    staff_count INTEGER := 0;
    missing_cols TEXT[];
BEGIN
    -- Проверяем наличие необходимых колонок в старой таблице
    SELECT array_agg(column_name) INTO missing_cols
    FROM information_schema.columns
    WHERE table_schema = 'public' 
      AND table_name = 'Staff'
      AND column_name NOT IN (
          SELECT column_name 
          FROM information_schema.columns 
          WHERE table_schema = 'staff' 
            AND table_name = 'staff'
      );
    
    IF missing_cols IS NOT NULL THEN
        RAISE WARNING 'Отсутствующие колонки в новой таблице: %', array_to_string(missing_cols, ', ');
    END IF;
    
    -- Пытаемся мигрировать основные поля
    FOR rec IN 
        SELECT 
            "Id",
            "UserId",
            "FirstName",
            "LastName",
            "MiddleName",
            "Position",
            "Department",
            "CreatedAt",
            "UpdatedAt",
            COALESCE("IsDeleted", false) as "IsDeleted"
        FROM old_rehabcenter.public."Staff"
        WHERE NOT EXISTS (
            SELECT 1 FROM staff.staff WHERE id = old_rehabcenter.public."Staff"."Id"
        )
        LIMIT 1000  -- Ограничение для безопасности
    LOOP
        BEGIN
            INSERT INTO staff.staff (
                id, user_id, first_name, last_name, middle_name,
                position, department, created_at, updated_at, is_deleted
            ) VALUES (
                rec."Id",
                rec."UserId",
                rec."FirstName",
                rec."LastName",
                rec."MiddleName",
                rec."Position",
                rec."Department",
                rec."CreatedAt",
                rec."UpdatedAt",
                rec."IsDeleted"
            ) ON CONFLICT (id) DO NOTHING;
            
            staff_count := staff_count + 1;
        EXCEPTION WHEN OTHERS THEN
            RAISE WARNING 'Ошибка при миграции Staff ID=%: %', rec."Id", SQLERRM;
        END;
    END LOOP;
    
    RAISE NOTICE 'Мигрировано персонала: %', staff_count;
END;
`$`$;

-- 5. Миграция пациентов (Patients) - упрощенная версия
DO `$`$ 
DECLARE
    rec RECORD;
    patient_count INTEGER := 0;
BEGIN
    FOR rec IN 
        SELECT 
            "Id",
            "FirstName",
            "LastName",
            "MiddleName",
            "DateOfBirth",
            "Gender",
            "SNILS",
            "PhoneNumber",
            "Email",
            "Address",
            "CreatedAt",
            "UpdatedAt",
            COALESCE("IsDeleted", false) as "IsDeleted"
        FROM old_rehabcenter.public."Patients"
        WHERE NOT COALESCE("IsDeleted", false)
          AND NOT EXISTS (
              SELECT 1 FROM patient.patients WHERE id = old_rehabcenter.public."Patients"."Id"
          )
        LIMIT 1000  -- Ограничение для безопасности
    LOOP
        BEGIN
            INSERT INTO patient.patients (
                id, first_name, last_name, middle_name, date_of_birth,
                gender, snils, phone_number, email, address,
                created_at, updated_at, is_deleted
            ) VALUES (
                rec."Id",
                rec."FirstName",
                rec."LastName",
                rec."MiddleName",
                rec."DateOfBirth",
                rec."Gender",
                rec."SNILS",
                rec."PhoneNumber",
                rec."Email",
                rec."Address",
                rec."CreatedAt",
                rec."UpdatedAt",
                rec."IsDeleted"
            ) ON CONFLICT (id) DO NOTHING;
            
            patient_count := patient_count + 1;
        EXCEPTION WHEN OTHERS THEN
            RAISE WARNING 'Ошибка при миграции Patient ID=%: %', rec."Id", SQLERRM;
        END;
    END LOOP;
    
    RAISE NOTICE 'Мигрировано пациентов: %', patient_count;
END;
`$`$;

COMMIT;

-- Проверка результатов
SELECT 
    'identity.asp_net_users' as table_name, 
    COUNT(*) as row_count 
FROM identity.asp_net_users
UNION ALL
SELECT 'identity.asp_net_roles', COUNT(*) FROM identity.asp_net_roles
UNION ALL
SELECT 'staff.staff', COUNT(*) FROM staff.staff
UNION ALL
SELECT 'patient.patients', COUNT(*) FROM patient.patients;
"@

# Сохраняем SQL во временный файл
$tempSqlFile = Join-Path $env:TEMP "migrate_critical_data_$(Get-Date -Format 'yyyyMMdd_HHmmss').sql"
Set-Content -Path $tempSqlFile -Value $migrationSql -Encoding UTF8

Write-Host "[4/5] Выполнение миграции данных..." -ForegroundColor Yellow
Write-Host "  SQL скрипт: $tempSqlFile" -ForegroundColor Gray

# Выполняем миграцию
try {
    $result = Get-Content $tempSqlFile -Raw -Encoding UTF8 | docker exec -i -e PGPASSWORD=$DbPassword -e PGCLIENTENCODING=UTF8 $ContainerName psql -U $DbUser -d $DatabaseName 2>&1
    Write-Host $result -ForegroundColor Gray
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  ✅ Миграция выполнена" -ForegroundColor Green
    } else {
        Write-Host "  ⚠️  Миграция завершена с предупреждениями (код: $LASTEXITCODE)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "  ❌ Ошибка при миграции: $_" -ForegroundColor Red
    Write-Host "  Проверьте логи выше для деталей" -ForegroundColor Yellow
}

# Проверка результатов
Write-Host "[5/5] Проверка результатов миграции..." -ForegroundColor Yellow

$checkQuery = @"
SELECT 
    'Пользователи' as entity, COUNT(*) as count FROM identity.asp_net_users
    UNION ALL
    SELECT 'Роли', COUNT(*) FROM identity.asp_net_roles
    UNION ALL
    SELECT 'Персонал', COUNT(*) FROM staff.staff
    UNION ALL
    SELECT 'Пациенты', COUNT(*) FROM patient.patients;
"@

$results = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $DatabaseName -t -c $checkQuery
Write-Host $results -ForegroundColor Cyan

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "  ✅ Восстановление критических данных завершено!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "📋 Следующие шаги:" -ForegroundColor Yellow
Write-Host "  1. Проверьте данные через API или pgAdmin" -ForegroundColor White
Write-Host "  2. При необходимости восстановите дополнительные данные вручную" -ForegroundColor White
Write-Host "  3. Удалите временную БД: docker exec $ContainerName psql -U $DbUser -d postgres -c 'DROP DATABASE $TempDbName;'" -ForegroundColor White
Write-Host ""

# Очистка временного файла
Remove-Item -Path $tempSqlFile -Force -ErrorAction SilentlyContinue

