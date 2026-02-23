using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DeBosh.Network;

namespace DeBosh.UI
{
    /// <summary>
    /// Room list and create/join room UI.
    /// </summary>
    public class LobbyUI : MonoBehaviour
    {
        [Header("Room List")]
        public Transform roomListContent;
        public GameObject roomItemPrefab;

        [Header("Create Room")]
        public TMP_InputField roomNameField;
        public Button createRoomButton;
        public Button refreshButton;

        [Header("Screens")]
        public GameObject lobbyScreen;

        [Header("Team Selection")]
        public Button redTeamButton;
        public Button blueTeamButton;
        public GameObject teamSelectPanel;

        private List<RoomData> _rooms = new();
        private int _selectedRoomId;

        private void Start()
        {
            createRoomButton.onClick.AddListener(OnCreateRoom);
            refreshButton.onClick.AddListener(RefreshRooms);
            if (redTeamButton != null) redTeamButton.onClick.AddListener(() => JoinSelectedRoom("red"));
            if (blueTeamButton != null) blueTeamButton.onClick.AddListener(() => JoinSelectedRoom("blue"));
            if (teamSelectPanel != null) teamSelectPanel.SetActive(false);
        }

        public async void RefreshRooms()
        {
            _rooms = await NetworkManager.Instance.GetRooms();

            // Clear existing list
            foreach (Transform child in roomListContent)
                Destroy(child.gameObject);

            foreach (var room in _rooms)
            {
                var item = Instantiate(roomItemPrefab, roomListContent);
                var text = item.GetComponentInChildren<TMP_Text>();
                if (text != null) text.text = $"{room.name}  [{room.map}]  ({room.status})";

                var btn = item.GetComponent<Button>();
                int roomId = room.id;
                btn.onClick.AddListener(() => OnRoomSelected(roomId));
            }
        }

        private void OnRoomSelected(int roomId)
        {
            _selectedRoomId = roomId;
            if (teamSelectPanel != null)
                teamSelectPanel.SetActive(true);
        }

        private void JoinSelectedRoom(string team)
        {
            if (teamSelectPanel != null) teamSelectPanel.SetActive(false);
            lobbyScreen.SetActive(false);
            GameManager.Instance.StartGame(_selectedRoomId, team);
        }

        private async void OnCreateRoom()
        {
            var name = roomNameField.text.Trim();
            if (string.IsNullOrEmpty(name)) name = "Room " + Random.Range(100, 999);

            var room = await NetworkManager.Instance.CreateRoom(name, "warehouse", 10);
            if (room != null)
            {
                Debug.Log($"[Lobby] Created room: {room.name} (ID: {room.id})");
                RefreshRooms();
            }
        }
    }
}
