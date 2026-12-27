using Naraya.Audio;
using Naraya.Player;
using Naraya.World;
using UnityEngine;

namespace Naraya.Vehicles
{
    /// <summary>
    /// Arcade-sim vehicle controller with distinct handling per vehicle type,
    /// collision damage, smoke states, wheel spin/steering, leaning two-wheelers, and night headlights.
    /// </summary>
    public class VehicleController : MonoBehaviour, IInteractable
    {
        public string VehicleId;
        public VehicleSpec Spec;
        public float Durability { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool IsPlayerControlled { get; private set; }

        // Mobile driving inputs set by MobileUIBuilder
        [HideInInspector] public float TouchThrottle;
        [HideInInspector] public float TouchBrake;
        [HideInInspector] public float TouchSteer;
        [HideInInspector] public bool TouchHandbrake;

        private VehicleVisualParts _visuals;
        private Rigidbody _rb;
        private Color _originalColor;
        private bool _smokePlaying;

        public string InteractionPrompt => $"Enter {Spec?.DisplayName ?? "Vehicle"}";
        public float InteractionRange => Spec != null ? Mathf.Max(3.2f, Spec.Length * 0.85f) : 3.4f;
        public Transform Transform => transform;

        public void Initialize(string id, VehicleType type, Color bodyColor)
        {
            VehicleId = id;
            Spec = VehicleCatalog.GetSpec(type);
            Durability = Spec.MaxDurability;
            _originalColor = bodyColor;

            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(Spec.Width, Spec.Height, Spec.Length);
            col.center = new Vector3(0f, Spec.Height * 0.5f, 0f);

            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = Spec.Mass;
            _rb.drag = 0.85f;
            _rb.angularDrag = 4.2f;
            _rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;

            _visuals = VehicleMeshBuilder.BuildVehicle(transform, Spec, bodyColor);

            if (InteractionSystem.Instance != null)
                InteractionSystem.Instance.Register(this);
        }

        private void OnDestroy()
        {
            if (InteractionSystem.Instance != null)
                InteractionSystem.Instance.Unregister(this);
        }

        public bool CanInteract(GameObject actor)
        {
            return !IsPlayerControlled && PlayerController.Instance != null && !PlayerController.Instance.IsInVehicle;
        }

        public void Interact(GameObject actor)
        {
            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.EnterVehicle(this);
            }
        }

        public void SetPlayerControl(bool controlled)
        {
            IsPlayerControlled = controlled;
            if (!controlled)
            {
                TouchThrottle = 0f;
                TouchBrake = 0f;
                TouchSteer = 0f;
                TouchHandbrake = false;
                if (ProceduralAudioManager.Instance != null)
                    ProceduralAudioManager.Instance.UpdateEngineSound(false, 0f, 1f);
            }
        }

        public void RepairFull()
        {
            Durability = Spec.MaxDurability;
            if (_visuals != null && _visuals.BodyRenderer != null)
                _visuals.BodyRenderer.material.color = Color.white;
            if (_visuals != null && _visuals.DamageSmoke != null)
            {
                _visuals.DamageSmoke.GetComponent<ParticleSystem>().Stop();
                _smokePlaying = false;
            }
        }

        public void Honk()
        {
            if (ProceduralAudioManager.Instance != null)
                ProceduralAudioManager.Instance.PlayHorn();
        }

        public float GetSpeedKmh() => Mathf.Abs(CurrentSpeed) * 3.6f;

        private void Update()
        {
            bool night = TimeAndWeatherSystem.Instance != null && TimeAndWeatherSystem.Instance.IsNight;
            if (_visuals != null)
            {
                if (_visuals.LeftHeadlight != null) _visuals.LeftHeadlight.enabled = night && (IsPlayerControlled || Mathf.Abs(CurrentSpeed) > 0.5f);
                if (_visuals.RightHeadlight != null) _visuals.RightHeadlight.enabled = night && (IsPlayerControlled || Mathf.Abs(CurrentSpeed) > 0.5f);
            }

            if (IsPlayerControlled && ProceduralAudioManager.Instance != null)
            {
                float ratio = Mathf.Abs(CurrentSpeed) / Mathf.Max(1f, Spec.MaxSpeed);
                ProceduralAudioManager.Instance.UpdateEngineSound(true, ratio, Spec.EnginePitchBase);
            }
        }

        private void FixedUpdate()
        {
            if (IsPlayerControlled)
            {
                float throttle = TouchThrottle;
                float brake = TouchBrake;
                float steer = TouchSteer;
                bool handbrake = TouchHandbrake;

                // Keyboard fallback for desktop/editor testing
                if (Mathf.Abs(throttle) < 0.01f && Mathf.Abs(brake) < 0.01f)
                {
                    float v = Input.GetAxisRaw("Vertical");
                    if (v > 0.01f) throttle = v;
                    else if (v < -0.01f) brake = -v;
                }
                if (Mathf.Abs(steer) < 0.01f)
                {
                    steer = Input.GetAxisRaw("Horizontal");
                }
                if (!handbrake) handbrake = Input.GetKey(KeyCode.Space);

                ApplyDrivePhysics(throttle, brake, steer, handbrake);
            }
            else
            {
                CurrentSpeed = Vector3.Dot(_rb.velocity, transform.forward);
            }

            UpdateVisuals(TouchSteer);
        }

        public void ApplyDrivePhysics(float throttle, float brake, float steer, bool handbrake)
        {
            float dt = Time.fixedDeltaTime;
            float dmgFactor = Durability <= 10f ? 0.55f : 1f;

            if (throttle > 0.01f)
            {
                CurrentSpeed += throttle * Spec.Acceleration * dmgFactor * dt;
            }
            else if (brake > 0.01f)
            {
                if (CurrentSpeed > 0.5f)
                    CurrentSpeed -= brake * Spec.BrakeForce * dt;
                else
                    CurrentSpeed -= brake * Spec.Acceleration * 0.55f * dt;
            }
            else
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, 4.5f * dt);
            }

            if (handbrake)
            {
                CurrentSpeed = Mathf.MoveTowards(CurrentSpeed, 0f, Spec.BrakeForce * 1.45f * dt);
            }

            CurrentSpeed = Mathf.Clamp(CurrentSpeed, -Spec.ReverseSpeed, Spec.MaxSpeed * dmgFactor);

            // Steering scales smoothly with speed
            if (Mathf.Abs(CurrentSpeed) > 0.25f)
            {
                float dir = CurrentSpeed >= 0f ? 1f : -1f;
                float speedFactor = Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / 7f);
                float turnDelta = steer * Spec.TurnSpeed * speedFactor * dir * dt;
                _rb.MoveRotation(_rb.rotation * Quaternion.Euler(0f, turnDelta, 0f));
            }

            Vector3 fwdVel = transform.forward * CurrentSpeed;
            _rb.velocity = new Vector3(fwdVel.x, _rb.velocity.y, fwdVel.z);
        }

        private void UpdateVisuals(float steerInput)
        {
            if (_visuals == null) return;

            float wheelSpin = CurrentSpeed * Time.fixedDeltaTime * 95f;
            for (int i = 0; i < _visuals.Wheels.Count; i++)
            {
                _visuals.Wheels[i].Rotate(wheelSpin, 0f, 0f, Space.Self);
            }

            float steerAngle = Mathf.Clamp(steerInput != 0f ? steerInput : Input.GetAxisRaw("Horizontal"), -1f, 1f) * 26f;
            for (int i = 0; i < _visuals.FrontSteerWheels.Count; i++)
            {
                _visuals.FrontSteerWheels[i].localRotation = Quaternion.Euler(0f, steerAngle, 0f);
            }

            if (Spec.IsTwoWheeler && _visuals.BodyPivot != null)
            {
                float lean = -steerAngle * 0.65f * Mathf.Clamp01(Mathf.Abs(CurrentSpeed) / 10f);
                _visuals.BodyPivot.localRotation = Quaternion.Lerp(
                    _visuals.BodyPivot.localRotation, Quaternion.Euler(0f, 0f, lean), 8f * Time.fixedDeltaTime);
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            float impact = collision.relativeVelocity.magnitude;
            if (impact > 4.5f)
            {
                float damage = (impact - 4.0f) * 2.2f;
                Durability = Mathf.Max(5f, Durability - damage);
                if (IsPlayerControlled && ProceduralAudioManager.Instance != null)
                {
                    ProceduralAudioManager.Instance.PlayImpact(Mathf.Clamp01(impact / 18f));
                }

                float ratio = Durability / Spec.MaxDurability;
                if (ratio < 0.35f && !_smokePlaying && _visuals != null && _visuals.DamageSmoke != null)
                {
                    _visuals.DamageSmoke.GetComponent<ParticleSystem>().Play();
                    _smokePlaying = true;
                }
            }
        }
    }
}
