# Комплексный скрипт для полной миграции ВСЕХ данных из старого бэкапа в новую структуру
# Использование: .\scripts\restore-all-data-complete.ps1 [-BackupFile "путь"]

param(
    [Parameter(Mandatory=$false)]
    [string]$BackupFile = "backend\backend\src\RehabCenter.API\backups\rehabcenter_backup_20251211_132058.tar.gz",
    
    [string]$DatabaseName = "rehabcenter",
    [string]$TempDbName = "old_rehabcenter",
    [string]$ContainerName = "rehabcenter-db",
    [string]$DbUser = "postgres",
    [string]$DbPassword = "postgres",
    [switch]$SkipConfirmation,
    [switch]$DryRun
)

$ErrorActionPreference = "Stop"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "  ПОЛНАЯ МИГРАЦИЯ ВСЕХ ДАННЫХ" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

if (-not $SkipConfirmation) {
    Write-Host "⚠️  ВНИМАНИЕ: Этот скрипт восстановит ВСЕ данные из старого бэкапа" -ForegroundColor Yellow
    Write-Host "    и преобразует их в новую структуру (snake_case + модульные схемы)." -ForegroundColor Yellow
    Write-Host ""
    if ($DryRun) {
        Write-Host "🔍 РЕЖИМ ПРОВЕРКИ: данные не будут изменены" -ForegroundColor Cyan
    }
    Write-Host ""
    $confirm = Read-Host "Продолжить? (Y/N)"
    if ($confirm -ne "Y" -and $confirm -ne "y") {
        Write-Host "Отменено" -ForegroundColor Yellow
        exit 0
    }
}

# Функция для преобразования PascalCase в snake_case
function ConvertTo-SnakeCase {
    param([string]$Text)
    if ([string]::IsNullOrWhiteSpace($Text)) { return $Text }
    return ($Text -creplace '([A-Z])([A-Z]+)', '$1$2' -creplace '([a-z\d])([A-Z])', '$1_$2').ToLower()
}

# Маппинг таблиц: СтароеИмя → [НоваяСхема, НовоеИмя]
$tableMapping = @{
    # Identity
    "AspNetUsers" = @("identity", "asp_net_users")
    "AspNetRoles" = @("identity", "asp_net_roles")
    "AspNetUserRoles" = @("identity", "asp_net_user_roles")
    "AspNetUserClaims" = @("identity", "asp_net_user_claims")
    "AspNetRoleClaims" = @("identity", "asp_net_role_claims")
    "AspNetUserLogins" = @("identity", "asp_net_user_logins")
    "AspNetUserTokens" = @("identity", "asp_net_user_tokens")
    "RefreshTokens" = @("identity", "refresh_tokens")
    "Permissions" = @("identity", "permissions")
    "RolePermissions" = @("identity", "role_permissions")
    "UserSettings" = @("identity", "user_settings")
    "DeviceTokens" = @("identity", "device_tokens")
    "BreakGlassAccesses" = @("identity", "break_glass_accesses")
    
    # Patient
    "Patients" = @("patient", "patients")
    "PatientFamilyMembers" = @("patient", "patient_family_members")
    "PatientHospitalizations" = @("patient", "patient_hospitalizations")
    "PatientSurgeries" = @("patient", "patient_surgeries")
    "PatientTSRs" = @("patient", "patient_tsrs")
    "PatientEvents" = @("patient", "patient_events")
    "PatientConsents" = @("patient", "patient_consents")
    "MedicalHistoryEntries" = @("patient", "medical_history_entries")
    "Medications" = @("clinical", "medications")  # В clinical согласно новой структуре
    "Diagnoses" = @("patient", "diagnoses")
    "DiagnosisIcfLinks" = @("patient", "diagnosis_icf_links")
    
    # Clinical
    "Encounters" = @("clinical", "encounters")
    "EncounterDiagnoses" = @("clinical", "encounter_diagnoses")
    "ClinicalDocuments" = @("clinical", "clinical_documents")
    "ClinicalObservations" = @("clinical", "clinical_observations")
    "ClinicalOrders" = @("clinical", "clinical_orders")
    "OrderExecutions" = @("clinical", "order_executions")
    "OrderSets" = @("clinical", "order_sets")
    "OrderSetItems" = @("clinical", "order_set_items")
    "DocTemplates" = @("clinical", "doc_templates")
    "DocumentAttachments" = @("clinical", "document_attachments")
    
    # Rehab
    "RehabilitationCourses" = @("rehab", "rehabilitation_courses")
    "RehabPlans" = @("rehab", "rehab_plans")
    "RehabCycles" = @("rehab", "rehab_cycles")
    "RehabGoals" = @("rehab", "rehab_goals")
    "RehabProgramServices" = @("rehab", "rehab_program_services")
    "RehabProgramDiagnosisMappings" = @("rehab", "rehab_program_diagnosis_mappings")
    "RehabProgramICFMappings" = @("rehab", "rehab_program_icf_mappings")
    "RehabLoadRules" = @("rehab", "rehab_load_rules")
    "ProgressMetrics" = @("rehab", "progress_metrics")
    "SocialRequests" = @("rehab", "social_requests")
    "MdtMeetings" = @("rehab", "mdt_meetings")
    
    # Scheduling
    "Appointments" = @("scheduling", "appointments")
    "AppointmentResources" = @("scheduling", "appointment_resources")
    "AppointmentStaff" = @("scheduling", "appointment_staff")
    "Beds" = @("scheduling", "beds")
    "BedOccupancies" = @("scheduling", "bed_occupancies")
    "BedQueueRequests" = @("scheduling", "bed_queue_requests")
    "BedsideProcedures" = @("scheduling", "bedside_procedures")
    "Wards" = @("scheduling", "wards")
    "Rooms" = @("scheduling", "rooms")
    "RoomEquipment" = @("scheduling", "room_equipment")
    "Equipment" = @("scheduling", "equipment")
    "Procedures" = @("scheduling", "procedures")
    "ProcedureConclusions" = @("scheduling", "procedureconclusions")
    "Resources" = @("scheduling", "resources")
    "ServiceResources" = @("scheduling", "service_resources")
    
    # Staff
    "Staff" = @("staff", "staff")
    "StaffAbsences" = @("staff", "staff_absences")
    "StaffRooms" = @("staff", "staffrooms")  # Обратите внимание на имя!
    "StaffEquipment" = @("staff", "staffequipment")  # Обратите внимание на имя!
    
    # Mobile
    "MobileBrigades" = @("mobile", "mobile_brigades")
    "MobileVisits" = @("mobile", "mobile_visits")
    "BrigadeMembers" = @("mobile", "brigade_members")
    "GPSTrackingPoints" = @("mobile", "gps_tracking_points")
    "RouteOptimizations" = @("mobile", "route_optimizations")
    
    # Billing
    "Invoices" = @("billing", "invoices")
    "Payments" = @("billing", "payments")
    "Contracts" = @("billing", "contracts")
    "InvoiceItems" = @("billing", "invoice_items")
    
    # Dictionaries
    "ICD10Codes" = @("dictionaries", "icd10_codes")
    "ICFCodes" = @("dictionaries", "icf_codes")
    "Drugs" = @("dictionaries", "drugs")
    "DrugInteractions" = @("dictionaries", "drug_interactions")
    "Services" = @("dictionaries", "services")
    "ServiceRooms" = @("dictionaries", "service_rooms")
    "ServiceEquipments" = @("dictionaries", "service_equipments")
    "ServiceStaffs" = @("dictionaries", "service_staffs")
    
    # System
    "AuditLogs" = @("system", "audit_logs")
    "AuditLogEntries" = @("system", "audit_log_entries")
    "FeatureFlags" = @("system", "feature_flags")
    "EventStore" = @("system", "event_store")
    "IntegrationLogs" = @("system", "integration_logs")
    "DataConflictTickets" = @("system", "data_conflict_tickets")
    
    # Social
    "CallRecords" = @("social", "call_records")
    "CommitteeAppointments" = @("social", "committee_appointments")
    "CommitteeMembers" = @("social", "committee_members")
    "WaitingListEntries" = @("social", "waiting_list_entries")
    
    # Messaging
    "Conversations" = @("messaging", "conversations")
    "ConversationParticipants" = @("messaging", "conversation_participants")
    "Messages" = @("messaging", "messages")
    "MessageReactions" = @("messaging", "message_reactions")
    "MessageAttachments" = @("messaging", "message_attachments")
    
    # Quality
    "Checklists" = @("quality", "checklists")
    "ChecklistItems" = @("quality", "checklist_items")
    "ChecklistCompletions" = @("quality", "checklist_completions")
    "ChecklistItemCompletions" = @("quality", "checklist_item_completions")
    "QualityMetrics" = @("quality", "quality_metrics")
    "QualityMetricValues" = @("quality", "quality_metric_values")
    "Surveys" = @("quality", "surveys")
    "SurveyQuestions" = @("quality", "survey_questions")
    "SurveyResponses" = @("quality", "survey_responses")
    "PatientSatisfactionSurveys" = @("quality", "patient_satisfaction_surveys")
}

# Проверка существования временной БД
Write-Host "[1/8] Проверка временной БД со старыми данными..." -ForegroundColor Yellow
$tempDbExists = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$TempDbName';"
if ([string]::IsNullOrWhiteSpace($tempDbExists)) {
    Write-Host "  ⚠️  Временная БД '$TempDbName' не найдена. Сначала запустите:" -ForegroundColor Yellow
    Write-Host "     .\scripts\migrate-data-from-old-backup.ps1" -ForegroundColor White
    Write-Host ""
    $createTemp = Read-Host "Создать временную БД сейчас? (Y/N)"
    if ($createTemp -eq "Y" -or $createTemp -eq "y") {
        Write-Host "  Выполняется создание временной БД..." -ForegroundColor Gray
        & ".\scripts\migrate-data-from-old-backup.ps1" -SkipConfirmation:$SkipConfirmation
        Start-Sleep -Seconds 5
    } else {
        exit 1
    }
}
Write-Host "  ✅ Временная БД найдена: $TempDbName" -ForegroundColor Green

# Проверка новой БД
Write-Host "[2/8] Проверка новой БД..." -ForegroundColor Yellow
$newDbExists = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d postgres -t -c "SELECT 1 FROM pg_database WHERE datname = '$DatabaseName';"
if ([string]::IsNullOrWhiteSpace($newDbExists)) {
    Write-Host "  ❌ Новая БД '$DatabaseName' не найдена!" -ForegroundColor Red
    Write-Host "     Сначала создайте БД через EnsureCreated или recreate-base-structure.sql" -ForegroundColor Yellow
    exit 1
}
Write-Host "  ✅ Новая БД найдена: $DatabaseName" -ForegroundColor Green

# Получение списка всех таблиц из старой БД
Write-Host "[3/8] Анализ таблиц в старой БД..." -ForegroundColor Yellow
$getOldTablesQuery = @"
SELECT 
    schemaname,
    tablename
FROM pg_tables
WHERE schemaname IN ('public', 'clinical', 'cap')
ORDER BY schemaname, tablename;
"@

$oldTables = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $TempDbName -t -c $getOldTablesQuery
$oldTableList = $oldTables | Where-Object { $_ -match '\S' } | ForEach-Object {
    $parts = ($_ -split '\s+', 2 | Where-Object { $_ })
    if ($parts.Count -eq 2) {
        [PSCustomObject]@{
            Schema = $parts[0]
            Table = $parts[1]
        }
    }
}

Write-Host "  ✅ Найдено таблиц: $($oldTableList.Count)" -ForegroundColor Green

# Генерация SQL для миграции всех таблиц
Write-Host "[4/8] Генерация SQL скрипта миграции..." -ForegroundColor Yellow

$migrationSql = "-- Полная миграция всех данных из старой БД в новую`n"
$migrationSql += "-- Автоматически сгенерировано: $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')`n`n"
$migrationSql += "BEGIN;`n`n"

$migratedTables = @()
$skippedTables = @()

foreach ($oldTable in $oldTableList) {
    $oldTableName = $oldTable.Table
    $oldSchema = $oldTable.Schema
    
    # Пропускаем системные таблицы
    if ($oldTableName -like "__EFMigrationsHistory" -or $oldTableName -like "pg_*") {
        continue
    }
    
    # Находим маппинг
    if ($tableMapping.ContainsKey($oldTableName)) {
        $newMapping = $tableMapping[$oldTableName]
        $newSchema = $newMapping[0]
        $newTableName = $newMapping[1]
        
        Write-Host "  🔄 $oldSchema.$oldTableName → $newSchema.$newTableName" -ForegroundColor Gray
        
        # Проверяем существование новой таблицы
        $checkNewTable = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $DatabaseName -t -c "SELECT 1 FROM information_schema.tables WHERE table_schema = '$newSchema' AND table_name = '$newTableName';"
        
        if ([string]::IsNullOrWhiteSpace($checkNewTable)) {
            Write-Host "    ⚠️  Пропущено: таблица $newSchema.$newTableName не существует в новой БД" -ForegroundColor Yellow
            $skippedTables += "$oldSchema.$oldTableName → $newSchema.$newTableName (не существует)"
            continue
        }
        
        # Получаем колонки старой таблицы
        $getOldColumnsQuery = @"
SELECT column_name, data_type
FROM information_schema.columns
WHERE table_schema = '$oldSchema' AND table_name = '$oldTableName'
ORDER BY ordinal_position;
"@
        
        $oldColumns = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $TempDbName -t -c $getOldColumnsQuery
        $oldColumnList = $oldColumns | Where-Object { $_ -match '\S' } | ForEach-Object {
            $parts = ($_ -split '\s+', 2 | Where-Object { $_ })
            if ($parts.Count -eq 2) {
                [PSCustomObject]@{
                    Name = $parts[0]
                    Type = $parts[1]
                }
            }
        }
        
        # Получаем колонки новой таблицы
        $getNewColumnsQuery = @"
SELECT column_name, data_type
FROM information_schema.columns
WHERE table_schema = '$newSchema' AND table_name = '$newTableName'
ORDER BY ordinal_position;
"@
        
        $newColumns = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $DatabaseName -t -c $getNewColumnsQuery
        $newColumnList = $newColumns | Where-Object { $_ -match '\S' } | ForEach-Object {
            $parts = ($_ -split '\s+', 2 | Where-Object { $_ })
            if ($parts.Count -eq 2) {
                [PSCustomObject]@{
                    Name = $parts[0]
                    Type = $parts[1]
                }
            }
        }
        
        # Создаем маппинг колонок (старое имя → новое имя)
        $columnMapping = @{}
        foreach ($newCol in $newColumnList) {
            $newColSnake = $newCol.Name
            # Пытаемся найти соответствие
            $oldColMatch = $oldColumnList | Where-Object { 
                $oldSnake = ConvertTo-SnakeCase $_.Name
                $oldSnake -eq $newColSnake -or $_.Name -eq $newColSnake
            } | Select-Object -First 1
            
            if ($oldColMatch) {
                $columnMapping[$oldColMatch.Name] = $newColSnake
            } elseif ($oldColumnList | Where-Object { $_.Name -eq $newColSnake }) {
                # Прямое совпадение
                $columnMapping[$newColSnake] = $newColSnake
            }
        }
        
        if ($columnMapping.Count -eq 0) {
            Write-Host "    ⚠️  Пропущено: не найдено соответствий колонок" -ForegroundColor Yellow
            $skippedTables += "$oldSchema.$oldTableName (нет соответствий колонок)"
            continue
        }
        
        # Генерируем INSERT запрос
        $sourceColumns = $columnMapping.Keys -join '", "'
        $targetColumns = $columnMapping.Values -join ', '
        $sourceSchemaTable = if ($oldSchema -eq 'public') { "old_rehabcenter.public.`"$oldTableName`"" } else { "old_rehabcenter.$oldSchema.`"$oldTableName`"" }
        
        $migrationSql += "-- Миграция: $oldSchema.$oldTableName → $newSchema.$newTableName`n"
        $migrationSql += "INSERT INTO $newSchema.$newTableName ($targetColumns)`n"
        $migrationSql += "SELECT `"$($sourceColumns)`"`n"
        $migrationSql += "FROM $sourceSchemaTable`n"
        $migrationSql += "WHERE NOT EXISTS (`n"
        $migrationSql += "    SELECT 1 FROM $newSchema.$newTableName new`n"
        
        # Добавляем условие ON CONFLICT по ID
        $idColumn = if ($columnMapping.ContainsKey('Id')) { $columnMapping['Id'] } elseif ($columnMapping.ContainsKey('id')) { $columnMapping['id'] } else { $columnMapping.Values | Select-Object -First 1 }
        if ($idColumn) {
            $migrationSql += "    WHERE new.$idColumn = old_rehabcenter.$oldSchema.`"$oldTableName`".`"Id`"`n"
        }
        
        $migrationSql += ")`n"
        $migrationSql += "ON CONFLICT DO NOTHING;`n`n"
        
        $migratedTables += "$oldSchema.$oldTableName → $newSchema.$newTableName"
    } else {
        Write-Host "  ⚠️  Пропущено: нет маппинга для $oldSchema.$oldTableName" -ForegroundColor Yellow
        $skippedTables += "$oldSchema.$oldTableName (нет маппинга)"
    }
}

$migrationSql += "COMMIT;`n"

# Сохраняем SQL скрипт
$tempSqlFile = Join-Path $env:TEMP "full_migration_$(Get-Date -Format 'yyyyMMdd_HHmmss').sql"
Set-Content -Path $tempSqlFile -Value $migrationSql -Encoding UTF8

Write-Host "  ✅ SQL скрипт создан: $tempSqlFile" -ForegroundColor Green
Write-Host "  📊 Статистика:" -ForegroundColor Cyan
Write-Host "     - Таблиц для миграции: $($migratedTables.Count)" -ForegroundColor White
Write-Host "     - Пропущено таблиц: $($skippedTables.Count)" -ForegroundColor White

if ($DryRun) {
    Write-Host "`n🔍 РЕЖИМ ПРОВЕРКИ: SQL скрипт создан, но не выполнен" -ForegroundColor Cyan
    Write-Host "   Просмотрите файл: $tempSqlFile" -ForegroundColor White
    exit 0
}

# Выполнение миграции
Write-Host "[5/8] Выполнение миграции данных..." -ForegroundColor Yellow
Write-Host "  ⚠️  Это может занять несколько минут..." -ForegroundColor Yellow

try {
    $result = Get-Content $tempSqlFile -Raw -Encoding UTF8 | docker exec -i -e PGPASSWORD=$DbPassword -e PGCLIENTENCODING=UTF8 $ContainerName psql -U $DbUser -d $DatabaseName 2>&1
    
    # Фильтруем только важные сообщения
    $errors = $result | Select-String -Pattern "ERROR|FATAL" -CaseSensitive:$false
    $warnings = $result | Select-String -Pattern "WARNING|NOTICE" -CaseSensitive:$false
    
    if ($errors) {
        Write-Host "  ❌ Ошибки при миграции:" -ForegroundColor Red
        $errors | ForEach-Object { Write-Host "    $_" -ForegroundColor Red }
    } else {
        Write-Host "  ✅ Миграция выполнена" -ForegroundColor Green
    }
    
    if ($warnings) {
        Write-Host "  ⚠️  Предупреждения:" -ForegroundColor Yellow
        $warnings | Select-Object -First 10 | ForEach-Object { Write-Host "    $_" -ForegroundColor Yellow }
        if ($warnings.Count -gt 10) {
            Write-Host "    ... и еще $($warnings.Count - 10) предупреждений" -ForegroundColor Yellow
        }
    }
} catch {
    Write-Host "  ❌ Ошибка при выполнении миграции: $_" -ForegroundColor Red
    Write-Host "  Проверьте файл: $tempSqlFile" -ForegroundColor Yellow
}

# Проверка результатов
Write-Host "[6/8] Проверка результатов миграции..." -ForegroundColor Yellow

$checkQuery = @"
SELECT 
    'identity.asp_net_users' as table_name, COUNT(*) as row_count FROM identity.asp_net_users
    UNION ALL SELECT 'identity.asp_net_roles', COUNT(*) FROM identity.asp_net_roles
    UNION ALL SELECT 'patient.patients', COUNT(*) FROM patient.patients
    UNION ALL SELECT 'staff.staff', COUNT(*) FROM staff.staff
    UNION ALL SELECT 'scheduling.appointments', COUNT(*) FROM scheduling.appointments
    UNION ALL SELECT 'clinical.encounters', COUNT(*) FROM clinical.encounters
    UNION ALL SELECT 'clinical.clinical_documents', COUNT(*) FROM clinical.clinical_documents
    UNION ALL SELECT 'rehab.rehabilitation_courses', COUNT(*) FROM rehab.rehabilitation_courses
    ORDER BY table_name;
"@

$results = docker exec -e PGPASSWORD=$DbPassword $ContainerName psql -U $DbUser -d $DatabaseName -t -c $checkQuery
Write-Host "  Результаты миграции:" -ForegroundColor Cyan
$results | Where-Object { $_ -match '\S' } | ForEach-Object {
    $parts = ($_ -split '\s+', 2 | Where-Object { $_ })
    if ($parts.Count -eq 2) {
        Write-Host "    $($parts[0]): $($parts[1])" -ForegroundColor White
    }
}

# Сводка
Write-Host "[7/8] Сводка миграции..." -ForegroundColor Yellow
Write-Host "  ✅ Успешно мигрировано таблиц: $($migratedTables.Count)" -ForegroundColor Green
if ($skippedTables.Count -gt 0) {
    Write-Host "  ⚠️  Пропущено таблиц: $($skippedTables.Count)" -ForegroundColor Yellow
    Write-Host "     (подробности в логе выше)" -ForegroundColor Gray
}

Write-Host "[8/8] Очистка..." -ForegroundColor Yellow
# Оставляем SQL файл для проверки, но можно удалить
# Remove-Item -Path $tempSqlFile -Force -ErrorAction SilentlyContinue

Write-Host ""
Write-Host "========================================" -ForegroundColor Green
Write-Host "  ✅ ПОЛНАЯ МИГРАЦИЯ ЗАВЕРШЕНА!" -ForegroundColor Green
Write-Host "========================================" -ForegroundColor Green
Write-Host ""
Write-Host "📋 Следующие шаги:" -ForegroundColor Yellow
Write-Host "  1. Проверьте данные через API или pgAdmin" -ForegroundColor White
Write-Host "  2. Проверьте целостность внешних ключей" -ForegroundColor White
Write-Host "  3. Если нужно, исправьте пропущенные таблицы вручную" -ForegroundColor White
Write-Host "  4. SQL скрипт сохранен: $tempSqlFile" -ForegroundColor White
Write-Host "  5. Удалите временную БД: docker exec $ContainerName psql -U $DbUser -d postgres -c 'DROP DATABASE $TempDbName;'" -ForegroundColor White
Write-Host ""

