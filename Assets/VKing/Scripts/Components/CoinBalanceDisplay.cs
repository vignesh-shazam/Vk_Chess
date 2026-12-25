using TMPro;
using UnityEngine;
using ChessRealms.Core;
using ChessRealms.Economy;

namespace VKing.UI
{
    /// <summary>
    /// Displays the player's current coin balance.
    /// Subscribes to CoinsEarnedEvent and CoinsSpentEvent to auto-refresh.
    /// Place in any header/HUD panel.
    /// </summary>
    public class CoinBalanceDisplay : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _balanceText;
        [SerializeField] private string          _format = "🪙 {0:N0}";

        private void OnEnable()
        {
            EventBus.Subscribe<CoinsEarnedEvent>(OnCoinsChanged);
            EventBus.Subscribe<CoinsSpentEvent>(OnCoinsChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<CoinsEarnedEvent>(OnCoinsChanged);
            EventBus.Unsubscribe<CoinsSpentEvent>(OnCoinsChanged);
        }

        private void OnCoinsChanged(CoinsEarnedEvent _) => Refresh();
        private void OnCoinsChanged(CoinsSpentEvent _)  => Refresh();

        private void Refresh()
        {
            // CoinWallet reads PlayerPrefs, so we can read without a service reference
            int balance = UnityEngine.PlayerPrefs.GetInt("coin_wallet_balance", 0);
            if (_balanceText != null)
                _balanceText.text = string.Format(_format, balance);
        }
    }
}
