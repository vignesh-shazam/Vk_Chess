using UnityEngine;

namespace ChessRealms.Performance
{
    /// <summary>
    /// Development-build-only on-screen performance overlay.
    ///
    /// Shows FPS, frame time, memory, battery, and current quality preset.
    /// Rendered using OnGUI — zero draw call impact when disabled.
    /// Stripped from release builds via DEVELOPMENT_BUILD conditional.
    ///
    /// Toggle with: PerformanceDebugOverlay.Instance.Toggle()
    /// or by tapping the screen with 3 fingers.
    /// </summary>
    public class PerformanceDebugOverlay : MonoBehaviour
    {
        public static PerformanceDebugOverlay Instance { get; private set; }

        [SerializeField] private bool _showOnStart = false;
        [SerializeField] private KeyCode _toggleKey = KeyCode.F1;

        private bool _visible;
        private GUIStyle _style;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _visible = _showOnStart;
        }

        public void Toggle() => _visible = !_visible;
        public void Show()   => _visible = true;
        public void Hide()   => _visible = false;

        private void Update()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Keyboard toggle (editor/desktop)
            if (Input.GetKeyDown(_toggleKey)) Toggle();

            // 3-finger tap toggle (mobile dev builds)
            if (Input.touchCount == 3)
            {
                bool allBegan = true;
                for (int i = 0; i < 3; i++)
                    if (Input.GetTouch(i).phase != TouchPhase.Began) { allBegan = false; break; }
                if (allBegan) Toggle();
            }
#endif
        }

        private void OnGUI()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (!_visible || PerformanceMonitor.Instance == null) return;

            _style ??= new GUIStyle(GUI.skin.box)
            {
                fontSize  = Mathf.RoundToInt(Screen.height * 0.025f),
                alignment = TextAnchor.UpperLeft,
                normal    = { textColor = Color.white }
            };

            var mon = PerformanceMonitor.Instance;
            var snap = mon.TakeSnapshot();

            string text =
                $"FPS:     {snap.FPS:F0}\n" +
                $"Frame:   {snap.FrameTimeMs:F1} ms\n" +
                $"Memory:  {snap.MemoryUsageMB} MB\n" +
                $"Battery: {(snap.BatteryLevel >= 0 ? $"{snap.BatteryLevel*100:F0}%" : "N/A")}" +
                                 $"{(snap.IsCharging ? " ⚡" : "")}\n" +
                $"Quality: {(Data.Performance.GraphicsPreset)snap.QualityLevel}\n" +
                $"Device:  {snap.DeviceModel}\n" +
                $"RAM:     {snap.SystemRAM_MB} MB";

            float w = Screen.width  * 0.4f;
            float h = Screen.height * 0.25f;
            GUI.Box(new Rect(10, 10, w, h), text, _style);
#endif
        }
    }
}
