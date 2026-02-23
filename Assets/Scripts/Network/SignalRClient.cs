using System;
using System.Collections.Generic;
using UnityEngine;
using Newtonsoft.Json;

namespace DeBosh.Network
{
    /// <summary>
    /// Lightweight SignalR-like client using WebSocket + JSON protocol.
    /// Unity doesn't have a built-in SignalR client, so we use native WebSocket
    /// with the SignalR JSON hub protocol (handshake + invocation messages).
    /// </summary>
    public class SignalRClient : MonoBehaviour
    {
        private NativeWebSocket.WebSocket _ws;
        private bool _connected;
        private bool _handshakeDone;
        private readonly Dictionary<string, Action<string>> _handlers = new();

        // Events
        public event Action OnConnected;
        public event Action OnDisconnected;

        public bool IsConnected => _connected && _handshakeDone;

        public void On(string method, Action<string> handler)
        {
            _handlers[method] = handler;
        }

        public async void Connect(string hubUrl, string token = null)
        {
            var url = hubUrl.Replace("http://", "ws://").Replace("https://", "wss://");
            if (!string.IsNullOrEmpty(token))
                url += $"?access_token={token}";

            _ws = new NativeWebSocket.WebSocket(url);

            _ws.OnOpen += () =>
            {
                Debug.Log("[SignalR] WebSocket connected, sending handshake");
                // SignalR JSON protocol handshake
                var handshake = "{\"protocol\":\"json\",\"version\":1}\u001e";
                _ws.SendText(handshake);
            };

            _ws.OnMessage += (bytes) =>
            {
                var raw = System.Text.Encoding.UTF8.GetString(bytes);
                // SignalR messages are terminated with 0x1E
                var messages = raw.Split('\u001e', StringSplitOptions.RemoveEmptyEntries);

                foreach (var msg in messages)
                {
                    try
                    {
                        var obj = JsonConvert.DeserializeObject<Dictionary<string, object>>(msg);
                        if (obj == null) continue;

                        // Handshake response (empty or has error)
                        if (!_handshakeDone)
                        {
                            _handshakeDone = true;
                            _connected = true;
                            Debug.Log("[SignalR] Handshake complete");
                            MainThreadDispatcher.Enqueue(() => OnConnected?.Invoke());
                            continue;
                        }

                        // type 1 = Invocation
                        if (obj.ContainsKey("type") && Convert.ToInt32(obj["type"]) == 1)
                        {
                            var target = obj["target"]?.ToString();
                            var arguments = obj["arguments"]?.ToString();
                            if (target != null && _handlers.ContainsKey(target))
                            {
                                var args = arguments;
                                MainThreadDispatcher.Enqueue(() => _handlers[target]?.Invoke(args));
                            }
                        }
                        // type 6 = Ping, respond with pong
                        else if (obj.ContainsKey("type") && Convert.ToInt32(obj["type"]) == 6)
                        {
                            _ws.SendText("{\"type\":6}\u001e");
                        }
                    }
                    catch (Exception e)
                    {
                        Debug.LogWarning($"[SignalR] Parse error: {e.Message} — raw: {msg}");
                    }
                }
            };

            _ws.OnError += (err) =>
            {
                Debug.LogError($"[SignalR] Error: {err}");
            };

            _ws.OnClose += (code) =>
            {
                _connected = false;
                _handshakeDone = false;
                Debug.Log($"[SignalR] Disconnected: {code}");
                MainThreadDispatcher.Enqueue(() => OnDisconnected?.Invoke());
            };

            await _ws.Connect();
        }

        public void Send(string method, params object[] args)
        {
            if (!IsConnected) return;

            var msg = JsonConvert.SerializeObject(new
            {
                type = 1,
                target = method,
                arguments = args,
            }) + "\u001e";

            _ws.SendText(msg);
        }

        private void Update()
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            _ws?.DispatchMessageQueue();
#endif
        }

        public async void Disconnect()
        {
            if (_ws != null)
                await _ws.Close();
        }

        private void OnDestroy()
        {
            Disconnect();
        }
    }
}
