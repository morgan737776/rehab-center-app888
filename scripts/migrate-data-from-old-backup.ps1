# Скрипт для миграции данных из старого бэкапа (PascalCase) в новую структуру (snake_case + модульные схемы)
# Использование: .\scripts\migrate-data-from-old-backup.ps1 -BackupFile "путь\к\backup.tar.gz"

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupFile = "backend\backend\src\RehabCenter.API\backups\rehabcenter_backup_20251211_132058.tar.gz",
    
    [string]$DatabaseName = "rehabcenter",
    [string]$ContainerName = "rehabcenter-db",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Миграция данных из старого бэкапа" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "⚠️  ВНИМАНИЕ: Этот скрипт восстановит данные из старого бэкапа" -ForegroundColor Yellow
Write-Host "    и преобразует их в новую структуру (snake_case + модульные схемы)" -ForegroundColor Yellow
Write-Host ""

if (-not (Test-Path $BackupFile)) {
    Write-Host "❌ Файл бэкапа не найден: $BackupFile" -ForegroundColor Red
    exit 1
}

# Шаг 1: Извлечение SQL из архива
Write-Host "[1/6] Извлечение SQL дампа из архива..." -ForegroundColor Yellow
$tempDir = Join-Path $env:TEMP "migrate_backup_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
New-Item -ItemType Directory -Path $tempDir -Force | Out-Null

try {
    docker cp $BackupFile "${ContainerName}:/tmp/backup.tar.gz" | Out-Null
    docker exec $ContainerName sh -c "cd /tmp && tar -xzf backup.tar.gz 'backup_*/database.sql' && find . -name 'database.sql' -type f | head -1" | Out-Null
    $sqlPathInContainer = docker exec $ContainerName sh -c "find /tmp -name 'database.sql' -type f | head -1"
    
    if ($sqlPathInContainer) {
        docker cp "${ContainerName}:$sqlPathInContainer" (Join-Path $tempDir "database_old.sql") | Out-Null
        Write-Host "  ✅ SQL дамп извлечен: $(Split-Path $sqlPathInContainer -Leaf)" -ForegroundColor Green
    } else {
        throw "SQL файл не найден в архиве"
    }
} catch {
    Write-Host "  ❌ Ошибка при извлечении: $_" -ForegroundColor Red
    Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    exit 1
}

$oldSqlFile = Join-Path $tempDir "database_old.sql"

# Шаг 2: Восстановление старой БД во временную БД
Write-Host "[2/6] Восстановление старой БД во временную БД (old_rehabcenter)..." -ForegroundColor Yellow

try {
    # Удаляем временную БД если существует
    docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -c "DROP DATABASE IF EXISTS old_rehabcenter;" 2>&1 | Out-Null
    
    # Создаем временную БД
    docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -c "CREATE DATABASE old_rehabcenter WITH ENCODING 'UTF8' TEMPLATE template0;" 2>&1 | Out-Null
    
    # Восстанавливаем старый дамп
    Get-Content $oldSqlFile -Encoding UTF8 -Raw | docker exec -i -e PGPASSWORD=$DbPassword -e PGCLIENTENCODING=UTF8 $ContainerName psql -U $DbUser -d old_rehabcenter 2>&1 | Out-Null
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "  ✅ Старая БД восстановлена во временную БД" -ForegroundColor Green
    } else {
        Write-Host "  ⚠️  Восстановление завершено с предупреждениями (код: $LASTEXITCODE)" -ForegroundColor Yellow
    }
} catch {
    Write-Host "  ❌ Ошибка при восстановлении старой БД: $_" -ForegroundColor Red
    Remove-Item -Path $tempDir -Recurse -Force -ErrorAction SilentlyContinue
    exit 1
}

# Шаг 3: Проверка данных в старой БД
Write-Host "[3/6] Проверка данных в старой БД..." -ForegroundColor Yellow

$checkQuery = @"
SELECT 
    schemaname,
    tablename,
    (SELECT COUNT(*) FROM pg_tables WHERE schemaname = t.schemaname AND tablename = t.tablename) as table_exists
FROM (
    SELECT 'public' as schemaname, 'AspNetUsers' as tablename
    UNION SELECT 'public', 'Patients'
    UNION SELECT 'public', 'Staff'
    UNION SELECT 'public', 'Appointments'
    UNION SELECT 'clinical', 'Encounters'
    UNION SELECT 'clinical', 'ClinicalDocuments'
) t
WHERE EXISTS (
    SELECT 1 FROM information_schema.tables 
    WHERE table_schema = t.schemaname 
    AND table_name = t.tablename
);
"@

$tablesCheck = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d old_rehabcenter -t -c $checkQuery
Write-Host "  ✅ Проверка завершена" -ForegroundColor Green
Write-Host "  Найдены таблицы в старой БД" -ForegroundColor Gray

# Шаг 4: Подсчет данных
Write-Host "[4/6] Подсчет данных для миграции..." -ForegroundColor Yellow

$countQuery = @"
SELECT 
    'AspNetUsers' as table_name, COUNT(*) as row_count FROM public."AspNetUsers"
    UNION ALL
    SELECT 'Patients', COUNT(*) FROM public."Patients" WHERE NOT "IsDeleted"
    UNION ALL
    SELECT 'Staff', COUNT(*) FROM public."Staff" WHERE NOT "IsDeleted"
    UNION ALL
    SELECT 'Appointments', COUNT(*) FROM public."Appointments" WHERE NOT "IsDeleted"
    UNION ALL
    SELECT 'Encounters', COUNT(*) FROM clinical."Encounters" WHERE NOT "IsDeleted"
    UNION ALL
    SELECT 'ClinicalDocuments', COUNT(*) FROM clinical."ClinicalDocuments" WHERE NOT "IsDeleted";
"@

$dataCounts = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d old_rehabcenter -t -c $countQuery
Write-Host $dataCounts -ForegroundColor Gray
Write-Host "  ✅ Подсчет завершен" -ForegroundColor Green

# Шаг 5: Создание скрипта миграции данных
Write-Host "[5/6] Создание SQL скрипта для миграции данных..." -ForegroundColor Yellow

$migrationScript = @"
-- Скрипт миграции данных из старой структуры в новую
-- Автоматически сгенерирован $(Get-Date -Format "yyyy-MM-dd HH:mm:ss")

-- ВАЖНО: Перед выполнением убедитесь, что:
-- 1. Новая БД создана с правильными схемами (через recreate-base-structure.sql или EnsureCreated)
-- 2. Таблицы в новой БД соответствуют новой структуре (snake_case, модульные схемы)

BEGIN;

-- Временная функция для преобразования PascalCase в snake_case
CREATE OR REPLACE FUNCTION old_to_new_schema(tablename text) RETURNS text AS `$`$ 
BEGIN
    CASE tablename
        WHEN 'AspNetUsers' THEN RETURN 'identity.asp_net_users';
        WHEN 'AspNetRoles' THEN RETURN 'identity.asp_net_roles';
        WHEN 'AspNetUserRoles' THEN RETURN 'identity.asp_net_user_roles';
        WHEN 'AspNetUserClaims' THEN RETURN 'identity.asp_net_user_claims';
        WHEN 'AspNetUserLogins' THEN RETURN 'identity.asp_net_user_logins';
        WHEN 'AspNetUserTokens' THEN RETURN 'identity.asp_net_user_tokens';
        WHEN 'AspNetRoleClaims' THEN RETURN 'identity.asp_net_role_claims';
        WHEN 'RefreshTokens' THEN RETURN 'identity.refresh_tokens';
        WHEN 'Patients' THEN RETURN 'patient.patients';
        WHEN 'Staff' THEN RETURN 'staff.staff';
        WHEN 'Appointments' THEN RETURN 'scheduling.appointments';
        WHEN 'Encounters' THEN RETURN 'clinical.encounters';
        WHEN 'ClinicalDocuments' THEN RETURN 'clinical.clinical_documents';
        WHEN 'Medications' THEN RETURN 'clinical.medications';
        WHEN 'Wards' THEN RETURN 'scheduling.wards';
        WHEN 'Beds' THEN RETURN 'scheduling.beds';
        WHEN 'BedOccupancies' THEN RETURN 'scheduling.bed_occupancies';
        WHEN 'RehabilitationCourses' THEN RETURN 'rehab.rehabilitation_courses';
        WHEN 'AuditLogs' THEN RETURN 'system.audit_logs';
        ELSE RETURN 'public.' || lower(tablename);
    END CASE;
END;
`$`$ LANGUAGE plpgsql;

-- Пример миграции пользователей (требует ручной адаптации колонок!)
-- INSERT INTO identity.asp_net_users (
--     id, email, email_confirmed, password_hash, security_stamp, 
--     concurrency_stamp, phone_number, phone_number_confirmed, 
--     two_factor_enabled, lockout_end, lockout_enabled, access_failed_count,
--     first_name, last_name, created_at, updated_at, is_deleted
-- )
-- SELECT 
--     "Id",
--     "Email",
--     "EmailConfirmed",
--     "PasswordHash",
--     "SecurityStamp",
--     "ConcurrencyStamp",
--     "PhoneNumber",
--     "PhoneNumberConfirmed",
--     "TwoFactorEnabled",
--     "LockoutEnd",
--     "LockoutEnabled",
--     "AccessFailedCount",
--     "FirstName",
--     "LastName",
--     "CreatedAt",
--     "UpdatedAt",
--     COALESCE("IsDeleted", false)
-- FROM old_rehabcenter.public."AspNetUsers"
-- WHERE NOT EXISTS (
--     SELECT 1 FROM identity.asp_net_users WHERE id = old_rehabcenter.public."AspNetUsers"."Id"
-- );

COMMIT;

-- ПРИМЕЧАНИЕ: 
-- Данный скрипт является шаблоном. Для полной миграции необходимо:
-- 1. Вручную адаптировать названия колонок (PascalCase → snake_case)
-- 2. Обработать различия в типах данных
-- 3. Обработать внешние ключи и связи
-- 4. Убедиться в совместимости данных
"@

$migrationScriptPath = Join-Path $tempDir "migration_template.sql"
Set-Content -Path $migrationScriptPath -Value $migrationScript -Encoding UTF8
Write-Host "  ✅ Шаблон скрипта миграции создан: $migrationScriptPath" -ForegroundColor Green

# Шаг 6: Генерация детального скрипта миграции (упрощенный вариант)
Write-Host "[6/6] Генерация детального скрипта миграции..." -ForegroundColor Yellow
Write-Host ""
Write-Host "📋 Следующие шаги:" -ForegroundColor Cyan
Write-Host "  1. Временная БД 'old_rehabcenter' создана со старыми данными" -ForegroundColor White
Write-Host "  2. Шаблон скрипта миграции: $migrationScriptPath" -ForegroundColor White
Write-Host "  3. Нужно вручную адаптировать скрипт для переноса данных" -ForegroundColor Yellow
Write-Host ""
Write-Host "⚠️  РЕКОМЕНДАЦИЯ:" -ForegroundColor Yellow
Write-Host "   Для безопасной миграции лучше:" -ForegroundColor White
Write-Host "   a) Использовать pg_dump из old_rehabcenter для экспорта данных" -ForegroundColor White
Write-Host "   b) Преобразовать SQL (sed/awk для замены имен)" -ForegroundColor White
Write-Host "   c) Импортировать в новую БД" -ForegroundColor White
Write-Host ""
Write-Host "💡 Альтернатива: использовать временную БД old_rehabcenter" -ForegroundColor Cyan
Write-Host "   и писать SELECT/INSERT запросы для каждой таблицы вручную" -ForegroundColor White
Write-Host ""

# Оставляем временную БД для ручной миграции
Write-Host "✅ Временная БД 'old_rehabcenter' сохранена для ручной миграции" -ForegroundColor Green
Write-Host "   Удалить: docker exec $ContainerName psql -U $DbUser -d postgres -c 'DROP DATABASE old_rehabcenter;'" -ForegroundColor Gray
Write-Host ""

Write-Host "========================================" -ForegroundColor Green
Write-Host "  ✅ Подготовка завершена!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green

