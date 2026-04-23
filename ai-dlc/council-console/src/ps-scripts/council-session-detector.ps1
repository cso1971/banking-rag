# Council Session Detector
# Helper script to detect active council sessions and read configuration

param(
    [string]$LogDir = "council-log",
    [string]$BasePath = $PSScriptRoot,
    [int]$MaxAgeMinutes = 30
)

# Find project root (council-console/)
function Find-ProjectRoot {
    $current = $BasePath
    while ($current -and $current -ne (Split-Path $current)) {
        if (Test-Path (Join-Path $current "council-models")) {
            return $current
        }
        $current = Split-Path $current
    }
    return $null
}

# Get all council log directories
function Get-CouncilLogDirs {
    param([string]$RootPath)
    
    $logDirs = @()
    $councilLogPath = Join-Path $RootPath $LogDir
    
    # Check root council-log
    if (Test-Path $councilLogPath) {
        $dirs = Get-ChildItem -Path $councilLogPath -Directory -ErrorAction SilentlyContinue
        foreach ($dir in $dirs) {
            $logDirs += @{
                TopicSlug = $dir.Name
                Path = $dir.FullName
                LogsPath = Join-Path $dir.FullName "logs"
                LastModified = $dir.LastWriteTime
            }
        }
    }
    
    # Check council-models/*/council-log (legacy locations)
    $modelsPath = Join-Path $RootPath "council-models"
    if (Test-Path $modelsPath) {
        $modelDirs = Get-ChildItem -Path $modelsPath -Directory -ErrorAction SilentlyContinue
        foreach ($modelDir in $modelDirs) {
            $modelLogPath = Join-Path $modelDir.FullName $LogDir
            if (Test-Path $modelLogPath) {
                $dirs = Get-ChildItem -Path $modelLogPath -Directory -ErrorAction SilentlyContinue
                foreach ($dir in $dirs) {
                    $logDirs += @{
                        TopicSlug = $dir.Name
                        Path = $dir.FullName
                        LogsPath = Join-Path $dir.FullName "logs"
                        LastModified = $dir.LastWriteTime
                    }
                }
            }
        }
    }
    
    return $logDirs
}

# Check if session is active (has recent activity)
function Test-SessionActive {
    param(
        [hashtable]$Session,
        [int]$MaxAgeMinutes
    )
    
    $cutoff = (Get-Date).AddMinutes(-$MaxAgeMinutes)
    
    # Check if directory was modified recently
    if ($Session.LastModified -gt $cutoff) {
        return $true
    }
    
    # Check if any log files were modified recently
    if (Test-Path $Session.LogsPath) {
        $logFiles = Get-ChildItem -Path $Session.LogsPath -File -ErrorAction SilentlyContinue
        foreach ($file in $logFiles) {
            if ($file.LastWriteTime -gt $cutoff) {
                return $true
            }
        }
    }
    
    # Check if round files were modified recently
    $roundFiles = Get-ChildItem -Path $Session.Path -Filter "round-*.md" -ErrorAction SilentlyContinue
    foreach ($file in $roundFiles) {
        if ($file.LastWriteTime -gt $cutoff) {
            return $true
        }
    }
    
    return $false
}

# Parse a council.config.json and return Coordinator + teammate names
function Read-AgentsFromConfig {
    param([string]$ConfigPath)
    
    $config = Get-Content $ConfigPath -Raw | ConvertFrom-Json
    $agents = @("Coordinator")
    if ($config.agents.teammates) {
        foreach ($teammate in $config.agents.teammates) {
            $agents += $teammate.name
        }
    }
    return $agents
}

# Read council config to get agent names.
# When $SessionPath is provided the function first checks whether the session
# lives inside a model-specific council-log directory
# (council-models/{model}/council-log/{slug}) and, if so, reads the config of
# that model. This ensures adversarial-debate, parallel-investigation,
# story-refinement-pipeline, etc. each return their own teammate list.
function Get-CouncilAgents {
    param(
        [string]$RootPath,
        [string]$TopicSlug,
        [string]$SessionPath = $null
    )
    
    $modelsPath = Join-Path $RootPath "council-models"
    
    # --- Strategy 1: match session path to its owning model directory ---
    if ($SessionPath -and (Test-Path $modelsPath)) {
        $normalizedSession = $SessionPath.Replace('/', '\')
        $normalizedModels  = $modelsPath.Replace('/', '\')
        
        if ($normalizedSession.StartsWith($normalizedModels, [System.StringComparison]::OrdinalIgnoreCase)) {
            $relative = $normalizedSession.Substring($normalizedModels.Length).TrimStart('\')
            $modelName = ($relative -split '\\')[0]
            
            if ($modelName) {
                # Walk up from the model dir looking for council.config.json
                # (handles nested stages like story-refinement-pipeline/stage-1-refinery)
                $searchDir = Join-Path $modelsPath $modelName
                $configPath = Join-Path $searchDir "council.config.json"
                
                if (-not (Test-Path $configPath)) {
                    # Try one level deeper (e.g. stage-1-refinery)
                    $subDirs = Get-ChildItem -Path $searchDir -Directory -ErrorAction SilentlyContinue
                    foreach ($sub in $subDirs) {
                        $candidateLogDir = Join-Path $sub.FullName $LogDir
                        if ($normalizedSession.StartsWith($candidateLogDir.Replace('/', '\'), [System.StringComparison]::OrdinalIgnoreCase)) {
                            $configPath = Join-Path $sub.FullName "council.config.json"
                            break
                        }
                    }
                }
                
                if (Test-Path $configPath) {
                    try {
                        return Read-AgentsFromConfig -ConfigPath $configPath
                    } catch {
                        # Fall through to next strategy
                    }
                }
            }
        }
    }
    
    # --- Strategy 2: scan all model configs and return the first found ---
    if (Test-Path $modelsPath) {
        $modelDirs = Get-ChildItem -Path $modelsPath -Directory -ErrorAction SilentlyContinue
        foreach ($modelDir in $modelDirs) {
            $configPath = Join-Path $modelDir.FullName "council.config.json"
            if (Test-Path $configPath) {
                try {
                    return Read-AgentsFromConfig -ConfigPath $configPath
                } catch {
                    # Continue to next config
                }
            }
        }
    }
    
    # --- Fallback ---
    return @("Coordinator", "Product Analyst", "Architect", "QA Strategist")
}

# Main function: Get active sessions
function Get-ActiveSessions {
    param(
        [string]$BasePath = $PSScriptRoot,
        [string]$LogDir = "council-log",
        [int]$MaxAgeMinutes = 30
    )
    
    $projectRoot = Find-ProjectRoot -BasePath $BasePath
    if (-not $projectRoot) {
        Write-Error "Could not find council-console project root"
        return @()
    }
    
    $allSessions = Get-CouncilLogDirs -RootPath $projectRoot -LogDir $LogDir
    $activeSessions = @()
    
    foreach ($session in $allSessions) {
        if (Test-SessionActive -Session $session -MaxAgeMinutes $MaxAgeMinutes) {
            $agents = Get-CouncilAgents -RootPath $projectRoot -TopicSlug $session.TopicSlug -SessionPath $session.Path
            $session.Agents = $agents
            $activeSessions += $session
        }
    }
    
    # Sort by last modified (most recent first)
    $activeSessions = $activeSessions | Sort-Object -Property LastModified -Descending
    
    return $activeSessions
}

# Export functions (only when loaded as a module)
if ($MyInvocation.MyCommand.ScriptBlock.Module) {
    Export-ModuleMember -Function Get-ActiveSessions, Get-CouncilAgents, Read-AgentsFromConfig, Find-ProjectRoot
}

# If run directly, show active sessions
if ($MyInvocation.InvocationName -ne '.') {
    $sessions = Get-ActiveSessions -BasePath $BasePath -LogDir $LogDir -MaxAgeMinutes $MaxAgeMinutes
    
    if ($sessions.Count -eq 0) {
        Write-Host "No active council sessions found." -ForegroundColor Yellow
        exit 0
    }
    
    Write-Host "Active Council Sessions:" -ForegroundColor Cyan
    Write-Host ""
    
    for ($i = 0; $i -lt $sessions.Count; $i++) {
        $session = $sessions[$i]
        Write-Host "[$i] $($session.TopicSlug)" -ForegroundColor Green
        Write-Host "    Path: $($session.Path)" -ForegroundColor Gray
        Write-Host "    Last Modified: $($session.LastModified)" -ForegroundColor Gray
        Write-Host "    Agents: $($session.Agents -join ', ')" -ForegroundColor Gray
        Write-Host ""
    }
    
    return $sessions
}
