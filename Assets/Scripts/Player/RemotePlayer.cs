using UnityEngine;

namespace DeBosh.Player
{
    /// <summary>
    /// Represents another player in the scene. Smoothly interpolates position/rotation.
    /// </summary>
    public class RemotePlayer : MonoBehaviour
    {
        public int playerId;
        public string username;
        public float lerpSpeed = 15f;

        private Vector3 _targetPos;
        private float _targetRotX;
        private float _targetRotY;
        private bool _isDead;

        private void Start()
        {
            _targetPos = transform.position;
        }

        public void SetTarget(Vector3 pos, float rotX, float rotY)
        {
            _targetPos = pos;
            _targetRotX = rotX;
            _targetRotY = rotY;
        }

        public void SetDead()
        {
            _isDead = true;
            // Play death animation or ragdoll here
            // For now, just lay flat
            transform.localScale = new Vector3(1f, 0.2f, 1f);
        }

        public void SetAlive(Vector3 spawnPos)
        {
            _isDead = false;
            _targetPos = spawnPos;
            transform.position = spawnPos;
            transform.localScale = Vector3.one;
        }

        private void Update()
        {
            if (_isDead) return;

            transform.position = Vector3.Lerp(transform.position, _targetPos, Time.deltaTime * lerpSpeed);
            transform.rotation = Quaternion.Slerp(transform.rotation,
                Quaternion.Euler(0, _targetRotY, 0), Time.deltaTime * lerpSpeed);
        }
    }
}
