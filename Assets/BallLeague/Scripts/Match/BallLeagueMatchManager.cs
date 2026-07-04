using BallLeague.Player;
using BallLeague.Networking;
using Photon.Pun;
using UnityEngine;
using UnityEngine.UI;

namespace BallLeague.Match
{
    public class BallLeagueMatchManager : MonoBehaviourPunCallbacks
    {
        [Header("Match")]
        [SerializeField] private float matchDurationSeconds = 300f;
        [SerializeField] private string matchBallPrefabName = "MatchBall";
        [SerializeField] private Transform matchBallSpawn;
        [SerializeField] private Transform playerOneSpawn;
        [SerializeField] private Transform playerTwoSpawn;

        [Header("Fallback Positions")]
        [SerializeField] private Vector3 matchBallFallbackSpawn = new Vector3(0f, 1.25f, 0f);
        [SerializeField] private Vector3 playerOneFallbackSpawn = new Vector3(0f, 1f, -12f);
        [SerializeField] private Vector3 playerTwoFallbackSpawn = new Vector3(0f, 1f, 12f);

        [Header("Optional UI")]
        [SerializeField] private Text timerText;
        [SerializeField] private Text scoreText;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private GameObject losePanel;

        private const string StartTimeKey = "bl_start_time";
        private const string ScoreOneKey = "bl_score_one";
        private const string ScoreTwoKey = "bl_score_two";

        private MatchBallController matchBall;
        private bool matchEnded;

        private void Start()
        {
            HideResultPanels();

            if (PhotonNetwork.IsMasterClient)
            {
                BallLeagueTeam.AssignMissingTeamsIfMaster();
                EnsureRoomMatchProperties();
                SpawnMatchBall();
            }

            UpdateScoreUi();
        }

        private void Update()
        {
            UpdateTimer();
            UpdateScoreUi();
        }

        public void GoalScored(int scoringPlayerIndex)
        {
            if (!PhotonNetwork.IsMasterClient || matchEnded)
            {
                return;
            }

            int scoreOne = GetRoomInt(ScoreOneKey);
            int scoreTwo = GetRoomInt(ScoreTwoKey);

            if (scoringPlayerIndex == 0)
            {
                scoreOne++;
            }
            else
            {
                scoreTwo++;
            }

            PhotonNetwork.CurrentRoom.SetCustomProperties(new ExitGames.Client.Photon.Hashtable
            {
                { ScoreOneKey, scoreOne },
                { ScoreTwoKey, scoreTwo }
            });

            photonView.RPC(nameof(RpcResetRound), RpcTarget.All);
        }

        public override void OnPlayerLeftRoom(Photon.Realtime.Player otherPlayer)
        {
            if (PhotonNetwork.IsMasterClient)
            {
                EndMatch();
            }
        }

        public override void OnPlayerEnteredRoom(Photon.Realtime.Player newPlayer)
        {
            BallLeagueTeam.AssignMissingTeamsIfMaster();
        }

        private void EnsureRoomMatchProperties()
        {
            ExitGames.Client.Photon.Hashtable properties = new ExitGames.Client.Photon.Hashtable();

            if (!PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(StartTimeKey))
            {
                properties[StartTimeKey] = PhotonNetwork.Time;
            }

            if (!PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(ScoreOneKey))
            {
                properties[ScoreOneKey] = 0;
            }

            if (!PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(ScoreTwoKey))
            {
                properties[ScoreTwoKey] = 0;
            }

            if (properties.Count > 0)
            {
                PhotonNetwork.CurrentRoom.SetCustomProperties(properties);
            }
        }

        private void SpawnMatchBall()
        {
            if (matchBall != null)
            {
                return;
            }

            Vector3 position = matchBallSpawn != null ? matchBallSpawn.position : matchBallFallbackSpawn;
            GameObject ballObject = PhotonNetwork.Instantiate(matchBallPrefabName, position, Quaternion.identity);
            matchBall = ballObject.GetComponent<MatchBallController>();
        }

        private void UpdateTimer()
        {
            if (!PhotonNetwork.InRoom || !PhotonNetwork.CurrentRoom.CustomProperties.ContainsKey(StartTimeKey))
            {
                return;
            }

            double startTime = (double)PhotonNetwork.CurrentRoom.CustomProperties[StartTimeKey];
            float elapsed = (float)(PhotonNetwork.Time - startTime);
            float remaining = Mathf.Max(0f, matchDurationSeconds - elapsed);

            if (timerText != null)
            {
                int minutes = Mathf.FloorToInt(remaining / 60f);
                int seconds = Mathf.FloorToInt(remaining % 60f);
                timerText.text = minutes.ToString("00") + ":" + seconds.ToString("00");
            }

            if (remaining <= 0f && !matchEnded && PhotonNetwork.IsMasterClient)
            {
                EndMatch();
            }
        }

        private void UpdateScoreUi()
        {
            if (scoreText == null || !PhotonNetwork.InRoom)
            {
                return;
            }

            scoreText.text = GetRoomInt(ScoreOneKey) + " - " + GetRoomInt(ScoreTwoKey);
        }

        private void EndMatch()
        {
            matchEnded = true;
            photonView.RPC(nameof(RpcShowResult), RpcTarget.All, GetRoomInt(ScoreOneKey), GetRoomInt(ScoreTwoKey));
        }

        private int GetRoomInt(string key)
        {
            if (PhotonNetwork.CurrentRoom == null || !PhotonNetwork.CurrentRoom.CustomProperties.TryGetValue(key, out object value))
            {
                return 0;
            }

            return (int)value;
        }

        private int GetLocalPlayerIndex()
        {
            if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(BallLeagueTeam.PlayerTeamKey, out object value))
            {
                return (int)value;
            }

            return BallLeagueTeam.Blue;
        }

        private void HideResultPanels()
        {
            if (winPanel != null)
            {
                winPanel.SetActive(false);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(false);
            }
        }

        [PunRPC]
        private void RpcResetRound()
        {
            ResetPlayers();
            ResetBall();
        }

        [PunRPC]
        private void RpcShowResult(int scoreOne, int scoreTwo)
        {
            matchEnded = true;

            int localIndex = GetLocalPlayerIndex();
            bool localWon = localIndex == 0 ? scoreOne >= scoreTwo : scoreTwo >= scoreOne;

            if (winPanel != null)
            {
                winPanel.SetActive(localWon);
            }

            if (losePanel != null)
            {
                losePanel.SetActive(!localWon);
            }
        }

        private void ResetPlayers()
        {
            BallPlayerController[] players = FindObjectsOfType<BallPlayerController>();
            foreach (BallPlayerController player in players)
            {
                int playerIndex = GetPlayerTeam(player.photonView.Owner);
                Transform spawn = playerIndex == 0 ? playerOneSpawn : playerTwoSpawn;
                Vector3 fallback = playerIndex == 0 ? playerOneFallbackSpawn : playerTwoFallbackSpawn;
                Vector3 position = spawn != null ? spawn.position : fallback;
                Quaternion rotation = spawn != null ? spawn.rotation : Quaternion.LookRotation(playerIndex == 0 ? Vector3.forward : Vector3.back);

                player.photonView.RPC("RpcResetPlayer", RpcTarget.All, position, rotation);
            }
        }

        private void ResetBall()
        {
            if (matchBall == null)
            {
                matchBall = FindObjectOfType<MatchBallController>();
            }

            if (matchBall == null)
            {
                return;
            }

            Vector3 position = matchBallSpawn != null ? matchBallSpawn.position : matchBallFallbackSpawn;
            matchBall.photonView.RPC("RpcResetBall", RpcTarget.All, position);
        }

        private int GetPlayerTeam(Photon.Realtime.Player player)
        {
            if (player != null && player.CustomProperties.TryGetValue(BallLeagueTeam.PlayerTeamKey, out object value))
            {
                return (int)value;
            }

            return BallLeagueTeam.Blue;
        }
    }
}
