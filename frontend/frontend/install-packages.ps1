# Скрипт установки npm пакетов
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Установка npm пакетов" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Переход в директорию скрипта
Set-Location $PSScriptRoot

# Поиск npm в стандартных местах
$npmPaths = @(
    "C:\Program Files\nodejs\npm.cmd",
    "C:\Program Files (x86)\nodejs\npm.cmd",
    "$env:APPDATA\npm\npm.cmd",
    "$env:LOCALAPPDATA\Programs\nodejs\npm.cmd"
)

$npmFound = $false
$npmPath = $null

# Проверка стандартных путей
foreach ($path in $npmPaths) {
    if (Test-Path $path) {
        $npmPath = $path
        $npmFound = $true
        Write-Host "Найден npm: $path" -ForegroundColor Green
        break
    }
}

# Если не найден, проверяем PATH
if (-not $npmFound) {
    $npmCmd = Get-Command npm -ErrorAction SilentlyContinue
    if ($npmCmd) {
        $npmPath = $npmCmd.Source
        $npmFound = $true
        Write-Host "Найден npm в PATH: $npmPath" -ForegroundColor Green
    }
}

# Если npm не найден
if (-not $npmFound) {
    Write-Host "ОШИБКА: npm не найден!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Пожалуйста:" -ForegroundColor Yellow
    Write-Host "1. Установите Node.js с https://nodejs.org/" -ForegroundColor Yellow
    Write-Host "2. Перезапустите терминал" -ForegroundColor Yellow
    Write-Host "3. Запустите этот скрипт снова" -ForegroundColor Yellow
    Write-Host ""
    Read-Host "Нажмите Enter для выхода"
    exit 1
}

# Установка пакетов
Write-Host ""
Write-Host "Установка пакетов из package.json..." -ForegroundColor Yellow
Write-Host ""

try {
    & $npmPath install
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host ""
        Write-Host "========================================" -ForegroundColor Green
        Write-Host "УСТАНОВКА ЗАВЕРШЕНА УСПЕШНО!" -ForegroundColor Green
        Write-Host "========================================" -ForegroundColor Green
        Write-Host ""
        
        # Проверка установки @tanstack/react-virtual
        if (Test-Path "node_modules\@tanstack\react-virtual\package.json") {
            Write-Host "✅ @tanstack/react-virtual установлен!" -ForegroundColor Green
        } else {
            Write-Host "⚠️ @tanstack/react-virtual не найден в node_modules" -ForegroundColor Yellow
        }
        
        Write-Host ""
        Write-Host "Все пакеты установлены. Можно перезапустить dev сервер." -ForegroundColor Green
        Write-Host ""
    } else {
        Write-Host ""
        Write-Host "ОШИБКА при установке пакетов!" -ForegroundColor Red
        Write-Host "Код ошибки: $LASTEXITCODE" -ForegroundColor Red
        Write-Host ""
    }
} catch {
    Write-Host ""
    Write-Host "ОШИБКА: $($_.Exception.Message)" -ForegroundColor Red
    Write-Host ""
}

Read-Host "Нажмите Enter для выхода"

