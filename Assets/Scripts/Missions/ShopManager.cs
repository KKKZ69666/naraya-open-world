using System;
using Naraya.Audio;
using Naraya.Player;
using Naraya.Vehicles;
using Naraya.World;
using UnityEngine;

namespace Naraya.Missions
{
    /// <summary>
    /// Handles Warung food/drink shop, Streetwear outfit kiosk, and Auto Repair garage.
    /// </summary>
    public class ShopManager : MonoBehaviour
    {
        public static ShopManager Instance { get; private set; }

        public bool IsOpen { get; private set; }
        public string ShopTitle { get; private set; }
        public string ShopType { get; private set; } // "warung", "wardrobe", "garage"

        public event Action OnShopChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void OpenShop(string title, string type)
        {
            ShopTitle = title;
            ShopType = type;
            IsOpen = true;
            OnShopChanged?.Invoke();
        }

        public void CloseShop()
        {
            IsOpen = false;
            OnShopChanged?.Invoke();
        }

        public void BuyItem(string itemId)
        {
            if (EconomyAndInventory.Instance == null) return;
            ItemDefinition def = EconomyAndInventory.Instance.GetDefinition(itemId);
            if (def == null) return;

            if (EconomyAndInventory.Instance.TrySpendMoney(def.Price, def.DisplayName))
            {
                EconomyAndInventory.Instance.AddItem(itemId, 1);
                if (ProceduralAudioManager.Instance != null)
                    ProceduralAudioManager.Instance.PlayCash();
            }
        }

        public void UseItem(string itemId)
        {
            if (EconomyAndInventory.Instance == null || PlayerController.Instance == null) return;
            ItemDefinition def = EconomyAndInventory.Instance.GetDefinition(itemId);
            if (def == null || !EconomyAndInventory.Instance.RemoveItem(itemId, 1)) return;

            if (def.HealAmount > 0f) PlayerController.Instance.Heal(def.HealAmount);
            if (def.StaminaRestore > 0f) PlayerController.Instance.RestoreStamina(def.StaminaRestore);
            if (def.RepairsVehicle && VehicleManager.Instance != null)
            {
                VehicleController vc = PlayerController.Instance.CurrentVehicle
                    ?? VehicleManager.Instance.FindNearestVehicle(PlayerController.Instance.transform.position, 10f);
                if (vc != null) vc.RepairFull();
            }
        }

        public void RepairNearestVehicle()
        {
            if (EconomyAndInventory.Instance == null || VehicleManager.Instance == null || PlayerController.Instance == null) return;
            VehicleController vc = PlayerController.Instance.CurrentVehicle
                ?? VehicleManager.Instance.FindNearestVehicle(PlayerController.Instance.transform.position, 18f);
            if (vc == null) return;

            if (EconomyAndInventory.Instance.TrySpendMoney(35, "Vehicle Repair"))
            {
                vc.RepairFull();
                EconomyAndInventory.Instance.ClaimVehicle(vc.VehicleId);
                if (ProceduralAudioManager.Instance != null)
                    ProceduralAudioManager.Instance.PlayCash();
            }
        }
    }
}
