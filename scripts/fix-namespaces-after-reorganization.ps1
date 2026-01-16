# ============================================
# Скрипт для исправления using директив после реорганизации сервисов
# ============================================

$ErrorActionPreference = "Stop"
$basePath = "backend\backend\src"

Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Исправление using директив после реорганизации" -ForegroundColor Cyan
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""

# Маппинг старых namespace на новые
$namespaceMapping = @{
    "RehabCenter.Application.Services" = @{
        "Clinical" = @(
            "ClinicalDocumentService", "ClinicalOrderService", "EncounterService",
            "EncounterDiagnosisService", "ObservationsService", "ScalesService", "RehabilitationService"
        )
        "Patients" = @(
            "PatientService", "PatientConsentService", "PatientDeduplicationService", "WaitingListService"
        )
        "Scheduling" = @(
            "AppointmentValidationService", "CommitteeSchedulingService",
            "StaffAvailabilityService", "ResourceAllocationService"
        )
        "Integration" = @(
            "EGISZService", "EncounterSyncService", "IntegrationLogService"
        )
        "Documents" = @(
            "DocumentTemplateService", "DocumentExportService", "CdaGenerationService",
            "DigitalSignatureService", "ReportGenerationService", "ReportExportService"
        )
        "Admin" = @(
            "AuditService", "PermissionService", "SecurityService",
            "BreakGlassService", "QualityAnalyticsService"
        )
        "Communication" = @(
            "MessageService", "ConversationService", "NotificationService",
            "EmailService", "SmsService", "PushNotificationService",
            "BroadcastService", "VoipService"
        )
        "Resources" = @(
            "InventoryService", "ReferenceDataService", "FileStorageService"
        )
        "Billing" = @(
            "BillingService", "ContractService", "PaidServicesReportService"
        )
        "Social" = @(
            "SocialRequestService", "CallRecordService"
        )
        "Infrastructure" = @(
            "CacheService", "BackupService", "MonitoringService",
            "RetryService", "FeatureFlagService", "UserActivityService",
            "EventStoreService", "ExportService", "CsvImportService",
            "BlacklistService", "CryptoProValidationService", "OcspClient",
            "OrderExecutionService", "ReadOnlyDbContext", "RehabPlanningService",
            "AuthService"
        )
    }
}

# Функция для обновления using директив в файле
function Update-UsingDirectives {
    param(
        [string]$FilePath
    )
    
    if (-not (Test-Path $FilePath)) {
        return
    }
    
    $content = Get-Content -Path $FilePath -Raw -Encoding UTF8
    $originalContent = $content
    $changed = $false
    
    # Обновляем using для сервисов
    foreach ($domain in $namespaceMapping["RehabCenter.Application.Services"].Keys) {
        foreach ($serviceName in $namespaceMapping["RehabCenter.Application.Services"][$domain]) {
            $oldUsing = "using RehabCenter.Application.Services;"
            $newUsing = "using RehabCenter.Application.Services.$domain;"
            
            # Заменяем using для сервисов
            if ($content -match "using RehabCenter\.Application\.Services;") {
                # Проверяем, используется ли этот сервис в файле
                $servicePattern = "\b$serviceName\b"
                if ($content -match $servicePattern) {
                    $content = $content -replace $oldUsing, $newUsing
                    $changed = $true
                }
            }
            
            # Обновляем using для интерфейсов
            $oldInterfaceUsing = "using RehabCenter.Application.Services.Interfaces;"
            $newInterfaceUsing = "using RehabCenter.Application.Services.Interfaces.$domain;"
            
            $interfaceName = "I$serviceName"
            if ($content -match "using RehabCenter\.Application\.Services\.Interfaces;") {
                if ($content -match "\b$interfaceName\b") {
                    $content = $content -replace $oldInterfaceUsing, $newInterfaceUsing
                    $changed = $true
                }
            }
        }
    }
    
    if ($changed) {
        Set-Content -Path $FilePath -Value $content -Encoding UTF8 -NoNewline
        Write-Host "  ✓ Обновлен: $FilePath" -ForegroundColor Green
        return $true
    }
    
    return $false
}

# Поиск всех .cs файлов
$filesToUpdate = Get-ChildItem -Path $basePath -Recurse -Filter "*.cs" | Where-Object {
    $_.FullName -notmatch "\\bin\\" -and
    $_.FullName -notmatch "\\obj\\" -and
    $_.FullName -notmatch "\\Migrations\\"
}

$updatedCount = 0
$totalCount = $filesToUpdate.Count

Write-Host "Найдено файлов для проверки: $totalCount" -ForegroundColor White
Write-Host ""

foreach ($file in $filesToUpdate) {
    if (Update-UsingDirectives -FilePath $file.FullName) {
        $updatedCount++
    }
}

Write-Host ""
Write-Host "============================================" -ForegroundColor Cyan
Write-Host "Итоги:" -ForegroundColor Cyan
Write-Host "  Обновлено файлов: $updatedCount из $totalCount" -ForegroundColor Green
Write-Host "============================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "ВАЖНО: После выполнения проверьте компиляцию:" -ForegroundColor Yellow
Write-Host "  dotnet build backend/backend/src/RehabCenter.API/RehabCenter.API.csproj" -ForegroundColor Gray
Write-Host ""

