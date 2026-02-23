using UnityEngine;
using DeBosh.Network;
using DeBosh.Player;
using DeBosh.Weapons;

namespace DeBosh
{
    /// <summary>
    /// Central game manager: handles game state, HUD updates, respawn logic.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Player")]
        public GameObject localPlayerPrefab;
        public Transform[] spawnPoints;

        [Header("UI References")]
        public TMPro.TMP_Text healthText;
        public TMPro.TMP_Text armorText;
        public TMPro.TMP_Text ammoText;
        public TMPro.TMP_Text killFeedText;
        public TMPro.TMP_Text weaponText;
        public GameObject deathScreen;
        public GameObject crosshair;

        private PlayerController _localPlayer;
        private WeaponController _weaponController;
        private int _health = 100;
        private int _armor = 0;
        private int _ammo = 15;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void StartGame(int roomId, string team)
        {
            // Connect to SignalR
            var net = NetworkManager.Instance;
            var hub = $"{net.serverUrl}/gamehub";
            net.SignalR.Connect(hub, net.authToken);

            net.SignalR.OnConnected += () =>
            {
                Debug.Log("[Game] Connected to server, joining room");
                net.SignalR.Send("JoinRoom", roomId, net.playerId, net.username, team);
                SpawnLocalPlayer();
            };
        }

        private void SpawnLocalPlayer()
        {
            var spawnPos = spawnPoints != null && spawnPoints.Length > 0
                ? spawnPoints[Random.Range(0, spawnPoints.Length)].position
                : new Vector3(0, 1, 0);

            var go = Instantiate(localPlayerPrefab, spawnPos, Quaternion.identity);
            _localPlayer = go.GetComponent<PlayerController>();
            _weaponController = go.GetComponent<WeaponController>();

            UpdateHUD();
            if (deathScreen != null) deathScreen.SetActive(false);
            if (crosshair != null) crosshair.SetActive(true);
        }

        public void OnLocalPlayerDied()
        {
            _health = 0;
            UpdateHUD();
            if (deathScreen != null) deathScreen.SetActive(true);
            if (crosshair != null) crosshair.SetActive(false);

            // Auto-respawn after 3 seconds
            Invoke(nameof(RequestRespawn), 3f);
        }

        private void RequestRespawn()
        {
            NetworkManager.Instance.SignalR.Send("Respawn");
        }

        public void OnLocalPlayerRespawned(int health, int ammo)
        {
            _health = health;
            _ammo = ammo;
            _armor = 0;
            UpdateHUD();
            if (deathScreen != null) deathScreen.SetActive(false);
            if (crosshair != null) crosshair.SetActive(true);
        }

        public void OnLocalPlayerDamaged(int damage, int health, int armor)
        {
            _health = health;
            _armor = armor;
            UpdateHUD();
            // Screen flash red effect could go here
        }

        public void OnAmmoUpdated(int ammo)
        {
            _ammo = ammo;
            if (_weaponController != null) _weaponController.SetAmmo(ammo);
            UpdateHUD();
        }

        public void AddKillFeed(string killerName, string victimName, string weapon)
        {
            if (killFeedText != null)
                killFeedText.text = $"{killerName} [{weapon}] {victimName}\n" + killFeedText.text;
        }

        private void UpdateHUD()
        {
            if (healthText != null) healthText.text = $"{_health}";
            if (armorText != null) armorText.text = $"{_armor}";
            if (ammoText != null) ammoText.text = $"{_ammo}";
            if (weaponText != null && _weaponController != null)
                weaponText.text = _weaponController.CurrentWeapon.ToUpper();
        }
    }
}
