using UnityEngine;
using DeBosh.Network;

namespace DeBosh.Weapons
{
    /// <summary>
    /// Handles shooting, weapon switching, reloading.
    /// Attach to the Player object.
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [Header("Shooting")]
        public Transform firePoint; // Camera transform or gun barrel
        public float fireRate = 0.15f;
        public LayerMask shootableMask;

        [Header("Weapons")]
        public string[] availableWeapons = { "pistol", "rifle", "shotgun", "sniper" };
        public int currentWeaponIndex = 0;

        [Header("Effects")]
        public GameObject muzzleFlashPrefab;
        public GameObject bulletHolePrefab;
        public AudioClip shootSound;

        private float _nextFireTime;
        private AudioSource _audioSource;
        private int _ammo = 15;

        public string CurrentWeapon => availableWeapons[currentWeaponIndex];
        public int Ammo => _ammo;

        private void Start()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
                _audioSource = gameObject.AddComponent<AudioSource>();

            if (firePoint == null)
                firePoint = GetComponentInChildren<Camera>()?.transform;
        }

        private void Update()
        {
            // Shoot
            if (Input.GetMouseButton(0) && Time.time >= _nextFireTime && _ammo > 0)
            {
                _nextFireTime = Time.time + fireRate;
                Shoot();
            }

            // Reload
            if (Input.GetKeyDown(KeyCode.R))
            {
                NetworkManager.Instance.SignalR.Send("Reload");
            }

            // Switch weapons with scroll wheel or number keys
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (scroll > 0) SwitchWeapon(1);
            else if (scroll < 0) SwitchWeapon(-1);

            if (Input.GetKeyDown(KeyCode.Alpha1)) SetWeapon(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SetWeapon(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SetWeapon(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SetWeapon(3);
        }

        private void Shoot()
        {
            _ammo--;

            // Visual effects
            if (muzzleFlashPrefab != null && firePoint != null)
            {
                var flash = Instantiate(muzzleFlashPrefab, firePoint.position, firePoint.rotation);
                Destroy(flash, 0.1f);
            }

            if (shootSound != null)
                _audioSource.PlayOneShot(shootSound);

            // Raycast for local hit feedback
            if (firePoint != null && Physics.Raycast(firePoint.position, firePoint.forward, out var hit, 200f, shootableMask))
            {
                if (bulletHolePrefab != null)
                {
                    var hole = Instantiate(bulletHolePrefab, hit.point + hit.normal * 0.01f,
                        Quaternion.LookRotation(hit.normal));
                    Destroy(hole, 5f);
                }
            }

            // Send to server
            var dir = firePoint != null ? firePoint.forward : transform.forward;
            var origin = firePoint != null ? firePoint.position : transform.position;
            NetworkManager.Instance.SignalR.Send("Shoot",
                origin.x, origin.y, origin.z,
                dir.x, dir.y, dir.z);
        }

        private void SwitchWeapon(int direction)
        {
            currentWeaponIndex = (currentWeaponIndex + direction + availableWeapons.Length) % availableWeapons.Length;
            NetworkManager.Instance.SignalR.Send("SwitchWeapon", CurrentWeapon);
        }

        private void SetWeapon(int index)
        {
            if (index < 0 || index >= availableWeapons.Length) return;
            currentWeaponIndex = index;
            NetworkManager.Instance.SignalR.Send("SwitchWeapon", CurrentWeapon);
        }

        public void SetAmmo(int ammo)
        {
            _ammo = ammo;
        }
    }
}
