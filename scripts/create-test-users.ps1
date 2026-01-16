# create-test-users.ps1
# Скрипт для создания тестовых пользователей для нагрузочного тестирования

param(
    [string]$ApiUrl = "http://localhost:5000",
    [string]$AdminEmail = "admin@rehabcenter.local",
    [string]$AdminPassword = "Admin123!",
    [int]$UserCount = 20
)

Write-Host "`n🚀 Создание тестовых пользователей для нагрузочного тестирования`n" -ForegroundColor Cyan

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

# Роли для пользователей
$roles = @("Doctor", "Nurse", "Therapist", "Registrar", "Manager")

# Шаг 2: Создание пользователей
Write-Host "`n2. Создание $UserCount тестовых пользователей..." -ForegroundColor Yellow

$successCount = 0
$failCount = 0
$createdUsers = @()

for ($i = 1; $i -le $UserCount; $i++) {
    $roleIndex = ($i - 1) % $roles.Count
    $role = $roles[$roleIndex]
    
    $userData = @{
        email = "testuser$i@rehabcenter.local"
        password = "Test123!"
        firstName = "Test"
        lastName = "User$i"
        roles = @($role)
        isActive = $true
    } | ConvertTo-Json

    try {
        $response = Invoke-RestMethod -Uri "$ApiUrl/api/admin/users" `
            -Method Post `
            -Headers $headers `
            -Body $userData `
            -ErrorAction Stop

        $createdUsers += [PSCustomObject]@{
            Email = $userData | ConvertFrom-Json | Select-Object -ExpandProperty email
            Role = $role
            Status = "Created"
        }
        $successCount++
        Write-Host "   ✓ Создан пользователь $i/$UserCount : testuser$i@rehabcenter.local ($role)" -ForegroundColor Green
        
        # Небольшая задержка между запросами
        Start-Sleep -Milliseconds 100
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
        
        if ($errorMessage -like "*уже существует*" -or $errorMessage -like "*already exists*") {
            $createdUsers += [PSCustomObject]@{
                Email = "testuser$i@rehabcenter.local"
                Role = $role
                Status = "Already exists"
            }
            Write-Host "   ⚠ Пользователь $i/$UserCount уже существует: testuser$i@rehabcenter.local" -ForegroundColor Yellow
            $successCount++
        } else {
            Write-Host "   ✗ Ошибка создания пользователя $i/$UserCount : $errorMessage" -ForegroundColor Red
            $failCount++
        }
    }
}

# Шаг 3: Сохранение списка пользователей
Write-Host "`n3. Сохранение списка пользователей..." -ForegroundColor Yellow
$usersFile = "load-test-results/test-users.json"
if (-not (Test-Path "load-test-results")) {
    New-Item -ItemType Directory -Path "load-test-results" -Force | Out-Null
}

$usersExport = @{
    created = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss")
    total = $UserCount
    success = $successCount
    failed = $failCount
    users = $createdUsers
}

$usersExport | ConvertTo-Json -Depth 10 | Out-File -FilePath $usersFile -Encoding UTF8
Write-Host "   ✓ Список сохранен в $usersFile" -ForegroundColor Green

# Итоговый отчет
Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
Write-Host "📊 ИТОГОВЫЙ ОТЧЕТ:" -ForegroundColor Cyan
Write-Host "  ✓ Успешно создано: $successCount пользователей" -ForegroundColor Green
if ($failCount -gt 0) {
    Write-Host "  ✗ Ошибок: $failCount" -ForegroundColor Red
}
Write-Host "  📁 Файл со списком: $usersFile" -ForegroundColor White
Write-Host "`n💡 Все пользователи имеют пароль: Test123!" -ForegroundColor Yellow
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

