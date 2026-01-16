# МАСТЕР-СКРИПТ: Полное восстановление всех данных из старого бэкапа
# Автоматически выполняет все этапы миграции
# Использование: .\scripts\restore-all-data.ps1

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupFile = "backend\backend\src\RehabCenter.API\backups\rehabcenter_backup_20251211_132058.tar.gz",
    
    [switch]$SkipConfirmation
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  МАСТЕР-СКРИПТ: ПОЛНОЕ ВОССТАНОВЛЕНИЕ" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if (-not $SkipConfirmation) {
    Write-Host "Этот скрипт выполнит ПОЛНУЮ миграцию всех данных:" -ForegroundColor Yellow
    Write-Host "  1. Извлечет SQL дамп из бэкапа" -ForegroundColor White
    Write-Host "  2. Восстановит старую БД во временную (old_rehabcenter)" -ForegroundColor White
    Write-Host "  3. Мигрирует ВСЕ данные в новую структуру" -ForegroundColor White
    Write-Host "  4. Преобразует PascalCase → snake_case и схемы" -ForegroundColor White
    Write-Host ""
    Write-Host "[WARNING] ВНИМАНИЕ: Это займет время и может изменить данные в БД!" -ForegroundColor Red
    Write-Host ""
    $confirm = Read-Host "Продолжить? (Y/N)"
    if ($confirm -ne "Y" -and $confirm -ne "y") {
        Write-Host "Отменено" -ForegroundColor Yellow
        exit 0
    }
}

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptDir

# Шаг 1: Создание временной БД
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "ШАГ 1/3: Подготовка временной БД" -ForegroundColor Cyan
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$step1Script = Join-Path $scriptDir "migrate-data-from-old-backup.ps1"
if (Test-Path $step1Script) {
    if ($SkipConfirmation) {
        & $step1Script -BackupFile $BackupFile
    } else {
        & $step1Script -BackupFile $BackupFile
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[ERROR] Ошибка на шаге 1. Прерывание." -ForegroundColor Red
        exit 1
    }
} else {
    Write-Host "[ERROR] Скрипт migrate-data-from-old-backup.ps1 не найден!" -ForegroundColor Red
    exit 1
}

# Шаг 2: Миграция критических данных
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "ШАГ 2/3: Миграция критических данных" -ForegroundColor Cyan
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$step2Script = Join-Path $scriptDir "restore-critical-data.ps1"
if (Test-Path $step2Script) {
    if ($SkipConfirmation) {
        & $step2Script -SkipConfirmation
    } else {
        & $step2Script
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "WARNING: Предупреждение на шаге 2 (критические данные). Продолжаем..." -ForegroundColor Yellow
    }
} else {
    Write-Host "[WARNING] Скрипт restore-critical-data.ps1 не найден. Пропуск..." -ForegroundColor Yellow
}

# Шаг 3: Полная миграция всех данных
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "ШАГ 3/3: Полная миграция ВСЕХ данных" -ForegroundColor Cyan
Write-Host "════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

$step3Script = Join-Path $scriptDir "restore-all-data-complete.ps1"
if (Test-Path $step3Script) {
    if ($SkipConfirmation) {
        & $step3Script -SkipConfirmation
    } else {
        & $step3Script
    }
    if ($LASTEXITCODE -ne 0) {
        Write-Host "[WARNING] Миграция завершена с предупреждениями. Проверьте логи." -ForegroundColor Yellow
    }
} else {
    Write-Host "[ERROR] Скрипт restore-all-data-complete.ps1 не найден!" -ForegroundColor Red
    exit 1
}

# Финальная проверка
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "ФИНАЛЬНАЯ ПРОВЕРКА" -ForegroundColor Green
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host ""

Write-Host "Проверка основных таблиц..." -ForegroundColor Yellow
$checkQuery = 'SELECT ''Users'' as entity, COUNT(*)::text as count FROM identity.asp_net_users UNION ALL SELECT ''Roles'', COUNT(*)::text FROM identity.asp_net_roles UNION ALL SELECT ''Patients'', COUNT(*)::text FROM patient.patients UNION ALL SELECT ''Staff'', COUNT(*)::text FROM staff.staff UNION ALL SELECT ''Appointments'', COUNT(*)::text FROM scheduling.appointments UNION ALL SELECT ''RehabCourses'', COUNT(*)::text FROM rehab.rehabilitation_courses;'

$results = docker exec -e PGPASSWORD=postgres rehabcenter-db psql -U postgres -d rehabcenter -t -c $checkQuery
Write-Host ""
Write-Host "Results:" -ForegroundColor Cyan
$results | Where-Object { $_ -match '\S' } | ForEach-Object {
    $line = $_.Trim()
    if ($line -match '(.+)\s+\|\s+(.+)') {
        $entity = $matches[1].Trim()
        $count = $matches[2].Trim()
        $icon = if ([int]$count -gt 0) { "[OK]" } else { "[WARN]" }
        $color = if ([int]$count -gt 0) { "Green" } else { "Yellow" }
        Write-Host "  $icon $entity : $count" -ForegroundColor $color
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "  [OK] ВОССТАНОВЛЕНИЕ ЗАВЕРШЕНО!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "Рекомендации:" -ForegroundColor Yellow
Write-Host "  1. Перезапустите API: docker-compose restart api" -ForegroundColor White
Write-Host "  2. Проверьте данные в веб-интерфейсе" -ForegroundColor White  
Write-Host "  3. Удалите временную БД после проверки:" -ForegroundColor White
Write-Host "     docker exec rehabcenter-db psql -U postgres -d postgres -c `"DROP DATABASE old_rehabcenter;`"" -ForegroundColor Gray
Write-Host ""

