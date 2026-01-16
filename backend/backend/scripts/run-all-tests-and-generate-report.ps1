# Скрипт для запуска всех тестов и генерации отчета
param(
    [string]$OutputFile = "TEST_RESULTS_COMPLETE.md",
    [switch]$GenerateCoverage = $true
)

$ErrorActionPreference = "Stop"
$ProgressPreference = "SilentlyContinue"

Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "  ЗАПУСК ТЕСТОВ И ГЕНЕРАЦИЯ ОТЧЕТА" -ForegroundColor Green
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host ""

$scriptPath = Split-Path -Parent $MyInvocation.MyCommand.Path
$backendPath = Join-Path $scriptPath ".."
$backendPath = Resolve-Path $backendPath

Set-Location $backendPath

$results = @{
    TotalTests = 0
    PassedTests = 0
    FailedTests = 0
    SkippedTests = 0
    Duration = ""
    TestProjects = @()
    Coverage = ""
    Timestamp = Get-Date -Format "yyyy-MM-dd HH:mm:ss"
}

# Список тестовых проектов
$testProjects = @(
    "src\RehabCenter.Application.Tests\RehabCenter.Application.Tests.csproj",
    "src\RehabCenter.API.Tests\RehabCenter.API.Tests.csproj",
    "tests\RehabCenter.Tests\RehabCenter.Tests.csproj"
)

Write-Host "📋 Найдено тестовых проектов: $($testProjects.Count)" -ForegroundColor Cyan
Write-Host ""

$allResults = @()
$totalPassed = 0
$totalFailed = 0
$totalSkipped = 0

foreach ($project in $testProjects) {
    $projectPath = Join-Path $backendPath $project
    if (-not (Test-Path $projectPath)) {
        Write-Host "⚠️  Проект не найден: $project" -ForegroundColor Yellow
        continue
    }
    
    $projectName = Split-Path -Leaf (Split-Path -Parent $project)
    Write-Host "🧪 Запуск тестов: $projectName" -ForegroundColor Yellow
    
    $trxFile = Join-Path $backendPath "test-results-$projectName.trx"
    $coverageFile = Join-Path $backendPath "coverage-$projectName.cobertura.xml"
    
    # Запуск тестов
    $testArgs = @(
        "test",
        "`"$projectPath`"",
        "--no-build",
        "--verbosity", "normal",
        "--logger", "trx;LogFileName=$trxFile",
        "--logger", "console;verbosity=normal"
    )
    
    if ($GenerateCoverage) {
        $testArgs += "--collect:`"XPlat Code Coverage`""
    }
    
    try {
        $testOutput = & dotnet $testArgs 2>&1 | Out-String
        
        # Парсинг результатов
        $passedMatch = [regex]::Match($testOutput, "Passed!\s+(\d+)")
        $failedMatch = [regex]::Match($testOutput, "Failed!\s+(\d+)")
        $totalMatch = [regex]::Match($testOutput, "Total tests:\s+(\d+)")
        
        $passed = if ($passedMatch.Success) { [int]$passedMatch.Groups[1].Value } else { 0 }
        $failed = if ($failedMatch.Success) { [int]$failedMatch.Groups[1].Value } else { 0 }
        $total = if ($totalMatch.Success) { [int]$totalMatch.Groups[1].Value } else { 0 }
        
        $totalPassed += $passed
        $totalFailed += $failed
        $totalSkipped += ($total - $passed - $failed)
        
        $projectResult = @{
            Name = $projectName
            Total = $total
            Passed = $passed
            Failed = $failed
            Skipped = $total - $passed - $failed
            Status = if ($failed -eq 0) { "✅ Успешно" } else { "❌ Есть ошибки" }
        }
        
        $allResults += $projectResult
        
        Write-Host "   ✅ Успешно: $passed" -ForegroundColor Green
        Write-Host "   ❌ Провалено: $failed" -ForegroundColor $(if ($failed -gt 0) { "Red" } else { "Gray" })
        Write-Host "   ⏭️  Пропущено: $($total - $passed - $failed)" -ForegroundColor Gray
        Write-Host ""
    }
    catch {
        Write-Host "   ❌ Ошибка при запуске тестов: $_" -ForegroundColor Red
        $projectResult = @{
            Name = $projectName
            Total = 0
            Passed = 0
            Failed = 0
            Skipped = 0
            Status = "❌ Ошибка запуска"
        }
        $allResults += $projectResult
    }
}

# Генерация отчета
Write-Host "📊 Генерация отчета..." -ForegroundColor Cyan

$report = @"
# ПОЛНЫЙ ОТЧЕТ О РЕЗУЛЬТАТАХ ТЕСТИРОВАНИЯ

**Дата:** $($results.Timestamp)  
**Версия:** 1.0  
**Статус:** Завершено

---

## ОБЩАЯ СТАТИСТИКА

| Метрика | Значение |
|---------|----------|
| **Всего тестов** | $($totalPassed + $totalFailed + $totalSkipped) |
| **Успешных** | $totalPassed ✅ |
| **Проваленных** | $totalFailed ❌ |
| **Пропущенных** | $totalSkipped ⏭️ |
| **Успешность** | $([math]::Round(($totalPassed / ($totalPassed + $totalFailed)) * 100, 2))% |

---

## РЕЗУЛЬТАТЫ ПО ПРОЕКТАМ

| Проект | Всего | Успешно | Провалено | Пропущено | Статус |
|--------|-------|---------|-----------|-----------|--------|
"@

foreach ($result in $allResults) {
    $report += "| $($result.Name) | $($result.Total) | $($result.Passed) | $($result.Failed) | $($result.Skipped) | $($result.Status) |`n"
}

$report += @"

---

## ДЕТАЛЬНАЯ СТАТИСТИКА

### RehabCenter.Application.Tests
**Назначение:** Юнит-тесты для Application слоя

**Статистика:**
- Всего тестов: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Application.Tests" } | Select-Object -ExpandProperty Total)
- Успешных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Application.Tests" } | Select-Object -ExpandProperty Passed)
- Проваленных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Application.Tests" } | Select-Object -ExpandProperty Failed)

### RehabCenter.API.Tests
**Назначение:** Интеграционные тесты для API слоя

**Статистика:**
- Всего тестов: $($allResults | Where-Object { $_.Name -eq "RehabCenter.API.Tests" } | Select-Object -ExpandProperty Total)
- Успешных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.API.Tests" } | Select-Object -ExpandProperty Passed)
- Проваленных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.API.Tests" } | Select-Object -ExpandProperty Failed)

### RehabCenter.Tests
**Назначение:** Общие тесты (Infrastructure, Background Services)

**Статистика:**
- Всего тестов: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Tests" } | Select-Object -ExpandProperty Total)
- Успешных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Tests" } | Select-Object -ExpandProperty Passed)
- Проваленных: $($allResults | Where-Object { $_.Name -eq "RehabCenter.Tests" } | Select-Object -ExpandProperty Failed)

---

## РЕКОМЕНДАЦИИ

1. ✅ Все успешные тесты работают корректно
2. ⚠️ Необходимо исправить проваленные тесты (если есть)
3. 📈 Рекомендуется увеличить покрытие кода до 70%+
4. 🔄 Настроить автоматический запуск тестов в CI/CD

---

## СЛЕДУЮЩИЕ ШАГИ

1. Анализ проваленных тестов (если есть)
2. Увеличение покрытия кода
3. Добавление новых тестов для недостаточно покрытых модулей
4. Интеграция в CI/CD pipeline

---

**Обновлено:** $($results.Timestamp)
"@

$outputPath = Join-Path $backendPath $OutputFile
$report | Out-File -FilePath $outputPath -Encoding UTF8

Write-Host ""
Write-Host "✅ Отчет сохранен: $outputPath" -ForegroundColor Green
Write-Host ""
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "  РЕЗУЛЬТАТЫ" -ForegroundColor Green
Write-Host "════════════════════════════════════════" -ForegroundColor Green
Write-Host "Всего тестов: $($totalPassed + $totalFailed + $totalSkipped)" -ForegroundColor White
Write-Host "Успешных: $totalPassed" -ForegroundColor Green
Write-Host "Проваленных: $totalFailed" -ForegroundColor $(if ($totalFailed -gt 0) { "Red" } else { "Gray" })
Write-Host "Пропущенных: $totalSkipped" -ForegroundColor Gray
Write-Host ""

