using System;
using System.Collections.Concurrent;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using ChessRealms.AI; // UnityMainThreadDispatcher

namespace ChessRealms.Networking
{
    /// <summary>
    /// Thin WebSocket wrapper.
    ///
    /// - Connects/disconnects asynchronously.
    /// - Receives messages on a background thread and queues them for
    ///   dispatch to the Unity main thread via UnityMainThreadDispatcher.
    /// - Sends JSON strings from any thread.
    /// - Handles ping/pong heartbeat to detect silent disconnections.
    /// - Automatic reconnect is managed by MatchNetworkClient, not here.
    ///
    /// WebGL: ClientWebSocket is not available on WebGL — this class guards
    /// against that and raises OnError with a clear message.
    /// </summary>
    public sealed class WebSocketClient : IDisposable
    {
        // ------------------------------------------------------------------ //
        //  Events (raised on Unity main thread)
        // ------------------------------------------------------------------ //
        public event Action           OnConnected;
        public event Action<string>   OnMessage;
        public event Action<string>   OnError;
        public event Action<bool>     OnDisconnected;   // bool = wasClean

        // ------------------------------------------------------------------ //
        //  State
        // ------------------------------------------------------------------ //
        public bool IsConnected => _ws?.State == WebSocketState.Open;
        public bool IsConnecting => _ws?.State == WebSocketState.Connecting;

        private ClientWebSocket      _ws;
        private CancellationTokenSource _cts;
        private string               _url;

        private const int ReceiveBufferSize = 8192;
        private const int PingIntervalMs    = 15_000;

        // ------------------------------------------------------------------ //
        //  Connect
        // ------------------------------------------------------------------ //

        public async Task ConnectAsync(string url, CancellationToken ct = default)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            await UnityMainThreadDispatcher.RunAsync(() =>
                OnError?.Invoke("WebSocket via ClientWebSocket is not supported on WebGL. Use NativeWebSocket package."));
            return;
#endif
            _url = url;
            _cts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            _ws?.Dispose();
            _ws = new ClientWebSocket();

            try
            {
                await _ws.ConnectAsync(new Uri(url), _cts.Token);
                await UnityMainThreadDispatcher.RunAsync(() => OnConnected?.Invoke());

                _ = ReceiveLoopAsync(_cts.Token);
                _ = PingLoopAsync(_cts.Token);
            }
            catch (OperationCanceledException)
            {
                // Cancelled cleanly — no error event
            }
            catch (Exception ex)
            {
                await UnityMainThreadDispatcher.RunAsync(() =>
                    OnError?.Invoke($"Connect failed: {ex.Message}"));
            }
        }

        // ------------------------------------------------------------------ //
        //  Send
        // ------------------------------------------------------------------ //

        public async Task SendAsync(string json, CancellationToken ct = default)
        {
            if (!IsConnected)
            {
                Debug.LogWarning("[WebSocketClient] Cannot send — not connected.");
                return;
            }

            try
            {
                var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(json));
                await _ws.SendAsync(bytes, WebSocketMessageType.Text, true, ct);
            }
            catch (Exception ex)
            {
                await UnityMainThreadDispatcher.RunAsync(() =>
                    OnError?.Invoke($"Send failed: {ex.Message}"));
            }
        }

        // ------------------------------------------------------------------ //
        //  Disconnect
        // ------------------------------------------------------------------ //

        public async Task DisconnectAsync()
        {
            _cts?.Cancel();
            if (_ws?.State == WebSocketState.Open)
            {
                try
                {
                    await _ws.CloseAsync(
                        WebSocketCloseStatus.NormalClosure, "Client disconnect",
                        CancellationToken.None);
                }
                catch { /* ignore close errors */ }
            }
        }

        // ------------------------------------------------------------------ //
        //  IDisposable
        // ------------------------------------------------------------------ //

        public void Dispose()
        {
            _cts?.Cancel();
            _ws?.Dispose();
        }

        // ------------------------------------------------------------------ //
        //  Receive loop
        // ------------------------------------------------------------------ //

        private async Task ReceiveLoopAsync(CancellationToken ct)
        {
            var buffer = new byte[ReceiveBufferSize];
            var sb     = new StringBuilder();

            try
            {
                while (_ws.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    sb.Clear();
                    WebSocketReceiveResult result;

                    do
                    {
                        result = await _ws.ReceiveAsync(
                            new ArraySegment<byte>(buffer), ct);

                        if (result.MessageType == WebSocketMessageType.Close)
                        {
                            await UnityMainThreadDispatcher.RunAsync(() =>
                                OnDisconnected?.Invoke(true));
                            return;
                        }

                        sb.Append(Encoding.UTF8.GetString(buffer, 0, result.Count));
                    }
                    while (!result.EndOfMessage);

                    var message = sb.ToString();
                    await UnityMainThreadDispatcher.RunAsync(() =>
                        OnMessage?.Invoke(message));
                }
            }
            catch (OperationCanceledException) { /* clean cancel */ }
            catch (Exception ex)
            {
                await UnityMainThreadDispatcher.RunAsync(() =>
                {
                    OnError?.Invoke($"Receive error: {ex.Message}");
                    OnDisconnected?.Invoke(false);
                });
            }
        }

        // ------------------------------------------------------------------ //
        //  Ping loop
        // ------------------------------------------------------------------ //

        private async Task PingLoopAsync(CancellationToken ct)
        {
            try
            {
                while (!ct.IsCancellationRequested)
                {
                    await Task.Delay(PingIntervalMs, ct);
                    if (!IsConnected) break;

                    var ping = new PingMsg { timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
                    await SendAsync(UnityEngine.JsonUtility.ToJson(ping), ct);
                }
            }
            catch (OperationCanceledException) { /* clean cancel */ }
        }
    }
}
