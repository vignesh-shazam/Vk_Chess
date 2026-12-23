# VigMate — Quick Build Guide

## ✅ FASTEST METHOD: Build in Unity Editor

### Step 1: Open Unity
1. Launch **Unity Hub**
2. Click on project: **Vk_Chess**
3. Wait 2-5 minutes for project to load

### Step 2: Build APK
In Unity menu, choose **ONE** of these:

**Option A: Use Build Menu (Easiest)**
- Go to: **Build VigMate → 🛠 Debug APK (Development + USB)**
- Wait 10-20 minutes
- APK saved to: `Builds/Release/VigMate_v1.0.0_1_debug.apk`

**Option B: Standard Build Settings**
- Go to: **File → Build Settings**
- Platform: **Android** (should be selected)
- **UNCHECK** "Build App Bundle"
- Click: **Build**
- Save as: `Builds/Android/VigMate_Debug.apk`

### Step 3: Install to Phone
After build completes, run in PowerShell:
```powershell
cd "e:\User V\Projects\Vk_Chess"
.\install-to-device.ps1
```

Or manually:
```powershell
$adb = "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe"
& $adb install -r "e:\User V\Projects\Vk_Chess\Builds\Release\VigMate_v1.0.0_1_debug.apk"
```

### Step 4: Share via WhatsApp
Run:
```powershell
.\share-apk.ps1
```
Choose option 1 to copy APK to phone's Download folder.

---

## 🔧 If Build Fails

### "Volume/VolumeProfile not found"
Already fixed in code. If you still see this:
1. Close Unity
2. Delete: `Library/ScriptAssemblies` folder
3. Delete: `Library/Bee` folder  
4. Reopen project in Unity
5. Build again

### "Scenes not in Build Settings"
1. File → Build Settings
2. Click "Add Open Scenes" or drag scenes from Project panel:
   - Assets/_Project/Scenes/Bootstrap.unity
   - Assets/_Project/Scenes/MainMenu.unity
   - Assets/_Project/Scenes/GameplayOffline.unity
   - Assets/_Project/Scenes/GameplayOnline.unity
   - Assets/_Project/Scenes/BoardPreview.unity

### "Android SDK/NDK not found"
1. Edit → Preferences → External Tools
2. Click "Android" tab
3. Click checkboxes to auto-detect SDK/NDK
4. Or set manually:
   - SDK: `C:\Users\VigneshDurai\AppData\Local\Android\Sdk`
   - NDK: Unity will download automatically

---

## 📱 After Install

### Test Checklist
- [ ] App launches
- [ ] Main menu appears
- [ ] Offline vs AI works (try Easy)
- [ ] Pieces move with animations
- [ ] Camera can rotate/zoom
- [ ] Settings menu opens

### Share via WhatsApp
1. Open WhatsApp on your phone
2. Select contact or group
3. Tap 📎 (attach)
4. Select "Document"
5. Navigate to Downloads
6. Select VigMate_Debug.apk
7. Send!

---

## 📞 Quick Commands

```powershell
# Check device connected
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" devices

# Install APK
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" install -r "path\to\apk"

# Copy APK to phone
& "C:\Users\VigneshDurai\AppData\Local\Android\Sdk\platform-tools\adb.exe" push "path\to\apk" /sdcard/Download/

# View Unity logs while building
Get-Content "e:\User V\Projects\Vk_Chess\Builds\build.log" -Wait -Tail 10
```
