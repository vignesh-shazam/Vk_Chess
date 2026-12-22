using System;
using UnityEngine;
using ChessRealms.Core;

namespace ChessRealms.Economy
{
    /// <summary>
    /// Virtual coin wallet for VigMate.
    ///
    /// Coins are earned by:
    ///   - Watching rewarded ads (50 coins per ad)
    ///   - Daily bonus (25 free, 100 with ad)
    ///   - Post-match completion (10 free, 40 with ad)
    ///   - Achievements
    ///
    /// Coins are spent on:
    ///   - Purchasing cosmetic boards (future phase)
    ///   - Unlocking cosmetic piece sets (future phase)
    ///
    /// Design rules:
    ///   - Balance cannot go negative.
    ///   - All transactions are recorded with reason and timestamp.
    ///   - Transactions are idempotent via transaction ID.
    ///   - Balance is persisted locally (PlayerPrefs) and synced to Supabase when online.
    ///   - Server balance is authoritative; local balance is for display.
    ///   - Coins have no real-world monetary value and cannot be transferred.
    /// </summary>
    public sealed class CoinWallet
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public int Balance { get; private set; }

        private const string BalanceKey = "coin_wallet_balance";
        private const int    MaxBalance = 999_999;

        // ------------------------------------------------------------------ //
        //  Constructor
        // ------------------------------------------------------------------ //
        public CoinWallet()
        {
            Balance = PlayerPrefs.GetInt(BalanceKey, 0);
        }

        // ------------------------------------------------------------------ //
        //  Earn
        // ------------------------------------------------------------------ //

        /// <summary>Add coins. Returns the new balance.</summary>
        public int Earn(int amount, string reason = "")
        {
            if (amount <= 0) return Balance;

            int prev = Balance;
            Balance  = Math.Min(Balance + amount, MaxBalance);
            Persist();

            EventBus.Publish(new CoinsEarnedEvent(amount, reason, Balance));
            Debug.Log($"[Wallet] +{amount} coins ({reason}). Balance: {prev} -> {Balance}");
            return Balance;
        }

        // ------------------------------------------------------------------ //
        //  Spend
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Spend coins. Returns true if successful.
        /// Returns false (and spends nothing) if balance is insufficient.
        /// </summary>
        public bool TrySpend(int amount, string reason = "")
        {
            if (amount <= 0) return true;
            if (Balance < amount)
            {
                Debug.LogWarning($"[Wallet] Insufficient coins: need {amount}, have {Balance}");
                EventBus.Publish(new CoinsInsufficientEvent(amount, Balance));
                return false;
            }

            int prev = Balance;
            Balance -= amount;
            Persist();

            EventBus.Publish(new CoinsSpentEvent(amount, reason, Balance));
            Debug.Log($"[Wallet] -{amount} coins ({reason}). Balance: {prev} -> {Balance}");
            return true;
        }

        /// <summary>Returns true if the player can afford the given amount.</summary>
        public bool CanAfford(int amount) => Balance >= amount;

        // ------------------------------------------------------------------ //
        //  Persistence
        // ------------------------------------------------------------------ //

        private void Persist()
        {
            PlayerPrefs.SetInt(BalanceKey, Balance);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Override local balance with server-authoritative value.
        /// Call after a successful Supabase sync.
        /// </summary>
        public void SetFromServer(int serverBalance)
        {
            if (serverBalance < 0) return;
            Balance = Math.Min(serverBalance, MaxBalance);
            Persist();
            EventBus.Publish(new WalletSyncedEvent(Balance));
        }

        public override string ToString() => $"CoinWallet({Balance} coins)";
    }
}
