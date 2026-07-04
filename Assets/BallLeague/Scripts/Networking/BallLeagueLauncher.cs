using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BallLeague.Networking
{
    public class BallLeagueLauncher : MonoBehaviourPunCallbacks
    {
        [Header("Photon")]
        [SerializeField] private string gameVersion = "0.1";
        [SerializeField] private byte maxPlayersPerRoom = 2;
        [SerializeField] private string gameSceneName = "GameScene";
        [SerializeField] private float hostAutoStartDelay = 3f;

        [Header("Optional UI")]
        [SerializeField] private Button playButton;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Text statusText;

        private enum LobbyAction
        {
            None,
            Host,
            Join
        }

        private bool isBusy;
        private LobbyAction pendingAction;
        private Coroutine hostStartRoutine;

        private void Awake()
        {
            PhotonNetwork.AutomaticallySyncScene = true;
        }

        private void Start()
        {
            ResolveSceneReferences();
            SetStatus("Ready");

            if (playButton != null)
            {
                playButton.onClick.AddListener(Play);
            }

            if (hostButton != null)
            {
                hostButton.onClick.AddListener(Host);
            }

            if (joinButton != null)
            {
                joinButton.onClick.AddListener(Join);
            }
        }

        private void OnDestroy()
        {
            if (playButton != null)
            {
                playButton.onClick.RemoveListener(Play);
            }

            if (hostButton != null)
            {
                hostButton.onClick.RemoveListener(Host);
            }

            if (joinButton != null)
            {
                joinButton.onClick.RemoveListener(Join);
            }
        }

        public void Play()
        {
            Host();
        }

        public void Host()
        {
            Debug.Log("[BallLeagueLauncher] PLAY button clicked");
            SetStatus("Host clicked");
            StartLobbyAction(LobbyAction.Host);
        }

        public void Join()
        {
            Debug.Log("[BallLeagueLauncher] JOIN button clicked");
            SetStatus("Join clicked");
            StartLobbyAction(LobbyAction.Join);
        }

        private void StartLobbyAction(LobbyAction action)
        {
            if (isBusy)
            {
                return;
            }

            pendingAction = action;
            isBusy = true;
            SetInteractable(false);

            if (PhotonNetwork.IsConnectedAndReady)
            {
                ExecutePendingAction();
                return;
            }

            PhotonNetwork.GameVersion = gameVersion;
            PhotonNetwork.ConnectUsingSettings();
            SetStatus("Connecting...");
        }

        public override void OnConnectedToMaster()
        {
            SetStatus("Connected");

            if (isBusy)
            {
                ExecutePendingAction();
            }
        }

        public override void OnJoinRandomFailed(short returnCode, string message)
        {
            isBusy = false;
            pendingAction = LobbyAction.None;
            SetInteractable(true);
            SetStatus("No room found");
        }

        public override void OnJoinedRoom()
        {
            SetStatus("Joined room " + PhotonNetwork.CurrentRoom.PlayerCount + "/" + maxPlayersPerRoom);
            BallLeagueTeam.AssignMissingTeamsIfMaster();

            if (PhotonNetwork.IsMasterClient && pendingAction == LobbyAction.Host)
            {
                StartHostAutoLoad();
            }
        }

        public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
        {
            SetStatus("Player joined " + PhotonNetwork.CurrentRoom.PlayerCount + "/" + maxPlayersPerRoom);
            BallLeagueTeam.AssignMissingTeamsIfMaster();

            if (PhotonNetwork.CurrentRoom.PlayerCount == maxPlayersPerRoom && PhotonNetwork.IsMasterClient)
            {
                PhotonNetwork.CurrentRoom.IsOpen = false;
            }
        }

        public override void OnDisconnected(DisconnectCause cause)
        {
            isBusy = false;
            pendingAction = LobbyAction.None;
            SetInteractable(true);
            SetStatus("Disconnected: " + cause);
        }

        public void Leave()
        {
            if (PhotonNetwork.InRoom)
            {
                PhotonNetwork.LeaveRoom();
                return;
            }

            if (PhotonNetwork.IsConnected)
            {
                PhotonNetwork.Disconnect();
            }
        }

        public override void OnLeftRoom()
        {
            isBusy = false;
            pendingAction = LobbyAction.None;
            SetInteractable(true);

            if (SceneManager.GetActiveScene().name != "LobbyScene")
            {
                SceneManager.LoadScene("LobbyScene");
            }
        }

        private void ResolveSceneReferences()
        {
            if (playButton == null)
            {
                GameObject playButtonObject = GameObject.Find("PlayButton");
                if (playButtonObject != null)
                {
                    playButton = playButtonObject.GetComponent<Button>();
                }
            }

            if (hostButton == null)
            {
                GameObject hostButtonObject = GameObject.Find("HostButton");
                if (hostButtonObject != null)
                {
                    hostButton = hostButtonObject.GetComponent<Button>();
                }
            }

            if (joinButton == null)
            {
                GameObject joinButtonObject = GameObject.Find("JoinButton");
                if (joinButtonObject != null)
                {
                    joinButton = joinButtonObject.GetComponent<Button>();
                }
            }

            if (statusText == null)
            {
                GameObject statusTextObject = GameObject.Find("StatusText");
                if (statusTextObject != null)
                {
                    statusText = statusTextObject.GetComponent<Text>();
                }
            }

            Debug.Log("[BallLeagueLauncher] HostButton reference: " + (hostButton != null ? "found" : "missing"));
            Debug.Log("[BallLeagueLauncher] JoinButton reference: " + (joinButton != null ? "found" : "missing"));
        }

        private void ExecutePendingAction()
        {
            if (pendingAction == LobbyAction.Host)
            {
                CreateHostRoom();
                return;
            }

            if (pendingAction == LobbyAction.Join)
            {
                JoinExistingRoom();
            }
        }

        private void CreateHostRoom()
        {
            SetStatus("Creating host room...");

            RoomOptions roomOptions = new RoomOptions
            {
                MaxPlayers = maxPlayersPerRoom,
                IsOpen = true,
                IsVisible = true,
                CleanupCacheOnLeave = true
            };

            PhotonNetwork.CreateRoom(null, roomOptions, TypedLobby.Default);
        }

        private void JoinExistingRoom()
        {
            SetStatus("Joining room...");
            PhotonNetwork.JoinRandomRoom(null, maxPlayersPerRoom);
        }

        private void StartHostAutoLoad()
        {
            if (hostStartRoutine != null)
            {
                return;
            }

            hostStartRoutine = StartCoroutine(HostAutoLoadRoutine());
        }

        private System.Collections.IEnumerator HostAutoLoadRoutine()
        {
            SetStatus("Starting in 3...");
            yield return new WaitForSeconds(hostAutoStartDelay);

            if (!PhotonNetwork.IsMasterClient || !PhotonNetwork.InRoom)
            {
                yield break;
            }

            BallLeagueTeam.AssignMissingTeamsIfMaster();

            if (PhotonNetwork.CurrentRoom.PlayerCount >= maxPlayersPerRoom)
            {
                PhotonNetwork.CurrentRoom.IsOpen = false;
            }

            SetStatus("Loading game...");
            PhotonNetwork.LoadLevel(gameSceneName);
        }

        private void SetStatus(string status)
        {
            if (statusText != null)
            {
                statusText.text = status;
            }

            Debug.Log("[BallLeagueLauncher] " + status);
        }

        private void SetInteractable(bool interactable)
        {
            if (playButton != null)
            {
                playButton.interactable = interactable;
            }

            if (hostButton != null)
            {
                hostButton.interactable = interactable;
            }

            if (joinButton != null)
            {
                joinButton.interactable = interactable;
            }
        }
    }
}
