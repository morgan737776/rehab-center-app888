param(
    [string]$OutputDir = ".\\INSTALLATION_PACKAGE",
    [switch]$IncludeUploads = $true,
    [switch]$IncludeNodeModules = $false
)

$ErrorActionPreference = "Stop"

function Write-Header([string]$text) {
    Write-Host ""
    Write-Host "==== $text ====" -ForegroundColor Cyan
}

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectRoot = Split-Path -Parent $scriptPath

Write-Header "Create full backup (db + uploads + redis)"

$backupDate = Get-Date -Format "yyyyMMdd_HHmmss"
$backupDir = Join-Path $projectRoot "backups\\$backupDate"
$dbContainer = "rehabcenter-db"
$redisContainer = "rehabcenter-redis"

New-Item -ItemType Directory -Force -Path $backupDir | Out-Null

$dbName = if ($env:POSTGRES_DB) { $env:POSTGRES_DB } else { "rehabcenter" }
$dbUser = if ($env:POSTGRES_USER) { $env:POSTGRES_USER } else { "postgres" }

$dbRunning = docker ps --format "{{.Names}}" | Select-String -Pattern $dbContainer
if ($dbRunning) {
    Write-Host "Backing up PostgreSQL database..."
    $dbDumpPath = Join-Path $backupDir "database.sql"
    docker exec $dbContainer pg_dump -U $dbUser -d $dbName --no-owner --no-acl --encoding=UTF8 --format=plain | Out-File -FilePath $dbDumpPath -Encoding UTF8

    $size = (Get-Item $dbDumpPath).Length
    if ($size -eq 0) {
        throw "Database dump is empty."
    }

    Compress-Archive -Path $dbDumpPath -DestinationPath (Join-Path $backupDir "database.sql.zip") -Force
    Remove-Item $dbDumpPath -Force
    Write-Host "Database backup complete."
} else {
    Write-Host "Database container not running, skip db backup." -ForegroundColor Yellow
}

if ($IncludeUploads) {
    $uploadsCandidates = @("uploads", "app/uploads", "backend/uploads")
    $uploadsFound = $false
    foreach ($dir in $uploadsCandidates) {
        $abs = Join-Path $projectRoot $dir
        if (Test-Path $abs) {
            Write-Host "Backing up uploads from $dir..."
            Compress-Archive -Path $abs -DestinationPath (Join-Path $backupDir "files.zip") -Force
            $uploadsFound = $true
            break
        }
    }
    if (-not $uploadsFound) {
        Write-Host "Uploads directory not found, skip uploads backup." -ForegroundColor Yellow
    }
}

$redisRunning = docker ps --format "{{.Names}}" | Select-String -Pattern $redisContainer
if ($redisRunning) {
    Write-Host "Backing up Redis..."
    docker exec $redisContainer redis-cli SAVE 2>&1 | Out-Null
    docker cp "${redisContainer}:/data/dump.rdb" (Join-Path $backupDir "redis.rdb") 2>&1 | Out-Null
} else {
    Write-Host "Redis container not running, skip redis backup." -ForegroundColor Yellow
}

$files = Get-ChildItem $backupDir -File | Select-Object -ExpandProperty Name
$metadata = @{
    backup_date = $backupDate
    created_at = (Get-Date -Format "yyyy-MM-ddTHH:mm:ssZ")
    database_name = $dbName
    files = $files
}
$metadata | ConvertTo-Json -Depth 10 | Out-File -FilePath (Join-Path $backupDir "backup_metadata.json") -Encoding UTF8

Write-Header "Create installation package (manual copy)"

function Copy-DirectoryWithExclude {
    param(
        [string]$Source,
        [string]$DestinationRoot,
        [string[]]$ExcludeDirs = @()
    )

    if (-not (Test-Path $Source)) {
        Write-Host "Skip missing source: $Source" -ForegroundColor Yellow
        return
    }

    $sourceName = Split-Path -Leaf $Source
    $destPath = Join-Path $DestinationRoot $sourceName
    New-Item -ItemType Directory -Path $destPath -Force | Out-Null

    $excludeArgs = @()
    foreach ($dir in $ExcludeDirs) {
        $excludeArgs += "/XD"
        $excludeArgs += $dir
    }

    $robocopyArgs = @(
        "`"$Source`"",
        "`"$destPath`"",
        "/E",
        "/NFL",
        "/NDL",
        "/NJH",
        "/NJS",
        "/NC",
        "/NS",
        "/NP"
    ) + $excludeArgs

    & robocopy @robocopyArgs 2>&1 | Out-Null
}

$packageRoot = Join-Path $projectRoot $OutputDir
if (Test-Path $packageRoot) {
    Remove-Item -Path $packageRoot -Recurse -Force
}
New-Item -ItemType Directory -Path $packageRoot -Force | Out-Null

Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "backend") -DestinationRoot $packageRoot -ExcludeDirs @("bin","obj","TestResults","backups")
if (-not $IncludeNodeModules) {
    Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "frontend") -DestinationRoot $packageRoot -ExcludeDirs @("node_modules","dist",".next","build")
} else {
    Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "frontend") -DestinationRoot $packageRoot -ExcludeDirs @("dist",".next","build")
}

Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "scripts") -DestinationRoot $packageRoot
Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "init-scripts") -DestinationRoot $packageRoot
Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "monitoring") -DestinationRoot $packageRoot
Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "automation") -DestinationRoot $packageRoot

Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "backups") -DestinationRoot $packageRoot
if ($IncludeUploads) {
    Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "uploads") -DestinationRoot $packageRoot
}

Copy-DirectoryWithExclude -Source (Join-Path $projectRoot "database-backup") -DestinationRoot $packageRoot

$rootFiles = @(
    "docker-compose.yml",
    "docker-compose.production.yml",
    "local.env",
    "README.md",
    "BACKUP_INSTRUCTIONS.md",
    "DEPLOYMENT_GUIDE.md",
    "DOCKER_START_INSTRUCTIONS.md",
    "DOCUMENTATION_INDEX.md",
    "CHECK_LEGACY_SEEDER.md"
)
foreach ($file in $rootFiles) {
    $src = Join-Path $projectRoot $file
    if (Test-Path $src) {
        Copy-Item -Path $src -Destination $packageRoot -Force
    }
}

Write-Header "Done"
Write-Host "Package created at: $packageRoot"

