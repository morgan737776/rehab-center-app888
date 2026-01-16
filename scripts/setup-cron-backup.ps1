# scripts/setup-cron-backup.ps1
# Настройка автоматического резервного копирования через Task Scheduler (Windows)

$ScriptPath = Join-Path $PSScriptRoot "backup-automation.ps1"
$TaskName = "RehabCenter-DailyBackup"
$SchedulerService = Get-Service -Name Schedule -ErrorAction SilentlyContinue

if (-not $SchedulerService) {
    Write-Host "⚠️  Task Scheduler service is not available" -ForegroundColor Yellow
    Write-Host "   Please run backups manually using: .\scripts\backup-automation.ps1" -ForegroundColor Yellow
    exit 0
}

Write-Host "`n📅 Setting up automatic daily backups..." -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# Удаляем существующую задачу (если есть)
try {
    Unregister-ScheduledTask -TaskName $TaskName -Confirm:$false -ErrorAction SilentlyContinue
    Write-Host "✓ Removed existing task (if any)" -ForegroundColor Green
} catch {
    # Игнорируем ошибки
}

# Создаем новую задачу
$Action = New-ScheduledTaskAction -Execute "PowerShell.exe" `
    -Argument "-NoProfile -ExecutionPolicy Bypass -File `"$ScriptPath`""

$Trigger = New-ScheduledTaskTrigger -Daily -At 2am

$Settings = New-ScheduledTaskSettingsSet `
    -AllowStartIfOnBatteries `
    -DontStopIfGoingOnBatteries `
    -StartWhenAvailable `
    -RunOnlyIfNetworkAvailable `
    -RestartCount 3 `
    -RestartInterval (New-TimeSpan -Minutes 1)

$Principal = New-ScheduledTaskPrincipal -UserId "$env:USERDOMAIN\$env:USERNAME" -LogonType Interactive

try {
    Register-ScheduledTask `
        -TaskName $TaskName `
        -Action $Action `
        -Trigger $Trigger `
        -Settings $Settings `
        -Principal $Principal `
        -Description "Daily backup for RehabCenter system" | Out-Null

    Write-Host "✅ Scheduled task created successfully!" -ForegroundColor Green
    Write-Host "`n📊 Task Details:" -ForegroundColor Cyan
    Write-Host "  • Task Name: $TaskName" -ForegroundColor White
    Write-Host "  • Schedule: Daily at 2:00 AM" -ForegroundColor White
    Write-Host "  • Script: $ScriptPath" -ForegroundColor White
    Write-Host "`n💡 To view the task:" -ForegroundColor Yellow
    Write-Host "   Get-ScheduledTask -TaskName '$TaskName'" -ForegroundColor Gray
    Write-Host "`n💡 To remove the task:" -ForegroundColor Yellow
    Write-Host "   Unregister-ScheduledTask -TaskName '$TaskName' -Confirm:`$false" -ForegroundColor Gray
    Write-Host "`n═══════════════════════════════════════════════════`n" -ForegroundColor Gray
} catch {
    Write-Host "❌ Failed to create scheduled task: $_" -ForegroundColor Red
    Write-Host "`n💡 You can run backups manually using:" -ForegroundColor Yellow
    Write-Host "   .\scripts\backup-automation.ps1" -ForegroundColor Gray
    exit 1
}

