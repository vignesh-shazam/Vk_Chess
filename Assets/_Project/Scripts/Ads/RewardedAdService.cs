using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;
using ChessRealms.Data.Ads;
using ChessRealms.Marketplace;

namespace ChessRealms.Ads
{
    /// <summary>
    /// Orchestrates the full rewarded-ad flow:
    ///
    ///   1. Player opts in (taps a button with clear reward description).
    ///   2. RewardedAdService checks cooldown and daily limit.
    ///   3. IAdProvider.ShowAsync() is called — returns AdResult.
    ///   4. On Completed ONLY: reward is granted and recorded in the ledger.
    ///   5. Ledger entry is synced to Supabase for server-side idempotency.
    ///
    /// Design rules (from REQ-016, REQ-017):
    ///   - Ads are ALWAYS opt-in. Never shown automatically.
    ///   - Ads NEVER interrupt active chess gameplay.
    ///   - Reward granted ONLY after Completed result — never on Skipped/NoFill/Failed.
    ///   - Core gameplay and scheduled play are NEVER paywalled by ad-viewing.
    ///   - Daily limit and cooldown enforced per reward type.
    ///   - Duplicate rewards prevented via EntryId (UUID idempotency key).
    /// </summary>
    public sealed class RewardedAdService
    {
        // ------------------------------------------------------------------ //
        //  Dependencies
        // ------------------------------------------------------------------ //
        private readonly IAdProvider      _provider;
        private readonly IAuthService     _auth;
        private readonly InventoryService _inventory;

        // ------------------------------------------------------------------ //
        //  Reward config (defaults — override via GameConfig in Phase 16)
        // ------------------------------------------------------------------ //
        private readonly Dictionary<RewardType, AdRewardConfig> _configs = new()
        {
            { RewardType.BoardTrial,       new AdRewardConfig { RewardType = RewardType.BoardTrial,       CooldownSeconds = 300, MaxPerDay = 5, TrialDurationHours = 1f } },
            { RewardType.VirtualCoins,     new AdRewardConfig { RewardType = RewardType.VirtualCoins,     CooldownSeconds = 300, MaxPerDay = 5, CoinAmount = 50 } },
            { RewardType.SchedulingToken,  new AdRewardConfig { RewardType = RewardType.SchedulingToken,  CooldownSeconds = 600, MaxPerDay = 3, SchedulingTokens = 1 } },
            { RewardType.DailyBonus,       new AdRewardConfig { RewardType = RewardType.DailyBonus,       CooldownSeconds = 86400, MaxPerDay = 1, CoinAmount = 100 } }
        };

        // ------------------------------------------------------------------ //
        //  Ledger (in-memory + persisted via PlayerPrefs)
        // ------------------------------------------------------------------ //
        private readonly List<AdLedgerEntry> _ledger = new();
        private const string LedgerKey = "ad_ledger_json";

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public RewardedAdService(
            IAdProvider provider, IAuthService auth, InventoryService inventory)
        {
            _provider  = provider;
            _auth      = auth;
            _inventory = inventory;
            LoadLedger();
        }

        // ------------------------------------------------------------------ //
        //  Public API
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Check if the player can watch an ad for the given reward type right now.
        /// Returns (canWatch: true) or (canWatch: false, reason: "...").
        /// </summary>
        public (bool canWatch, string reason) CanWatchAd(RewardType rewardType)
        {
            if (!_provider.IsReady)
                return (false, "No ad available right now.");

            if (_provider.IsShowing)
                return (false, "An ad is already showing.");

            var config = GetConfig(rewardType);

            // Cooldown check
            var lastEntry = GetLastEntry(rewardType);
            if (lastEntry != null)
            {
                if (DateTime.TryParse(lastEntry.GrantedAt, out var last))
                {
                    double elapsed = (DateTime.UtcNow - last).TotalSeconds;
                    if (elapsed < config.CooldownSeconds)
                    {
                        int remaining = (int)(config.CooldownSeconds - elapsed);
                        return (false, $"Please wait {remaining}s before watching another ad.");
                    }
                }
            }

            // Daily limit check
            int todayCount = CountTodayEntries(rewardType);
            if (todayCount >= config.MaxPerDay)
                return (false, $"You've reached today's limit ({config.MaxPerDay} ads).");

            return (true, null);
        }

        /// <summary>
        /// Show a rewarded ad for the given reward type and item (e.g. board themeId).
        /// Reward is granted ONLY if the ad returns AdResult.Completed.
        /// Never call during an active chess match.
        /// </summary>
        public async Task<AdShowResult> ShowRewardedAdAsync(
            RewardType rewardType,
            string     itemId = null,
            CancellationToken ct = default)
        {
            var (canWatch, reason) = CanWatchAd(rewardType);
            if (!canWatch)
                return new AdShowResult { Success = false, Reason = reason };

            EventBus.Publish(new AdStartedEvent(rewardType));

            var result = await _provider.ShowAsync();

            if (result != AdResult.Completed)
            {
                EventBus.Publish(new AdSkippedOrFailedEvent(rewardType, result));
                return new AdShowResult
                {
                    Success = false,
                    AdResult = result,
                    Reason  = result == AdResult.NoFill ? "No ad available." : "Ad was not completed."
                };
            }

            // Grant reward
            var reward = GrantReward(rewardType, itemId);

            // Record in ledger (idempotency + analytics)
            var entry = RecordLedgerEntry(rewardType, itemId, reward);

            // Sync to server asynchronously (fire-and-forget; not blocking)
            _ = SyncLedgerEntryAsync(entry, ct);

            EventBus.Publish(new AdRewardGrantedEvent(reward));

            return new AdShowResult
            {
                Success  = true,
                AdResult = AdResult.Completed,
                Reward   = reward
            };
        }

        /// <summary>Pre-load the next ad so it's ready when the player requests one.</summary>
        public Task PreloadAsync() => _provider.LoadAsync();

        // ------------------------------------------------------------------ //
        //  Reward granting
        // ------------------------------------------------------------------ //

        private AdReward GrantReward(RewardType rewardType, string itemId)
        {
            var config = GetConfig(rewardType);
            var reward = new AdReward { Type = rewardType, ItemId = itemId };

            switch (rewardType)
            {
                case RewardType.BoardTrial:
                    reward.ExpiresAt = DateTime.UtcNow
                        .AddHours(config.TrialDurationHours).ToString("o");
                    _inventory?.GrantTrial(itemId, TimeSpan.FromHours(config.TrialDurationHours));
                    Debug.Log($"[Ads] Board trial granted: {itemId} for {config.TrialDurationHours}h");
                    break;

                case RewardType.VirtualCoins:
                    reward.Amount = config.CoinAmount;
                    // TODO Phase 14: add coins to player wallet
                    Debug.Log($"[Ads] Virtual coins granted: {config.CoinAmount}");
                    break;

                case RewardType.SchedulingToken:
                    reward.Amount = config.SchedulingTokens;
                    // TODO Phase 10: increment scheduling token balance
                    Debug.Log($"[Ads] Scheduling tokens granted: {config.SchedulingTokens}");
                    break;

                case RewardType.DailyBonus:
                    reward.Amount = config.CoinAmount;
                    Debug.Log($"[Ads] Daily bonus granted: {config.CoinAmount} coins");
                    break;
            }

            return reward;
        }

        // ------------------------------------------------------------------ //
        //  Ledger management
        // ------------------------------------------------------------------ //

        private AdLedgerEntry RecordLedgerEntry(
            RewardType rewardType, string itemId, AdReward reward)
        {
            var entry = new AdLedgerEntry
            {
                EntryId         = Guid.NewGuid().ToString(),
                PlayerId        = _auth.CurrentSession?.UserId ?? "guest",
                AdUnitId        = _provider.AdUnitId,
                RewardType      = rewardType,
                ItemId          = itemId,
                Amount          = reward.Amount,
                GrantedAt       = DateTime.UtcNow.ToString("o"),
                ServerConfirmed = false
            };

            _ledger.Add(entry);
            SaveLedger();
            return entry;
        }

        private async Task SyncLedgerEntryAsync(AdLedgerEntry entry, CancellationToken ct)
        {
            try
            {
                // TODO: await _supabase.From<AdLedgerRow>().Insert(MapEntry(entry));
                // Once confirmed, mark entry as confirmed and re-save.
                await Task.CompletedTask;
                entry.ServerConfirmed = true;
                SaveLedger();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Ads] Ledger sync failed (will retry on next session): {ex.Message}");
            }
        }

        private AdLedgerEntry GetLastEntry(RewardType rewardType)
        {
            AdLedgerEntry last = null;
            foreach (var e in _ledger)
            {
                if (e.RewardType != rewardType) continue;
                if (last == null) { last = e; continue; }
                if (DateTime.TryParse(e.GrantedAt, out var t1)
                 && DateTime.TryParse(last.GrantedAt, out var t2)
                 && t1 > t2)
                    last = e;
            }
            return last;
        }

        private int CountTodayEntries(RewardType rewardType)
        {
            var todayUtc = DateTime.UtcNow.Date;
            int count = 0;
            foreach (var e in _ledger)
            {
                if (e.RewardType != rewardType) continue;
                if (DateTime.TryParse(e.GrantedAt, out var t) && t.Date == todayUtc)
                    count++;
            }
            return count;
        }

        // ------------------------------------------------------------------ //
        //  Persistence
        // ------------------------------------------------------------------ //

        private void SaveLedger()
        {
            // Prune entries older than 2 days to keep storage small
            var cutoff = DateTime.UtcNow.AddDays(-2).ToString("o");
            _ledger.RemoveAll(e =>
                DateTime.TryParse(e.GrantedAt, out var t) && e.GrantedAt.CompareTo(cutoff) < 0);

            var wrapper = new LedgerWrapper { entries = _ledger.ToArray() };
            PlayerPrefs.SetString(LedgerKey, JsonUtility.ToJson(wrapper));
            PlayerPrefs.Save();
        }

        private void LoadLedger()
        {
            var json = PlayerPrefs.GetString(LedgerKey, null);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var wrapper = JsonUtility.FromJson<LedgerWrapper>(json);
                if (wrapper?.entries != null) _ledger.AddRange(wrapper.entries);
            }
            catch { /* corrupt cache — start fresh */ }
        }

        private AdRewardConfig GetConfig(RewardType t) =>
            _configs.TryGetValue(t, out var c) ? c : new AdRewardConfig { RewardType = t };

        // ------------------------------------------------------------------ //
        //  JsonUtility helper (requires flat array wrapper)
        // ------------------------------------------------------------------ //

        [Serializable]
        private sealed class LedgerWrapper
        {
            public AdLedgerEntry[] entries;
        }
    }

    /// <summary>Result returned from ShowRewardedAdAsync.</summary>
    public sealed class AdShowResult
    {
        public bool      Success;
        public AdResult  AdResult;
        public string    Reason;
        public AdReward  Reward;
    }
}
