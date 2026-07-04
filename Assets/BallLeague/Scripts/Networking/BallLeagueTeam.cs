namespace BallLeague.Networking
{
    using ExitGames.Client.Photon;
    using Photon.Pun;
    using UnityEngine;

    public static class BallLeagueTeam
    {
        public const string PlayerTeamKey = "bl_team";
        public const int Blue = 0;
        public const int Red = 1;

        public static void AssignMissingTeamsIfMaster()
        {
            if (!PhotonNetwork.IsMasterClient || PhotonNetwork.CurrentRoom == null)
            {
                return;
            }

            bool blueTaken = false;
            bool redTaken = false;

            foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
            {
                if (!player.CustomProperties.TryGetValue(PlayerTeamKey, out object value))
                {
                    continue;
                }

                int team = (int)value;
                blueTaken |= team == Blue;
                redTaken |= team == Red;
            }

            foreach (Photon.Realtime.Player player in PhotonNetwork.PlayerList)
            {
                if (player.CustomProperties.ContainsKey(PlayerTeamKey))
                {
                    continue;
                }

                int team;
                if (!blueTaken && !redTaken)
                {
                    team = Random.value < 0.5f ? Blue : Red;
                }
                else if (!blueTaken)
                {
                    team = Blue;
                }
                else if (!redTaken)
                {
                    team = Red;
                }
                else
                {
                    team = Random.value < 0.5f ? Blue : Red;
                }

                player.SetCustomProperties(new Hashtable { { PlayerTeamKey, team } });
                blueTaken |= team == Blue;
                redTaken |= team == Red;
                Debug.Log("[BallLeagueTeam] Assigned actor " + player.ActorNumber + " to team " + team);
            }
        }
    }
}
