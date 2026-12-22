# VigMate â€” Branch & Contribution Strategy

## Branch Model

```
main          â† Production only. Never commit directly. Merged from develop at release milestones only.
develop       â† Integration branch. All completed phase branches merge here.
phase/NN-name â† One branch per development phase. Created at phase start, merged at phase end.
```

### Rules

| Branch | Who pushes | When |
|---|---|---|
| `main` | No one directly | Only merged from `develop` at a production release (Phase 20 or hotfix) |
| `develop` | Merge commits only | After each phase branch is complete and tested |
| `phase/NN-name` | Active development | All work for that phase goes here |

### Phase workflow (followed automatically by the coding agent)

1. **Phase start** â€” create `phase/NN-name` from `develop`:
   ```
   git checkout develop
   git pull origin develop
   git checkout -b phase/NN-name
   git push -u origin phase/NN-name
   ```

2. **During phase** â€” commit to the phase branch with `[PhaseNN]` prefix messages.

3. **Phase end** â€” merge phase branch into `develop`, push, tag:
   ```
   git checkout develop
   git merge --no-ff phase/NN-name -m "Merge phase/NN-name into develop\n\n..."
   git push origin develop
   git tag phase-NN-complete
   git push origin phase-NN-complete
   ```

4. **Production release** (Phase 20 / hotfix only):
   ```
   git checkout main
   git merge --no-ff develop -m "Release vX.Y.Z"
   git push origin main
   git tag vX.Y.Z
   git push origin vX.Y.Z
   ```

## Commit Message Format

```
[PhaseNN] Short imperative description (max 72 chars)

- Detail line 1
- Detail line 2
BLOCKER: note any unresolved blockers
```

## Current Phase Branches

| Branch | Status | Remote |
|---|---|---|
| `phase/01-foundation` | âœ… Merged to develop | `origin/phase/01-foundation` |
| `phase/02-characters` | âœ… Merged to develop | `origin/phase/02-characters` |
| `phase/03-boards` | âœ… Merged to develop | `origin/phase/03-boards` |
| `phase/04-animation` | âœ… Merged to develop | `origin/phase/04-animation` |
| `phase/05-chess-rules` | âœ… Merged to develop | `origin/phase/05-chess-rules` |
| `phase/06-offline-ai` | âœ… Merged to develop | `origin/phase/06-offline-ai` |
| `phase/07-auth` | âœ… Merged to develop | `origin/phase/07-auth` |
| `phase/08-online-matchmaking` | âœ… Merged to develop | `origin/phase/08-online-matchmaking` |
| `phase/09-private-rooms` | âœ… Merged to develop | `origin/phase/09-private-rooms` |
| `phase/10-scheduled-matches` | âœ… Merged to develop | `origin/phase/10-scheduled-matches` |
| `phase/11-marketplace` | âœ… Merged to develop | `origin/phase/11-marketplace` |
| `phase/12-rewarded-ads` | âœ… Merged to develop | `origin/phase/12-rewarded-ads` |
| *(phases 13â€“20)* | â¬œ Not started | â€” |

