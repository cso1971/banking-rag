# Watch Council Sessions with tmux-like layout
# Creates Windows Terminal panes to monitor Agent Teams sessions in real-time

param(
    [string]$TopicSlug,
    [string]$LogDir = "council-log",
    [string]$BasePath = $PSScriptRoot,
    [switch]$UseWindowsTerminal = $true,
    [switch]$ListSessions = $false
)

# Import session detector
$detectorPath = Join-Path $PSScriptRoot "council-session-detector.ps1"
if (Test-Path $detectorPath) {
    . $detectorPath
} else {
    Write-Error "Cannot find council-session-detector.ps1"
    exit 1
}

# Find project root
$projectRoot = Find-ProjectRoot -BasePath $BasePath
if (-not $projectRoot) {
    Write-Error "Could not find council-console project root. Make sure you're running from council-console directory."
    exit 1
}

# List sessions and exit
if ($ListSessions) {
    $sessions = Get-ActiveSessions -BasePath $BasePath -LogDir $LogDir -MaxAgeMinutes 60
    exit 0
}

# Find session to watch
$sessionPath = $null
$agents = @()

if ($TopicSlug) {
    # Find specific session
    $allSessions = Get-CouncilLogDirs -RootPath $projectRoot -LogDir $LogDir
    $session = $allSessions | Where-Object { $_.TopicSlug -eq $TopicSlug } | Select-Object -First 1
    
    if ($session) {
        $sessionPath = $session.Path
        $agents = Get-CouncilAgents -RootPath $projectRoot -TopicSlug $TopicSlug -SessionPath $sessionPath
    } else {
        Write-Error "Session '$TopicSlug' not found"
        exit 1
    }
} else {
    # Find most recent active session
    $sessions = Get-ActiveSessions -BasePath $BasePath -LogDir $LogDir -MaxAgeMinutes 60
    
    if ($sessions.Count -eq 0) {
        Write-Host "No active council sessions found." -ForegroundColor Yellow
        Write-Host "Available sessions:" -ForegroundColor Cyan
        $allSessions = Get-CouncilLogDirs -RootPath $projectRoot -LogDir $LogDir
        foreach ($s in $allSessions | Sort-Object -Property LastModified -Descending | Select-Object -First 10) {
            Write-Host "  - $($s.TopicSlug)" -ForegroundColor Gray
        }
        Write-Host ""
        Write-Host "Usage: .\watch-council-tmux.ps1 -TopicSlug <slug>" -ForegroundColor Yellow
        exit 1
    }
    
    $session = $sessions[0]
    $sessionPath = $session.Path
    $agents = $session.Agents
    $TopicSlug = $session.TopicSlug
    
    Write-Host "Watching session: $TopicSlug" -ForegroundColor Green
}

# Normalize agent names for log files (remove spaces, lowercase)
function Get-LogFileName {
    param([string]$AgentName)
    $normalized = $AgentName -replace '\s+', '' -replace '[^a-zA-Z0-9]', ''
    return "$($normalized.ToLower()).log"
}

# Check if Windows Terminal is available
function Test-WindowsTerminal {
    $wtPath = Get-Command "wt.exe" -ErrorAction SilentlyContinue
    return $null -ne $wtPath
}

# Create Windows Terminal layout
function Start-WindowsTerminalLayout {
    param(
        [string]$SessionPath,
        [string[]]$Agents,
        [string]$TopicSlug
    )
    
    $logsPath = Join-Path $SessionPath "logs"
    $tempDir = Join-Path $env:TEMP "council-watch-$TopicSlug"
    New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
    
    # Create temporary PowerShell scripts for each pane
    $scriptFiles = @()
    $paneIndex = 0
    
    # Create scripts for each agent
    foreach ($agent in $agents) {
        $logFile = Join-Path $logsPath (Get-LogFileName -AgentName $agent)
        $scriptFile = Join-Path $tempDir "watch-$paneIndex.ps1"
        
        if (Test-Path $logFile) {
            $scriptContent = @"
`$Host.UI.RawUI.WindowTitle = '$agent - $TopicSlug'
Get-Content -Path '$logFile' -Wait -Tail 50
"@
        } else {
            $scriptContent = @"
`$Host.UI.RawUI.WindowTitle = '$agent - $TopicSlug'
Write-Host 'Waiting for $agent log...' -ForegroundColor Yellow
while (`$true) {
    if (Test-Path '$logFile') {
        Get-Content -Path '$logFile' -Wait -Tail 50
        break
    }
    Start-Sleep -Seconds 2
}
"@
        }
        
        Set-Content -Path $scriptFile -Value $scriptContent
        $scriptFiles += $scriptFile
        $paneIndex++
    }
    
    # Create status script
    $statusScript = Join-Path $tempDir "status.ps1"
    $statusContent = @"
`$Host.UI.RawUI.WindowTitle = 'Status - $TopicSlug'
`$SessionPath = '$SessionPath'
while (`$true) {
    Clear-Host
    Write-Host '=== Council Status ===' -ForegroundColor Cyan
    Write-Host ''
    `$roundFiles = Get-ChildItem -Path `$SessionPath -Filter 'round-*.md' -ErrorAction SilentlyContinue | Sort-Object Name
    if (`$roundFiles) {
        Write-Host 'Rounds completed:' -ForegroundColor Yellow
        `$roundFiles | ForEach-Object {
            `$roundNum = `$_.Name -replace 'round-|\.md', ''
            Write-Host "  Round `$roundNum - `$(`$_.LastWriteTime)" -ForegroundColor Gray
        }
    } else {
        Write-Host 'No rounds yet...' -ForegroundColor Yellow
    }
    `$decision = Get-ChildItem -Path `$SessionPath -Filter 'decision.md' -ErrorAction SilentlyContinue
    if (`$decision) {
        Write-Host ''
        Write-Host '✓ Decision reached!' -ForegroundColor Green
    }
    `$rejection = Get-ChildItem -Path `$SessionPath -Filter 'rejection.md' -ErrorAction SilentlyContinue
    if (`$rejection) {
        Write-Host ''
        Write-Host '✗ Topic rejected' -ForegroundColor Magenta
    }
    `$escalation = Get-ChildItem -Path `$SessionPath -Filter 'escalation.md' -ErrorAction SilentlyContinue
    if (`$escalation) {
        Write-Host ''
        Write-Host '⚠ Escalation' -ForegroundColor Yellow
    }
    Start-Sleep -Seconds 2
}
"@
    Set-Content -Path $statusScript -Value $statusContent
    $scriptFiles += $statusScript
    
    # Build Windows Terminal command with script files
    $commands = @()
    for ($i = 0; $i -lt $scriptFiles.Count; $i++) {
        $scriptFile = $scriptFiles[$i]
        $psCommand = "powershell -NoExit -File `"$scriptFile`""
        
        if ($i -eq 0) {
            # First pane - main window
            $commands += $psCommand
        } elseif ($i -lt ($agents.Count)) {
            # Split vertically for first row of agents
            if ($i -le ($agents.Count / 2)) {
                $commands += "split-pane -V $psCommand"
            } else {
                $commands += "split-pane -H $psCommand"
            }
        } else {
            # Status pane at the bottom
            $commands += "split-pane -H $psCommand"
        }
    }
    
    # Join all commands
    $fullCommand = $commands -join " ; "
    
    Write-Host "Launching Windows Terminal with $($agents.Count + 1) panes..." -ForegroundColor Cyan
    Write-Host "Session: $TopicSlug" -ForegroundColor Gray
    Write-Host "Agents: $($agents -join ', ')" -ForegroundColor Gray
    Write-Host "Temp scripts: $tempDir" -ForegroundColor DarkGray
    Write-Host ""
    
    # Execute Windows Terminal command
    Start-Process "wt.exe" -ArgumentList $fullCommand
}

# Create separate PowerShell windows (fallback) using temp script files
function Start-SeparateWindows {
    param(
        [string]$SessionPath,
        [string[]]$Agents,
        [string]$TopicSlug
    )
    
    $logsPath = Join-Path $SessionPath "logs"
    $tempDir = Join-Path $env:TEMP "council-watch-$TopicSlug"
    New-Item -ItemType Directory -Path $tempDir -Force | Out-Null
    
    $paneIndex = 0
    foreach ($agent in $agents) {
        $logFile = Join-Path $logsPath (Get-LogFileName -AgentName $agent)
        $scriptFile = Join-Path $tempDir "sep-$paneIndex.ps1"
        
        if (Test-Path $logFile) {
            $scriptContent = @"
`$Host.UI.RawUI.WindowTitle = '$agent - $TopicSlug'
Get-Content -Path '$logFile' -Wait -Tail 50
"@
        } else {
            $scriptContent = @"
`$Host.UI.RawUI.WindowTitle = '$agent - $TopicSlug'
Write-Host 'Waiting for $agent log...' -ForegroundColor Yellow
while (`$true) {
    if (Test-Path '$logFile') {
        Get-Content -Path '$logFile' -Wait -Tail 50
        break
    }
    Start-Sleep -Seconds 2
}
"@
        }
        
        Set-Content -Path $scriptFile -Value $scriptContent
        Start-Process "powershell.exe" -ArgumentList "-NoExit", "-File", $scriptFile
        $paneIndex++
    }
    
    # Status window via temp script
    $statusScript = Join-Path $tempDir "sep-status.ps1"
    $statusContent = @"
`$Host.UI.RawUI.WindowTitle = 'Status - $TopicSlug'
`$SessionPath = '$SessionPath'
while (`$true) {
    Clear-Host
    Write-Host '=== Council Status ===' -ForegroundColor Cyan
    Write-Host ''
    `$roundFiles = Get-ChildItem -Path `$SessionPath -Filter 'round-*.md' -ErrorAction SilentlyContinue | Sort-Object Name
    if (`$roundFiles) {
        Write-Host 'Rounds completed:' -ForegroundColor Yellow
        `$roundFiles | ForEach-Object {
            `$roundNum = `$_.Name -replace 'round-|\.md', ''
            Write-Host "  Round `$roundNum - `$(`$_.LastWriteTime)" -ForegroundColor Gray
        }
    } else {
        Write-Host 'No rounds yet...' -ForegroundColor Yellow
    }
    `$decision = Get-ChildItem -Path `$SessionPath -Filter 'decision.md' -ErrorAction SilentlyContinue
    if (`$decision) {
        Write-Host ''
        Write-Host 'Decision reached!' -ForegroundColor Green
    }
    `$rejection = Get-ChildItem -Path `$SessionPath -Filter 'rejection.md' -ErrorAction SilentlyContinue
    if (`$rejection) {
        Write-Host ''
        Write-Host 'Topic rejected' -ForegroundColor Magenta
    }
    `$escalation = Get-ChildItem -Path `$SessionPath -Filter 'escalation.md' -ErrorAction SilentlyContinue
    if (`$escalation) {
        Write-Host ''
        Write-Host 'Escalation' -ForegroundColor Yellow
    }
    Start-Sleep -Seconds 2
}
"@
    Set-Content -Path $statusScript -Value $statusContent
    Start-Process "powershell.exe" -ArgumentList "-NoExit", "-File", $statusScript
    
    Write-Host "Launched $($agents.Count + 1) separate PowerShell windows" -ForegroundColor Cyan
    Write-Host "Temp scripts: $tempDir" -ForegroundColor DarkGray
}

# Guard: ensure we have a valid session before launching panes
if (-not $sessionPath) {
    Write-Error "No session path resolved. Use -TopicSlug to specify a session, or wait for the council to create its log directory."
    Write-Host ""
    Write-Host "Available sessions:" -ForegroundColor Cyan
    $allSessions = Get-CouncilLogDirs -RootPath $projectRoot -LogDir $LogDir
    foreach ($s in $allSessions | Sort-Object -Property LastModified -Descending | Select-Object -First 10) {
        Write-Host "  - $($s.TopicSlug)" -ForegroundColor Gray
    }
    exit 1
}

# Main execution
if ($UseWindowsTerminal -and (Test-WindowsTerminal)) {
    Start-WindowsTerminalLayout -SessionPath $sessionPath -Agents $agents -TopicSlug $TopicSlug
} else {
    if ($UseWindowsTerminal) {
        Write-Warning "Windows Terminal not found. Falling back to separate windows."
    }
    Start-SeparateWindows -SessionPath $sessionPath -Agents $agents -TopicSlug $TopicSlug
}

Write-Host ""
Write-Host "Press any key to exit (windows will remain open)..." -ForegroundColor Gray
$null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
