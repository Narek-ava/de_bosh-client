using UnityEngine;

namespace DeBosh.Player
{
    /// <summary>
    /// First-person player controller: WASD movement, mouse look, jump, sprint.
    /// Attach to the Player prefab with a CharacterController component.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5f;
        public float sprintSpeed = 9f;
        public float jumpForce = 7f;
        public float gravity = -20f;

        [Header("Mouse Look")]
        public float mouseSensitivity = 2f;
        public Transform cameraTransform;

        private CharacterController _cc;
        private Vector3 _velocity;
        private float _xRotation;
        private bool _isGrounded;

        private void Start()
        {
            _cc = GetComponent<CharacterController>();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;

            if (cameraTransform == null)
                cameraTransform = GetComponentInChildren<Camera>()?.transform;
        }

        private void Update()
        {
            HandleMouseLook();
            HandleMovement();
        }

        private void HandleMouseLook()
        {
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            _xRotation -= mouseY;
            _xRotation = Mathf.Clamp(_xRotation, -85f, 85f);

            if (cameraTransform != null)
                cameraTransform.localRotation = Quaternion.Euler(_xRotation, 0f, 0f);

            transform.Rotate(Vector3.up * mouseX);
        }

        private void HandleMovement()
        {
            _isGrounded = _cc.isGrounded;
            if (_isGrounded && _velocity.y < 0)
                _velocity.y = -2f;

            float h = Input.GetAxis("Horizontal");
            float v = Input.GetAxis("Vertical");

            Vector3 move = transform.right * h + transform.forward * v;
            float speed = Input.GetKey(KeyCode.LeftShift) ? sprintSpeed : walkSpeed;
            _cc.Move(move * speed * Time.deltaTime);

            if (Input.GetButtonDown("Jump") && _isGrounded)
                _velocity.y = jumpForce;

            _velocity.y += gravity * Time.deltaTime;
            _cc.Move(_velocity * Time.deltaTime);
        }

        /// <summary>
        /// Returns current position and rotation for network sync.
        /// </summary>
        public (Vector3 pos, float rotX, float rotY) GetSyncData()
        {
            return (transform.position, _xRotation, transform.eulerAngles.y);
        }

        /// <summary>
        /// Teleport player to a spawn position.
        /// </summary>
        public void SetPosition(Vector3 pos)
        {
            _cc.enabled = false;
            transform.position = pos;
            _cc.enabled = true;
        }
    }
}
