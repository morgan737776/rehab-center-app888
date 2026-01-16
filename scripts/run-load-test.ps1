# run-load-test.ps1
param(
    [switch]$WithMonitoring,
    [int]$Users = 100
)

Write-Host "🚀 Starting RehabCenter Load Test" -ForegroundColor Cyan

# Проверка здоровья системы
Write-Host "Checking system health..." -ForegroundColor Yellow
try {
    $healthCheck = Invoke-WebRequest -Uri "http://localhost:5000/health" -UseBasicParsing -ErrorAction SilentlyContinue
} catch {
    try {
        $healthCheck = Invoke-WebRequest -Uri "http://localhost:5000/api/dashboard/stats" -UseBasicParsing -ErrorAction SilentlyContinue
    } catch {
        Write-Host "❌ API is not healthy! Please ensure the API is running on http://localhost:5000" -ForegroundColor Red
        exit 1
    }
}
Write-Host "✓ API is healthy" -ForegroundColor Green

# Создание директории для результатов
if (-not (Test-Path "load-test-results")) {
    New-Item -ItemType Directory -Path "load-test-results" | Out-Null
}

# Проверка наличия K6
$k6Installed = Get-Command k6 -ErrorAction SilentlyContinue
if (-not $k6Installed) {
    Write-Host "K6 is not installed. Attempting to install..." -ForegroundColor Yellow
    
    # Попытка установки через winget
    try {
        winget install k6
        Write-Host "✓ K6 installed successfully" -ForegroundColor Green
    } catch {
        Write-Host "❌ Failed to install K6 automatically. Please install manually:" -ForegroundColor Red
        Write-Host "   winget install k6" -ForegroundColor Yellow
        Write-Host "   Or download from: https://k6.io/docs/getting-started/installation/" -ForegroundColor Yellow
        exit 1
    }
}

# Запуск мониторинга (опционально)
if ($WithMonitoring) {
    Write-Host "Starting monitoring stack..." -ForegroundColor Yellow
    docker-compose -f docker-compose.monitoring.yml up -d
    
    Write-Host "Waiting for InfluxDB to be ready..." -ForegroundColor Yellow
    Start-Sleep -Seconds 10
    
    # Запуск K6 с выводом в InfluxDB
    Write-Host "Running K6 load test with InfluxDB output..." -ForegroundColor Cyan
    k6 run `
        --out influxdb=http://admin:admin123@localhost:8086/k6 `
        --summary-export=load-test-results/summary.json `
        k6-scripts/rehabcenter-load-test.js
} else {
    # Запуск K6 локально
    Write-Host "Running K6 load test..." -ForegroundColor Cyan
    k6 run `
        --summary-export=load-test-results/summary.json `
        k6-scripts/rehabcenter-load-test.js
}

# Генерация отчета
if (Test-Path "load-test-results/summary.json") {
    Write-Host "Generating report..." -ForegroundColor Yellow
    
    if (Get-Command node -ErrorAction SilentlyContinue) {
        node scripts/analyze-results.js load-test-results/summary.json | Out-File -FilePath load-test-results/report.txt -Encoding utf8
    }
    
    Write-Host "✅ Load test completed!" -ForegroundColor Green
    Write-Host "Results saved to:" -ForegroundColor Cyan
    Write-Host "  - load-test-results/summary.json"
    Write-Host "  - load-test-results/summary.html"
    if (Test-Path "load-test-results/report.txt") {
        Write-Host "  - load-test-results/report.txt"
        
        Write-Host "`n=== Quick Report ===" -ForegroundColor Cyan
        Get-Content load-test-results/report.txt
    }
} else {
    Write-Host "❌ Failed to generate results" -ForegroundColor Red
    exit 1
}

