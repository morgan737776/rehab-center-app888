# Скрипт для применения индексов производительности
# Использование: .\apply-performance-indexes.ps1

Write-Host "=== Применение индексов производительности ===" -ForegroundColor Cyan

$migrationFile = "src\RehabCenter.Infrastructure\Migrations\20250115_PerformanceIndexes.sql"
$fullPath = Join-Path (Get-Location) $migrationFile

if (-not (Test-Path $fullPath)) {
    Write-Host "Файл миграции не найден: $fullPath" -ForegroundColor Red
    exit 1
}

Write-Host "Чтение файла миграции..." -ForegroundColor Yellow
$sqlContent = Get-Content $fullPath -Raw -Encoding UTF8

# Разделяем на отдельные команды
$commands = $sqlContent -split ";" | Where-Object { $_.Trim() -ne "" -and $_ -notmatch "^[\s]*--" }

$successCount = 0
$errorCount = 0

foreach ($command in $commands) {
    $command = $command.Trim()
    if ($command -match "CREATE INDEX") {
        $indexName = if ($command -match 'CREATE INDEX[^"]*"([^"]+)"') { $matches[1] } else { "unknown" }
        Write-Host "Создание индекса: $indexName..." -ForegroundColor Yellow -NoNewline
        
        try {
            # Экранируем кавычки для PowerShell
            $escapedCommand = $command -replace '"', '\"'
            $result = docker-compose exec -T db psql -U postgres -d rehabcenter -c $escapedCommand 2>&1
            
            if ($LASTEXITCODE -eq 0 -or $result -match "already exists") {
                Write-Host " OK" -ForegroundColor Green
                $successCount++
            } else {
                Write-Host " ERROR" -ForegroundColor Red
                Write-Host "  $result" -ForegroundColor Red
                $errorCount++
            }
        } catch {
            Write-Host " ERROR: $_" -ForegroundColor Red
            $errorCount++
        }
    }
}

Write-Host "`n=== Результаты ===" -ForegroundColor Cyan
Write-Host "Успешно: $successCount" -ForegroundColor Green
Write-Host "Ошибок: $errorCount" -ForegroundColor $(if ($errorCount -eq 0) { "Green" } else { "Red" })

if ($errorCount -eq 0) {
    Write-Host "`nВсе индексы успешно применены!" -ForegroundColor Green
} else {
    Write-Host "`nНекоторые индексы не были применены. Проверьте логи выше." -ForegroundColor Yellow
}

