using BallLeague.Networking;
using UnityEngine;
using UnityEngine.EventSystems;

namespace BallLeague.UI
{
    public class LobbyPlayButtonRelay : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
    {
        public enum LauncherAction
        {
            Host,
            Join
        }

        [SerializeField] private BallLeagueLauncher launcher;
        [SerializeField] private LauncherAction action;

        private void Awake()
        {
            if (launcher == null)
            {
                launcher = FindObjectOfType<BallLeagueLauncher>();
            }
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            Debug.Log("[LobbyPlayButtonRelay] Pointer down on " + action);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            Debug.Log("[LobbyPlayButtonRelay] Pointer click on " + action);

            if (launcher == null)
            {
                return;
            }

            if (action == LauncherAction.Host)
            {
                launcher.Host();
            }
            else
            {
                launcher.Join();
            }
        }
    }
}
