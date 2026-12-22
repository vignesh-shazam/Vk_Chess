using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Competitive;

namespace ChessRealms.Competitive
{
    /// <summary>
    /// Manages player achievements.
    ///
    /// Achievement progress is tracked server-side.
    /// The client fetches progress on login and listens for unlock events
    /// from the match service (arrive with the GameOver message).
    ///
    /// All coin rewards are granted server-side after unlock — never on the client.
    /// </summary>
    public sealed class AchievementService
    {
        // ------------------------------------------------------------------ //
        //  Catalog (static — defined here; can be loaded from remote config)
        // ------------------------------------------------------------------ //
        public static readonly List<AchievementDefinition> Catalog = new()
        {
            new() { AchievementId = "first_win",         DisplayName = "First Victory",        Description = "Win your first game.",                       Rarity = AchievementRarity.Common,    CoinReward = 25  },
            new() { AchievementId = "ten_wins",          DisplayName = "Rising Star",           Description = "Win 10 games.",                             Rarity = AchievementRarity.Common,    CoinReward = 50  },
            new() { AchievementId = "fifty_wins",        DisplayName = "Chess Knight",          Description = "Win 50 games.",                             Rarity = AchievementRarity.Rare,      CoinReward = 150 },
            new() { AchievementId = "hundred_wins",      DisplayName = "Master of the Board",   Description = "Win 100 games.",                            Rarity = AchievementRarity.Epic,      CoinReward = 400 },
            new() { AchievementId = "first_checkmate",   DisplayName = "Scholar's Threat",      Description = "Deliver your first checkmate.",              Rarity = AchievementRarity.Common,    CoinReward = 25  },
            new() { AchievementId = "blitz_winner",      DisplayName = "Speed Demon",           Description = "Win a Bullet or Blitz game.",               Rarity = AchievementRarity.Common,    CoinReward = 30  },
            new() { AchievementId = "rating_1500",       DisplayName = "Expert",                Description = "Reach a rating of 1500.",                   Rarity = AchievementRarity.Rare,      CoinReward = 200 },
            new() { AchievementId = "rating_2000",       DisplayName = "Grandmaster Aspirant",  Description = "Reach a rating of 2000.",                   Rarity = AchievementRarity.Legendary, CoinReward = 500 },
            new() { AchievementId = "play_100_games",    DisplayName = "Seasoned Player",       Description = "Play 100 games.",                           Rarity = AchievementRarity.Rare,      CoinReward = 100 },
            new() { AchievementId = "win_streak_5",      DisplayName = "On a Roll",             Description = "Win 5 games in a row.",                     Rarity = AchievementRarity.Rare,      CoinReward = 100 },
            new() { AchievementId = "private_room",      DisplayName = "Host",                  Description = "Complete a game in a private room.",        Rarity = AchievementRarity.Common,    CoinReward = 20  },
            new() { AchievementId = "scheduled_match",   DisplayName = "Punctual",              Description = "Complete a scheduled match.",               Rarity = AchievementRarity.Common,    CoinReward = 20  },
        };

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public List<PlayerAchievement> PlayerProgress { get; private set; } = new();

        private readonly IAuthService _auth;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public AchievementService(IAuthService auth) => _auth = auth;

        // ------------------------------------------------------------------ //
        //  Load progress
        // ------------------------------------------------------------------ //

        public async Task LoadAsync(CancellationToken ct = default)
        {
            var session = _auth.CurrentSession;
            if (session == null || session.IsGuest) return;

            try
            {
                // TODO: var rows = await _supabase
                //   .From<AchievementRow>()
                //   .Where(r => r.PlayerId == session.UserId)
                //   .Get();
                // PlayerProgress = MapRows(rows.Models);

                await Task.CompletedTask; // stub
                EnsureAllAchievementsPresent();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Achievements] Load failed: {ex.Message}");
                EnsureAllAchievementsPresent();
            }

            EventBus.Publish(new AchievementsLoadedEvent(PlayerProgress));
        }

        // ------------------------------------------------------------------ //
        //  Apply an unlock received from the server (via GameOver message)
        // ------------------------------------------------------------------ //

        public void ApplyUnlock(string achievementId, int coinsGranted)
        {
            var progress = PlayerProgress.Find(p => p.AchievementId == achievementId);
            if (progress != null)
            {
                progress.IsUnlocked = true;
                progress.UnlockedAt = DateTime.UtcNow.ToString("o");
            }

            var def = Catalog.Find(d => d.AchievementId == achievementId);
            EventBus.Publish(new AchievementUnlockedEvent(achievementId, def?.DisplayName, coinsGranted));
            Debug.Log($"[Achievements] Unlocked: {achievementId} (+{coinsGranted} coins)");
        }

        // ------------------------------------------------------------------ //
        //  Queries
        // ================================================================== //

        public int UnlockedCount =>
            PlayerProgress.FindAll(p => p.IsUnlocked).Count;

        public int TotalCount => Catalog.Count;

        public PlayerAchievement GetProgress(string achievementId) =>
            PlayerProgress.Find(p => p.AchievementId == achievementId);

        // ------------------------------------------------------------------ //
        //  Helpers
        // ------------------------------------------------------------------ //

        private void EnsureAllAchievementsPresent()
        {
            foreach (var def in Catalog)
            {
                if (PlayerProgress.Find(p => p.AchievementId == def.AchievementId) == null)
                {
                    PlayerProgress.Add(new PlayerAchievement
                    {
                        AchievementId = def.AchievementId,
                        IsUnlocked    = false,
                        Progress      = 0,
                        Target        = 1
                    });
                }
            }
        }
    }
}
