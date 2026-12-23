# VigMate — Quick Test & Share Guide

## Option 1: Build in Unity (Recommended)

### Step 1: Open Unity
1. Open Unity Hub
2. Open project: `e:\User V\Projects\Vk_Chess`
3. Wait for project to load (may take 2-5 minutes first time)

### Step 2: Configure Build Settings
1. Go to: **File → Build Settings**
2. Platform: **Android** (should already be selected)
3. Click **Player Settings** button
4. Under **Other Settings**:
   - Package Name: `com.vigmate.chess`
   - Minimum API Level: **Android 6.0 (API 23)**
   - Target API Level: **Android 14 (API 34)**
   - Scripting Backend: **IL2CPP**
   - Target Architectures: **ARM64** ✓ (uncheck ARMv7)

### Step 3: Build APK
1. Back in Build Settings window
2. **UNCHECK** "Build App Bundle (Google Play)"
3. Click **Build**
4. Save as: `Builds/Android/VigMate_Debug.apk`
5. Wait for build (10-20 minutes depending on hardware)

### Step 4: Install to Your Device
#### Via USB:
```powershell
$adb = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
& $adb install -r "e:\User V\Projects\Vk_Chess\Builds\Android\VigMate_Debug.apk"
```

#### Or manually:
1. Copy APK to your phone via USB file transfer
2. On phone: tap APK file
3. Allow "Install from Unknown Sources" if prompted
4. Tap Install

---

## Option 2: Use Unity Build Menu (If ReleasePipeline is set up)

1. In Unity, go to: **Build VigMate → 🛠 Debug APK**
2. Wait for build to complete
3. APK will be at: `Builds/Release/VigMate_v1.0.0_1_debug.apk`
4. Install using ADB or file transfer

---

## Share via WhatsApp

### Method 1: Direct from Phone
1. Ensure APK is in your phone's **Downloads** or **Documents** folder
2. Open WhatsApp
3. Open chat with friend/group
4. Tap **📎** (attach) → **Document**
5. Navigate to APK file
6. Send!

### Method 2: Upload to Cloud First
1. Upload APK to Google Drive / Dropbox
2. Share link via WhatsApp
3. Recipient downloads from cloud

### Method 3: ADB Push to Phone
```powershell
$adb = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
$apk = "e:\User V\Projects\Vk_Chess\Builds\Android\VigMate_Debug.apk"
& $adb push $apk /sdcard/Download/VigMate_Debug.apk
```
Then share from phone's Downloads folder via WhatsApp.

---

## Testing Checklist

After installing on your device:

- [ ] App launches without crash
- [ ] Bootstrap scene loads
- [ ] Main menu appears
- [ ] Offline vs AI works (try Easy difficulty)
- [ ] Piece movement animations play
- [ ] Camera controls (pinch/zoom, rotate)
- [ ] Settings menu opens
- [ ] Profile screen shows (even if placeholder)

**Note:** Online features (matchmaking, rooms) require backend to be running.

---

## Troubleshooting

### "App not installed"
- Enable "Install from Unknown Sources" in phone settings
- Or: Settings → Security → Unknown Sources → Enable for this APK

### APK too large for WhatsApp (>100MB)
- WhatsApp has 100MB limit for documents
- Use Google Drive link instead
- Or compress/split with RAR (not recommended)

### Build fails in Unity
- Check Console for errors (red messages)
- Ensure all scenes are added to Build Settings
- Verify Android SDK/NDK paths in Unity Preferences
- Try: Edit → Preferences → External Tools → verify Android paths

### ADB device not detected
- Enable USB Debugging on phone: Settings → Developer Options
- If Developer Options hidden: tap Build Number 7 times
- Try different USB cable (some cables are charge-only)
- Run: `adb devices` to verify connection

---

## Quick Commands Reference

```powershell
# Check connected device
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" devices

# Install APK
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" install -r "path\to\VigMate.apk"

# Copy APK to phone
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" push "path\to\VigMate.apk" /sdcard/Download/

# Uninstall from device
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" uninstall com.vigmate.chess

# View device logs (useful for debugging crashes)
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" logcat -s Unity
```
