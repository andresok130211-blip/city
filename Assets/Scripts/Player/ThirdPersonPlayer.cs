using UnityEngine;

namespace FirstDay.Mobile
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonPlayer : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 4.2f;
        [SerializeField] private float turnSpeed = 12f;
        [SerializeField] private float cameraSensitivity = 0.16f;
        [SerializeField] private float cameraDistance = 4.2f;
        [SerializeField] private float cameraHeight = 1.55f;
        private CharacterController controller;
        private VirtualJoystick joystick;
        private Transform cameraTransform;
        private float yaw;
        private float pitch = 13f;
        private bool firstPerson;

        public float MoveSpeed => moveSpeed;
        public float CameraSensitivity => cameraSensitivity;
        public bool IsFirstPerson => firstPerson;

        public void Initialize(VirtualJoystick input, Camera cameraRef)
        {
            controller = GetComponent<CharacterController>();
            joystick = input;
            cameraTransform = cameraRef.transform;
            yaw = transform.eulerAngles.y;
            UpdateCamera(true);
        }

        private void Awake() => controller = GetComponent<CharacterController>();

        private void Update()
        {
            if (controller == null || joystick == null) return;
            Vector2 input = joystick.Value;
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
            Vector3 move = forward * input.y + right * input.x;
            if (move.sqrMagnitude > 1f) move.Normalize();
            controller.SimpleMove(move * moveSpeed);
            if (move.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(move), turnSpeed * Time.deltaTime);
            UpdateCamera(false);
        }

        public void RotateCamera(Vector2 delta)
        {
            yaw += delta.x * cameraSensitivity;
            pitch = Mathf.Clamp(pitch - delta.y * cameraSensitivity, -12f, 55f);
            UpdateCamera(false);
        }

        public void ToggleView()
        {
            firstPerson = !firstPerson;
            UpdateCamera(true);
        }

        public void SetMoveSpeed(float value)
        {
            moveSpeed = Mathf.Clamp(value, 2f, 6f);
        }

        public void SetCameraSensitivity(float value)
        {
            cameraSensitivity = Mathf.Clamp(value, 0.06f, 0.32f);
        }

        public void ResetCamera()
        {
            yaw = transform.eulerAngles.y;
            pitch = 13f;
            UpdateCamera(true);
        }

        private void UpdateCamera(bool instant)
        {
            if (cameraTransform == null) return;
            Vector3 focus = transform.position + Vector3.up * (firstPerson ? 1.62f : cameraHeight);
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 position = firstPerson ? focus + rotation * new Vector3(0.12f, 0f, 0.08f) :
                focus - rotation * Vector3.forward * cameraDistance;
            if (!firstPerson)
            {
                Vector3 ray = position - focus;
                float distance = ray.magnitude;
                if (distance > 0.01f && Physics.SphereCast(focus, .18f, ray.normalized, out RaycastHit obstruction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    if (obstruction.transform != transform)
                        position = focus + ray.normalized * Mathf.Max(.35f, obstruction.distance - .12f);
                }
            }
            if (instant)
            {
                cameraTransform.SetPositionAndRotation(position, rotation);
            }
            else
            {
                cameraTransform.position = Vector3.Lerp(cameraTransform.position, position, 16f * Time.deltaTime);
                cameraTransform.rotation = Quaternion.Slerp(cameraTransform.rotation, rotation, 14f * Time.deltaTime);
            }
        }
    }
}
