using Photon.Pun;
using UnityEngine;

namespace BallLeague.Player
{
    [RequireComponent(typeof(BallPlayerController))]
    [RequireComponent(typeof(PhotonView))]
    public class PlayerCollisionExplosion : MonoBehaviourPun
    {
        [SerializeField] private float explosionSpeedThreshold = 16f;
        [SerializeField] private float respawnDelay = 2f;
        [SerializeField] private GameObject visualRoot;

        private Rigidbody body;
        private Collider[] colliders;
        private Renderer[] renderers;
        private bool isExploded;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            colliders = GetComponentsInChildren<Collider>();

            renderers = visualRoot != null ? visualRoot.GetComponentsInChildren<Renderer>() : GetComponentsInChildren<Renderer>();
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!photonView.IsMine || isExploded)
            {
                return;
            }

            PlayerCollisionExplosion otherPlayer = collision.collider.GetComponentInParent<PlayerCollisionExplosion>();
            if (otherPlayer == null || otherPlayer == this)
            {
                return;
            }

            if (body.linearVelocity.magnitude < explosionSpeedThreshold)
            {
                return;
            }

            otherPlayer.photonView.RPC(nameof(RpcExplodeAndRespawn), RpcTarget.All, respawnDelay);
        }

        [PunRPC]
        private void RpcExplodeAndRespawn(float delay)
        {
            if (isExploded)
            {
                return;
            }

            StartCoroutine(RespawnRoutine(delay));
        }

        private System.Collections.IEnumerator RespawnRoutine(float delay)
        {
            isExploded = true;
            SetActiveState(false);

            if (photonView.IsMine)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }

            yield return new WaitForSeconds(delay);

            SetActiveState(true);
            isExploded = false;
        }

        private void SetActiveState(bool active)
        {
            foreach (Renderer playerRenderer in renderers)
            {
                playerRenderer.enabled = active;
            }

            foreach (Collider playerCollider in colliders)
            {
                playerCollider.enabled = active;
            }
        }
    }
}
