# Скрипт для проверки XSLT endpoint
# Использование: .\verify-xslt-endpoint.ps1 -DocumentId <guid> -BaseUrl "http://localhost:5174"

param(
    [Parameter(Mandatory=$true)]
    [string]$DocumentId,
    
    [string]$BaseUrl = "http://localhost:5174",
    
    [string]$Token = ""
)

Write-Host "=== Проверка XSLT Endpoint ===" -ForegroundColor Cyan
Write-Host ""

$endpoint = "$BaseUrl/api/clinical/clinicaldocuments/$DocumentId/preview-html"

Write-Host "🔗 Endpoint: $endpoint" -ForegroundColor Yellow
Write-Host ""

try {
    $headers = @{
        "Accept" = "text/html,application/xhtml+xml,application/xml;q=0.9,*/*;q=0.8"
        "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36"
    }
    
    if ($Token) {
        $headers["Authorization"] = "Bearer $Token"
    }
    
    Write-Host "📡 Отправка запроса..." -ForegroundColor Yellow
    
    $response = Invoke-WebRequest -Uri $endpoint -Method GET -Headers $headers -ErrorAction Stop
    
    Write-Host "✅ Запрос успешен!" -ForegroundColor Green
    Write-Host "   Status Code: $($response.StatusCode)" -ForegroundColor White
    Write-Host "   Content Type: $($response.Headers['Content-Type'])" -ForegroundColor White
    Write-Host "   Content Length: $($response.Content.Length) bytes" -ForegroundColor White
    Write-Host ""
    
    # Проверка содержимого HTML
    $html = $response.Content
    
    if ($html -match '<!DOCTYPE html|<!doctype html|<html') {
        Write-Host "✅ HTML документ валиден" -ForegroundColor Green
    } else {
        Write-Host "⚠️ Возможно, ответ не является HTML документом" -ForegroundColor Yellow
    }
    
    if ($html -match 'Times New Roman|font-family.*Times') {
        Write-Host "✅ Стили Times New Roman найдены" -ForegroundColor Green
    }
    
    if ($html -match 'Клинический документ|CDA|HL7') {
        Write-Host "✅ Медицинская терминология найдена" -ForegroundColor Green
    }
    
    if ($html -match '<table|<h1|<h2') {
        Write-Host "✅ HTML структура найдена (таблицы, заголовки)" -ForegroundColor Green
    }
    
    # Сохранение результата в файл для проверки
    $outputFile = "xslt-preview-output.html"
    $html | Out-File -FilePath $outputFile -Encoding UTF8
    Write-Host ""
    Write-Host "💾 HTML сохранен в файл: $outputFile" -ForegroundColor Cyan
    Write-Host "   Откройте файл в браузере для визуальной проверки" -ForegroundColor White
    
} catch {
    if ($_.Exception.Response) {
        $statusCode = $_.Exception.Response.StatusCode.value__
        Write-Host "❌ Ошибка HTTP: $statusCode" -ForegroundColor Red
        
        if ($statusCode -eq 404) {
            Write-Host "   Документ с ID $DocumentId не найден" -ForegroundColor Yellow
        } elseif ($statusCode -eq 401) {
            Write-Host "   Требуется авторизация. Укажите токен через параметр -Token" -ForegroundColor Yellow
        } elseif ($statusCode -eq 503) {
            Write-Host "   CDA R2 Generation Service не настроен" -ForegroundColor Yellow
        }
    } else {
        Write-Host "❌ Ошибка: $_" -ForegroundColor Red
    }
    
    exit 1
}

Write-Host ""
Write-Host "=== Завершено ===" -ForegroundColor Green


