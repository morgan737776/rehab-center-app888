# scripts/disaster-recovery.ps1
# Disaster Recovery процедура для RehabCenter (PowerShell версия)

$ErrorActionPreference = "Continue"

$CONTAINER_DB = "rehabcenter-db"
$CONTAINER_REDIS = "rehabcenter-redis"
$CONTAINER_API = "rehabcenter-api"
$CONTAINER_RABBITMQ = "rehabcenter-rabbitmq"
$DB_NAME = "RehabCenterDb"
$DB_USER = "postgres"

Write-Host "`n🚨 DISASTER RECOVERY PROCEDURE" -ForegroundColor Red
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# 1. Проверка состояния системы
function Check-SystemHealth {
    Write-Host "📊 Checking system health..." -ForegroundColor Yellow
    Write-Host "───────────────────────────────────────────────" -ForegroundColor Gray
    
    $services = @($CONTAINER_API, $CONTAINER_DB, $CONTAINER_REDIS, $CONTAINER_RABBITMQ)
    $allHealthy = $true
    
    foreach ($service in $services) {
        $container = docker ps --format "{{.Names}}" | Select-String -Pattern "^${service}$"
        if ($container) {
            $status = docker inspect --format='{{.State.Status}}' $service 2>&1
            if ($status -eq "running") {
                Write-Host "✅ $service is running" -ForegroundColor Green
            } else {
                Write-Host "⚠️  $service is $status" -ForegroundColor Yellow
                $allHealthy = $false
            }
        } else {
            Write-Host "❌ $service is DOWN or not found" -ForegroundColor Red
            $allHealthy = $false
        }
    }
    
    Write-Host "───────────────────────────────────────────────" -ForegroundColor Gray
    
    if ($allHealthy) {
        Write-Host "✅ All services are healthy" -ForegroundColor Green
        return $true
    } else {
        Write-Host "❌ Some services are unhealthy" -ForegroundColor Red
        return $false
    }
}

# 2. Восстановление из последнего бэкапа
function Restore-FromBackup {
    Write-Host "`n🔄 Starting restoration from backup..." -ForegroundColor Yellow
    Write-Host "───────────────────────────────────────────────" -ForegroundColor Gray
    
    # Найти последний бэкап
    $backupBases = @("backups", "C:\backups", "/backups")
    $backupBase = $null
    
    foreach ($base in $backupBases) {
        if (Test-Path $base) {
            $backupBase = $base
            break
        }
    }
    
    if (-not $backupBase) {
        Write-Host "❌ No backups directory found!" -ForegroundColor Red
        return $false
    }
    
    $latestBackup = Get-ChildItem $backupBase -Directory | Sort-Object CreationTime -Descending | Select-Object -First 1
    
    if (-not $latestBackup) {
        Write-Host "❌ No backup found!" -ForegroundColor Red
        return $false
    }
    
    $backupPath = $latestBackup.FullName
    Write-Host "📁 Found backup: $($latestBackup.Name)" -ForegroundColor Cyan
    Write-Host "📍 Backup path: $backupPath" -ForegroundColor Gray
    
    # Восстановить БД
    $dbBackup = Get-ChildItem $backupPath -File | Where-Object { $_.Name -like "*database*" } | Select-Object -First 1
    if ($dbBackup) {
        Write-Host "📊 Restoring database from $($dbBackup.Name)..." -ForegroundColor Yellow
        try {
            if ($dbBackup.Extension -eq ".gz") {
                # Для Windows может потребоваться 7-Zip или другой инструмент
                Write-Host "⚠️  Note: .gz extraction may require 7-Zip or WSL" -ForegroundColor Yellow
            } elseif ($dbBackup.Extension -eq ".zip") {
                $tempSql = Join-Path $env:TEMP "restore_$(Get-Date -Format 'yyyyMMddHHmmss').sql"
                Expand-Archive -Path $dbBackup.FullName -DestinationPath $env:TEMP -Force
                Get-Content (Join-Path $env:TEMP "database.sql") | docker exec -i $CONTAINER_DB psql -U $DB_USER $DB_NAME
                Remove-Item $tempSql -Force -ErrorAction SilentlyContinue
                Write-Host "✅ Database restored" -ForegroundColor Green
            }
        } catch {
            Write-Host "⚠️  Warning: Database restoration failed: $_" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️  Warning: Database backup file not found" -ForegroundColor Yellow
    }
    
    # Восстановить файлы
    $filesBackup = Get-ChildItem $backupPath -File | Where-Object { $_.Name -like "*files*" } | Select-Object -First 1
    if ($filesBackup) {
        Write-Host "📁 Restoring files from $($filesBackup.Name)..." -ForegroundColor Yellow
        try {
            $extractPath = if (Test-Path "app") { "app" } else { "." }
            Expand-Archive -Path $filesBackup.FullName -DestinationPath $extractPath -Force
            Write-Host "✅ Files restored" -ForegroundColor Green
        } catch {
            Write-Host "⚠️  Warning: Files restoration failed: $_" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️  Warning: Files backup not found (skipping)" -ForegroundColor Yellow
    }
    
    # Восстановить Redis
    $redisBackup = Join-Path $backupPath "redis.rdb"
    if (Test-Path $redisBackup) {
        Write-Host "🔴 Restoring Redis from redis.rdb..." -ForegroundColor Yellow
        try {
            docker cp $redisBackup "${CONTAINER_REDIS}:/data/dump.rdb"
            docker restart $CONTAINER_REDIS 2>&1 | Out-Null
            Write-Host "✅ Redis restored" -ForegroundColor Green
        } catch {
            Write-Host "⚠️  Warning: Redis restoration failed: $_" -ForegroundColor Yellow
        }
    } else {
        Write-Host "⚠️  Warning: Redis backup not found (skipping)" -ForegroundColor Yellow
    }
    
    Write-Host "───────────────────────────────────────────────" -ForegroundColor Gray
    Write-Host "✅ Restoration completed from backup: $($latestBackup.Name)" -ForegroundColor Green
    return $true
}

# 3. Перезапуск сервисов
function Restart-Services {
    Write-Host "`n🔄 Restarting services..." -ForegroundColor Yellow
    Write-Host "───────────────────────────────────────────────" -ForegroundColor Gray
    
    $services = @($CONTAINER_DB, $CONTAINER_REDIS, $CONTAINER_RABBITMQ, $CONTAINER_API)
    
    foreach ($service in $services) {
        $container = docker ps -a --format "{{.Names}}" | Select-String -Pattern "^${service}$"
        if ($container) {
            Write-Host "🔄 Restarting $service..." -ForegroundColor Yellow
            docker restart $service 2>&1 | Out-Null
            Start-Sleep -Seconds 2
        }
    }
    
    Write-Host "✅ Services restarted" -ForegroundColor Green
}

# Главная логика
function Main {
    if (-not (Check-SystemHealth)) {
        Write-Host "`n⚠️  System unhealthy, starting recovery procedure...`n" -ForegroundColor Yellow
        
        $restoreConfirm = Read-Host "Do you want to restore from backup? (yes/no)"
        if ($restoreConfirm -eq "yes" -or $restoreConfirm -eq "y") {
            if (Restore-FromBackup) {
                Write-Host "`n🔄 Restarting services..." -ForegroundColor Yellow
                Restart-Services
                
                Write-Host "`n⏳ Waiting for services to be ready (30 seconds)..." -ForegroundColor Yellow
                Start-Sleep -Seconds 30
                
                Write-Host ""
                if (Check-SystemHealth) {
                    Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
                    Write-Host "✅ Disaster recovery completed successfully!" -ForegroundColor Green
                    Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray
                    return $true
                } else {
                    Write-Host "`n⚠️  Warning: Some services are still unhealthy after recovery" -ForegroundColor Yellow
                    return $false
                }
            } else {
                Write-Host "`n❌ Recovery failed. Please check logs and try again." -ForegroundColor Red
                return $false
            }
        } else {
            Write-Host "Recovery cancelled." -ForegroundColor Yellow
            return $false
        }
    } else {
        Write-Host "`n✅ System is healthy. No recovery needed." -ForegroundColor Green
        return $true
    }
}

# Выполняем главную логику
Main

