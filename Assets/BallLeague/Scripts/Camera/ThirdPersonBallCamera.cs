using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace BallLeague.Camera
{
    public class ThirdPersonBallCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 5f, -8f);
        [SerializeField] private float followSharpness = 10f;
        [SerializeField] private float lookHeight = 1f;
        [SerializeField] private float mouseSensitivity = 3f;
        [SerializeField] private float minPitch = -12f;
        [SerializeField] private float maxPitch = 55f;

        private float yaw;
        private float pitch = 18f;
        private bool legacyInputAvailable = true;

        private void Start()
        {
            Vector3 euler = transform.eulerAngles;
            yaw = euler.y;
            pitch = euler.x;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector2 lookInput = ReadLookInput();
            yaw += lookInput.x * mouseSensitivity;
            pitch -= lookInput.y * mouseSensitivity;
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 desiredPosition = target.position + rotation * offset;
            transform.position = Vector3.Lerp(transform.position, desiredPosition, Time.deltaTime * followSharpness);
            transform.LookAt(target.position + Vector3.up * lookHeight);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;

            if (target == null)
            {
                return;
            }

            Vector3 flatForward = target.forward;
            flatForward.y = 0f;

            if (flatForward.sqrMagnitude > 0.01f)
            {
                yaw = Quaternion.LookRotation(flatForward).eulerAngles.y;
            }
        }

        private Vector2 ReadLookInput()
        {
            Vector2 lookInput = Vector2.zero;

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                lookInput = mouse.delta.ReadValue() * 0.05f;
            }
#endif

            if (legacyInputAvailable)
            {
                try
                {
                    Vector2 legacyLook = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
                    if (legacyLook.sqrMagnitude > lookInput.sqrMagnitude)
                    {
                        lookInput = legacyLook;
                    }
                }
                catch (System.InvalidOperationException)
                {
                    legacyInputAvailable = false;
                }
            }

            return lookInput;
        }
    }
}
