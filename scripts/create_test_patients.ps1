# Скрипт для создания 10 тестовых пациентов через API
# Требуется авторизация администратора

$apiUrl = "http://localhost:5000"
$loginUrl = "$apiUrl/api/auth/login"
$testDataUrl = "$apiUrl/api/test-data/patients"

Write-Host "=== Создание тестовых пациентов ===" -ForegroundColor Cyan
Write-Host ""

# Запрос учетных данных администратора
Write-Host "Введите учетные данные администратора:" -ForegroundColor Yellow
$email = Read-Host "Email"
$password = Read-Host "Password" -AsSecureString
$plainPassword = [Runtime.InteropServices.Marshal]::PtrToStringAuto(
    [Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
)

# Авторизация
Write-Host ""
Write-Host "Авторизация..." -ForegroundColor Yellow
$loginBody = @{
    email = $email
    password = $plainPassword
} | ConvertTo-Json

try {
    $loginResponse = Invoke-RestMethod -Uri $loginUrl -Method Post -Body $loginBody -ContentType "application/json" -ErrorAction Stop
    $token = $loginResponse.accessToken
    
    Write-Host "✓ Авторизация успешна" -ForegroundColor Green
    Write-Host ""
    
    # Создание тестовых пациентов
    Write-Host "Создание 10 тестовых пациентов..." -ForegroundColor Yellow
    
    $headers = @{
        "Authorization" = "Bearer $token"
        "Content-Type" = "application/json"
    }
    
    $response = Invoke-RestMethod -Uri $testDataUrl -Method Post -Headers $headers -ErrorAction Stop
    
    Write-Host ""
    Write-Host "✓ Успешно создано $($response.count) тестовых пациентов!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Созданные пациенты:" -ForegroundColor Cyan
    $response.patients | ForEach-Object {
        Write-Host "  - $($_.fullName) ($($_.age) лет, $($_.gender), $($_.disabilityGroup))" -ForegroundColor White
    }
}
catch {
    Write-Host ""
    Write-Host "✗ Ошибка: $($_.Exception.Message)" -ForegroundColor Red
    if ($_.ErrorDetails.Message) {
        Write-Host "Детали: $($_.ErrorDetails.Message)" -ForegroundColor Red
    }
    exit 1
}

Write-Host ""
Write-Host "=== Готово ===" -ForegroundColor Cyan



