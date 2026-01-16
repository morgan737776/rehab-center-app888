# create-test-data.ps1
# Скрипт для создания тестовых данных через API

param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$AdminEmail = "admin@rehabcenter.local",
    [string]$AdminPassword = "Admin123!",
    [switch]$Force = $false
)

Write-Host "`n🚀 Создание тестовых данных для нагрузочного тестирования`n" -ForegroundColor Cyan

# Шаг 1: Получение токена администратора
Write-Host "1. Получение токена администратора..." -ForegroundColor Yellow
try {
    $loginBody = @{
        email = $AdminEmail
        password = $AdminPassword
    } | ConvertTo-Json

    $loginResponse = Invoke-RestMethod -Uri "$ApiUrl/api/auth/login" `
        -Method Post `
        -ContentType "application/json" `
        -Body $loginBody `
        -ErrorAction Stop

    $token = $loginResponse.token
    if (-not $token) {
        $token = $loginResponse.accessToken
    }

    if (-not $token) {
        throw "Токен не получен"
    }

    Write-Host "   ✓ Токен получен" -ForegroundColor Green
} catch {
    Write-Host "   ✗ Ошибка входа: $_" -ForegroundColor Red
    Write-Host "   Попробуйте указать правильные данные администратора" -ForegroundColor Yellow
    exit 1
}

# Подготовка заголовков
$headers = @{
    "Authorization" = "Bearer $token"
    "Content-Type" = "application/json"
}

# Шаг 2: Создание тестовых данных через TestDataController
Write-Host "`n2. Создание тестовых данных через API..." -ForegroundColor Yellow

$seedUrl = "$ApiUrl/api/testdata/seed"
if ($Force) {
    $seedUrl += "?force=true"
}

try {
    Write-Host "   Выполнение POST $seedUrl..." -ForegroundColor White
    $seedResponse = Invoke-RestMethod -Uri $seedUrl `
        -Method Post `
        -Headers $headers `
        -ErrorAction Stop

    Write-Host "   ✓ Тестовые данные созданы успешно" -ForegroundColor Green
    
    if ($seedResponse.stats) {
        Write-Host "`n   📊 Статистика созданных данных:" -ForegroundColor Cyan
        Write-Host "     • Пациенты: $($seedResponse.stats.patients)" -ForegroundColor White
        Write-Host "     • Сотрудники: $($seedResponse.stats.staff)" -ForegroundColor White
        Write-Host "     • Курсы реабилитации: $($seedResponse.stats.courses)" -ForegroundColor White
        Write-Host "     • Назначения: $($seedResponse.stats.appointments)" -ForegroundColor White
        Write-Host "     • Кровати: $($seedResponse.stats.beds)" -ForegroundColor White
        Write-Host "     • Услуги: $($seedResponse.stats.services)" -ForegroundColor White
        Write-Host "     • Программы: $($seedResponse.stats.programs)" -ForegroundColor White
    } else {
        Write-Host "   ℹ $($seedResponse.message)" -ForegroundColor Yellow
        if ($seedResponse.stats) {
            Write-Host "`n   📊 Текущая статистика данных:" -ForegroundColor Cyan
            Write-Host "     • Пациенты: $($seedResponse.stats.patients)" -ForegroundColor White
            Write-Host "     • Сотрудники: $($seedResponse.stats.staff)" -ForegroundColor White
            Write-Host "     • Курсы: $($seedResponse.stats.courses)" -ForegroundColor White
            Write-Host "     • Назначения: $($seedResponse.stats.appointments)" -ForegroundColor White
        }
    }

    # Шаг 3: Создание дополнительных назначений (если нужно)
    Write-Host "`n3. Создание дополнительных назначений..." -ForegroundColor Yellow
    try {
        $appointmentsResponse = Invoke-RestMethod -Uri "$ApiUrl/api/testdata/seed-appointments" `
            -Method Post `
            -Headers $headers `
            -ErrorAction Stop

        if ($appointmentsResponse.message) {
            Write-Host "   ℹ $($appointmentsResponse.message)" -ForegroundColor Yellow
        } else {
            Write-Host "   ✓ Дополнительные назначения созданы" -ForegroundColor Green
        }
    } catch {
        Write-Host "   ⚠ Не удалось создать дополнительные назначения: $($_.Exception.Message)" -ForegroundColor Yellow
    }

    # Итоговый отчет
    Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
    Write-Host "✅ ТЕСТОВЫЕ ДАННЫЕ СОЗДАНЫ" -ForegroundColor Green
    Write-Host "`n💡 Теперь можно запустить нагрузочное тестирование" -ForegroundColor Yellow
    Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

} catch {
    $errorMessage = $_.Exception.Message
    if ($_.Exception.Response) {
        $reader = New-Object System.IO.StreamReader($_.Exception.Response.GetResponseStream())
        $errorBody = $reader.ReadToEnd()
        try {
            $errorJson = $errorBody | ConvertFrom-Json
            $errorMessage = $errorJson.message
        } catch {
            $errorMessage = $errorBody
        }
    }
    
    Write-Host "   ✗ Ошибка создания тестовых данных: $errorMessage" -ForegroundColor Red
    
    if ($errorMessage -like "*уже существуют*" -or $errorMessage -like "*already exists*") {
        Write-Host "`n💡 Используйте параметр -Force для принудительного пересоздания данных" -ForegroundColor Yellow
        Write-Host "   .\scripts\create-test-data.ps1 -Force" -ForegroundColor White
    }
    
    exit 1
}

