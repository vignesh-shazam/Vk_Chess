# VigMate Build Progress Monitor
param([int]$RefreshSeconds = 10)

$logFile = "e:\User V\Projects\Vk_Chess\Builds\build.log"
$apkPath = "e:\User V\Projects\Vk_Chess\Builds\Release\VigMate_v1.0.0_1_debug.apk"

function Get-BuildProgress {
    if (-not (Test-Path $logFile)) {
        return @{ Stage = "Initializing"; Percent = 0; Message = "Waiting for Unity to start..." }
    }
    
    $content = Get-Content $logFile -Tail 100 -ErrorAction SilentlyContinue | Out-String
    $allContent = Get-Content $logFile -Raw -ErrorAction SilentlyContinue
    
    # Build stages and their approximate percentages
    $stages = @{
        "Refreshing native plugins"             = @{ Percent = 5;  Stage = "Loading project" }
        "Initialize engine"                     = @{ Percent = 10; Stage = "Initializing Unity" }
        "Rebuilding Library"                    = @{ Percent = 15; Stage = "Importing assets" }
        "Compiling shader"                      = @{ Percent = 25; Stage = "Compiling shaders" }
        "Compiling scripts"                     = @{ Percent = 30; Stage = "Compiling C# scripts" }
        "Building Player"                       = @{ Percent = 40; Stage = "Building Android player" }
        "Building Gradle project"               = @{ Percent = 50; Stage = "Setting up Gradle" }
        "gradle.properties"                     = @{ Percent = 55; Stage = "Configuring Gradle" }
        "Picking Best Architecture"             = @{ Percent = 60; Stage = "Optimizing for ARM64" }
        "Starting Gradle"                       = @{ Percent = 65; Stage = "Running Gradle build" }
        "Task :launcher:preBuild"               = @{ Percent = 70; Stage = "Pre-build tasks" }
        "Task :launcher:compileDebug"           = @{ Percent = 75; Stage = "Compiling native code" }
        "Task :unityLibrary:bundleDebug"        = @{ Percent = 80; Stage = "Bundling Unity library" }
        "Task :launcher:mergeDebugNativeLibs"   = @{ Percent = 85; Stage = "Merging native libraries" }
        "Task :launcher:packageDebug"           = @{ Percent = 90; Stage = "Packaging APK" }
        "Task :launcher:assembleDebug"          = @{ Percent = 95; Stage = "Assembling APK" }
        "Build completed"                       = @{ Percent = 100; Stage = "Complete" }
    }
    
    # Find the most recent stage
    $currentStage = @{ Percent = 0; Stage = "Starting"; Message = "" }
    
    foreach ($pattern in $stages.Keys | Sort-Object { $stages[$_].Percent }) {
        if ($allContent -match [regex]::Escape($pattern)) {
            $currentStage = $stages[$pattern].Clone()
            $currentStage.Message = $pattern
        }
    }
    
    # Check for APK completion
    if (Test-Path $apkPath) {
        return @{ Percent = 100; Stage = "Complete"; Message = "APK created successfully!" }
    }
    
    # Check for errors
    if ($content -match "Build failed|Error building Player|failed with exit code") {
        return @{ Percent = 0; Stage = "Failed"; Message = "Build failed - check log for details" }
    }
    
    return $currentStage
}

function Show-ProgressBar {
    param([int]$Percent, [string]$Stage, [string]$Message)
    
    $barWidth = 50
    $filled = [math]::Floor($barWidth * $Percent / 100)
    $empty = $barWidth - $filled
    
    $bar = ("[" + ("█" * $filled) + ("░" * $empty) + "]")
    
    $color = if ($Percent -eq 100) { "Green" } 
             elseif ($Percent -ge 75) { "Cyan" }
             elseif ($Percent -ge 50) { "Yellow" }
             else { "White" }
    
    Write-Host "`r$bar $Percent% - $Stage" -NoNewline -ForegroundColor $color
}

Clear-Host
Write-Host "=== VigMate Build Progress Monitor ===" -ForegroundColor Cyan
Write-Host "Monitoring: $logFile" -ForegroundColor Gray
Write-Host "Refreshing every $RefreshSeconds seconds (Ctrl+C to stop)" -ForegroundColor Gray
Write-Host ""

$startTime = Get-Date
$lastPercent = -1

while ($true) {
    $progress = Get-BuildProgress
    $elapsed = (Get-Date) - $startTime
    
    # Only update display if progress changed
    if ($progress.Percent -ne $lastPercent) {
        Write-Host "`r$(' ' * 100)`r" -NoNewline
        Show-ProgressBar -Percent $progress.Percent -Stage $progress.Stage -Message $progress.Message
        $lastPercent = $progress.Percent
    }
    
    # Show elapsed time
    $elapsedStr = "{0:D2}:{1:D2}" -f $elapsed.Minutes, $elapsed.Seconds
    Write-Host "  [$elapsedStr]" -NoNewline -ForegroundColor Gray
    
    if ($progress.Percent -eq 100 -or $progress.Stage -eq "Failed") {
        Write-Host ""
        Write-Host ""
        
        if ($progress.Percent -eq 100) {
            $apkSize = [math]::Round((Get-Item $apkPath).Length / 1MB, 2)
            Write-Host "✅ BUILD COMPLETE!" -ForegroundColor Green
            Write-Host ""
            Write-Host "APK: $apkSize MB" -ForegroundColor Cyan
            Write-Host "Location: $apkPath" -ForegroundColor Gray
            Write-Host ""
            Write-Host "Next steps:" -ForegroundColor Yellow
            Write-Host "  .\install-to-device.ps1   # Install to phone" -ForegroundColor Cyan
            Write-Host "  .\share-apk.ps1           # Share via WhatsApp" -ForegroundColor Cyan
        } else {
            Write-Host "❌ BUILD FAILED" -ForegroundColor Red
            Write-Host ""
            Write-Host "Check log for errors:" -ForegroundColor Yellow
            Write-Host "  $logFile" -ForegroundColor Cyan
            Write-Host ""
            Write-Host "Last 10 lines:" -ForegroundColor Yellow
            Get-Content $logFile -Tail 10 -ErrorAction SilentlyContinue | ForEach-Object {
                if ($_ -match "error|fail") {
                    Write-Host "  $_" -ForegroundColor Red
                } else {
                    Write-Host "  $_" -ForegroundColor Gray
                }
            }
        }
        break
    }
    
    Start-Sleep -Seconds $RefreshSeconds
}
