# VigMate - Install to Device
$adb = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
$apk = "e:\User V\Projects\Vk_Chess\Builds\Release\VigMate_v1.0.0_1_debug.apk"

Write-Host "=== Installing VigMate to Device ===" -ForegroundColor Cyan
Write-Host ""

# Check device
Write-Host "Checking device connection..." -ForegroundColor Yellow
& $adb devices
Write-Host ""

if (-not (Test-Path $apk)) {
    Write-Host "ERROR: APK not found at: $apk" -ForegroundColor Red
    Write-Host "Build may still be in progress or failed." -ForegroundColor Yellow
    Write-Host "Check: Builds\Release\ for APK files" -ForegroundColor Gray
    exit 1
}

$apkSize = [math]::Round((Get-Item $apk).Length / 1MB, 2)
Write-Host "Found APK: $apkSize MB" -ForegroundColor Green
Write-Host ""

Write-Host "Installing... (this may take 1-2 minutes)" -ForegroundColor Yellow
& $adb install -r $apk

if ($LASTEXITCODE -eq 0) {
    Write-Host ""
    Write-Host "✅ SUCCESS! VigMate installed on your device!" -ForegroundColor Green
    Write-Host ""
    Write-Host "You can now:" -ForegroundColor Cyan
    Write-Host "  1. Launch the app on your phone" -ForegroundColor White
    Write-Host "  2. Test gameplay features" -ForegroundColor White
    Write-Host "  3. Share APK via WhatsApp (see share-apk.ps1)" -ForegroundColor White
} else {
    Write-Host ""
    Write-Host "❌ Installation failed" -ForegroundColor Red
    Write-Host "Common fixes:" -ForegroundColor Yellow
    Write-Host "  - Enable USB debugging on phone" -ForegroundColor Gray
    Write-Host "  - Allow installation from Unknown Sources" -ForegroundColor Gray
    Write-Host "  - Try different USB cable" -ForegroundColor Gray
}
