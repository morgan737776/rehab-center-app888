# PowerShell скрипт для автоматического добавления 10 тестовых пациентов через SQL
# Использует правильную кодировку UTF-8

Write-Host "=== Добавление 10 тестовых пациентов через SQL ===" -ForegroundColor Cyan
Write-Host ""

$sqlFile = "backend\backend\src\RehabCenter.Infrastructure\Data\Migrations\SQL\seed_test_patients.sql"

if (-not (Test-Path $sqlFile)) {
    Write-Host "✗ Файл SQL скрипта не найден: $sqlFile" -ForegroundColor Red
    exit 1
}

Write-Host "Копирование SQL скрипта в контейнер..." -ForegroundColor Yellow
docker cp $sqlFile rehabcenter-db:/tmp/seed_test_patients.sql

if ($LASTEXITCODE -ne 0) {
    Write-Host "✗ Ошибка при копировании файла" -ForegroundColor Red
    exit 1
}

Write-Host "✓ Файл скопирован" -ForegroundColor Green
Write-Host ""
Write-Host "Выполнение SQL скрипта..." -ForegroundColor Yellow

$result = docker exec rehabcenter-db psql -U postgres -d rehabcenter -f /tmp/seed_test_patients.sql 2>&1

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "✓ SQL скрипт выполнен успешно!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Результат:" -ForegroundColor Cyan
    $result | Select-Object -Last 20
} else {
    Write-Host ""
    Write-Host "✗ Ошибка при выполнении SQL скрипта:" -ForegroundColor Red
    $result | Select-Object -Last 10
    exit 1
}

Write-Host ""
Write-Host "=== Готово ===" -ForegroundColor Cyan



