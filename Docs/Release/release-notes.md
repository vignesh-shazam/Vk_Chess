# VigMate — Release Notes

**Version:** 1.0.0 (Build 1)
**Date:** 2026-12-22
**Package:** com.vigmate.chess
**Platform:** Android ARM64 (min SDK 23, target SDK 34)

---

## Initial Release — VigMate 1.0.0

### Core Features
- **3D Chess Gameplay** — realistic chess with cinematic animations
- **Offline vs AI** — 6 difficulty levels (Beginner to Master, powered by Stockfish)
- **Local Pass-and-Play** — two players on one device
- **Online Matchmaking** — real-time server-authoritative chess (5 time controls)
- **Private Rooms** — invite friends via 6-character room code
- **Scheduled Matches** — plan games in advance with reminders

### Monetization (Free-to-Play)
- **Rewarded Ads** — optional ads for coin bonuses (never forced during gameplay)
- **Virtual Coins** — earned through gameplay and daily rewards
- **Daily Rewards** — free daily coins + ad bonus
- **Board Marketplace** — Classic Wood free, premium boards unlockable via ads

### Social
- **Player Profiles** — ELO rating, stats, match history
- **Friends & Social** — friend requests, presence, in-game emotes
- **Leaderboard** — global and weekly rankings
- **Achievements** — 12 achievements with coin rewards

### Technical
- Unity 6 LTS (URP, ARM64)
- Supabase Auth (Google Sign-In + Guest)
- Node.js WebSocket authoritative match server
- Google AdMob rewarded ads
- Real-time admin configuration sync

---

## Known Issues / Limitations

| Issue | Severity | Plan |
|---|---|---|
| Stockfish binary requires manual install | High | Phase 06 owner action |
| Google Sign-In SDK not yet integrated | High | Phase 07 owner action |
| 3D character assets placeholder | Medium | Phase 02 owner action |
| Play Store not yet published | — | Phase 20 |

---

## Installation

```bash
# Install via ADB (debug build)
adb install -r "Builds/Android/VigMate_v1.0.0_1_debug.apk"

# Or transfer to device and install manually (enable Unknown Sources)
```

---

## Privacy Policy
See: https://your-domain.com/privacy-policy (create before Play Store submission)

## Support
See: Docs/PRE-RELEASE-CHECKLIST.md for full release requirements.
