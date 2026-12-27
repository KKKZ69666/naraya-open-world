using System.Collections.Generic;
using Naraya.Missions;
using Naraya.NPC;
using Naraya.Player;
using Naraya.World;
using UnityEngine;

namespace Naraya.AI
{
    /// <summary>
    /// Functioning NPC AI with sidewalk waypoint navigation, obstacle avoidance,
    /// daily schedules, player reaction, procedural animation, and dialogue interaction.
    /// Supports distance-based simulation throttling for smooth Android performance.
    /// </summary>
    public class NpcAgent : MonoBehaviour, IInteractable
    {
        public string NpcId;
        public string DisplayName;
        public NpcCategory Category;
        public NpcPersonality Personality;
        public NpcActivityState CurrentState = NpcActivityState.Idle;
        public string[] DialogueLines;
        public string ActionTag = ""; // e.g. "shop_warung", "wardrobe", "garage", "mission_first_footing"

        private ArticulatedCharacterRig _rig;
        private List<Vector3> _waypoints = new List<Vector3>();
        private int _waypointIndex;
        private float _walkSpeed = 1.65f;
        private float _animPhase;
        private float _stateTimer;
        private bool _isStationary;
        private List<NpcScheduleSlot> _schedule = new List<NpcScheduleSlot>();

        public string InteractionPrompt => $"Talk to {DisplayName}";
        public float InteractionRange => 3.2f;
        public Transform Transform => transform;

        public void Initialize(string id, string name, NpcCategory category, NpcPersonality personality,
            Color shirtColor, Color pantsColor, List<Vector3> waypoints, bool stationary, string[] dialogue, string actionTag = "")
        {
            NpcId = id;
            DisplayName = name;
            Category = category;
            Personality = personality;
            DialogueLines = dialogue;
            ActionTag = actionTag;
            _isStationary = stationary;
            _waypoints = waypoints ?? new List<Vector3>();
            _walkSpeed = personality == NpcPersonality.Busy ? 2.15f : (personality == NpcPersonality.Relaxed ? 1.35f : 1.65f);

            Color skin = new Color(0.75f + Random.Range(-0.06f, 0.04f), 0.58f + Random.Range(-0.05f, 0.04f), 0.46f + Random.Range(-0.04f, 0.04f));
            _rig = CharacterMeshBuilder.BuildRig(transform, $"NpcRig_{id}", skin, new Color(0.09f, 0.08f, 0.08f), false);

            Material shirtMat = ProceduralTextureFactory.GetSolidMaterial($"npc_s_{ColorUtility.ToHtmlStringRGB(shirtColor)}", shirtColor, 0.03f);
            Material pantsMat = ProceduralTextureFactory.GetSolidMaterial($"npc_p_{ColorUtility.ToHtmlStringRGB(pantsColor)}", pantsColor, 0.035f);
            if (_rig.TorsoRenderer != null) _rig.TorsoRenderer.material = shirtMat;
            if (_rig.LeftSleeveRenderer != null) _rig.LeftSleeveRenderer.material = shirtMat;
            if (_rig.RightSleeveRenderer != null) _rig.RightSleeveRenderer.material = shirtMat;
            if (_rig.LeftLegRenderer != null) _rig.LeftLegRenderer.material = pantsMat;
            if (_rig.RightLegRenderer != null) _rig.RightLegRenderer.material = pantsMat;
            if (_rig.InnerTee != null) _rig.InnerTee.SetActive(false);

            CapsuleCollider col = gameObject.AddComponent<CapsuleCollider>();
            col.height = 1.72f;
            col.radius = 0.30f;
            col.center = new Vector3(0f, 0.86f, 0f);

            CurrentState = stationary ? NpcActivityState.Working : NpcActivityState.Walking;
            _stateTimer = Random.Range(3f, 8f);

            // Simple daily schedule
            _schedule.Add(new NpcScheduleSlot { StartHour = 6f, EndHour = 17f, Activity = stationary ? NpcActivityState.Working : NpcActivityState.Walking, Location = transform.position });
            _schedule.Add(new NpcScheduleSlot { StartHour = 17f, EndHour = 22f, Activity = stationary ? NpcActivityState.Idle : NpcActivityState.Sitting, Location = transform.position });
            _schedule.Add(new NpcScheduleSlot { StartHour = 22f, EndHour = 6f, Activity = NpcActivityState.Idle, Location = transform.position });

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
            return PlayerController.Instance != null && !PlayerController.Instance.IsInVehicle;
        }

        public void Interact(GameObject actor)
        {
            CurrentState = NpcActivityState.Talking;
            _stateTimer = 4f;
            if (actor != null)
            {
                Vector3 dir = actor.transform.position - transform.position;
                dir.y = 0f;
                if (dir.sqrMagnitude > 0.01f)
                    transform.rotation = Quaternion.LookRotation(dir);
            }

            if (DialogueManager.Instance != null)
            {
                DialogueManager.Instance.ShowDialogue(DisplayName, Category.ToString(), DialogueLines, () =>
                {
                    OnDialogueClosed();
                });
            }

            if (MissionManager.Instance != null)
                MissionManager.Instance.NotifyTalkedToNpc(NpcId);
        }

        private void OnDialogueClosed()
        {
            if (ActionTag == "shop_warung" && ShopManager.Instance != null)
                ShopManager.Instance.OpenShop("Warung Kopi Naraya", "warung");
            else if (ActionTag == "wardrobe" && ShopManager.Instance != null)
                ShopManager.Instance.OpenShop("Naraya Streetwear", "wardrobe");
            else if (ActionTag == "garage" && ShopManager.Instance != null)
                ShopManager.Instance.OpenShop("Bengkel Naraya Garage", "garage");

            CurrentState = _isStationary ? NpcActivityState.Working : NpcActivityState.Walking;
        }

        public void Simulate(float dt, float distanceToPlayer, float maxSimDistance)
        {
            if (distanceToPlayer > maxSimDistance)
                return;

            // Update schedule mood
            if (TimeAndWeatherSystem.Instance != null && CurrentState != NpcActivityState.Talking)
            {
                float h = TimeAndWeatherSystem.Instance.TimeOfDayHours;
                if (h >= 21f || h < 6f)
                {
                    if (!_isStationary) _walkSpeed = 1.2f;
                }
            }

            float speed = 0f;

            if (CurrentState == NpcActivityState.Talking || _isStationary)
            {
                _stateTimer -= dt;
                if (_stateTimer <= 0f && CurrentState == NpcActivityState.Talking)
                    CurrentState = _isStationary ? NpcActivityState.Working : NpcActivityState.Walking;
            }
            else if (distanceToPlayer < 2.2f && Personality == NpcPersonality.Cautious)
            {
                CurrentState = NpcActivityState.ReactingToPlayer;
            }
            else if (_waypoints.Count > 1)
            {
                CurrentState = NpcActivityState.Walking;
                Vector3 target = _waypoints[_waypointIndex];
                Vector3 toTarget = target - transform.position;
                toTarget.y = 0f;

                if (toTarget.magnitude < 0.8f)
                {
                    _waypointIndex = (_waypointIndex + 1) % _waypoints.Count;
                }
                else
                {
                    Vector3 moveDir = toTarget.normalized;
                    // Lightweight forward obstacle check
                    if (distanceToPlayer < 45f && Physics.Raycast(transform.position + Vector3.up * 0.9f, moveDir, 1.3f))
                    {
                        moveDir = Quaternion.Euler(0f, 38f, 0f) * moveDir;
                        CurrentState = NpcActivityState.AvoidingObstacle;
                    }

                    transform.position += moveDir * (_walkSpeed * dt);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(moveDir), 6f * dt);
                    speed = _walkSpeed;
                }
            }

            // Skip limb animation when far away for Android frame budget
            if (distanceToPlayer < 48f)
            {
                Animate(dt, speed);
            }
        }

        private void Animate(float dt, float speed)
        {
            if (_rig == null) return;
            if (speed > 0.2f)
            {
                _animPhase += dt * 6.5f;
                float swing = Mathf.Sin(_animPhase) * 24f;
                _rig.LeftLeg.localRotation = Quaternion.Euler(swing, 0f, 0f);
                _rig.RightLeg.localRotation = Quaternion.Euler(-swing, 0f, 0f);
                _rig.LeftArm.localRotation = Quaternion.Euler(-swing * 0.7f, 0f, 0f);
                _rig.RightArm.localRotation = Quaternion.Euler(swing * 0.7f, 0f, 0f);
            }
            else
            {
                _animPhase += dt * 2.0f;
                float gesture = CurrentState == NpcActivityState.Talking ? Mathf.Sin(_animPhase * 2.2f) * 14f : 0f;
                _rig.LeftLeg.localRotation = Quaternion.Slerp(_rig.LeftLeg.localRotation, Quaternion.identity, 8f * dt);
                _rig.RightLeg.localRotation = Quaternion.Slerp(_rig.RightLeg.localRotation, Quaternion.identity, 8f * dt);
                _rig.LeftArm.localRotation = Quaternion.Euler(-gesture, 0f, -3f);
                _rig.RightArm.localRotation = Quaternion.Euler(gesture * 0.6f, 0f, 3f);
            }
        }
    }
}
