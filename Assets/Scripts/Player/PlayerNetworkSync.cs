using UnityEngine;
using DeBosh.Network;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace DeBosh.Player
{
    /// <summary>
    /// Sends local player position to server and receives other players' positions.
    /// Spawns/despawns remote player objects.
    /// </summary>
    public class PlayerNetworkSync : MonoBehaviour
    {
        [Header("Sync Settings")]
        public float sendRate = 0.05f; // 20 times per second
        public GameObject remotePlayerPrefab;

        private PlayerController _controller;
        private float _sendTimer;
        private readonly System.Collections.Generic.Dictionary<int, RemotePlayer> _remotePlayers = new();

        private void Start()
        {
            _controller = GetComponent<PlayerController>();
            var signalR = NetworkManager.Instance.SignalR;

            signalR.On("PlayerMoved", OnPlayerMoved);
            signalR.On("PlayerJoined", OnPlayerJoined);
            signalR.On("PlayerLeft", OnPlayerLeft);
            signalR.On("ExistingPlayers", OnExistingPlayers);
            signalR.On("PlayerShot", OnPlayerShot);
            signalR.On("PlayerKilled", OnPlayerKilled);
            signalR.On("PlayerRespawned", OnPlayerRespawned);
            signalR.On("TookDamage", OnTookDamage);
            signalR.On("AmmoUpdate", OnAmmoUpdate);
            signalR.On("PlayerSwitchedWeapon", OnPlayerSwitchedWeapon);
        }

        private void Update()
        {
            if (!NetworkManager.Instance.SignalR.IsConnected) return;

            _sendTimer += Time.deltaTime;
            if (_sendTimer >= sendRate)
            {
                _sendTimer = 0;
                var (pos, rotX, rotY) = _controller.GetSyncData();
                NetworkManager.Instance.SignalR.Send("UpdatePosition", pos.x, pos.y, pos.z, rotX, rotY);
            }
        }

        private void OnPlayerMoved(string args)
        {
            var arr = JArray.Parse(args);
            int id = arr[0].Value<int>();
            float x = arr[1].Value<float>();
            float y = arr[2].Value<float>();
            float z = arr[3].Value<float>();
            float rotX = arr[4].Value<float>();
            float rotY = arr[5].Value<float>();

            if (_remotePlayers.TryGetValue(id, out var rp))
            {
                rp.SetTarget(new Vector3(x, y, z), rotX, rotY);
            }
        }

        private void OnPlayerJoined(string args)
        {
            var state = JsonConvert.DeserializeObject<PlayerStateData>(args.TrimStart('[').TrimEnd(']'));
            if (state.playerId == NetworkManager.Instance.playerId) return;
            SpawnRemotePlayer(state);
        }

        private void OnExistingPlayers(string args)
        {
            var players = JsonConvert.DeserializeObject<PlayerStateData[]>(args);
            foreach (var p in players)
            {
                if (p.playerId != NetworkManager.Instance.playerId)
                    SpawnRemotePlayer(p);
            }
        }

        private void OnPlayerLeft(string args)
        {
            var arr = JArray.Parse(args);
            int id = arr[0].Value<int>();
            if (_remotePlayers.TryGetValue(id, out var rp))
            {
                Destroy(rp.gameObject);
                _remotePlayers.Remove(id);
            }
        }

        private void OnPlayerShot(string args)
        {
            var arr = JArray.Parse(args);
            int shooterId = arr[0].Value<int>();
            // Visual: muzzle flash, bullet trail, etc. — extend here
            Debug.Log($"[Game] Player {shooterId} fired a shot");
        }

        private void OnPlayerKilled(string args)
        {
            var arr = JArray.Parse(args);
            int killerId = arr[0].Value<int>();
            int victimId = arr[1].Value<int>();
            string weapon = arr[2].Value<string>();

            Debug.Log($"[Game] Player {killerId} killed {victimId} with {weapon}");

            if (victimId == NetworkManager.Instance.playerId)
            {
                // Local player died
                GameManager.Instance?.OnLocalPlayerDied();
            }

            if (_remotePlayers.TryGetValue(victimId, out var rp))
            {
                rp.SetDead();
            }
        }

        private void OnPlayerRespawned(string args)
        {
            var state = JsonConvert.DeserializeObject<PlayerStateData>(args.TrimStart('[').TrimEnd(']'));
            if (state.playerId == NetworkManager.Instance.playerId)
            {
                _controller.SetPosition(new Vector3(state.x, state.y, state.z));
                GameManager.Instance?.OnLocalPlayerRespawned(state.health, state.ammo);
            }
            else if (_remotePlayers.TryGetValue(state.playerId, out var rp))
            {
                rp.SetAlive(new Vector3(state.x, state.y, state.z));
            }
        }

        private void OnTookDamage(string args)
        {
            var arr = JArray.Parse(args);
            int damage = arr[0].Value<int>();
            int health = arr[1].Value<int>();
            int armor = arr[2].Value<int>();
            GameManager.Instance?.OnLocalPlayerDamaged(damage, health, armor);
        }

        private void OnAmmoUpdate(string args)
        {
            var arr = JArray.Parse(args);
            int ammo = arr[0].Value<int>();
            GameManager.Instance?.OnAmmoUpdated(ammo);
        }

        private void OnPlayerSwitchedWeapon(string args)
        {
            var arr = JArray.Parse(args);
            int id = arr[0].Value<int>();
            string weapon = arr[1].Value<string>();
            // Could update remote player model weapon here
        }

        private void SpawnRemotePlayer(PlayerStateData state)
        {
            if (_remotePlayers.ContainsKey(state.playerId)) return;

            var go = Instantiate(remotePlayerPrefab, new Vector3(state.x, state.y, state.z), Quaternion.identity);
            go.name = $"Remote_{state.username}";
            var rp = go.AddComponent<RemotePlayer>();
            rp.playerId = state.playerId;
            rp.username = state.username;
            _remotePlayers[state.playerId] = rp;
        }
    }
}
