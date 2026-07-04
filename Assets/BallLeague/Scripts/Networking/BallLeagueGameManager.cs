using Photon.Pun;
using System.Collections;
using UnityEngine;

namespace BallLeague.Networking
{
    public class BallLeagueGameManager : MonoBehaviourPunCallbacks
    {
        [Header("Player")]
        [SerializeField] private string playerPrefabName = "BallPlayer";
        [SerializeField] private Transform playerOneSpawn;
        [SerializeField] private Transform playerTwoSpawn;

        [Header("Fallback Spawns")]
        [SerializeField] private Vector3 playerOneFallbackSpawn = new Vector3(0f, 1f, -12f);
        [SerializeField] private Vector3 playerTwoFallbackSpawn = new Vector3(0f, 1f, 12f);

        private void Start()
        {
            if (!PhotonNetwork.InRoom)
            {
                Debug.LogWarning("[BallLeagueGameManager] Game scene started outside a Photon room.");
                return;
            }

            StartCoroutine(SpawnLocalPlayerWhenTeamReady());
        }

        public override void OnLeftRoom()
        {
            UnityEngine.SceneManagement.SceneManager.LoadScene("LobbyScene");
        }

        public void LeaveMatch()
        {
            if (PhotonNetwork.InRoom)
            {
                PhotonNetwork.LeaveRoom();
            }
        }

        private IEnumerator SpawnLocalPlayerWhenTeamReady()
        {
            float timeoutAt = Time.time + 5f;
            while (!PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(BallLeagueTeam.PlayerTeamKey) && Time.time < timeoutAt)
            {
                yield return null;
            }

            SpawnLocalPlayer();
        }

        private void SpawnLocalPlayer()
        {
            int playerIndex = GetLocalTeam();
            Transform spawn = playerIndex == 0 ? playerOneSpawn : playerTwoSpawn;
            Vector3 fallback = playerIndex == 0 ? playerOneFallbackSpawn : playerTwoFallbackSpawn;
            Vector3 position = spawn != null ? spawn.position : fallback;
            Quaternion rotation = spawn != null ? spawn.rotation : Quaternion.LookRotation(playerIndex == 0 ? Vector3.forward : Vector3.back);

            GameObject playerObject = PhotonNetwork.Instantiate(playerPrefabName, position, rotation);
            Debug.Log("[BallLeagueGameManager] Spawned local player: " + playerObject.name + " team=" + playerIndex);
        }

        private int GetLocalTeam()
        {
            if (PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(BallLeagueTeam.PlayerTeamKey, out object value))
            {
                return (int)value;
            }

            return BallLeagueTeam.Blue;
        }
    }
}
