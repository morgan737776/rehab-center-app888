# Simple archive creation script
param(
    [string]$OutputPath = ".\deployment-archive"
)

$ErrorActionPreference = "Continue"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$archiveName = "rehabcenter-deployment-$timestamp"
$tempDir = Join-Path $env:TEMP $archiveName
$finalArchive = Join-Path $OutputPath "$archiveName.zip"

Write-Host "Creating archive: $archiveName" -ForegroundColor Cyan

# Cleanup
if (Test-Path $tempDir) { Remove-Item $tempDir -Recurse -Force }
if (-not (Test-Path $OutputPath)) { New-Item -ItemType Directory -Path $OutputPath -Force | Out-Null }

# Create structure
$archiveRoot = Join-Path $tempDir "rehabcenter"
New-Item -ItemType Directory -Path $archiveRoot -Force | Out-Null

# Copy frontend
Write-Host "[1/6] Copying frontend..." -ForegroundColor Yellow
if (Test-Path ".\frontend") {
    robocopy ".\frontend" "$archiveRoot\frontend" /E /XD node_modules bin obj .next dist build /NFL /NDL /NJH /NJS /NP | Out-Null
    Write-Host "  Frontend copied" -ForegroundColor Green
}

# Copy backend
Write-Host "[2/6] Copying backend..." -ForegroundColor Yellow
if (Test-Path ".\backend") {
    robocopy ".\backend" "$archiveRoot\backend" /E /XD bin obj .vs .idea /NFL /NDL /NJH /NJS /NP | Out-Null
    Write-Host "  Backend copied" -ForegroundColor Green
}

# Copy Docker files
Write-Host "[3/6] Copying Docker configuration..." -ForegroundColor Yellow
Copy-Item ".\docker-compose.yml" -Destination $archiveRoot -Force -ErrorAction SilentlyContinue
Copy-Item ".\docker-compose.production.yml" -Destination $archiveRoot -Force -ErrorAction SilentlyContinue
Get-ChildItem -Path . -Filter "Dockerfile*" -Recurse -File | Where-Object { 
    $_.FullName -notmatch "node_modules" -and $_.FullName -notmatch "bin" -and $_.FullName -notmatch "obj" 
} | ForEach-Object {
    $relPath = $_.FullName.Replace((Get-Location).Path + "\", "")
    $dest = Join-Path $archiveRoot $relPath
    $destDir = Split-Path $dest -Parent
    if (-not (Test-Path $destDir)) { New-Item -ItemType Directory -Path $destDir -Force | Out-Null }
    Copy-Item $_.FullName -Destination $dest -Force
}
Write-Host "  Docker configuration copied" -ForegroundColor Green

# Copy scripts and config
Write-Host "[4/6] Copying scripts and configuration..." -ForegroundColor Yellow
if (Test-Path ".\scripts") { robocopy ".\scripts" "$archiveRoot\scripts" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
if (Test-Path ".\init-scripts") { robocopy ".\init-scripts" "$archiveRoot\init-scripts" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
if (Test-Path ".\monitoring") { robocopy ".\monitoring" "$archiveRoot\monitoring" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
if (Test-Path ".\automation") { robocopy ".\automation" "$archiveRoot\automation" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
Copy-Item ".\README.md" -Destination $archiveRoot -Force -ErrorAction SilentlyContinue
Copy-Item ".\INSTALLATION_FROM_ARCHIVE.md" -Destination $archiveRoot -Force -ErrorAction SilentlyContinue
Write-Host "  Scripts and configuration copied" -ForegroundColor Green

# Export database
Write-Host "[5/6] Exporting database..." -ForegroundColor Yellow
$dbBackupDir = Join-Path $archiveRoot "database-backup"
New-Item -ItemType Directory -Path $dbBackupDir -Force | Out-Null
$dbContainer = docker ps --filter "name=rehabcenter-db" --format "{{.Names}}" 2>$null
if ($dbContainer -eq "rehabcenter-db") {
    $dbBackupFile = Join-Path $dbBackupDir "rehabcenter_backup_$timestamp.sql"
    docker exec -e PGCLIENTENCODING=UTF8 rehabcenter-db pg_dump -U postgres -d rehabcenter --encoding=UTF8 --no-owner --no-privileges --clean --if-exists 2>$null | Out-File -FilePath $dbBackupFile -Encoding UTF8
    if ($LASTEXITCODE -eq 0) {
        $size = (Get-Item $dbBackupFile).Length / 1MB
        Write-Host "  Database backup created: $([math]::Round($size, 2)) MB" -ForegroundColor Green
    } else {
        Write-Host "  Database backup failed" -ForegroundColor Yellow
    }
} else {
    Write-Host "  Database container not running, skipping" -ForegroundColor Yellow
}

# Copy backups and uploads
Write-Host "[6/6] Copying backups and uploads..." -ForegroundColor Yellow
if (Test-Path ".\backups") { robocopy ".\backups" "$archiveRoot\backups" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
if (Test-Path ".\uploads") { robocopy ".\uploads" "$archiveRoot\uploads" /E /NFL /NDL /NJH /NJS /NP | Out-Null }
Write-Host "  Backups and uploads copied" -ForegroundColor Green

# Create archive
Write-Host "[7/7] Creating ZIP archive..." -ForegroundColor Yellow
Compress-Archive -Path "$tempDir\*" -DestinationPath $finalArchive -Force
$archiveSize = (Get-Item $finalArchive).Length / 1MB

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "Archive created successfully!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host "Path: $finalArchive" -ForegroundColor Cyan
Write-Host "Size: $([math]::Round($archiveSize, 2)) MB" -ForegroundColor Cyan
Write-Host ""

# Cleanup
Remove-Item $tempDir -Recurse -Force

