using Photon.Pun;
using UnityEngine;

namespace BallLeague.Match
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PhotonView))]
    public class MatchBallController : MonoBehaviourPun, IPunObservable
    {
        [SerializeField] private float remoteSmoothing = 12f;

        private Rigidbody body;
        private Vector3 networkPosition;
        private Quaternion networkRotation;
        private Vector3 networkVelocity;
        private Vector3 networkAngularVelocity;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            networkPosition = transform.position;
            networkRotation = transform.rotation;
        }

        private void Start()
        {
            body.isKinematic = !photonView.IsMine;
        }

        private void Update()
        {
            if (photonView.IsMine)
            {
                return;
            }

            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * remoteSmoothing);
            transform.rotation = Quaternion.Slerp(transform.rotation, networkRotation, Time.deltaTime * remoteSmoothing);
        }

        [PunRPC]
        public void RpcResetBall(Vector3 position)
        {
            transform.position = position;
            transform.rotation = Quaternion.identity;

            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            networkPosition = position;
            networkRotation = Quaternion.identity;
            networkVelocity = Vector3.zero;
            networkAngularVelocity = Vector3.zero;
        }

        public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
        {
            if (stream.IsWriting)
            {
                stream.SendNext(transform.position);
                stream.SendNext(transform.rotation);
                stream.SendNext(body.linearVelocity);
                stream.SendNext(body.angularVelocity);
                return;
            }

            networkPosition = (Vector3)stream.ReceiveNext();
            networkRotation = (Quaternion)stream.ReceiveNext();
            networkVelocity = (Vector3)stream.ReceiveNext();
            networkAngularVelocity = (Vector3)stream.ReceiveNext();

            float lag = Mathf.Abs((float)(PhotonNetwork.Time - info.SentServerTime));
            networkPosition += networkVelocity * lag;
        }
    }
}
