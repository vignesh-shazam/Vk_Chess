# VKing — Branch & Contribution Strategy

## Branch Model

| Branch | Purpose |
|--------|---------|
| `main` | **Production only** — receives merges from `develop` only when releasing to Play Store |
| `develop` | **Integration** — all fix and feature branches merge here |
| `fix/<name>` | Bug fix branch (kept after merge — never deleted) |
| `feature/<name>` | New feature branch (kept after merge — never deleted) |
| `chore/<name>` | Non-functional change: rename, docs, config (kept after merge) |

## Rules

- **Never commit directly to `main` or `develop`.**
- Every change — no matter how small — gets its own branch from `develop`.
- Branches are **kept after merging** so the full history is preserved.
- `main` is only updated when submitting an AAB to the Play Store.

## Workflow for Every Fix or Feature

```bash
# 1. Start from develop
git checkout develop
git pull origin develop

# 2. Create a new branch (keep it after merge — do NOT delete)
git checkout -b fix/your-fix-name   # or feature/ or chore/

# 3. Make changes and commit
git add <files>
git commit -m "fix: describe what was fixed"

# 4. Push the branch
git push origin fix/your-fix-name

# 5. Merge into develop (branch stays)
git checkout develop
git merge fix/your-fix-name --no-edit
git push origin develop
```

## Merging develop → main (Play Store Release Only)

```bash
git checkout main
git merge develop --no-edit
git push origin main
git tag v<major>.0.0  # e.g. v1.0.0
git push origin --tags
```

## Versioning — Automatic Semantic Versioning

Versions are bumped automatically by `BuildScript.cs` at build time.
**Never edit `bundleVersion` in ProjectSettings manually.**

| Build type | Version bump | Example |
|------------|-------------|---------|
| Debug APK | MINOR +1 | `0.1.0` → `0.2.0` |
| Release APK | MINOR +1 | same as debug |
| Play Store AAB | MAJOR +1 | `0.x.0` → `1.0.0` → `2.0.0` |

The `bundleVersionCode` always increments on every build and auto-rolls back on failure.

### APK filename format
`VKing_v0.2.0_build11_debug.apk`

## Commit Message Format

```
type: short description

fix:      bug fix
feat:     new feature
chore:    non-functional (rename, cleanup, docs)
refactor: code restructure without behavior change
test:     test-only change
build:    build config change
```
