using System;
using UnityEngine;

namespace Naraya.NPC
{
    public enum NpcCategory
    {
        Pedestrian,
        Shopkeeper,
        Driver,
        Worker,
        Student,
        Security,
        MissionCharacter
    }

    public enum NpcPersonality
    {
        Friendly,
        Cautious,
        Busy,
        Relaxed
    }

    public enum NpcActivityState
    {
        Walking,
        Idle,
        Sitting,
        Talking,
        Working,
        ReactingToPlayer,
        AvoidingObstacle
    }

    [Serializable]
    public class NpcScheduleSlot
    {
        public float StartHour;
        public float EndHour;
        public NpcActivityState Activity;
        public Vector3 Location;
    }
}
