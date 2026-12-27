using System;
using System.Collections.Generic;
using UnityEngine;

namespace Naraya.Missions
{
    public enum MissionStatus
    {
        NotStarted = 0,
        Active = 1,
        Completed = 2
    }

    public enum ObjectiveType
    {
        GoToLocation,
        TalkToNpc,
        EnterAnyVehicle,
        ChangeOutfit
    }

    [Serializable]
    public class MissionObjective
    {
        public string Description;
        public ObjectiveType Type;
        public Vector3 TargetPosition;
        public string TargetId; // NPC id, district name, or outfit id
        public float TriggerRadius = 6.5f;
    }

    [Serializable]
    public class MissionDefinition
    {
        public string Id;
        public string Title;
        public bool IsSideQuest;
        public int RewardMoney;
        public int RewardReputation;
        public string RewardItemId;
        public List<MissionObjective> Objectives = new List<MissionObjective>();

        public MissionStatus Status = MissionStatus.NotStarted;
        public int CurrentObjectiveIndex = 0;

        public MissionObjective CurrentObjective =>
            (CurrentObjectiveIndex >= 0 && CurrentObjectiveIndex < Objectives.Count)
                ? Objectives[CurrentObjectiveIndex]
                : null;
    }
}
