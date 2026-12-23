# VigMate Quick Build & Install Script
# Builds debug APK and installs to connected Android device via ADB

$ErrorActionPreference = "Stop"
$projectPath = "e:\User V\Projects\Vk_Chess"
$unityPath   = "C:\Program Files\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
$adbPath     = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
$buildDir    = "$projectPath\Builds\Android"
$apkName     = "VigMate_Debug.apk"
$outputPath  = "$buildDir\$apkName"

Write-Host "=== VigMate Quick Build & Install ===" -ForegroundColor Cyan
Write-Host ""

# Check Unity exists
if (-not (Test-Path $unityPath)) {
    Write-Host "ERROR: Unity not found at $unityPath" -ForegroundColor Red
    exit 1
}

# Check device connected
Write-Host "Checking for connected Android device..." -ForegroundColor Yellow
$devices = & $adbPath devices 2>&1 | Select-String -Pattern "device$"
if (-not $devices) {
    Write-Host "ERROR: No Android device connected. Connect via USB and enable USB debugging." -ForegroundColor Red
    exit 1
}
Write-Host "Device connected: OK" -ForegroundColor Green
Write-Host ""

# Create build directory
New-Item -ItemType Directory -Force -Path $buildDir | Out-Null

# Unity build command
Write-Host "Building debug APK with Unity..." -ForegroundColor Yellow
Write-Host "This will take 5-15 minutes depending on your hardware." -ForegroundColor Gray
Write-Host ""

$buildMethod = "ReleasePipeline.BuildDebugAPK"
$logFile = "$projectPath\Builds\build.log"

$unityArgs = @(
    "-quit",
    "-batchmode",
    "-nographics",
    "-projectPath", $projectPath,
    "-executeMethod", $buildMethod,
    "-logFile", $logFile
)

Write-Host "Command: Unity.exe $($unityArgs -join ' ')" -ForegroundColor Gray
Write-Host ""

$process = Start-Process -FilePath $unityPath -ArgumentList $unityArgs -PassThru -Wait
$exitCode = $process.ExitCode

Write-Host ""
if ($exitCode -ne 0) {
    Write-Host "ERROR: Unity build failed with exit code $exitCode" -ForegroundColor Red
    Write-Host "Check log: $logFile" -ForegroundColor Yellow
    if (Test-Path $logFile) {
        Write-Host "`n--- Last 20 lines of build log ---" -ForegroundColor Yellow
        Get-Content $logFile -Tail 20
    }
    exit $exitCode
}

# Check APK exists
if (-not (Test-Path $outputPath)) {
    Write-Host "ERROR: APK not found at $outputPath" -ForegroundColor Red
    Write-Host "Build may have succeeded but output path is different." -ForegroundColor Yellow
    Write-Host "Check: $buildDir" -ForegroundColor Yellow
    exit 1
}

$apkSize = (Get-Item $outputPath).Length / 1MB
Write-Host "Build succeeded! APK size: $([math]::Round($apkSize, 2)) MB" -ForegroundColor Green
Write-Host ""

# Install to device
Write-Host "Installing to device..." -ForegroundColor Yellow
& $adbPath install -r $outputPath 2>&1
if ($LASTEXITCODE -ne 0) {
    Write-Host "ERROR: ADB install failed" -ForegroundColor Red
    exit $LASTEXITCODE
}

Write-Host ""
Write-Host "=== SUCCESS ===" -ForegroundColor Green
Write-Host "VigMate installed on your device!" -ForegroundColor Green
Write-Host ""
Write-Host "APK location: $outputPath" -ForegroundColor Cyan
Write-Host "Share this APK via WhatsApp or any file-sharing app." -ForegroundColor Cyan
Write-Host ""
Write-Host "To share via WhatsApp:" -ForegroundColor Yellow
Write-Host "1. Copy APK to your phone's Downloads folder" -ForegroundColor Gray
Write-Host "2. Open WhatsApp, select contact/group" -ForegroundColor Gray
Write-Host "3. Attach file → Browse → select VigMate_Debug.apk" -ForegroundColor Gray
