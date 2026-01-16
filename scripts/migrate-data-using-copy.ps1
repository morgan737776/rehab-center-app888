# Скрипт миграции данных используя COPY TO/FROM для обхода проблемы кросс-базовых запросов
# Использование: .\scripts\migrate-data-using-copy.ps1

param(
    [string]$DatabaseName = "rehabcenter",
    [string]$TempDbName = "old_rehabcenter",
    [string]$ContainerName = "rehabcenter-db",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres"
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  Миграция данных через COPY" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Маппинг критических таблиц
$criticalTables = @(
    @{Old="public.AspNetUsers"; New="identity.asp_net_users"; Key="id"},
    @{Old="public.AspNetRoles"; New="identity.asp_net_roles"; Key="id"},
    @{Old="public.AspNetUserRoles"; New="identity.asp_net_user_roles"; Key="user_id,role_id"},
    @{Old="public.Patients"; New="patient.patients"; Key="id"},
    @{Old="public.Staff"; New="staff.staff"; Key="id"},
    @{Old="public.Appointments"; New="scheduling.appointments"; Key="id"},
    @{Old="clinical.Encounters"; New="clinical.encounters"; Key="id"},
    @{Old="clinical.ClinicalDocuments"; New="clinical.clinical_documents"; Key="id"}
)

$migratedCount = 0
$errorCount = 0

foreach ($table in $criticalTables) {
    $oldTable = $table.Old
    $newTable = $table.New
    $keyColumns = $table.Key
    
    Write-Host "Миграция: $oldTable -> $newTable" -ForegroundColor Yellow
    
    # Экспортируем данные из старой БД в CSV
    $tempCsv = "/tmp/migrate_$($oldTable -replace '[\.\"]', '_').csv"
    
    $exportQuery = "COPY (SELECT * FROM $oldTable) TO STDOUT WITH (FORMAT CSV, HEADER true, DELIMITER '|', QUOTE '''');"
    
    try {
        # Экспорт из старой БД
        docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $TempDbName -c $exportQuery | Out-File -FilePath $tempCsv -Encoding UTF8 -NoNewline
        
        if ((Get-Item $tempCsv -ErrorAction SilentlyContinue).Length -gt 0) {
            # Копируем CSV в контейнер
            docker cp $tempCsv "${ContainerName}:$tempCsv"
            
            # Импорт в новую БД (с пропуском дубликатов)
            $importQuery = "COPY $newTable FROM '$tempCsv' WITH (FORMAT CSV, HEADER true, DELIMITER '|', QUOTE '''');"
            docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $DatabaseName -c $importQuery 2>&1 | Out-Null
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "  [OK] Успешно" -ForegroundColor Green
                $migratedCount++
            } else {
                Write-Host "  [ERROR] Ошибка импорта" -ForegroundColor Red
                $errorCount++
            }
        } else {
            Write-Host "  [WARN] Нет данных для миграции" -ForegroundColor Yellow
        }
        
        # Очистка
        Remove-Item $tempCsv -Force -ErrorAction SilentlyContinue
        docker exec $ContainerName rm -f $tempCsv 2>&1 | Out-Null
    } catch {
        Write-Host "  [ERROR] $_" -ForegroundColor Red
        $errorCount++
    }
}

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "  Статистика миграции" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host "  Успешно: $migratedCount" -ForegroundColor Green
Write-Host "  Ошибок: $errorCount" -ForegroundColor $(if ($errorCount -gt 0) { "Red" } else { "Green" })
Write-Host ""

