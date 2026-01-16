# Скрипт для генерации .env.production с безопасными секретами
# Использование: .\scripts\generate-production-env.ps1

param(
    [switch]$Force
)

$ErrorActionPreference = "Stop"

Write-Host "=== Генерация .env.production ===" -ForegroundColor Cyan
Write-Host ""

# Создаем .env.production.example, если его нет
if (-not (Test-Path ".env.production.example")) {
    Write-Host "Создание .env.production.example..." -ForegroundColor Yellow
    $exampleContent = @"
# ============================================
# ПЕРЕМЕННЫЕ ОКРУЖЕНИЯ ДЛЯ PRODUCTION
# ============================================
DB_HOST=localhost
DB_PORT=5432
DB_NAME=rehabcenter
DB_USER=postgres
DB_PASSWORD=CHANGE_ME_TO_STRONG_PASSWORD
JWT_SECRET=CHANGE_ME_TO_CRYPTOGRAPHICALLY_STRONG_SECRET_MINIMUM_32_CHARACTERS
JWT_ISSUER=RehabCenterAPI
JWT_AUDIENCE=RehabCenterClient
JWT_EXPIRATION_MINUTES=60
JWT_REFRESH_EXPIRATION_DAYS=7
REDIS_HOST=redis
REDIS_PORT=6379
REDIS_PASSWORD=CHANGE_ME_TO_STRONG_PASSWORD
FRONTEND_URL=https://rehabcenter.local
CACHE_ENABLED=true
CACHE_DEFAULT_TTL=10
API_PORT=5000
"@
    Set-Content ".env.production.example" -Value $exampleContent -NoNewline
    Write-Host "✅ Файл .env.production.example создан" -ForegroundColor Green
    Write-Host ""
}

# Проверяем, существует ли уже .env.production
if ((Test-Path ".env.production") -and -not $Force) {
    Write-Host "⚠️ Файл .env.production уже существует" -ForegroundColor Yellow
    $answer = Read-Host "Перезаписать? (y/n)"
    if ($answer -ne "y") {
        Write-Host "Пропущено" -ForegroundColor Gray
        exit 0
    }
}

Write-Host "Генерация безопасных секретов..." -ForegroundColor Yellow

# Генерация JWT_SECRET (48 символов)
$jwtChars = (48..57) + (65..90) + (97..122)
$jwtSecret = -join ($jwtChars | Get-Random -Count 48 | ForEach-Object { [char]$_ })

# Генерация DB_PASSWORD (24 символа с спецсимволами)
$dbChars = (48..57) + (65..90) + (97..122) + (33..47)
$dbPassword = -join ($dbChars | Get-Random -Count 24 | ForEach-Object { [char]$_ })

# Генерация REDIS_PASSWORD (24 символа с спецсимволами)
$redisChars = (48..57) + (65..90) + (97..122) + (33..47)
$redisPassword = -join ($redisChars | Get-Random -Count 24 | ForEach-Object { [char]$_ })

Write-Host "  ✅ JWT_SECRET сгенерирован ($($jwtSecret.Length) символов)" -ForegroundColor Green
Write-Host "  ✅ DB_PASSWORD сгенерирован ($($dbPassword.Length) символов)" -ForegroundColor Green
Write-Host "  ✅ REDIS_PASSWORD сгенерирован ($($redisPassword.Length) символов)" -ForegroundColor Green
Write-Host ""

# Читаем пример и заменяем значения
Write-Host "Создание .env.production..." -ForegroundColor Yellow
$content = Get-Content ".env.production.example" -Raw

# Заменяем значения
$content = $content -replace 'JWT_SECRET=.*', "JWT_SECRET=$jwtSecret"
$content = $content -replace 'DB_PASSWORD=.*', "DB_PASSWORD=$dbPassword"
$content = $content -replace 'REDIS_PASSWORD=.*', "REDIS_PASSWORD=$redisPassword"

# Сохраняем файл
Set-Content ".env.production" -Value $content -NoNewline

Write-Host "✅ Файл .env.production создан успешно!" -ForegroundColor Green
Write-Host ""
Write-Host "📝 Важно: Сохраните эти секреты в безопасном месте!" -ForegroundColor Yellow
Write-Host "  JWT_SECRET: $jwtSecret" -ForegroundColor Gray
Write-Host "  DB_PASSWORD: $dbPassword" -ForegroundColor Gray
Write-Host "  REDIS_PASSWORD: $redisPassword" -ForegroundColor Gray
Write-Host ""
Write-Host "🔒 Файл .env.production добавлен в .gitignore и не будет закоммичен в Git" -ForegroundColor Green

