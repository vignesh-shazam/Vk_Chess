using System.Threading.Tasks;

namespace ChessRealms.Ads
{
    /// <summary>
    /// Contract for a rewarded ad provider.
    /// Concrete implementation: AdMobProvider.
    /// Tests use MockAdProvider.
    ///
    /// Design rules enforced by this interface:
    ///   - IsReady must be true before calling ShowAsync.
    ///   - ShowAsync returns AdResult — callers must handle all cases.
    ///   - Completion is verified by the callback, NOT by trusting a client bool.
    ///   - Forced ads during active gameplay are NEVER allowed.
    /// </summary>
    public interface IAdProvider
    {
        bool   IsReady     { get; }
        bool   IsShowing   { get; }
        string AdUnitId    { get; }

        /// <summary>Load the next rewarded ad. Must be called before ShowAsync.</summary>
        Task LoadAsync();

        /// <summary>
        /// Show the loaded ad. Returns AdResult.Completed only when the
        /// provider callback confirms the user watched the full ad.
        /// Never call during an active chess match.
        /// </summary>
        Task<AdResult> ShowAsync();
    }

    public enum AdResult
    {
        /// <summary>Ad was watched to completion — grant the reward.</summary>
        Completed,

        /// <summary>User skipped or closed the ad early — do NOT grant reward.</summary>
        Skipped,

        /// <summary>No ad was available (no-fill) — do NOT punish the user.</summary>
        NoFill,

        /// <summary>Ad failed to load or show — do NOT punish the user.</summary>
        Failed,

        /// <summary>Ad was not loaded before ShowAsync was called.</summary>
        NotReady
    }
}
