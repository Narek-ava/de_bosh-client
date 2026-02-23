using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using Newtonsoft.Json;

namespace DeBosh.Network
{
    [Serializable]
    public class LoginResponse
    {
        public int id;
        public string username;
        public string token;
    }

    [Serializable]
    public class RoomData
    {
        public int id;
        public string name;
        public string map;
        public int maxPlayers;
        public string status;
    }

    [Serializable]
    public class PlayerStateData
    {
        public int playerId;
        public string username;
        public int roomId;
        public string team;
        public float x, y, z;
        public float rotX, rotY;
        public int health;
        public int armor;
        public string currentWeapon;
        public bool isAlive;
        public int ammo;
        public int kills;
        public int deaths;
    }

    public class NetworkManager : MonoBehaviour
    {
        public static NetworkManager Instance { get; private set; }

        [Header("Server Settings")]
        public string serverUrl = "http://localhost:5228";

        [HideInInspector] public string authToken;
        [HideInInspector] public int playerId;
        [HideInInspector] public string username;

        public SignalRClient SignalR { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            SignalR = gameObject.AddComponent<SignalRClient>();
        }

        // --- REST API calls ---

        public async Task<LoginResponse> Register(string user, string pass)
        {
            var json = JsonConvert.SerializeObject(new { username = user, password = pass });
            var result = await PostJson($"{serverUrl}/api/auth/register", json);
            if (result == null) return null;
            var resp = JsonConvert.DeserializeObject<LoginResponse>(result);
            authToken = resp.token;
            playerId = resp.id;
            username = resp.username;
            return resp;
        }

        public async Task<LoginResponse> Login(string user, string pass)
        {
            var json = JsonConvert.SerializeObject(new { username = user, password = pass });
            var result = await PostJson($"{serverUrl}/api/auth/login", json);
            if (result == null) return null;
            var resp = JsonConvert.DeserializeObject<LoginResponse>(result);
            authToken = resp.token;
            playerId = resp.id;
            username = resp.username;
            return resp;
        }

        public async Task<List<RoomData>> GetRooms()
        {
            var result = await GetJson($"{serverUrl}/api/rooms");
            if (result == null) return new List<RoomData>();
            return JsonConvert.DeserializeObject<List<RoomData>>(result);
        }

        public async Task<RoomData> CreateRoom(string name, string map, int maxPlayers)
        {
            var json = JsonConvert.SerializeObject(new { name, map, maxPlayers });
            var result = await PostJson($"{serverUrl}/api/rooms", json, authToken);
            if (result == null) return null;
            return JsonConvert.DeserializeObject<RoomData>(result);
        }

        // --- HTTP helpers ---

        private async Task<string> PostJson(string url, string jsonBody, string token = null)
        {
            using var req = new UnityWebRequest(url, "POST");
            byte[] bodyRaw = System.Text.Encoding.UTF8.GetBytes(jsonBody);
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(token))
                req.SetRequestHeader("Authorization", $"Bearer {token}");

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"POST {url} failed: {req.error} — {req.downloadHandler.text}");
                return null;
            }
            return req.downloadHandler.text;
        }

        private async Task<string> GetJson(string url, string token = null)
        {
            using var req = UnityWebRequest.Get(url);
            if (!string.IsNullOrEmpty(token))
                req.SetRequestHeader("Authorization", $"Bearer {token}");

            var op = req.SendWebRequest();
            while (!op.isDone) await Task.Yield();

            if (req.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError($"GET {url} failed: {req.error}");
                return null;
            }
            return req.downloadHandler.text;
        }
    }
}
