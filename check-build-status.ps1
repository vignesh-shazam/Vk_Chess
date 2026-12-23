# VigMate Build Status Checker
# Run this anytime to check if your Unity build is finished

Clear-Host
Write-Host "════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host "    VigMate Build Status Checker" -ForegroundColor Cyan
Write-Host "════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# 1. Check if Unity is running
$unityProcess = Get-Process -Name "Unity" -ErrorAction SilentlyContinue
if ($unityProcess) {
    $elapsed = (Get-Date) - $unityProcess.StartTime
    Write-Host "⏳ BUILD IN PROGRESS" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "   Unity is building..." -ForegroundColor White
    Write-Host "   Time elapsed: $([math]::Floor($elapsed.TotalMinutes)) min $($elapsed.Seconds) sec" -ForegroundColor Gray
    Write-Host "   Typical build time: 10-20 minutes" -ForegroundColor Gray
    Write-Host ""
    Write-Host "   👀 In Unity Editor:" -ForegroundColor Cyan
    Write-Host "   • Check bottom-right corner for progress bar" -ForegroundColor White
    Write-Host "   • Status shows 'Compiling...', 'Building...', etc." -ForegroundColor White
    Write-Host ""
} else {
    Write-Host "○ Unity is not running" -ForegroundColor Gray
    Write-Host "   Either build hasn''t started yet, or it finished" -ForegroundColor Gray
    Write-Host ""
}

# 2. Check for APK file
Write-Host "──────────────────────────────────────────────" -ForegroundColor Gray
Write-Host ""

$apkLocations = @(
    "e:\User V\Projects\Vk_Chess\Builds\Release\VigMate_v1.0.0_1_debug.apk",
    "e:\User V\Projects\Vk_Chess\Builds\Android\VigMate_Debug.apk"
)

$foundApk = $null
foreach ($path in $apkLocations) {
    if (Test-Path $path) {
        $foundApk = $path
        break
    }
}

if ($foundApk) {
    $apkInfo = Get-Item $foundApk
    $sizeMB = [math]::Round($apkInfo.Length / 1MB, 2)
    $created = $apkInfo.LastWriteTime
    
    Write-Host "✅ BUILD COMPLETE!" -ForegroundColor Green
    Write-Host ""
    Write-Host "   📦 APK Created" -ForegroundColor Cyan
    Write-Host "   • Size: $sizeMB MB" -ForegroundColor White
    Write-Host "   • Location: $foundApk" -ForegroundColor Gray
    Write-Host "   • Created: $($created.ToString('yyyy-MM-dd HH:mm:ss'))" -ForegroundColor Gray
    Write-Host ""
    Write-Host "   🚀 Next Steps:" -ForegroundColor Cyan
    Write-Host "   1. Connect your phone via USB (enable USB debugging)" -ForegroundColor White
    Write-Host "   2. Run: .\install-to-device.ps1" -ForegroundColor Yellow
    Write-Host "   3. After testing, run: .\share-apk.ps1 (for WhatsApp)" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "   Or open APK location:" -ForegroundColor Cyan
    Write-Host "   explorer.exe /select,`"$foundApk`"" -ForegroundColor Gray
    Write-Host ""
} else {
    Write-Host "❌ NO APK FOUND" -ForegroundColor Red
    Write-Host ""
    Write-Host "   APK hasn''t been created yet." -ForegroundColor White
    Write-Host ""
    
    if (-not $unityProcess) {
        Write-Host "   🔧 To build:" -ForegroundColor Cyan
        Write-Host "   1. Open Unity Hub" -ForegroundColor White
        Write-Host "   2. Open project: Vk_Chess" -ForegroundColor White
        Write-Host "   3. In Unity: Build VigMate → 🛠 Debug APK" -ForegroundColor White
        Write-Host "   4. Wait 10-20 minutes" -ForegroundColor White
        Write-Host "   5. Run this script again to check" -ForegroundColor White
        Write-Host ""
    }
}

# 3. Additional Unity Editor indicators
Write-Host "──────────────────────────────────────────────" -ForegroundColor Gray
Write-Host ""
Write-Host "💡 How to Know Build is Finished in Unity:" -ForegroundColor Cyan
Write-Host ""
Write-Host "   ✓ Progress bar at bottom-right disappears" -ForegroundColor White
Write-Host "   ✓ Console shows: 'Build succeeded' or 'Build completed'" -ForegroundColor White
Write-Host "   ✓ File Explorer opens showing the APK (auto)" -ForegroundColor White
Write-Host "   ✓ Unity becomes responsive again (not frozen)" -ForegroundColor White
Write-Host ""
Write-Host "════════════════════════════════════════════════" -ForegroundColor Cyan
Write-Host ""

# Offer to check again
if ($unityProcess -and -not $foundApk) {
    Write-Host "Press any key to check again, or Ctrl+C to exit..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    & $MyInvocation.MyCommand.Path
}
