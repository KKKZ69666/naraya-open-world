using Naraya.Audio;
using Naraya.SaveSystem;
using Naraya.Vehicles;
using Naraya.World;
using UnityEngine;

namespace Naraya.Player
{
    /// <summary>
    /// Third-person character controller supporting walk, run, sprint, jump, crouch,
    /// procedural PS2-era limb animation, footsteps, stamina, health, and vehicle entry/exit.
    /// Accepts both keyboard/mouse (editor testing) and mobile touch input.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        public PlayerCharacterConfig Config = new PlayerCharacterConfig();
        public float Health { get; private set; } = 100f;
        public float MaxHealth { get; private set; } = 100f;
        public float Stamina { get; private set; } = 100f;
        public bool IsCrouching { get; private set; }
        public bool IsInVehicle => CurrentVehicle != null;
        public VehicleController CurrentVehicle { get; private set; }

        // Mobile touch inputs fed by MobileUIBuilder
        [HideInInspector] public Vector2 TouchMoveInput;
        [HideInInspector] public bool TouchSprintHeld;

        private CharacterController _cc;
        private ArticulatedCharacterRig _rig;
        private Transform _cameraTransform;
        private Vector3 _velocity;
        private float _animPhase;
        private float _footstepTimer;
        private float _baseHipsY = 0.92f;
        private bool _jumpRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            _cc = GetComponent<CharacterController>();
            _cc.height = 1.75f;
            _cc.radius = 0.32f;
            _cc.center = new Vector3(0f, 0.875f, 0f);
            _cc.stepOffset = 0.38f;
        }

        public void Initialize(Transform cameraTransform)
        {
            _cameraTransform = cameraTransform;
            _rig = CharacterMeshBuilder.BuildRig(
                transform,
                "ProtagonistModel",
                new Color(0.76f, 0.60f, 0.48f),
                new Color(0.08f, 0.08f, 0.09f),
                true);

            if (OutfitCustomizationManager.Instance != null)
            {
                OutfitCustomizationManager.Instance.BindRig(_rig);
            }
        }

        public void RequestJump()
        {
            _jumpRequested = true;
        }

        public void ToggleCrouch()
        {
            IsCrouching = !IsCrouching;
            _cc.height = IsCrouching ? 1.25f : 1.75f;
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);
        }

        public void Heal(float amount)
        {
            Health = Mathf.Clamp(Health + amount, 0f, MaxHealth);
        }

        public void RestoreStamina(float amount)
        {
            Stamina = Mathf.Clamp(Stamina + amount, 0f, 100f);
        }

        public void TakeDamage(float amount)
        {
            Health = Mathf.Clamp(Health - amount, 0f, MaxHealth);
            if (Health <= 0f)
            {
                // Respawn softly at Downtown plaza
                Health = MaxHealth;
                Stamina = 100f;
                TeleportTo(new Vector3(0f, 1.2f, -18f), 0f);
                if (EconomyAndInventory.Instance != null)
                {
                    EconomyAndInventory.Instance.AddMoney(-20, "Clinic Fee");
                }
            }
        }

        public void TeleportTo(Vector3 pos, float rotY)
        {
            bool wasEnabled = _cc.enabled;
            _cc.enabled = false;
            transform.position = pos;
            transform.rotation = Quaternion.Euler(0f, rotY, 0f);
            _velocity = Vector3.zero;
            _cc.enabled = wasEnabled;
        }

        public void EnterVehicle(VehicleController vehicle)
        {
            if (vehicle == null || IsInVehicle) return;
            CurrentVehicle = vehicle;
            IsCrouching = false;
            _cc.enabled = false;
            if (_rig != null) _rig.Root.gameObject.SetActive(false);
            transform.SetParent(vehicle.transform, false);
            transform.localPosition = Vector3.zero;
            vehicle.SetPlayerControl(true);
        }

        public void ExitVehicle()
        {
            if (!IsInVehicle) return;
            VehicleController vehicle = CurrentVehicle;
            vehicle.SetPlayerControl(false);
            CurrentVehicle = null;
            transform.SetParent(null, true);

            Vector3 exitPos = vehicle.transform.position - vehicle.transform.right * (vehicle.Spec.Width * 0.85f + 0.65f);
            exitPos.y = vehicle.transform.position.y + 0.25f;
            transform.position = exitPos;
            transform.rotation = Quaternion.Euler(0f, vehicle.transform.eulerAngles.y, 0f);

            if (_rig != null) _rig.Root.gameObject.SetActive(true);
            _cc.enabled = true;
            _velocity = Vector3.zero;
        }

        private void Update()
        {
            if (IsInVehicle) return;

            HandleMovement();
            if (InteractionSystem.Instance != null)
            {
                InteractionSystem.Instance.UpdateClosest(gameObject);
            }
        }

        private void HandleMovement()
        {
            Vector2 input = TouchMoveInput;
            if (input.sqrMagnitude < 0.01f)
            {
                float h = Input.GetAxisRaw("Horizontal");
                float v = Input.GetAxisRaw("Vertical");
                input = new Vector2(h, v);
            }
            if (input.magnitude > 1f) input.Normalize();

            bool sprintPressed = TouchSprintHeld || Input.GetKey(KeyCode.LeftShift);
            bool isSprinting = sprintPressed && !IsCrouching && input.magnitude > 0.2f && Stamina > 5f;
            if (isSprinting)
                Stamina = Mathf.Max(0f, Stamina - 18f * Time.deltaTime);
            else
                Stamina = Mathf.Min(100f, Stamina + 14f * Time.deltaTime);

            float targetSpeed = 0f;
            if (input.magnitude > 0.1f)
            {
                if (IsCrouching) targetSpeed = Config.CrouchSpeed;
                else if (isSprinting) targetSpeed = Config.SprintSpeed;
                else if (input.magnitude > 0.65f) targetSpeed = Config.RunSpeed;
                else targetSpeed = Config.WalkSpeed;
            }

            Vector3 moveDir = Vector3.zero;
            if (_cameraTransform != null && input.magnitude > 0.05f)
            {
                Vector3 camFwd = _cameraTransform.forward;
                Vector3 camRight = _cameraTransform.right;
                camFwd.y = 0f;
                camRight.y = 0f;
                camFwd.Normalize();
                camRight.Normalize();
                moveDir = (camFwd * input.y + camRight * input.x).normalized;

                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, Config.TurnSmoothSpeed * Time.deltaTime);
            }

            if (_cc.isGrounded)
            {
                if (_velocity.y < 0f) _velocity.y = -2.5f;

                if ((_jumpRequested || Input.GetKeyDown(KeyCode.Space)) && !IsCrouching)
                {
                    _velocity.y = Mathf.Sqrt(Config.JumpHeight * -2f * Config.Gravity);
                    _jumpRequested = false;
                }
            }
            else
            {
                _jumpRequested = false;
            }

            _velocity.y += Config.Gravity * Time.deltaTime;
            Vector3 horizontalMove = moveDir * (targetSpeed * Mathf.Clamp01(input.magnitude));
            _cc.Move((horizontalMove + new Vector3(0f, _velocity.y, 0f)) * Time.deltaTime);

            UpdateProceduralAnimation(horizontalMove.magnitude, isSprinting);
        }

        private void UpdateProceduralAnimation(float speed, bool isSprinting)
        {
            if (_rig == null) return;

            if (speed > 0.2f && _cc.isGrounded)
            {
                float rate = isSprinting ? 13.5f : (speed > 4.5f ? 10.5f : 6.8f);
                _animPhase += Time.deltaTime * rate;
                float swing = isSprinting ? 48f : (speed > 4.5f ? 34f : 20f);
                float legAngle = Mathf.Sin(_animPhase) * swing;
                float armAngle = -Mathf.Sin(_animPhase) * (swing * 0.85f);

                _rig.LeftLeg.localRotation = Quaternion.Euler(legAngle, 0f, 0f);
                _rig.RightLeg.localRotation = Quaternion.Euler(-legAngle, 0f, 0f);
                _rig.LeftArm.localRotation = Quaternion.Euler(armAngle, 0f, 0f);
                _rig.RightArm.localRotation = Quaternion.Euler(-armAngle, 0f, 0f);
                _rig.Torso.localRotation = Quaternion.Euler(isSprinting ? 12f : 5f, 0f, 0f);
                float bob = Mathf.Abs(Mathf.Sin(_animPhase)) * (isSprinting ? 0.055f : 0.03f);
                _rig.Hips.localPosition = new Vector3(0f, (IsCrouching ? 0.68f : _baseHipsY) + bob, 0f);

                _footstepTimer -= Time.deltaTime;
                if (_footstepTimer <= 0f)
                {
                    _footstepTimer = isSprinting ? 0.28f : (speed > 4.5f ? 0.36f : 0.52f);
                    if (ProceduralAudioManager.Instance != null)
                        ProceduralAudioManager.Instance.PlayFootstep(isSprinting || speed > 4.5f);
                }
            }
            else if (!_cc.isGrounded)
            {
                _rig.LeftLeg.localRotation = Quaternion.Euler(18f, 0f, 0f);
                _rig.RightLeg.localRotation = Quaternion.Euler(-14f, 0f, 0f);
                _rig.LeftArm.localRotation = Quaternion.Euler(-25f, 0f, -12f);
                _rig.RightArm.localRotation = Quaternion.Euler(-25f, 0f, 12f);
            }
            else
            {
                // Subtle breathing idle
                _animPhase += Time.deltaTime * 2.1f;
                float breathe = Mathf.Sin(_animPhase) * 0.012f;
                _rig.LeftLeg.localRotation = Quaternion.Slerp(_rig.LeftLeg.localRotation, Quaternion.identity, 10f * Time.deltaTime);
                _rig.RightLeg.localRotation = Quaternion.Slerp(_rig.RightLeg.localRotation, Quaternion.identity, 10f * Time.deltaTime);
                _rig.LeftArm.localRotation = Quaternion.Slerp(_rig.LeftArm.localRotation, Quaternion.Euler(0f, 0f, -3f), 10f * Time.deltaTime);
                _rig.RightArm.localRotation = Quaternion.Slerp(_rig.RightArm.localRotation, Quaternion.Euler(0f, 0f, 3f), 10f * Time.deltaTime);
                _rig.Torso.localRotation = Quaternion.Slerp(_rig.Torso.localRotation, Quaternion.Euler(IsCrouching ? 16f : 0f, 0f, 0f), 10f * Time.deltaTime);
                _rig.Hips.localPosition = new Vector3(0f, (IsCrouching ? 0.68f : _baseHipsY) + breathe, 0f);
            }
        }

        public void WriteToSave(SaveData data)
        {
            data.ProtagonistName = Config.DisplayName;
            data.PlayerPosX = transform.position.x;
            data.PlayerPosY = transform.position.y;
            data.PlayerPosZ = transform.position.z;
            data.PlayerRotY = transform.eulerAngles.y;
            data.Health = Health;
            data.MaxHealth = MaxHealth;
            data.Stamina = Stamina;
        }

        public void ReadFromSave(SaveData data)
        {
            if (!string.IsNullOrEmpty(data.ProtagonistName))
                Config.DisplayName = data.ProtagonistName;
            Health = Mathf.Clamp(data.Health, 1f, data.MaxHealth > 0f ? data.MaxHealth : 100f);
            MaxHealth = data.MaxHealth > 0f ? data.MaxHealth : 100f;
            Stamina = Mathf.Clamp(data.Stamina, 0f, 100f);
            TeleportTo(new Vector3(data.PlayerPosX, Mathf.Max(0.8f, data.PlayerPosY), data.PlayerPosZ), data.PlayerRotY);
        }
    }
}
