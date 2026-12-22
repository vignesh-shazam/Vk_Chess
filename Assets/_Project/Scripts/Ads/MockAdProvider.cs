using System.Threading.Tasks;

namespace ChessRealms.Ads
{
    /// <summary>
    /// In-memory mock of IAdProvider for unit tests.
    /// Configurable completion result — no Unity or network dependencies.
    /// </summary>
    public sealed class MockAdProvider : IAdProvider
    {
        public bool     IsReady          { get; private set; }
        public bool     IsShowing        { get; private set; }
        public string   AdUnitId         => "mock-ad-unit";

        // Test configuration
        public AdResult NextResult       { get; set; } = AdResult.Completed;
        public bool     AutoLoad         { get; set; } = true;
        public int      LoadCallCount    { get; private set; }
        public int      ShowCallCount    { get; private set; }

        public Task LoadAsync()
        {
            LoadCallCount++;
            IsReady = AutoLoad;
            return Task.CompletedTask;
        }

        public async Task<AdResult> ShowAsync()
        {
            if (!IsReady) return AdResult.NotReady;

            ShowCallCount++;
            IsShowing = true;
            IsReady   = false;

            await Task.CompletedTask; // synchronous for tests

            IsShowing = false;

            if (AutoLoad) await LoadAsync();

            return NextResult;
        }

        public void Reset()
        {
            IsReady = IsShowing = false;
            LoadCallCount = ShowCallCount = 0;
            NextResult = AdResult.Completed;
        }
    }
}
