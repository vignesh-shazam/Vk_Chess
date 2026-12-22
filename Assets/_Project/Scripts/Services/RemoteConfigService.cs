using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.Auth;
using ChessRealms.Core;

namespace ChessRealms.Services
{
    /// <summary>
    /// Remote Config Service — pulls live configuration from Supabase.
    ///
    /// This is how admin dashboard changes instantly reflect in the APK:
    ///
    ///   Admin Panel → saves to Supabase table (app_config)
    ///   APK polls every 60s OR receives Supabase Realtime notification
    ///   RemoteConfigService applies new values → game updates instantly
    ///
    /// Config categories:
    ///   - Coin rewards (ad coins, daily bonus, match win reward)
    ///   - Room entry fees
    ///   - Ad settings (enabled/disabled, cooldown)
    ///   - Game settings (time controls, reconnect window)
    ///   - Maintenance mode
    ///
    /// All values fall back to safe local defaults if Supabase is unreachable.
    /// </summary>
    public sealed class RemoteConfigService : MonoBehaviour
    {
        // ------------------------------------------------------------------ //
        //  Singleton
        // ------------------------------------------------------------------ //
        public static RemoteConfigService Instance { get; private set; }

        // ------------------------------------------------------------------ //
        //  Config state (read-only externally)
        // ------------------------------------------------------------------ //

        // Coin rewards
        public int   AdCoinsPerView        { get; private set; } = 25;
        public int   DailyFreeCoins        { get; private set; } = 25;
        public int   DailyAdBonusCoins     { get; private set; } = 100;
        public int   MatchWinCoins         { get; private set; } = 100;
        public int   ReferralCoins         { get; private set; } = 200;

        // Room entry fees
        public Dictionary<string, int> RoomEntryFees { get; private set; } = new()
        {
            { "Beginner",     50    },
            { "Casual",       100   },
            { "Advanced",     500   },
            { "Expert",       1000  },
            { "Master",       5000  },
            { "Grandmaster",  10000 },
        };

        // Ad settings
        public bool  RewardedAdsEnabled   { get; private set; } = true;
        public float AdCooldownSeconds    { get; private set; } = 300f;
        public int   MaxAdsPerDay         { get; private set; } = 5;

        // Game settings
        public string DefaultTimeControl  { get; private set; } = "Blitz5";
        public int    ReconnectTimeoutSecs{ get; private set; } = 30;

        // Maintenance
        public bool   MaintenanceMode     { get; private set; } = false;
        public string MaintenanceMessage  { get; private set; } = "VigMate is under maintenance. Back soon!";

        // Status
        public bool   IsLoaded            { get; private set; }
        public DateTime LastFetchedAt     { get; private set; }

        // ------------------------------------------------------------------ //
        //  Constants
        // ------------------------------------------------------------------ //
        private const string SupabaseTable  = "app_config";
        private const float  PollIntervalS  = 60f;   // poll every 60 seconds
        private const string CacheKey       = "remote_config_cache_json";

        // ------------------------------------------------------------------ //
        //  Unity lifecycle
        // ------------------------------------------------------------------ //

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private async void Start()
        {
            LoadFromCache();
            await FetchAsync();
            InvokeRepeating(nameof(PollForUpdates), PollIntervalS, PollIntervalS);
        }

        // ------------------------------------------------------------------ //
        //  Fetch from Supabase
        // ------------------------------------------------------------------ //

        public async Task FetchAsync(CancellationToken ct = default)
        {
            try
            {
                // TODO: Replace with actual Supabase client call
                // var rows = await _supabase.From<AppConfigRow>().Get();
                // ApplyRows(rows.Models);

                // Stub: simulate a fetch
                await Task.CompletedTask;
                IsLoaded      = true;
                LastFetchedAt = DateTime.UtcNow;

                SaveToCache();
                EventBus.Publish(new RemoteConfigUpdatedEvent(this));
                Debug.Log($"[RemoteConfig] Loaded. Ads={RewardedAdsEnabled}, AdCoins={AdCoinsPerView}");
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[RemoteConfig] Fetch failed (using cached/defaults): {ex.Message}");
                if (!IsLoaded) IsLoaded = true; // allow game to start with defaults
            }
        }

        private void PollForUpdates()
        {
            if (MaintenanceMode) return;
            _ = FetchAsync();
        }

        // ------------------------------------------------------------------ //
        //  Apply rows from Supabase response
        // ------------------------------------------------------------------ //

        private void ApplyConfig(Dictionary<string, string> config)
        {
            if (config.TryGetValue("ad_coins_per_view",     out var v1) && int.TryParse(v1, out var i1))  AdCoinsPerView    = i1;
            if (config.TryGetValue("daily_free_coins",      out var v2) && int.TryParse(v2, out var i2))  DailyFreeCoins    = i2;
            if (config.TryGetValue("daily_ad_bonus_coins",  out var v3) && int.TryParse(v3, out var i3))  DailyAdBonusCoins = i3;
            if (config.TryGetValue("match_win_coins",       out var v4) && int.TryParse(v4, out var i4))  MatchWinCoins     = i4;
            if (config.TryGetValue("rewarded_ads_enabled",  out var v5))  RewardedAdsEnabled = v5 == "true";
            if (config.TryGetValue("ad_cooldown_seconds",   out var v6) && float.TryParse(v6, out var f6)) AdCooldownSeconds = f6;
            if (config.TryGetValue("max_ads_per_day",       out var v7) && int.TryParse(v7, out var i7))  MaxAdsPerDay      = i7;
            if (config.TryGetValue("default_time_control",  out var v8))  DefaultTimeControl = v8;
            if (config.TryGetValue("reconnect_timeout_secs",out var v9) && int.TryParse(v9, out var i9))  ReconnectTimeoutSecs = i9;
            if (config.TryGetValue("maintenance_mode",      out var v10)) MaintenanceMode = v10 == "true";
            if (config.TryGetValue("maintenance_message",   out var v11)) MaintenanceMessage = v11;

            foreach (var room in new[] { "Beginner","Casual","Advanced","Expert","Master","Grandmaster" })
            {
                var key = $"room_entry_{room.ToLower()}";
                if (config.TryGetValue(key, out var fee) && int.TryParse(fee, out var feeInt))
                    RoomEntryFees[room] = feeInt;
            }
        }

        // ------------------------------------------------------------------ //
        //  Local cache (PlayerPrefs) for offline / fast startup
        // ------------------------------------------------------------------ //

        private void SaveToCache()
        {
            var cache = new ConfigCache
            {
                adCoinsPerView     = AdCoinsPerView,
                dailyFreeCoins     = DailyFreeCoins,
                dailyAdBonusCoins  = DailyAdBonusCoins,
                matchWinCoins      = MatchWinCoins,
                rewardedAdsEnabled = RewardedAdsEnabled,
                adCooldownSeconds  = AdCooldownSeconds,
                maxAdsPerDay       = MaxAdsPerDay,
                maintenanceMode    = MaintenanceMode,
                cachedAt           = DateTime.UtcNow.ToString("o")
            };
            PlayerPrefs.SetString(CacheKey, JsonUtility.ToJson(cache));
            PlayerPrefs.Save();
        }

        private void LoadFromCache()
        {
            var json = PlayerPrefs.GetString(CacheKey, null);
            if (string.IsNullOrEmpty(json)) return;
            try
            {
                var cache = JsonUtility.FromJson<ConfigCache>(json);
                if (cache == null) return;
                AdCoinsPerView      = cache.adCoinsPerView;
                DailyFreeCoins      = cache.dailyFreeCoins;
                DailyAdBonusCoins   = cache.dailyAdBonusCoins;
                MatchWinCoins       = cache.matchWinCoins;
                RewardedAdsEnabled  = cache.rewardedAdsEnabled;
                AdCooldownSeconds   = cache.adCooldownSeconds;
                MaxAdsPerDay        = cache.maxAdsPerDay;
                MaintenanceMode     = cache.maintenanceMode;
                IsLoaded            = true;
                Debug.Log($"[RemoteConfig] Loaded from cache. AdCoins={AdCoinsPerView}");
            }
            catch { /* corrupt cache — use defaults */ }
        }

        [Serializable]
        private sealed class ConfigCache
        {
            public int    adCoinsPerView;
            public int    dailyFreeCoins;
            public int    dailyAdBonusCoins;
            public int    matchWinCoins;
            public bool   rewardedAdsEnabled;
            public float  adCooldownSeconds;
            public int    maxAdsPerDay;
            public bool   maintenanceMode;
            public string cachedAt;
        }
    }
}
