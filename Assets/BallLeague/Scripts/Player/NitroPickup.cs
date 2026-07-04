using Photon.Pun;
using UnityEngine;

namespace BallLeague.Player
{
    public class NitroPickup : MonoBehaviourPun
    {
        [SerializeField] private float nitroAmount = 35f;
        [SerializeField] private float respawnDelay = 8f;
        [SerializeField] private GameObject visualRoot;
        [SerializeField] private Collider pickupCollider;

        private bool available = true;
        private Renderer[] renderers;

        private void Awake()
        {
            if (pickupCollider == null)
            {
                pickupCollider = GetComponent<Collider>();
            }

            renderers = visualRoot != null ? visualRoot.GetComponentsInChildren<Renderer>() : GetComponentsInChildren<Renderer>();
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!PhotonNetwork.IsMasterClient || !available)
            {
                return;
            }

            BallPlayerController player = other.GetComponentInParent<BallPlayerController>();
            if (player == null)
            {
                return;
            }

            player.photonView.RPC("RpcAddNitro", player.photonView.Owner, nitroAmount);
            photonView.RPC(nameof(RpcSetAvailable), RpcTarget.All, false);
            Invoke(nameof(Respawn), respawnDelay);
        }

        private void Respawn()
        {
            if (PhotonNetwork.IsMasterClient)
            {
                photonView.RPC(nameof(RpcSetAvailable), RpcTarget.All, true);
            }
        }

        [PunRPC]
        private void RpcSetAvailable(bool isAvailable)
        {
            available = isAvailable;

            foreach (Renderer pickupRenderer in renderers)
            {
                pickupRenderer.enabled = isAvailable;
            }

            if (pickupCollider != null)
            {
                pickupCollider.enabled = isAvailable;
            }
        }
    }
}
