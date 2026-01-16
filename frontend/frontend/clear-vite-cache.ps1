# Скрипт для очистки кэша Vite
Write-Host "Очистка кэша Vite..." -ForegroundColor Yellow

# Удаляем кэш Vite
if (Test-Path ".vite") {
    Remove-Item -Recurse -Force ".vite"
    Write-Host "✓ Удален .vite" -ForegroundColor Green
}

if (Test-Path "node_modules/.vite") {
    Remove-Item -Recurse -Force "node_modules/.vite"
    Write-Host "✓ Удален node_modules/.vite" -ForegroundColor Green
}

Write-Host "`nКэш очищен! Перезапустите dev-сервер (npm run dev)" -ForegroundColor Green

