# Главный скрипт для запуска всех тестов
# Выполняет комплексную проверку системы

Write-Host @"
╔══════════════════════════════════════════════════════════════╗
║     Комплексное тестирование системы RehabCenter             ║
╚══════════════════════════════════════════════════════════════╝
"@ -ForegroundColor Cyan

$testStartTime = Get-Date

# 1. Проверка API endpoints
Write-Host "`n[1/5] Проверка API endpoints..." -ForegroundColor Yellow
& "$PSScriptRoot\check_api_endpoints.ps1"
Start-Sleep -Seconds 2

# 2. Проверка базы данных
Write-Host "`n[2/5] Проверка связей в базе данных..." -ForegroundColor Yellow
& "$PSScriptRoot\check_database_relations.ps1"
Start-Sleep -Seconds 2

# 3. Проверка маршрутов фронтенда
Write-Host "`n[3/5] Проверка маршрутов фронтенда..." -ForegroundColor Yellow
& "$PSScriptRoot\check_frontend_routes.ps1"
Start-Sleep -Seconds 2

# 4. Нагрузочное тестирование (лёгкая нагрузка для начала)
Write-Host "`n[4/5] Нагрузочное тестирование API..." -ForegroundColor Yellow
Write-Host "  Параметры: 5 пользователей, 10 запросов каждый" -ForegroundColor Gray
& "$PSScriptRoot\load_test.ps1" -ConcurrentUsers 5 -RequestsPerUser 10
Start-Sleep -Seconds 2

# 5. Проверка производительности БД
Write-Host "`n[5/5] Проверка производительности БД..." -ForegroundColor Yellow
& "$PSScriptRoot\check_db_performance.ps1"
Start-Sleep -Seconds 2

$testEndTime = Get-Date
$totalDuration = ($testEndTime - $testStartTime).TotalSeconds

Write-Host @"
`n╔══════════════════════════════════════════════════════════════╗
║              Тестирование завершено                           ║
╚══════════════════════════════════════════════════════════════╝
"@ -ForegroundColor Green

Write-Host "Общее время тестирования: $([math]::Round($totalDuration, 2)) секунд" -ForegroundColor Cyan
Write-Host "`nРезультаты сохранены в файлы:" -ForegroundColor Yellow
Write-Host "  - api_test_results.json" -ForegroundColor White
Write-Host "  - database_check_results.json" -ForegroundColor White
Write-Host "  - frontend_routes_check.json" -ForegroundColor White
Write-Host "  - load_test_results.json" -ForegroundColor White
Write-Host "  - db_performance_results.json" -ForegroundColor White





