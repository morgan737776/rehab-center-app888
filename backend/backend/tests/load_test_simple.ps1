# Simplified Load Test Script
# Fixed encoding issues

param(
    [int]$ConcurrentUsers = 5,
    [int]$RequestsPerUser = 10,
    [string]$BaseUrl = "http://localhost:5000/api"
)

$ErrorActionPreference = "Continue"
$results = @()

Write-Host "=== Load Test ===" -ForegroundColor Cyan

# Get auth token
Write-Host "Getting auth token..." -ForegroundColor Yellow
try {
    $loginBody = @{
        email = "admin@rehabcenter.local"
        password = "Admin123!"
    } | ConvertTo-Json

    $loginResponse = Invoke-RestMethod -Uri "$BaseUrl/auth/login" -Method Post -Body $loginBody -ContentType "application/json" -ErrorAction Stop
    
    $token = if ($loginResponse.accessToken) { $loginResponse.accessToken } else { $loginResponse.token }
    
    if (-not $token) {
        throw "Token is empty"
    }
    
    $headers = @{
        "Authorization" = "Bearer $token"
        "Content-Type" = "application/json"
    }
    
    Write-Host "Token obtained" -ForegroundColor Green
} catch {
    Write-Host "Error getting token: $_" -ForegroundColor Red
    exit 1
}

# Test endpoints
$endpoints = @(
    "/patients?page=1&pageSize=20",
    "/staff",
    "/appointments?page=1&pageSize=20",
    "/dashboard/stats",
    "/beds/available"
)

Write-Host "`nStarting load test..." -ForegroundColor Yellow
Write-Host "Concurrent Users: $ConcurrentUsers" -ForegroundColor White
Write-Host "Requests per User: $RequestsPerUser" -ForegroundColor White
Write-Host "Total Requests: $($ConcurrentUsers * $RequestsPerUser * $endpoints.Count)" -ForegroundColor White

$startTime = Get-Date
$allResults = @()

# Run load test
$jobs = @()
for ($i = 1; $i -le $ConcurrentUsers; $i++) {
    $job = Start-Job -ScriptBlock {
        param($baseUrl, $token, $endpoints, $requestsPerUser)
        
        $jobHeaders = @{
            "Authorization" = "Bearer $token"
            "Content-Type" = "application/json"
        }
        
        $results = @()
        for ($j = 1; $j -le $requestsPerUser; $j++) {
            foreach ($endpoint in $endpoints) {
                try {
                    $stopwatch = [System.Diagnostics.Stopwatch]::StartNew()
                    $response = Invoke-WebRequest -Uri "$baseUrl$endpoint" -Method GET -Headers $jobHeaders -UseBasicParsing -ErrorAction Stop
                    $stopwatch.Stop()
                    
                    $results += @{
                        Endpoint = $endpoint
                        Success = $true
                        StatusCode = $response.StatusCode
                        ResponseTime = $stopwatch.ElapsedMilliseconds
                        Timestamp = Get-Date
                    }
                } catch {
                    $results += @{
                        Endpoint = $endpoint
                        Success = $false
                        StatusCode = if ($_.Exception.Response) { [int]$_.Exception.Response.StatusCode.value__ } else { 0 }
                        ResponseTime = 0
                        Error = $_.Exception.Message
                        Timestamp = Get-Date
                    }
                }
            }
            Start-Sleep -Milliseconds (Get-Random -Minimum 100 -Maximum 300)
        }
        return $results
    } -ArgumentList $BaseUrl, $token, $endpoints, $RequestsPerUser
    $jobs += $job
}

# Wait for completion
Write-Host "Waiting for jobs to complete..." -ForegroundColor Yellow
$jobs | Wait-Job | Out-Null

# Collect results
foreach ($job in $jobs) {
    $jobResults = Receive-Job -Job $job
    $allResults += $jobResults
    Remove-Job -Job $job
}

$endTime = Get-Date
$duration = ($endTime - $startTime).TotalSeconds

# Analyze results
$total = $allResults.Count
$successful = ($allResults | Where-Object { $_.Success }).Count
$failed = $total - $successful
$successRate = if ($total -gt 0) { ($successful / $total) * 100 } else { 0 }

$successfulResults = $allResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 }
$avgResponseTime = if ($successfulResults) { ($successfulResults | Measure-Object -Property ResponseTime -Average).Average } else { 0 }
$minResponseTime = if ($successfulResults) { ($successfulResults | Measure-Object -Property ResponseTime -Minimum).Minimum } else { 0 }
$maxResponseTime = if ($successfulResults) { ($successfulResults | Measure-Object -Property ResponseTime -Maximum).Maximum } else { 0 }

$sorted = $successfulResults | Sort-Object ResponseTime
$p95Index = [math]::Floor($sorted.Count * 0.95)
$p95ResponseTime = if ($sorted.Count -gt 0 -and $p95Index -lt $sorted.Count) { $sorted[$p95Index].ResponseTime } else { 0 }

$requestsPerSecond = if ($duration -gt 0) { $total / $duration } else { 0 }

# Display results
Write-Host "`n=== Results ===" -ForegroundColor Cyan
Write-Host "Total Requests: $total" -ForegroundColor White
Write-Host "Successful: $successful ($([math]::Round($successRate, 2))%)" -ForegroundColor $(if ($successRate -ge 95) { "Green" } else { "Yellow" })
Write-Host "Failed: $failed" -ForegroundColor $(if ($failed -eq 0) { "Green" } else { "Red" })
Write-Host "Duration: $([math]::Round($duration, 2))s" -ForegroundColor White
Write-Host "Requests/sec: $([math]::Round($requestsPerSecond, 2))" -ForegroundColor Cyan
Write-Host "Avg Response Time: $([math]::Round($avgResponseTime, 2))ms" -ForegroundColor Cyan
Write-Host "Min Response Time: $([math]::Round($minResponseTime, 2))ms" -ForegroundColor Green
Write-Host "Max Response Time: $([math]::Round($maxResponseTime, 2))ms" -ForegroundColor Yellow
Write-Host "P95 Response Time: $([math]::Round($p95ResponseTime, 2))ms" -ForegroundColor Cyan

# Endpoint statistics
Write-Host "`n=== Endpoint Statistics ===" -ForegroundColor Cyan
$endpointStats = $allResults | Group-Object Endpoint | ForEach-Object {
    $endpointResults = $_.Group
    $successfulCount = ($endpointResults | Where-Object { $_.Success }).Count
    $successfulEndpointResults = $endpointResults | Where-Object { $_.Success -and $_.ResponseTime -gt 0 }
    $avgTime = if ($successfulEndpointResults) { ($successfulEndpointResults | Measure-Object -Property ResponseTime -Average).Average } else { 0 }
    
    [PSCustomObject]@{
        Endpoint = $_.Name
        Total = $endpointResults.Count
        Successful = $successfulCount
        Failed = $endpointResults.Count - $successfulCount
        SuccessRate = [math]::Round(($successfulCount / $endpointResults.Count) * 100, 2)
        AvgResponseTime = [math]::Round($avgTime, 2)
    }
} | Sort-Object AvgResponseTime -Descending

$endpointStats | Format-Table -AutoSize

# Save results
$report = @{
    TestParameters = @{
        ConcurrentUsers = $ConcurrentUsers
        RequestsPerUser = $RequestsPerUser
        DurationSeconds = $duration
    }
    Summary = @{
        Total = $total
        Successful = $successful
        Failed = $failed
        SuccessRate = [math]::Round($successRate, 2)
        RequestsPerSecond = [math]::Round($requestsPerSecond, 2)
        AvgResponseTime = [math]::Round($avgResponseTime, 2)
        MinResponseTime = [math]::Round($minResponseTime, 2)
        MaxResponseTime = [math]::Round($maxResponseTime, 2)
        P95ResponseTime = [math]::Round($p95ResponseTime, 2)
    }
    EndpointStatistics = $endpointStats
    Timestamp = Get-Date
}

$report | ConvertTo-Json -Depth 10 | Out-File "load_test_results_final.json" -Encoding UTF8
Write-Host "`nResults saved to load_test_results_final.json" -ForegroundColor Green

# Performance score
$performanceScore = 100
if ($successRate -lt 95) { $performanceScore -= (95 - $successRate) * 2 }
if ($avgResponseTime -gt 500) { $performanceScore -= 20 } elseif ($avgResponseTime -gt 300) { $performanceScore -= 10 } elseif ($avgResponseTime -gt 200) { $performanceScore -= 5 }
if ($p95ResponseTime -gt 1000) { $performanceScore -= 15 } elseif ($p95ResponseTime -gt 500) { $performanceScore -= 10 }
if ($performanceScore -lt 0) { $performanceScore = 0 }

$grade = if ($performanceScore -ge 90) { "Excellent" } elseif ($performanceScore -ge 75) { "Good" } elseif ($performanceScore -ge 60) { "Fair" } else { "Needs Optimization" }
Write-Host "`nPerformance Score: $([math]::Round($performanceScore, 1))/100 - $grade" -ForegroundColor $(if ($performanceScore -ge 90) { "Green" } elseif ($performanceScore -ge 75) { "Yellow" } else { "Red" })

