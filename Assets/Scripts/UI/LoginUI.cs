using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeBosh.Network;

namespace DeBosh.UI
{
    /// <summary>
    /// Login/Register screen UI controller.
    /// </summary>
    public class LoginUI : MonoBehaviour
    {
        [Header("Input Fields")]
        public TMP_InputField usernameField;
        public TMP_InputField passwordField;

        [Header("Buttons")]
        public Button loginButton;
        public Button registerButton;

        [Header("Feedback")]
        public TMP_Text statusText;

        [Header("Screens")]
        public GameObject loginScreen;
        public GameObject lobbyScreen;

        private void Start()
        {
            loginButton.onClick.AddListener(OnLogin);
            registerButton.onClick.AddListener(OnRegister);
        }

        private async void OnLogin()
        {
            SetInteractable(false);
            statusText.text = "Logging in...";

            var result = await NetworkManager.Instance.Login(
                usernameField.text.Trim(),
                passwordField.text);

            if (result != null)
            {
                statusText.text = $"Welcome, {result.username}!";
                loginScreen.SetActive(false);
                lobbyScreen.SetActive(true);
                lobbyScreen.GetComponent<LobbyUI>()?.RefreshRooms();
            }
            else
            {
                statusText.text = "Login failed. Check credentials.";
                SetInteractable(true);
            }
        }

        private async void OnRegister()
        {
            SetInteractable(false);
            statusText.text = "Registering...";

            var result = await NetworkManager.Instance.Register(
                usernameField.text.Trim(),
                passwordField.text);

            if (result != null)
            {
                statusText.text = $"Registered! Welcome, {result.username}!";
                loginScreen.SetActive(false);
                lobbyScreen.SetActive(true);
                lobbyScreen.GetComponent<LobbyUI>()?.RefreshRooms();
            }
            else
            {
                statusText.text = "Registration failed. Try a different name.";
                SetInteractable(true);
            }
        }

        private void SetInteractable(bool interactable)
        {
            loginButton.interactable = interactable;
            registerButton.interactable = interactable;
            usernameField.interactable = interactable;
            passwordField.interactable = interactable;
        }
    }
}
