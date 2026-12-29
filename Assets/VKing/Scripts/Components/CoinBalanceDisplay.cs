using TMPro;
using UnityEngine;
using ChessRealms.Core;

namespace VKing.UI
{
    /// <summary>
    /// Displays the player's current coin balance.
    /// Subscribes to CoinsEarnedEvent and CoinsSpentEvent to auto-refresh.
    /// Uses plain ASCII formatting (no raw emojis/mojibake); pair with a coin icon sprite.
    /// </summary>
    public class CoinBalanceDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _balanceText;
        [SerializeField] private string          _format = "{0:N0}";

        private void OnEnable()
        {
            EventBus.Subscribe<CoinsEarnedEvent>(OnCoinsEarned);
            EventBus.Subscribe<CoinsSpentEvent>(OnCoinsSpent);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CoinsEarnedEvent>(OnCoinsEarned);
            EventBus.Unsubscribe<CoinsSpentEvent>(OnCoinsSpent);
        }

        private void OnCoinsEarned(CoinsEarnedEvent _) => Refresh();
        private void OnCoinsSpent(CoinsSpentEvent _)   => Refresh();

        public void Refresh()
        {
            int balance = PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_balanceText != null)
                _balanceText.text = string.Format(_format, balance);
        }
    }
}
