using UnityEngine;

namespace BallLeague.Match
{
    public class GoalTrigger : MonoBehaviour
    {
        [SerializeField] private BallLeagueMatchManager matchManager;
        [SerializeField] private int scoringPlayerIndex;

        private void Awake()
        {
            if (matchManager == null)
            {
                matchManager = FindObjectOfType<BallLeagueMatchManager>();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<MatchBallController>() == null)
            {
                return;
            }

            if (matchManager != null)
            {
                matchManager.GoalScored(scoringPlayerIndex);
            }
        }
    }
}
