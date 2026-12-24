# VKing — Branch & Contribution Strategy

## Branch Model

| Branch | Purpose |
|--------|---------|
| `main` | Production — only receives merges from `develop` before a Play Store release |
| `develop` | Integration — all fixes and features merge here first |
| `fix/<name>` | Individual bug fix branch |
| `feature/<name>` | New feature branch |
| `chore/<name>` | Non-functional changes (rename, docs, config) |

## Workflow for Every Fix or Feature

```bash
# 1. Start from develop
git checkout develop
git pull origin develop

# 2. Create a new branch
git checkout -b fix/your-fix-name   # or feature/ or chore/

# 3. Make changes, commit
git add <files>
git commit -m "fix: describe what was fixed"

# 4. Merge into develop
git checkout develop
git merge fix/your-fix-name --no-edit

# 5. Delete the fix branch
git branch -d fix/your-fix-name

# 6. Push develop
git push origin develop
```

## Merging develop → main (Production Release)

Only merge to `main` when ready to submit to Play Store:

```bash
git checkout main
git merge develop --no-edit
git push origin main
```

## Versioning — Automatic Semantic Versioning

Versions are bumped automatically by `BuildScript.cs` at build time.
**Never edit `bundleVersion` in ProjectSettings manually.**

| Build type | Version bump | Example |
|------------|-------------|---------|
| Debug APK (`Build VKing → Android Debug APK`) | MINOR +1 | `0.1.0` → `0.2.0` → `0.3.0` |
| Release APK (`Build VKing → Android Release APK`) | MINOR +1 | same as debug |
| Play Store AAB (`Build VKing → Android AAB`) | MAJOR +1, minor resets to 0 | `0.5.0` → `1.0.0` → `2.0.0` |

The `bundleVersionCode` (integer) always increments on every build and never resets.
If a build fails, the version is automatically rolled back.

### Naming convention

| Build | Filename |
|-------|---------|
| Debug APK | `VKing_v0.2.0_build11_debug.apk` |
| Release APK | `VKing_v0.2.0_build11_release.apk` |
| Play Store AAB | `VKing_v1.0.0_build11_release.aab` |

## Commit Message Format

```
type: short description

fix:      bug fix
feat:     new feature
chore:    non-functional change (rename, cleanup, docs)
refactor: code restructure without behavior change
test:     test-only change
build:    build config change
```
