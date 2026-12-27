using Naraya.Vehicles;
using UnityEngine;

namespace Naraya.Player
{
    /// <summary>
    /// Smooth third-person follow camera supporting touch drag look on Android and mouse look in Editor.
    /// Automatically adapts distance, height, and FOV when driving vehicles.
    /// </summary>
    public class ThirdPersonCamera : MonoBehaviour
    {
        public static ThirdPersonCamera Instance { get; private set; }

        public Transform Target;
        public float Sensitivity = 1.0f;
        public bool InvertY = false;

        private float _yaw = 0f;
        private float _pitch = 16f;
        private float _currentDist = 5.4f;
        private Camera _cam;

        public Vector2 PendingLookDelta;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _cam = GetComponent<Camera>();
            if (_cam == null) _cam = gameObject.AddComponent<Camera>();
            _cam.fieldOfView = 58f;
            _cam.nearClipPlane = 0.25f;
            _cam.farClipPlane = 240f;
            gameObject.tag = "MainCamera";
            if (GetComponent<AudioListener>() == null)
                gameObject.AddComponent<AudioListener>();
        }

        public void AddLookDelta(Vector2 delta)
        {
            PendingLookDelta += delta;
        }

        private void LateUpdate()
        {
            if (Target == null) return;

            bool inVehicle = PlayerController.Instance != null && PlayerController.Instance.IsInVehicle;
            VehicleController vehicle = inVehicle ? PlayerController.Instance.CurrentVehicle : null;

            // Mouse drag look fallback for editor testing
            Vector2 look = PendingLookDelta;
            PendingLookDelta = Vector2.zero;
            if (Input.GetMouseButton(1))
            {
                look.x += Input.GetAxis("Mouse X") * 12f;
                look.y += Input.GetAxis("Mouse Y") * 12f;
            }

            float sens = 0.22f * Sensitivity;
            _yaw += look.x * sens;
            _pitch += (InvertY ? look.y : -look.y) * sens;
            _pitch = Mathf.Clamp(_pitch, -8f, 62f);

            // Softly follow vehicle heading when driving and not actively dragging camera
            if (inVehicle && vehicle != null && look.sqrMagnitude < 0.01f && Mathf.Abs(vehicle.CurrentSpeed) > 1.2f)
            {
                float targetYaw = vehicle.transform.eulerAngles.y;
                _yaw = Mathf.LerpAngle(_yaw, targetYaw, 2.2f * Time.deltaTime);
            }

            float desiredDist = inVehicle ? (vehicle.Spec.Length * 1.45f + 2.8f) : 5.2f;
            float heightOffset = inVehicle ? (vehicle.Spec.Height * 0.95f + 0.9f) : 1.55f;
            _currentDist = Mathf.Lerp(_currentDist, desiredDist, 6f * Time.deltaTime);

            Vector3 pivot = (inVehicle && vehicle != null ? vehicle.transform.position : Target.position) + Vector3.up * heightOffset;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 desiredPos = pivot - rot * Vector3.forward * _currentDist;

            // Simple obstacle pullback raycast
            if (Physics.Linecast(pivot, desiredPos, out RaycastHit hit))
            {
                if (!hit.transform.IsChildOf(Target) && (vehicle == null || !hit.transform.IsChildOf(vehicle.transform)))
                {
                    desiredPos = hit.point + hit.normal * 0.3f;
                }
            }

            transform.position = Vector3.Lerp(transform.position, desiredPos, 14f * Time.deltaTime);
            transform.LookAt(pivot);

            float targetFov = inVehicle ? Mathf.Lerp(58f, 70f, Mathf.Clamp01(Mathf.Abs(vehicle.CurrentSpeed) / 28f)) : 58f;
            _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, 4f * Time.deltaTime);
        }
    }
}
