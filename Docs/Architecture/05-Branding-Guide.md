# VigMate -- Branding Guide

**Game Name:** VigMate
**Tagline:** Think Smart. Play Legendary.
**Package ID:** com.vigmate.chess
**Version:** 0.1.0

---

## 1. Brand Assets

| Asset | File | Dimensions | Use |
|---|---|---|---|
| APK Icon (source) | `Assets/_Project/Art/Branding/VigMate_APK_Icon.png` | 675 x 685 px | Android launcher icon |
| APK Icon (JPEG) | `Assets/_Project/Art/Branding/VigMate_APK_Icon.jpg` | 675 x 685 px | Backup / store listing |
| Logo (source) | `Assets/_Project/Art/Branding/VigMate_Logo.png` | 770 x 650 px | Splash screen, main menu |
| Logo (JPEG) | `Assets/_Project/Art/Branding/VigMate_Logo.jpg` | 770 x 650 px | Backup |

### Pre-sized Android Icons (density buckets)

| Density | Size | File |
|---|---|---|
| mdpi    | 48 x 48   | `AndroidIcons/mipmap-mdpi/ic_launcher.png` |
| hdpi    | 72 x 72   | `AndroidIcons/mipmap-hdpi/ic_launcher.png` |
| xhdpi   | 96 x 96   | `AndroidIcons/mipmap-xhdpi/ic_launcher.png` |
| xxhdpi  | 144 x 144 | `AndroidIcons/mipmap-xxhdpi/ic_launcher.png` |
| xxxhdpi | 192 x 192 | `AndroidIcons/mipmap-xxxhdpi/ic_launcher.png` |

---

## 2. Applying Icons in Unity Editor (required once)

1. Open the project in Unity 6 LTS.
2. Click the **VigMate** menu in the menu bar.
3. Select **Apply Branding Icons**.
4. A dialog confirms: "VigMate icons configured."

This runs `Assets/Editor/VigMateBrandingSetup.cs` which:
- Sets `ProductName = "VigMate"`
- Sets `PackageId = "com.vigmate.chess"`
- Assigns `VigMate_APK_Icon.png` to all Android icon slots in PlayerSettings

Alternatively, configure manually:
  `Edit -> Project Settings -> Player -> Android -> Icon`

---

## 3. Build Menu

After applying icons, build via the Unity menu bar:

```
Build VigMate  ->  Android Debug APK      (development + USB debug)
Build VigMate  ->  Android Release APK   (signed sideload)
Build VigMate  ->  Android AAB            (Play Store .aab)
```

Output: `Builds/Android/VigMate_v{version}_{debug|release}.{apk|aab}`

---

## 4. Application Identity

| Property | Value |
|---|---|
| Display name (Android) | VigMate |
| Package ID | com.vigmate.chess |
| Company | VigMate |
| Min Android SDK | 23 (Android 6.0) |
| Target Android SDK | 34 |
| Architecture | ARM64 |
| Previous package ID | com.chessrealms.game (never published) |

The package ID was changed from `com.chessrealms.game` to `com.vigmate.chess`.
Since the app was never published to the Play Store, there is no compatibility risk.

---

## 5. Splash Screen

Design direction: **Premium black and gold chess theme**

The splash screen (Bootstrap scene) should display:
- `VigMate_Logo.png` centred on a dark background (#0D0D0D or near-black)
- Tagline: *Think Smart. Play Legendary.*
- Loading indicator beneath
- Fade transition into the Main Menu

Logo usage rules:
- Maintain aspect ratio (770:650)
- Minimum height on mobile: 120dp
- Padding: 24dp on all sides
- Background: dark only (the logo has a dark background baked in)
- Do NOT place the logo on a white/light background

---

## 6. Colour Palette

| Role | Hex | Use |
|---|---|---|
| Background | `#0D0D0D` | Splash, main menu, settings |
| Gold primary | `#C9A84C` | Logo "Vig", accents, buttons |
| Gold highlight | `#FFD580` | Logo shimmer, highlights |
| Silver | `#C0C0C0` | Logo "Mate", secondary text |
| White | `#FFFFFF` | Body text |

---

## 7. What Was NOT Changed

The following are intentionally preserved -- they are internal implementation identifiers:

- C# namespaces (`ChessRealms.*`) -- changing 300+ files adds risk with no player-facing benefit
- ScriptableObject menu paths (`ChessRealms/...`) -- internal editor labels
- Supabase table names -- backend schema unchanged
- Test class names -- internal test infrastructure

These can be migrated in a dedicated refactor phase if desired.
