using System;
using System.Collections.Generic;
using Naraya.Settings;

namespace Naraya.SaveSystem
{
    [Serializable]
    public class InventoryEntry
    {
        public string ItemId;
        public int Quantity;
    }

    [Serializable]
    public class MissionSaveEntry
    {
        public string MissionId;
        public int Status; // 0 = NotStarted, 1 = Active, 2 = Completed
        public int ObjectiveIndex;
    }

    [Serializable]
    public class SaveData
    {
        public int Version = 1;
        public string SavedAtUtc = "";
        public string ProtagonistName = "Raka";

        // Player state
        public float PlayerPosX = 0f;
        public float PlayerPosY = 1.1f;
        public float PlayerPosZ = -18f;
        public float PlayerRotY = 0f;
        public float Health = 100f;
        public float MaxHealth = 100f;
        public float Stamina = 100f;

        // Economy & customization
        public int Money = 150;
        public int Reputation = 0;
        public string EquippedOutfitId = "ClassicStreet";
        public List<string> UnlockedOutfits = new List<string> { "ClassicStreet" };
        public List<string> OwnedVehicleIds = new List<string>();
        public List<InventoryEntry> Inventory = new List<InventoryEntry>();

        // World state
        public float TimeOfDayHours = 14.45f; // 14:27 matching art reference
        public int DayNumber = 1;
        public int WeatherType = 0; // 0 = Clear, 1 = Overcast, 2 = TropicalRain

        // Missions
        public string ActiveMissionId = "";
        public List<MissionSaveEntry> Missions = new List<MissionSaveEntry>();

        // Settings
        public GameSettingsData Settings = new GameSettingsData();
    }
}
