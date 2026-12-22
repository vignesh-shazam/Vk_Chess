using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace ChessRealms.AI
{
    /// <summary>
    /// Communicates with the Stockfish binary via its UCI (Universal Chess Interface) protocol.
    /// Stockfish runs as a child process; moves are exchanged over stdin/stdout.
    ///
    /// LICENSE NOTE (GPL-3.0):
    ///   Stockfish is licensed under GPL-3.0. Distributing this application requires:
    ///   1. Including the GPL-3.0 license text (shown in app About/Legal screen).
    ///   2. Offering the Stockfish source code (direct link or written offer valid 3 years).
    ///   See Docs/Architecture/03-Asset-Licensing-Log.md for the compliance plan.
    ///
    /// PLATFORM:
    ///   Android — Stockfish ARM64 binary placed in Assets/Plugins/Android/Stockfish/
    ///             and copied to Application.persistentDataPath on first launch.
    ///   WebGL   — Stockfish is NOT supported on WebGL (no process spawning).
    ///             StockfishBridge returns null on WebGL; callers must handle gracefully.
    ///
    /// SETUP (Phase 06 — owner action):
    ///   1. Download Stockfish 16 ARM64 for Android from https://stockfishchess.org/download/
    ///   2. Place binary at Assets/Plugins/Android/Stockfish/stockfish (no extension).
    ///   3. Verify GPL compliance plan in asset licensing log.
    /// </summary>
    public sealed class StockfishBridge : IChessAI, IDisposable
    {
        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool IsReady    { get; private set; }
        public bool IsThinking { get; private set; }

        public AIDifficulty Difficulty
        {
            get => _difficulty;
            set { _difficulty = value; ApplyDifficulty(); }
        }

        private AIDifficulty          _difficulty = AIDifficulty.Medium;
        private Process               _process;
        private StreamWriter          _stdin;
        private CancellationTokenSource _thinkingCts;
        private readonly object       _lock = new();

        private const string BinaryName      = "stockfish";
        private const int    ReadTimeoutMs   = 30_000;
        private const int    LaunchTimeoutMs = 5_000;

        // ------------------------------------------------------------------ //
        //  Initialization
        // ------------------------------------------------------------------ //

        /// <summary>
        /// Launch Stockfish and perform UCI handshake.
        /// Must be called once before GetBestMoveAsync.
        /// </summary>
        public async Task InitializeAsync()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            UnityEngine.Debug.LogWarning("[Stockfish] Not supported on WebGL. AI will be unavailable.");
            return;
#endif
            var binaryPath = GetBinaryPath();
            if (string.IsNullOrEmpty(binaryPath) || !File.Exists(binaryPath))
            {
                UnityEngine.Debug.LogError(
                    $"[Stockfish] Binary not found at: {binaryPath}\n" +
                    "Place the Stockfish ARM64 binary at Assets/Plugins/Android/Stockfish/stockfish " +
                    "and ensure it is copied to persistentDataPath on Android.");
                return;
            }

            try
            {
                _process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName               = binaryPath,
                        UseShellExecute        = false,
                        RedirectStandardInput  = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError  = true,
                        CreateNoWindow         = true
                    }
                };

                _process.Start();
                _stdin = _process.StandardInput;
                _stdin.AutoFlush = true;

                // UCI handshake
                await SendCommandAsync("uci");
                await WaitForResponseAsync("uciok", LaunchTimeoutMs);

                await SendCommandAsync("isready");
                await WaitForResponseAsync("readyok", LaunchTimeoutMs);

                ApplyDifficulty();
                IsReady = true;
                UnityEngine.Debug.Log("[Stockfish] Ready.");
            }
            catch (Exception ex)
            {
                UnityEngine.Debug.LogError($"[Stockfish] Failed to initialise: {ex.Message}");
            }
        }

        // ------------------------------------------------------------------ //
        //  IChessAI
        // ------------------------------------------------------------------ //

        public async Task<string> GetBestMoveAsync(string fen, CancellationToken ct = default)
        {
            if (!IsReady)
            {
                UnityEngine.Debug.LogWarning("[Stockfish] Not ready — returning null.");
                return null;
            }

            lock (_lock)
            {
                if (IsThinking)
                {
                    _thinkingCts?.Cancel();
                }
                _thinkingCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                IsThinking = true;
            }

            try
            {
                int depth = AIDifficultyConfig.GetDepth(_difficulty);

                await SendCommandAsync($"position fen {fen}");
                await SendCommandAsync($"go depth {depth}");

                return await ReadBestMoveAsync(_thinkingCts.Token);
            }
            catch (OperationCanceledException)
            {
                UnityEngine.Debug.Log("[Stockfish] Search cancelled.");
                return null;
            }
            finally
            {
                IsThinking = false;
            }
        }

        public void Stop()
        {
            if (IsThinking)
            {
                _thinkingCts?.Cancel();
                try { _stdin?.WriteLine("stop"); } catch { }
            }
        }

        // ------------------------------------------------------------------ //
        //  IDisposable
        // ------------------------------------------------------------------ //

        public void Dispose()
        {
            Stop();
            try { _stdin?.WriteLine("quit"); } catch { }
            try { _process?.Kill();           } catch { }
            _stdin?.Dispose();
            _process?.Dispose();
            IsReady    = false;
            IsThinking = false;
        }

        // ------------------------------------------------------------------ //
        //  Internals
        // ------------------------------------------------------------------ //

        private Task SendCommandAsync(string cmd)
        {
            _stdin.WriteLine(cmd);
            return Task.CompletedTask;
        }

        private async Task WaitForResponseAsync(string expected, int timeoutMs)
        {
            var cts  = new CancellationTokenSource(timeoutMs);
            while (!cts.Token.IsCancellationRequested)
            {
                var line = await _process.StandardOutput.ReadLineAsync();
                if (line != null && line.Contains(expected)) return;
            }
            throw new TimeoutException($"[Stockfish] Timed out waiting for '{expected}'");
        }

        private async Task<string> ReadBestMoveAsync(CancellationToken ct)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(
                ct, new CancellationTokenSource(ReadTimeoutMs).Token);

            while (!cts.Token.IsCancellationRequested)
            {
                var line = await _process.StandardOutput.ReadLineAsync();
                if (line == null) continue;

                if (line.StartsWith("bestmove"))
                {
                    var parts = line.Split(' ');
                    return parts.Length >= 2 ? parts[1] : null;
                }
            }
            return null;
        }

        private void ApplyDifficulty()
        {
            if (!IsReady) return;
            int skill = AIDifficultyConfig.GetSkillLevel(_difficulty);
            _stdin?.WriteLine($"setoption name Skill Level value {skill}");
        }

        private static string GetBinaryPath()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            // On Android: copy binary from StreamingAssets to persistentDataPath on first run
            var dest = Path.Combine(Application.persistentDataPath, BinaryName);
            if (!File.Exists(dest))
            {
                // The binary is extracted by the Android plugin loader at runtime.
                // If this path doesn't exist yet, the extraction hasn't happened.
                UnityEngine.Debug.LogWarning("[Stockfish] Binary not yet extracted to persistentDataPath.");
            }
            return dest;
#elif UNITY_EDITOR || UNITY_STANDALONE
            // Editor / Standalone: look alongside the binary in the Plugins folder
            return Path.Combine(
                Application.dataPath,
                "Plugins", "Android", "Stockfish", BinaryName);
#else
            return null;
#endif
        }
    }
}
