using System;
using System.Collections.Generic;
using Naraya.Audio;
using Naraya.Player;
using Naraya.SaveSystem;
using Naraya.World;
using UnityEngine;

namespace Naraya.Missions
{
    /// <summary>
    /// Manages original story missions and side quests with live map markers,
    /// distance tracking, rewards, and save/load persistence.
    /// </summary>
    public class MissionManager : MonoBehaviour
    {
        public static MissionManager Instance { get; private set; }

        public readonly List<MissionDefinition> Missions = new List<MissionDefinition>();
        public MissionDefinition ActiveMission { get; private set; }

        public event Action<MissionDefinition> OnMissionUpdated;
        public event Action<string> OnBannerNotification;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildDefaultMissions();
        }

        private void BuildDefaultMissions()
        {
            Missions.Clear();

            // Main Story 1: First Footing
            Missions.Add(new MissionDefinition
            {
                Id = "story_01_first_footing",
                Title = "First Footing",
                IsSideQuest = false,
                RewardMoney = 120,
                RewardReputation = 20,
                RewardItemId = "warung_coffee",
                Objectives = new List<MissionObjective>
                {
                    new MissionObjective { Description = "Talk to Pak Hendra at the Downtown Warung", Type = ObjectiveType.TalkToNpc, TargetId = "pak_hendra", TargetPosition = new Vector3(-7f, 0f, -11f), TriggerRadius = 4f },
                    new MissionObjective { Description = "Visit the Residential District alley", Type = ObjectiveType.GoToLocation, TargetPosition = new Vector3(-56f, 0f, 6f), TriggerRadius = 8f }
                }
            });

            // Main Story 2: Harbor Run
            Missions.Add(new MissionDefinition
            {
                Id = "story_02_harbor_run",
                Title = "Harbor Run",
                IsSideQuest = false,
                RewardMoney = 240,
                RewardReputation = 35,
                RewardItemId = "repair_kit",
                Objectives = new List<MissionObjective>
                {
                    new MissionObjective { Description = "Meet Foreman Darma at the Industrial Yard", Type = ObjectiveType.TalkToNpc, TargetId = "foreman_darma", TargetPosition = new Vector3(64f, 0f, 38f), TriggerRadius = 4f },
                    new MissionObjective { Description = "Enter a vehicle for the cargo run", Type = ObjectiveType.EnterAnyVehicle, TargetPosition = new Vector3(68f, 0f, 34f), TriggerRadius = 10f },
                    new MissionObjective { Description = "Deliver supplies to the Coastal Harbor dock", Type = ObjectiveType.GoToLocation, TargetPosition = new Vector3(0f, 0f, -92f), TriggerRadius = 10f }
                }
            });

            // Side Quest 1: Fresh Look
            Missions.Add(new MissionDefinition
            {
                Id = "side_01_fresh_look",
                Title = "Fresh Look",
                IsSideQuest = true,
                RewardMoney = 75,
                RewardReputation = 15,
                Objectives = new List<MissionObjective>
                {
                    new MissionObjective { Description = "Visit Mira at Naraya Streetwear", Type = ObjectiveType.TalkToNpc, TargetId = "wardrobe_mira", TargetPosition = new Vector3(11f, 0f, -24f), TriggerRadius = 4f },
                    new MissionObjective { Description = "Change into any outfit at the kiosk", Type = ObjectiveType.ChangeOutfit, TargetPosition = new Vector3(11f, 0f, -24f), TriggerRadius = 4f }
                }
            });

            // Side Quest 2: Coastal Cruise
            Missions.Add(new MissionDefinition
            {
                Id = "side_02_coastal_cruise",
                Title = "Coastal Cruise",
                IsSideQuest = true,
                RewardMoney = 140,
                RewardReputation = 25,
                Objectives = new List<MissionObjective>
                {
                    new MissionObjective { Description = "Reach the Coastal Road promenade", Type = ObjectiveType.GoToLocation, TargetPosition = new Vector3(-24f, 0f, -82f), TriggerRadius = 10f },
                    new MissionObjective { Description = "Drive north to the Suburban School plaza", Type = ObjectiveType.GoToLocation, TargetPosition = new Vector3(0f, 0f, 80f), TriggerRadius = 10f }
                }
            });
        }

        public void StartInitialMission()
        {
            if (ActiveMission == null)
            {
                MissionDefinition first = Missions.Find(m => m.Status == MissionStatus.NotStarted);
                if (first != null)
                {
                    StartMission(first.Id);
                }
            }

            if (OutfitCustomizationManager.Instance != null)
            {
                OutfitCustomizationManager.Instance.OnOutfitChanged += HandleOutfitChanged;
            }
        }

        private void OnDestroy()
        {
            if (OutfitCustomizationManager.Instance != null)
                OutfitCustomizationManager.Instance.OnOutfitChanged -= HandleOutfitChanged;
        }

        public bool StartMission(string missionId)
        {
            MissionDefinition m = Missions.Find(x => x.Id == missionId);
            if (m == null || m.Status == MissionStatus.Completed) return false;

            ActiveMission = m;
            m.Status = MissionStatus.Active;
            if (m.CurrentObjectiveIndex >= m.Objectives.Count)
                m.CurrentObjectiveIndex = 0;

            RefreshMarker();
            OnBannerNotification?.Invoke($"Mission Started: {m.Title}");
            OnMissionUpdated?.Invoke(m);
            return true;
        }

        public void NotifyTalkedToNpc(string npcId)
        {
            if (ActiveMission == null || ActiveMission.CurrentObjective == null) return;
            var obj = ActiveMission.CurrentObjective;
            if (obj.Type == ObjectiveType.TalkToNpc && obj.TargetId == npcId)
            {
                AdvanceObjective();
            }
        }

        private void HandleOutfitChanged(string outfitId)
        {
            if (ActiveMission == null || ActiveMission.CurrentObjective == null) return;
            if (ActiveMission.CurrentObjective.Type == ObjectiveType.ChangeOutfit)
            {
                AdvanceObjective();
            }
        }

        private void Update()
        {
            if (ActiveMission == null || ActiveMission.CurrentObjective == null || PlayerController.Instance == null)
                return;

            var obj = ActiveMission.CurrentObjective;
            if (obj.Type == ObjectiveType.GoToLocation)
            {
                float dist = Vector3.Distance(PlayerController.Instance.transform.position, obj.TargetPosition);
                if (dist <= obj.TriggerRadius)
                {
                    AdvanceObjective();
                }
            }
            else if (obj.Type == ObjectiveType.EnterAnyVehicle && PlayerController.Instance.IsInVehicle)
            {
                AdvanceObjective();
            }
        }

        public float GetDistanceToActiveObjective()
        {
            if (ActiveMission == null || ActiveMission.CurrentObjective == null || PlayerController.Instance == null)
                return -1f;
            return Vector3.Distance(PlayerController.Instance.transform.position, ActiveMission.CurrentObjective.TargetPosition);
        }

        private void AdvanceObjective()
        {
            if (ActiveMission == null) return;

            ActiveMission.CurrentObjectiveIndex++;
            if (ActiveMission.CurrentObjectiveIndex >= ActiveMission.Objectives.Count)
            {
                CompleteActiveMission();
            }
            else
            {
                RefreshMarker();
                OnBannerNotification?.Invoke($"Objective Updated: {ActiveMission.CurrentObjective.Description}");
                OnMissionUpdated?.Invoke(ActiveMission);
            }
        }

        private void CompleteActiveMission()
        {
            MissionDefinition done = ActiveMission;
            done.Status = MissionStatus.Completed;
            ActiveMission = null;

            if (MapMarkerManager.Instance != null)
            {
                MapMarkerManager.Instance.RemoveMarker("active_mission");
                MapMarkerManager.Instance.ClearMissionBeacon();
            }

            if (EconomyAndInventory.Instance != null)
            {
                EconomyAndInventory.Instance.AddMoney(done.RewardMoney, done.Title);
                EconomyAndInventory.Instance.AddReputation(done.RewardReputation);
                if (!string.IsNullOrEmpty(done.RewardItemId))
                    EconomyAndInventory.Instance.AddItem(done.RewardItemId, 1);
            }

            if (ProceduralAudioManager.Instance != null)
                ProceduralAudioManager.Instance.PlayMissionComplete();

            OnBannerNotification?.Invoke($"Mission Passed! +${done.RewardMoney}");
            OnMissionUpdated?.Invoke(done);

            // Auto-queue next unstarted mission
            MissionDefinition next = Missions.Find(m => m.Status == MissionStatus.NotStarted);
            if (next != null)
            {
                StartMission(next.Id);
            }

            if (SaveManager.Instance != null)
                SaveManager.Instance.SaveGame();
        }

        private void RefreshMarker()
        {
            if (MapMarkerManager.Instance == null || ActiveMission == null || ActiveMission.CurrentObjective == null)
                return;

            var obj = ActiveMission.CurrentObjective;
            Color color = ActiveMission.IsSideQuest ? new Color(0.28f, 0.78f, 0.95f) : new Color(0.98f, 0.78f, 0.16f);
            MapMarkerManager.Instance.AddOrUpdateMarker("active_mission", ActiveMission.Title, MapMarkerType.Mission, obj.TargetPosition, color);
        }

        public void WriteToSave(SaveData data)
        {
            data.ActiveMissionId = ActiveMission != null ? ActiveMission.Id : "";
            data.Missions.Clear();
            foreach (var m in Missions)
            {
                data.Missions.Add(new MissionSaveEntry
                {
                    MissionId = m.Id,
                    Status = (int)m.Status,
                    ObjectiveIndex = m.CurrentObjectiveIndex
                });
            }
        }

        public void ReadFromSave(SaveData data)
        {
            ActiveMission = null;
            if (data.Missions != null)
            {
                foreach (var entry in data.Missions)
                {
                    var m = Missions.Find(x => x.Id == entry.MissionId);
                    if (m != null)
                    {
                        m.Status = (MissionStatus)entry.Status;
                        m.CurrentObjectiveIndex = entry.ObjectiveIndex;
                    }
                }
            }

            if (!string.IsNullOrEmpty(data.ActiveMissionId))
            {
                var active = Missions.Find(x => x.Id == data.ActiveMissionId && x.Status == MissionStatus.Active);
                if (active != null)
                {
                    ActiveMission = active;
                    RefreshMarker();
                    OnMissionUpdated?.Invoke(ActiveMission);
                }
            }
        }
    }
}
