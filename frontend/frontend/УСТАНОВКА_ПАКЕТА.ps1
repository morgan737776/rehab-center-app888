# Скрипт установки @tanstack/react-virtual
Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Установка @tanstack/react-virtual" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Переход в директорию скрипта
Set-Location $PSScriptRoot

# Проверка наличия npm
$npmCmd = Get-Command npm -ErrorAction SilentlyContinue
if (-not $npmCmd) {
    Write-Host "ОШИБКА: npm не найден в PATH!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Пожалуйста, установите Node.js с официального сайта:" -ForegroundColor Yellow
    Write-Host "https://nodejs.org/" -ForegroundColor Yellow
    Write-Host ""
    Read-Host "Нажмите Enter для выхода"
    exit 1
}

Write-Host "npm найден: $($npmCmd.Source)" -ForegroundColor Green
Write-Host ""
Write-Host "Установка @tanstack/react-virtual..." -ForegroundColor Yellow

# Установка пакета
& npm install @tanstack/react-virtual

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "УСТАНОВКА ЗАВЕРШЕНА УСПЕШНО!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "Пакет @tanstack/react-virtual установлен." -ForegroundColor Green
    Write-Host "Теперь можно перезапустить dev сервер." -ForegroundColor Green
    Write-Host ""
} else {
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Red
    Write-Host "ОШИБКА ПРИ УСТАНОВКЕ" -ForegroundColor Red
    Write-Host "========================================" -ForegroundColor Red
    Write-Host ""
    Write-Host "Не удалось установить пакет." -ForegroundColor Yellow
    Write-Host "Проверьте подключение к интернету и права доступа." -ForegroundColor Yellow
    Write-Host ""
}

Read-Host "Нажмите Enter для выхода"

