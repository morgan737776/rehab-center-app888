# scripts/fast-rebuild.ps1
# Скрипт быстрой пересборки API с оптимизациями

param(
    [switch]$Optimized = $false,
    [switch]$NoCache = $false,
    [int]$WaitTimeout = 60
)

Write-Host "`n🚀 Fast API rebuild..." -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# Используем BuildKit для ускорения
$env:DOCKER_BUILDKIT = "1"
$env:COMPOSE_DOCKER_CLI_BUILD = "1"

# Определяем Dockerfile
$dockerfile = if ($Optimized) {
    "Dockerfile.api.optimized"
} else {
    "Dockerfile.dev"
}

Write-Host "📋 Using Dockerfile: $dockerfile" -ForegroundColor Cyan

# Останавливаем API
Write-Host "`n1️⃣ Stopping API container..." -ForegroundColor Yellow
docker stop rehabcenter-api 2>&1 | Out-Null

# Сборка с кэшированием
Write-Host "`n2️⃣ Building API with optimizations..." -ForegroundColor Yellow
$buildArgs = @(
    "build"
)

if ($NoCache) {
    $buildArgs += "--no-cache"
    Write-Host "   ⚠️  Building without cache (slower but clean)" -ForegroundColor Yellow
}

$buildArgs += @(
    "--cache-from", "mcr.microsoft.com/dotnet/sdk:8.0",
    "--cache-from", "mcr.microsoft.com/dotnet/aspnet:8.0-alpine",
    "api"
)

docker-compose $buildArgs 2>&1 | Select-Object -Last 15

if ($LASTEXITCODE -ne 0) {
    Write-Host "`n❌ Build failed!" -ForegroundColor Red
    exit 1
}

# Запуск
Write-Host "`n3️⃣ Starting API container..." -ForegroundColor Yellow
docker-compose up -d api 2>&1 | Out-Null

# Проверка готовности
Write-Host "`n4️⃣ Waiting for API to be ready..." -ForegroundColor Yellow
$maxAttempts = [math]::Floor($WaitTimeout / 2)
$attempt = 0
$apiReady = $false

while ($attempt -lt $maxAttempts) {
    try {
        $response = Invoke-WebRequest -Uri "http://localhost:5000/health" -Method Get -TimeoutSec 2 -UseBasicParsing -ErrorAction Stop
        if ($response.StatusCode -eq 200) {
            $responseBody = $response.Content | ConvertFrom-Json
            if ($responseBody.status -eq "Healthy" -or $responseBody.Status -eq "Healthy") {
                Write-Host "`n✅ API started successfully in $($attempt * 2) seconds!" -ForegroundColor Green
                $apiReady = $true
                break
            }
        }
    } catch {
        # API еще не готов
    }
    
    $attempt++
    Write-Host "." -NoNewline -ForegroundColor Gray
    Start-Sleep -Seconds 2
}

if (-not $apiReady) {
    Write-Host "`n⚠️  API did not become ready within $WaitTimeout seconds" -ForegroundColor Yellow
    Write-Host "   Checking logs..." -ForegroundColor Yellow
    docker logs rehabcenter-api --tail 20 2>&1
    exit 1
}

Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
Write-Host "✅ Fast rebuild completed!" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

Write-Host "💡 Usage tips:" -ForegroundColor Cyan
Write-Host "   • For optimized build: .\scripts\fast-rebuild.ps1 -Optimized" -ForegroundColor White
Write-Host "   • For clean build: .\scripts\fast-rebuild.ps1 -NoCache" -ForegroundColor White
Write-Host "   • For both: .\scripts\fast-rebuild.ps1 -Optimized -NoCache`n" -ForegroundColor White


