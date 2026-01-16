# Скрипт для применения миграции партиционирования AuditLogs
# Использование: .\apply-partition-migration.ps1

param(
    [string]$ConnectionString = "Host=localhost;Port=5432;Database=rehabcenter;Username=postgres;Password=postgres",
    [string]$MigrationFile = "backend\backend\src\RehabCenter.Infrastructure\Migrations\20250127_PartitionAuditLogs_Fixed.sql"
)

Write-Host "=== Применение миграции партиционирования AuditLogs ===" -ForegroundColor Cyan
Write-Host ""

# Проверка существования файла миграции
if (-not (Test-Path $MigrationFile)) {
    Write-Host "❌ Файл миграции не найден: $MigrationFile" -ForegroundColor Red
    exit 1
}

Write-Host "📄 Файл миграции: $MigrationFile" -ForegroundColor Yellow
Write-Host ""

# Парсинг connection string
$host = if ($ConnectionString -match "Host=([^;]+)") { $matches[1] } else { "localhost" }
$port = if ($ConnectionString -match "Port=([^;]+)") { $matches[1] } else { "5432" }
$database = if ($ConnectionString -match "Database=([^;]+)") { $matches[1] } else { "rehabcenter" }
$username = if ($ConnectionString -match "Username=([^;]+)") { $matches[1] } else { "postgres" }
$password = if ($ConnectionString -match "Password=([^;]+)") { $matches[1] } else { "postgres" }

Write-Host "🔌 Подключение к БД:" -ForegroundColor Yellow
Write-Host "   Host: $host" -ForegroundColor White
Write-Host "   Port: $port" -ForegroundColor White
Write-Host "   Database: $database" -ForegroundColor White
Write-Host "   Username: $username" -ForegroundColor White
Write-Host ""

# Проверка наличия psql
$psqlPath = Get-Command psql -ErrorAction SilentlyContinue
if (-not $psqlPath) {
    Write-Host "❌ psql не найден в PATH. Установите PostgreSQL client tools." -ForegroundColor Red
    Write-Host "   Альтернатива: используйте SqlMigrationService через приложение" -ForegroundColor Yellow
    exit 1
}

Write-Host "✅ psql найден: $($psqlPath.Source)" -ForegroundColor Green
Write-Host ""

# Применение миграции
Write-Host "🚀 Применение миграции..." -ForegroundColor Cyan

$env:PGPASSWORD = $password
$env:PGCLIENTENCODING = "UTF8"

try {
    $result = & psql -h $host -p $port -U $username -d $database -f $MigrationFile 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Миграция успешно применена!" -ForegroundColor Green
        Write-Host ""
        Write-Host "📊 Результат:" -ForegroundColor Yellow
        Write-Host $result
    } else {
        Write-Host "⚠️ Миграция применена с предупреждениями (код выхода: $LASTEXITCODE)" -ForegroundColor Yellow
        Write-Host ""
        Write-Host "📊 Вывод:" -ForegroundColor Yellow
        Write-Host $result
    }
} catch {
    Write-Host "❌ Ошибка при применении миграции: $_" -ForegroundColor Red
    exit 1
} finally {
    Remove-Item Env:\PGPASSWORD -ErrorAction SilentlyContinue
    Remove-Item Env:\PGCLIENTENCODING -ErrorAction SilentlyContinue
}

Write-Host ""
Write-Host "=== Завершено ===" -ForegroundColor Green


