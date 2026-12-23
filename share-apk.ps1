# VigMate - Prepare APK for WhatsApp Sharing
$adb = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
$apk = "e:\User V\Projects\Vk_Chess\Builds\Release\VigMate_v1.0.0_1_debug.apk"
$phonePath = "/sdcard/Download/VigMate_Debug.apk"

Write-Host "=== Preparing VigMate APK for WhatsApp Sharing ===" -ForegroundColor Cyan
Write-Host ""

if (-not (Test-Path $apk)) {
    Write-Host "ERROR: APK not found" -ForegroundColor Red
    exit 1
}

$apkSize = [math]::Round((Get-Item $apk).Length / 1MB, 2)
Write-Host "APK size: $apkSize MB" -ForegroundColor Green

if ($apkSize -gt 100) {
    Write-Host ""
    Write-Host "⚠️  WARNING: APK is larger than 100MB" -ForegroundColor Yellow
    Write-Host "WhatsApp document limit is 100MB. Consider:" -ForegroundColor Yellow
    Write-Host "  - Upload to Google Drive and share link instead" -ForegroundColor Gray
    Write-Host "  - Use file transfer apps like ShareIt" -ForegroundColor Gray
    Write-Host ""
}

Write-Host ""
Write-Host "Choose sharing method:" -ForegroundColor Yellow
Write-Host "  [1] Copy APK to phone's Download folder (then share from phone)" -ForegroundColor White
Write-Host "  [2] Open APK location in Explorer (manual copy)" -ForegroundColor White
Write-Host "  [3] Show instructions for Google Drive upload" -ForegroundColor White
Write-Host ""
$choice = Read-Host "Enter choice (1-3)"

switch ($choice) {
    "1" {
        Write-Host ""
        Write-Host "Copying APK to phone..." -ForegroundColor Yellow
        & $adb push $apk $phonePath
        if ($LASTEXITCODE -eq 0) {
            Write-Host ""
            Write-Host "✅ APK copied to phone's Download folder!" -ForegroundColor Green
            Write-Host ""
            Write-Host "On your phone:" -ForegroundColor Cyan
            Write-Host "  1. Open WhatsApp" -ForegroundColor White
            Write-Host "  2. Select contact or group" -ForegroundColor White
            Write-Host "  3. Tap 📎 (attach) → Document" -ForegroundColor White
            Write-Host "  4. Navigate to Downloads → VigMate_Debug.apk" -ForegroundColor White
            Write-Host "  5. Send!" -ForegroundColor White
        }
    }
    "2" {
        Write-Host ""
        Write-Host "Opening APK location..." -ForegroundColor Yellow
        explorer.exe /select,"$apk"
        Write-Host ""
        Write-Host "Copy the APK file to your phone via:" -ForegroundColor Cyan
        Write-Host "  - USB file transfer" -ForegroundColor White
        Write-Host "  - Email to yourself" -ForegroundColor White
        Write-Host "  - Upload to Google Drive" -ForegroundColor White
    }
    "3" {
        Write-Host ""
        Write-Host "=== Google Drive Upload Instructions ===" -ForegroundColor Cyan
        Write-Host ""
        Write-Host "1. Go to: https://drive.google.com" -ForegroundColor White
        Write-Host "2. Click 'New' → 'File upload'" -ForegroundColor White
        Write-Host "3. Select: $apk" -ForegroundColor Gray
        Write-Host "4. Wait for upload to complete" -ForegroundColor White
        Write-Host "5. Right-click uploaded file → 'Get link'" -ForegroundColor White
        Write-Host "6. Set to 'Anyone with the link can view'" -ForegroundColor White
        Write-Host "7. Copy link" -ForegroundColor White
        Write-Host "8. Share link via WhatsApp" -ForegroundColor White
        Write-Host ""
        Write-Host "Opening APK location..." -ForegroundColor Yellow
        explorer.exe /select,"$apk"
    }
    default {
        Write-Host "Invalid choice" -ForegroundColor Red
    }
}
