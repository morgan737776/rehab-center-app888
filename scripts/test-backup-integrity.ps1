# scripts/test-backup-integrity.ps1
# Проверка целостности бэкапа базы данных

param(
    [Parameter(Mandatory=$true)]
    [string]$BackupFile
)

$ErrorActionPreference = "Stop"

Write-Host "`n🔍 Testing backup integrity: $BackupFile" -ForegroundColor Cyan
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

# Проверяем существование файла
if (-not (Test-Path $BackupFile)) {
    Write-Host "❌ Error: Backup file not found: $BackupFile" -ForegroundColor Red
    exit 1
}

# Проверяем размер файла
$fileSize = (Get-Item $BackupFile).Length
if ($fileSize -eq 0) {
    Write-Host "❌ Error: Backup file is empty!" -ForegroundColor Red
    exit 1
}

Write-Host "✅ File exists: $BackupFile" -ForegroundColor Green
Write-Host "   Size: $([math]::Round($fileSize / 1MB, 2)) MB" -ForegroundColor Gray

# Если это ZIP файл, распаковываем
$sqlFile = $null
if ($BackupFile -like "*.zip") {
    Write-Host "`n📦 Extracting ZIP archive..." -ForegroundColor Yellow
    $tempDir = Join-Path $env:TEMP "backup_test_$(Get-Date -Format 'yyyyMMdd_HHmmss')"
    New-Item -ItemType Directory -Force -Path $tempDir | Out-Null
    
    try {
        Expand-Archive -Path $BackupFile -DestinationPath $tempDir -Force
        $sqlFile = Get-ChildItem $tempDir -Filter "*.sql" | Select-Object -First 1 -ExpandProperty FullName
        
        if (-not $sqlFile) {
            Write-Host "❌ Error: No SQL file found in archive!" -ForegroundColor Red
            exit 1
        }
        
        Write-Host "✅ Extracted SQL file: $sqlFile" -ForegroundColor Green
    } catch {
        Write-Host "❌ Error extracting archive: $_" -ForegroundColor Red
        exit 1
    }
} elseif ($BackupFile -like "*.sql") {
    $sqlFile = $BackupFile
} else {
    Write-Host "❌ Error: Unsupported backup format. Expected .sql or .zip" -ForegroundColor Red
    exit 1
}

# Проверяем содержимое SQL файла
Write-Host "`n🔍 Checking SQL file content..." -ForegroundColor Yellow

$sqlContent = Get-Content $sqlFile -Raw -Encoding UTF8

# Проверяем наличие ключевых элементов
$checks = @{
    "PostgreSQL version" = $sqlContent -match "-- PostgreSQL database dump"
    "CREATE TABLE" = $sqlContent -match "CREATE TABLE"
    "INSERT INTO" = $sqlContent -match "INSERT INTO"
    "COPY" = $sqlContent -match "^\s*COPY\s+" -or $sqlContent -match "COPY\s+.*\s+FROM\s+stdin"
}

Write-Host "`n📊 Integrity checks:" -ForegroundColor Cyan
foreach ($check in $checks.GetEnumerator()) {
    if ($check.Value) {
        Write-Host "   ✅ $($check.Key)" -ForegroundColor Green
    } else {
        Write-Host "   ⚠️  $($check.Key) - not found" -ForegroundColor Yellow
    }
}

# Подсчитываем количество таблиц в бэкапе
$tableCount = ([regex]::Matches($sqlContent, "CREATE TABLE", [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)).Count
Write-Host "`n📊 Statistics:" -ForegroundColor Cyan
Write-Host "   Tables found: $tableCount" -ForegroundColor White

# Подсчитываем количество INSERT statements
$insertCount = ([regex]::Matches($sqlContent, "INSERT INTO", [System.Text.RegularExpressions.RegexOptions]::IgnoreCase)).Count
Write-Host "   INSERT statements: $insertCount" -ForegroundColor White

# Проверяем наличие данных для ключевых таблиц
$keyTables = @("Drugs", "RehabPrograms", "RehabProgramServices", "ICFCodes", "DrugInteractions")
Write-Host "`n🔍 Checking key tables:" -ForegroundColor Cyan
foreach ($table in $keyTables) {
    $pattern = "INSERT INTO.*`"$table`"|COPY\s+.*`"$table`""
    if ($sqlContent -match $pattern) {
        Write-Host "   ✅ $table - data found" -ForegroundColor Green
    } else {
        Write-Host "   ⚠️  $table - no data found" -ForegroundColor Yellow
    }
}

# Очистка временных файлов
if ($tempDir -and (Test-Path $tempDir)) {
    Remove-Item $tempDir -Recurse -Force
    Write-Host "`n🧹 Cleaned up temporary files" -ForegroundColor Gray
}

Write-Host "`n═══════════════════════════════════════════════════" -ForegroundColor Gray
Write-Host "✅ Backup integrity check completed!" -ForegroundColor Green
Write-Host "═══════════════════════════════════════════════════`n" -ForegroundColor Gray

