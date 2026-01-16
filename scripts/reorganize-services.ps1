# ============================================
# ЭТАП 5: Скрипт для реорганизации сервисов по доменам
# ============================================
# Этот скрипт перемещает файлы сервисов в структурированные папки
# ВНИМАНИЕ: Выполняйте после создания резервной копии!
# ============================================

$ErrorActionPreference = "Stop"
$basePath = "backend\backend\src\RehabCenter.Application\Services"

# Определяем маппинг сервисов по доменам
$serviceMapping = @{
    # Clinical
    "ClinicalDocumentService" = "Clinical"
    "ClinicalOrderService" = "Clinical"
    "EncounterService" = "Clinical"
    "EncounterDiagnosisService" = "Clinical"
    "ObservationsService" = "Clinical"
    "ScalesService" = "Clinical"
    "RehabilitationService" = "Clinical"
    
    # Patients
    "PatientService" = "Patients"
    "PatientConsentService" = "Patients"
    "PatientDeduplicationService" = "Patients"
    "WaitingListService" = "Patients"
    
    # Scheduling
    "AppointmentValidationService" = "Scheduling"
    "CommitteeSchedulingService" = "Scheduling"
    "StaffAvailabilityService" = "Scheduling"
    "ResourceAllocationService" = "Scheduling"
    
    # Integration
    "EGISZService" = "Integration"
    "EncounterSyncService" = "Integration"
    "IntegrationLogService" = "Integration"
    
    # Documents
    "DocumentTemplateService" = "Documents"
    "DocumentExportService" = "Documents"
    "CdaGenerationService" = "Documents"
    "DigitalSignatureService" = "Documents"
    "ReportGenerationService" = "Documents"
    "ReportExportService" = "Documents"
    
    # Admin
    "AuditService" = "Admin"
    "PermissionService" = "Admin"
    "SecurityService" = "Admin"
    "BreakGlassService" = "Admin"
    "QualityAnalyticsService" = "Admin"
    
    # Communication
    "MessageService" = "Communication"
    "ConversationService" = "Communication"
    "NotificationService" = "Communication"
    "EmailService" = "Communication"
    "SmsService" = "Communication"
    "PushNotificationService" = "Communication"
    "BroadcastService" = "Communication"
    "VoipService" = "Communication"
    
    # Resources
    "InventoryService" = "Resources"
    "ReferenceDataService" = "Resources"
    "FileStorageService" = "Resources"
    
    # Billing
    "BillingService" = "Billing"
    "ContractService" = "Billing"
    "PaidServicesReportService" = "Billing"
    
    # Social
    "SocialRequestService" = "Social"
    "CallRecordService" = "Social"
    
    # Infrastructure
    "CacheService" = "Infrastructure"
    "BackupService" = "Infrastructure"
    "MonitoringService" = "Infrastructure"
    "RetryService" = "Infrastructure"
    "FeatureFlagService" = "Infrastructure"
    "UserActivityService" = "Infrastructure"
    "EventStoreService" = "Infrastructure"
    "ExportService" = "Infrastructure"
    "CsvImportService" = "Infrastructure"
    "BlacklistService" = "Infrastructure"
    "CryptoProValidationService" = "Infrastructure"
    "OcspClient" = "Infrastructure"
    "OrderExecutionService" = "Infrastructure"
    "ReadOnlyDbContext" = "Infrastructure"
    "RehabPlanningService" = "Infrastructure"
    "AuthService" = "Infrastructure"
}

# Функция для обновления namespace в файле
function Update-Namespace {
    param(
        [string]$FilePath,
        [string]$NewNamespace
    )
    
    $content = Get-Content -Path $FilePath -Raw -Encoding UTF8
    $oldNamespace = "namespace RehabCenter.Application.Services;"
    $newNamespace = "namespace RehabCenter.Application.Services.$NewNamespace;"
    
    if ($content -match "namespace RehabCenter\.Application\.Services(\.\w+)?;") {
        $content = $content -replace "namespace RehabCenter\.Application\.Services(\.\w+)?;", $newNamespace
        Set-Content -Path $FilePath -Value $content -Encoding UTF8 -NoNewline
        Write-Host "  ✓ Обновлен namespace в $FilePath" -ForegroundColor Green
    } else {
        Write-Host "  ⚠ Не найден namespace в $FilePath" -ForegroundColor Yellow
    }
}

# Функция для перемещения файла
function Move-ServiceFile {
    param(
        [string]$ServiceName,
        [string]$Domain
    )
    
    $sourceFile = Join-Path $basePath "$ServiceName.cs"
    $targetDir = Join-Path $basePath $Domain
    
    if (-not (Test-Path $sourceFile)) {
        Write-Host "  ⚠ Файл не найден: $sourceFile" -ForegroundColor Yellow
        return
    }
    
    # Создаем целевую директорию, если не существует
    if (-not (Test-Path $targetDir)) {
        New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
        Write-Host "  ✓ Создана директория: $targetDir" -ForegroundColor Green
    }
    
    $targetFile = Join-Path $targetDir "$ServiceName.cs"
    
    # Перемещаем файл
    Move-Item -Path $sourceFile -Destination $targetFile -Force
    Write-Host "  ✓ Перемещен: $ServiceName.cs -> $Domain/" -ForegroundColor Green
    
    # Обновляем namespace
    Update-Namespace -FilePath $targetFile -NewNamespace $Domain
}

# Функция для обработки интерфейсов
function Move-InterfaceFile {
    param(
        [string]$InterfaceName,
        [string]$Domain
    )
    
    $sourceFile = Join-Path $basePath "Interfaces\$InterfaceName.cs"
    $targetDir = Join-Path $basePath "Interfaces\$Domain"
    
    if (-not (Test-Path $sourceFile)) {
        return
    }
    
    # Создаем целевую директорию, если не существует
    if (-not (Test-Path $targetDir)) {
        New-Item -ItemType Directory -Path $targetDir -Force | Out-Null
    }
    
    $targetFile = Join-Path $targetDir "$InterfaceName.cs"
    
    # Перемещаем файл
    Move-Item -Path $sourceFile -Destination $targetFile -Force
    Write-Host "  ✓ Перемещен интерфейс: $InterfaceName.cs -> Interfaces/$Domain/" -ForegroundColor Green
    
    # Обновляем namespace
    $content = Get-Content -Path $targetFile -Raw -Encoding UTF8
    $oldNamespace = "namespace RehabCenter.Application.Services.Interfaces;"
    $newNamespace = "namespace RehabCenter.Application.Services.Interfaces.$Domain;"
    $content = $content -replace $oldNamespace, $newNamespace
    Set-Content -Path $targetFile -Value $content -Encoding UTF8 -NoNewline
}

# Основная логика
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Реорганизация сервисов по доменам" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Проверяем существование базовой директории
if (-not (Test-Path $basePath)) {
    Write-Host "ОШИБКА: Директория не найдена: $basePath" -ForegroundColor Red
    exit 1
}

Write-Host "Базовый путь: $basePath" -ForegroundColor Gray
Write-Host ""

# Перемещаем сервисы
$movedCount = 0
$skippedCount = 0

foreach ($service in $serviceMapping.Keys) {
    $domain = $serviceMapping[$service]
    Write-Host "Обработка: $service -> $domain" -ForegroundColor White
    
    if (Test-Path (Join-Path $basePath "$service.cs")) {
        Move-ServiceFile -ServiceName $service -Domain $domain
        $movedCount++
        
        # Перемещаем соответствующий интерфейс
        $interfaceName = "I$service"
        Move-InterfaceFile -InterfaceName $interfaceName -Domain $domain
    } else {
        Write-Host "  ⚠ Файл не найден: $service.cs" -ForegroundColor Yellow
        $skippedCount++
    }
    
    Write-Host ""
}

# Итоговая статистика
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Итоги:" -ForegroundColor Cyan
Write-Host "  Перемещено сервисов: $movedCount" -ForegroundColor Green
Write-Host "  Пропущено: $skippedCount" -ForegroundColor Yellow
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "ВАЖНО: После выполнения скрипта необходимо:" -ForegroundColor Yellow
Write-Host "  1. Обновить using директивы в контроллерах и других сервисах" -ForegroundColor Yellow
Write-Host "  2. Обновить регистрации в Program.cs" -ForegroundColor Yellow
Write-Host "  3. Проверить компиляцию проекта" -ForegroundColor Yellow
Write-Host ""

