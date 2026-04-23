# Quick test script for council session detector
# Usage: .\test-session-detector.ps1

. "$PSScriptRoot\council-session-detector.ps1"

Write-Host "Testing Council Session Detector" -ForegroundColor Cyan
Write-Host ""

$projectRoot = Find-ProjectRoot -BasePath $PSScriptRoot
if ($projectRoot) {
    Write-Host "Project root found: $projectRoot" -ForegroundColor Green
} else {
    Write-Host "Project root not found!" -ForegroundColor Red
    exit 1
}

Write-Host ""
Write-Host "Scanning for council sessions..." -ForegroundColor Yellow
$sessions = Get-ActiveSessions -BasePath $PSScriptRoot -MaxAgeMinutes 60

if ($sessions.Count -eq 0) {
    Write-Host "No active sessions found." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "All sessions:" -ForegroundColor Cyan
    $allSessions = Get-CouncilLogDirs -RootPath $projectRoot
    foreach ($s in $allSessions | Sort-Object -Property LastModified -Descending | Select-Object -First 10) {
        Write-Host "  - $($s.TopicSlug) (modified: $($s.LastModified))" -ForegroundColor Gray
    }
} else {
    Write-Host "Found $($sessions.Count) active session(s):" -ForegroundColor Green
    foreach ($session in $sessions) {
        Write-Host ""
        Write-Host "  Topic: $($session.TopicSlug)" -ForegroundColor Cyan
        Write-Host "  Path: $($session.Path)" -ForegroundColor Gray
        Write-Host "  Agents: $($session.Agents -join ', ')" -ForegroundColor Gray
        Write-Host "  Last Modified: $($session.LastModified)" -ForegroundColor Gray
    }
}

Write-Host ""
