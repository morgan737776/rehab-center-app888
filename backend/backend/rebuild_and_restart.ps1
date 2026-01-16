# Скрипт для пересборки и перезапуска backend

Write-Host "=== Пересборка и перезапуск Backend ===" -ForegroundColor Cyan

# Поиск dotnet CLI
$dotnetPath = $null

# Проверяем стандартные пути
$possiblePaths = @(
    "C:\Program Files\dotnet\dotnet.exe",
    "C:\Program Files (x86)\dotnet\dotnet.exe",
    "$env:USERPROFILE\.dotnet\dotnet.exe",
    "$env:ProgramFiles\dotnet\dotnet.exe"
)

foreach ($path in $possiblePaths) {
    if (Test-Path $path) {
        $dotnetPath = $path
        Write-Host "Найден dotnet: $dotnetPath" -ForegroundColor Green
        break
    }
}

# Если не найден, пробуем через PATH
if (-not $dotnetPath) {
    try {
        $dotnetPath = (Get-Command dotnet -ErrorAction Stop).Source
        Write-Host "Найден dotnet через PATH: $dotnetPath" -ForegroundColor Green
    } catch {
        Write-Host "ОШИБКА: dotnet CLI не найден!" -ForegroundColor Red
        Write-Host "Пожалуйста, установите .NET SDK или добавьте dotnet в PATH" -ForegroundColor Yellow
        Write-Host "Скачать можно здесь: https://dotnet.microsoft.com/download" -ForegroundColor Yellow
        exit 1
    }
}

# Останавливаем существующие процессы на портах 5000 и 5174
Write-Host "`nОстановка существующих процессов..." -ForegroundColor Yellow
$ports = @(5000, 5174)
foreach ($port in $ports) {
    $connections = netstat -ano | Select-String ":$port.*LISTENING"
    foreach ($conn in $connections) {
        $pid = ($conn -split '\s+')[-1]
        if ($pid -and $pid -ne "0") {
            try {
                $process = Get-Process -Id $pid -ErrorAction SilentlyContinue
                if ($process) {
                    Write-Host "Остановка процесса PID $pid ($($process.ProcessName)) на порту $port" -ForegroundColor Yellow
                    Stop-Process -Id $pid -Force -ErrorAction SilentlyContinue
                    Start-Sleep -Seconds 1
                }
            } catch {
                Write-Host "Не удалось остановить процесс $pid : $($_.Exception.Message)" -ForegroundColor Red
            }
        }
    }
}

# Переходим в директорию проекта
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = Join-Path $scriptDir "src\RehabCenter.API"
if (-not (Test-Path $projectPath)) {
    Write-Host "ОШИБКА: Не найдена директория проекта: $projectPath" -ForegroundColor Red
    Write-Host "Текущая директория: $(Get-Location)" -ForegroundColor Yellow
    exit 1
}

Set-Location $projectPath
Write-Host "`nТекущая директория: $(Get-Location)" -ForegroundColor Cyan

# Очистка предыдущей сборки
Write-Host "`nОчистка предыдущей сборки..." -ForegroundColor Yellow
& $dotnetPath clean -c Release 2>&1 | Out-Null
& $dotnetPath clean -c Debug 2>&1 | Out-Null

# Восстановление зависимостей
Write-Host "Восстановление зависимостей..." -ForegroundColor Yellow
& $dotnetPath restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ОШИБКА при восстановлении зависимостей!" -ForegroundColor Red
    exit 1
}

# Сборка проекта
Write-Host "`nСборка проекта..." -ForegroundColor Yellow
& $dotnetPath build -c Release --no-restore
if ($LASTEXITCODE -ne 0) {
    Write-Host "ОШИБКА при сборке проекта!" -ForegroundColor Red
    exit 1
}

Write-Host "`n✓ Сборка успешно завершена!" -ForegroundColor Green

# Запуск проекта
Write-Host "`nЗапуск backend сервера..." -ForegroundColor Yellow
Write-Host "Сервер будет запущен в фоновом режиме" -ForegroundColor Cyan
Write-Host "Для остановки используйте Ctrl+C или закройте это окно" -ForegroundColor Cyan
Write-Host "`n--- Логи сервера ---" -ForegroundColor Cyan

# Запускаем в фоновом режиме
$job = Start-Job -ScriptBlock {
    param($dotnet, $path)
    Set-Location $path
    & $dotnet run --no-build -c Release
} -ArgumentList $dotnetPath, $projectPath

# Ждем немного и проверяем статус
Start-Sleep -Seconds 3
if ($job.State -eq "Running") {
    Write-Host "✓ Backend сервер запущен!" -ForegroundColor Green
    Write-Host "Для просмотра логов используйте: Receive-Job -Id $($job.Id)" -ForegroundColor Cyan
    Write-Host "Для остановки используйте: Stop-Job -Id $($job.Id); Remove-Job -Id $($job.Id)" -ForegroundColor Cyan
} else {
    Write-Host "⚠ Предупреждение: Возможны проблемы при запуске" -ForegroundColor Yellow
    Receive-Job -Id $job.Id
}

Write-Host "`n=== Готово ===" -ForegroundColor Green

