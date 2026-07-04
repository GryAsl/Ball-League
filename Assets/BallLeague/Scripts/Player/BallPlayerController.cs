using Photon.Pun;
using BallLeague.Networking;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BallLeague.Player
{
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(PhotonView))]
    public class BallPlayerController : MonoBehaviourPun, IPunObservable
    {
        [Header("Movement")]
        [SerializeField] private float moveForce = 34f;
        [SerializeField] private float rollTorque = 22f;
        [SerializeField] private float maxGroundSpeed = 18f;
        [SerializeField] private float airControlMultiplier = 0.45f;
        [SerializeField] private float jumpImpulse = 8f;
        [SerializeField] private float groundCheckDistance = 1.05f;
        [SerializeField] private float groundCheckRadius = 0.35f;
        [SerializeField] private LayerMask groundMask = ~0;

        [Header("Nitro")]
        [SerializeField] private KeyCode nitroKey = KeyCode.LeftShift;
        [SerializeField] private float nitroAcceleration = 22f;
        [SerializeField] private float maxNitro = 100f;
        [SerializeField] private float nitroUsePerSecond = 35f;
        [SerializeField] private float nitroRegenPerSecond = 15f;

        [Header("Camera Relative Input")]
        [SerializeField] private bool useCameraRelativeMovement = true;

        private Rigidbody body;
        private float nitro;
        private Vector3 networkPosition;
        private Quaternion networkRotation;
        private Vector3 networkVelocity;
        private Vector2 moveInput;
        private bool nitroHeld;
        private bool jumpQueued;
        private bool legacyInputAvailable = true;

        public float Nitro01
        {
            get { return maxNitro <= 0f ? 0f : nitro / maxNitro; }
        }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.maxAngularVelocity = 40f;
            nitro = maxNitro;
            networkPosition = transform.position;
            networkRotation = transform.rotation;
        }

        private void Start()
        {
            ApplyTeamColor();

            if (!photonView.IsMine)
            {
                body.isKinematic = true;
                return;
            }

            BallLeague.Camera.ThirdPersonBallCamera cameraFollow = FindObjectOfType<BallLeague.Camera.ThirdPersonBallCamera>();
            if (cameraFollow != null)
            {
                cameraFollow.SetTarget(transform);
            }
        }

        private void ApplyTeamColor()
        {
            Renderer playerRenderer = GetComponentInChildren<Renderer>();
            if (playerRenderer == null || photonView.Owner == null)
            {
                return;
            }

            int team = BallLeagueTeam.Blue;
            if (photonView.Owner.CustomProperties.TryGetValue(BallLeagueTeam.PlayerTeamKey, out object value))
            {
                team = (int)value;
            }

            playerRenderer.material.color = team == BallLeagueTeam.Blue ? new Color(0.1f, 0.45f, 1f) : new Color(1f, 0.12f, 0.08f);
        }

        private void Update()
        {
            if (!photonView.IsMine)
            {
                SmoothRemoteMotion();
                return;
            }

            ReadInput();

            if (WasJumpPressedThisFrame() && IsGrounded())
            {
                jumpQueued = true;
            }

            RegenerateNitro();
        }

        private void FixedUpdate()
        {
            if (!photonView.IsMine)
            {
                return;
            }

            Move();
            Jump();
            Nitro();
            ClampHorizontalSpeed();
        }

        private void Move()
        {
            Vector3 input = new Vector3(moveInput.x, 0f, moveInput.y);
            input = Vector3.ClampMagnitude(input, 1f);

            if (input.sqrMagnitude <= 0.001f)
            {
                return;
            }

            Vector3 moveDirection = useCameraRelativeMovement ? GetCameraRelativeDirection(input) : input;
            float control = IsGrounded() ? 1f : airControlMultiplier;
            body.AddForce(moveDirection * moveForce * control, ForceMode.Acceleration);
            body.AddTorque(Vector3.Cross(Vector3.up, moveDirection) * rollTorque * control, ForceMode.Acceleration);
        }

        private void Jump()
        {
            if (!jumpQueued)
            {
                return;
            }

            jumpQueued = false;
            body.AddForce(Vector3.up * jumpImpulse, ForceMode.Impulse);
        }

        private void Nitro()
        {
            if (!nitroHeld || nitro <= 0f || body.linearVelocity.sqrMagnitude <= 0.25f)
            {
                return;
            }

            Vector3 currentDirection = body.linearVelocity.normalized;
            body.AddForce(currentDirection * nitroAcceleration, ForceMode.Acceleration);
            nitro = Mathf.Max(0f, nitro - nitroUsePerSecond * Time.fixedDeltaTime);
        }

        private void RegenerateNitro()
        {
            if (nitroHeld)
            {
                return;
            }

            nitro = Mathf.Min(maxNitro, nitro + nitroRegenPerSecond * Time.deltaTime);
        }

        private void ClampHorizontalSpeed()
        {
            Vector3 horizontalVelocity = new Vector3(body.linearVelocity.x, 0f, body.linearVelocity.z);
            if (horizontalVelocity.magnitude <= maxGroundSpeed)
            {
                return;
            }

            Vector3 clamped = horizontalVelocity.normalized * maxGroundSpeed;
            body.linearVelocity = new Vector3(clamped.x, body.linearVelocity.y, clamped.z);
        }

        private Vector3 GetCameraRelativeDirection(Vector3 input)
        {
            Transform cameraTransform = UnityEngine.Camera.main != null ? UnityEngine.Camera.main.transform : null;
            if (cameraTransform == null)
            {
                return input;
            }

            Vector3 forward = cameraTransform.forward;
            Vector3 right = cameraTransform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();

            return (forward * input.z + right * input.x).normalized;
        }

        private bool IsGrounded()
        {
            return Physics.SphereCast(transform.position, groundCheckRadius, Vector3.down, out _, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void ReadInput()
        {
            moveInput = Vector2.zero;
            nitroHeld = false;

#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                {
                    moveInput.x -= 1f;
                }

                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                {
                    moveInput.x += 1f;
                }

                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                {
                    moveInput.y += 1f;
                }

                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                {
                    moveInput.y -= 1f;
                }

                nitroHeld = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
            }
#endif

            if (legacyInputAvailable)
            {
                try
                {
                    Vector2 legacyInput = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                    if (legacyInput.sqrMagnitude > moveInput.sqrMagnitude)
                    {
                        moveInput = legacyInput;
                    }

                    nitroHeld |= Input.GetKey(nitroKey);
                }
                catch (System.InvalidOperationException)
                {
                    legacyInputAvailable = false;
                }
            }

            moveInput = Vector2.ClampMagnitude(moveInput, 1f);
        }

        private bool WasJumpPressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
#endif

            if (!legacyInputAvailable)
            {
                return false;
            }

            try
            {
                return Input.GetButtonDown("Jump");
            }
            catch (System.InvalidOperationException)
            {
                legacyInputAvailable = false;
                return false;
            }
        }

        private void SmoothRemoteMotion()
        {
            transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 12f);
            transform.rotation = Quaternion.Slerp(transform.rotation, networkRotation, Time.deltaTime * 12f);
        }

        [PunRPC]
        public void RpcResetPlayer(Vector3 position, Quaternion rotation)
        {
            transform.position = position;
            transform.rotation = rotation;

            if (body == null)
            {
                body = GetComponent<Rigidbody>();
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            jumpQueued = false;
            networkPosition = position;
            networkRotation = rotation;
            networkVelocity = Vector3.zero;
        }

        [PunRPC]
        public void RpcAddNitro(float amount)
        {
            nitro = Mathf.Min(maxNitro, nitro + amount);
        }

        public void OnPhotonSerializeView(PhotonStream stream, PhotonMessageInfo info)
        {
            if (stream.IsWriting)
            {
                stream.SendNext(transform.position);
                stream.SendNext(transform.rotation);
                stream.SendNext(body.linearVelocity);
                stream.SendNext(nitro);
                return;
            }

            networkPosition = (Vector3)stream.ReceiveNext();
            networkRotation = (Quaternion)stream.ReceiveNext();
            networkVelocity = (Vector3)stream.ReceiveNext();
            nitro = (float)stream.ReceiveNext();

            float lag = Mathf.Abs((float)(PhotonNetwork.Time - info.SentServerTime));
            networkPosition += networkVelocity * lag;
        }
    }
}
