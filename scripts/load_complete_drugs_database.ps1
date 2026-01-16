# Скрипт для загрузки ПОЛНОГО перечня лекарственных препаратов
# Включает русские и латинские названия, МНН, полную информацию и взаимодействия
# Дата: 2025-01-20

Write-Host "Загрузка полного перечня лекарств..." -ForegroundColor Green

# Путь к SQL файлу
$sqlFile = "backend/backend/src/RehabCenter.Infrastructure/Migrations/20250120_SeedCompleteDrugsDatabase.sql"

# Проверка существования файла
if (-not (Test-Path $sqlFile)) {
    Write-Host "Файл $sqlFile не найден. Создайте его сначала." -ForegroundColor Red
    exit 1
}

# Загрузка SQL скрипта в базу данных
Write-Host "Выполнение SQL скрипта..." -ForegroundColor Yellow
Get-Content $sqlFile -Encoding UTF8 | docker-compose exec -T db psql -U postgres -d rehabcenter

if ($LASTEXITCODE -eq 0) {
    Write-Host "✅ Лекарства успешно загружены!" -ForegroundColor Green
    
    # Проверка количества загруженных препаратов
    Write-Host "`nПроверка загруженных данных..." -ForegroundColor Yellow
    docker-compose exec -T db psql -U postgres -d rehabcenter -c 'SELECT COUNT(*) as total_drugs FROM "Drugs" WHERE "IsDeleted" = false;'
    docker-compose exec -T db psql -U postgres -d rehabcenter -c 'SELECT COUNT(*) as total_interactions FROM "DrugInteractions" WHERE "IsDeleted" = false;'
} else {
    Write-Host "❌ Ошибка при загрузке лекарств!" -ForegroundColor Red
    exit 1
}

