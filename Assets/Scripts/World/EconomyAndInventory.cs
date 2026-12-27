using System;
using System.Collections.Generic;
using Naraya.SaveSystem;
using UnityEngine;

namespace Naraya.World
{
    [Serializable]
    public class ItemDefinition
    {
        public string Id;
        public string DisplayName;
        public string Description;
        public int Price;
        public float HealAmount;
        public float StaminaRestore;
        public bool RepairsVehicle;
    }

    /// <summary>
    /// Manages player money, reputation, owned vehicles, and consumable inventory.
    /// </summary>
    public class EconomyAndInventory : MonoBehaviour
    {
        public static EconomyAndInventory Instance { get; private set; }

        public int Money { get; private set; } = 150;
        public int Reputation { get; private set; } = 0;

        public readonly List<ItemDefinition> Catalog = new List<ItemDefinition>
        {
            new ItemDefinition { Id = "warung_coffee", DisplayName = "Es Kopi Naraya", Description = "Restores stamina +50", Price = 12, StaminaRestore = 50f },
            new ItemDefinition { Id = "nasi_bungkus", DisplayName = "Nasi Bungkus", Description = "Restores health +35", Price = 18, HealAmount = 35f },
            new ItemDefinition { Id = "energy_drink", DisplayName = "Energy Tonic", Description = "Health +20, Stamina +100", Price = 25, HealAmount = 20f, StaminaRestore = 100f },
            new ItemDefinition { Id = "medkit", DisplayName = "First Aid Kit", Description = "Restores health +75", Price = 55, HealAmount = 75f },
            new ItemDefinition { Id = "repair_kit", DisplayName = "Wrench Repair Kit", Description = "Repairs nearby/current vehicle", Price = 65, RepairsVehicle = true }
        };

        private readonly Dictionary<string, int> _inventory = new Dictionary<string, int>();
        private readonly HashSet<string> _ownedVehicleIds = new HashSet<string>();

        public event Action<int> OnMoneyChanged;
        public event Action OnInventoryChanged;
        public event Action<string> OnToastRequested;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public void AddMoney(int amount, string reason = null)
        {
            if (amount == 0) return;
            Money = Mathf.Max(0, Money + amount);
            OnMoneyChanged?.Invoke(Money);
            if (!string.IsNullOrEmpty(reason))
            {
                string sign = amount > 0 ? "+" : "";
                OnToastRequested?.Invoke($"{sign}${amount} ({reason})");
            }
        }

        public bool TrySpendMoney(int amount, string reason = null)
        {
            if (amount < 0) return false;
            if (Money < amount)
            {
                OnToastRequested?.Invoke($"Need ${amount} (Have ${Money})");
                return false;
            }
            Money -= amount;
            OnMoneyChanged?.Invoke(Money);
            if (!string.IsNullOrEmpty(reason))
                OnToastRequested?.Invoke($"-${amount} ({reason})");
            return true;
        }

        public void AddReputation(int amount)
        {
            Reputation = Mathf.Max(0, Reputation + amount);
        }

        public ItemDefinition GetDefinition(string itemId)
        {
            for (int i = 0; i < Catalog.Count; i++)
            {
                if (Catalog[i].Id == itemId) return Catalog[i];
            }
            return null;
        }

        public void AddItem(string itemId, int quantity = 1)
        {
            if (string.IsNullOrEmpty(itemId) || quantity <= 0) return;
            _inventory.TryGetValue(itemId, out int current);
            _inventory[itemId] = current + quantity;
            OnInventoryChanged?.Invoke();
        }

        public bool RemoveItem(string itemId, int quantity = 1)
        {
            if (!_inventory.TryGetValue(itemId, out int current) || current < quantity)
                return false;
            int remaining = current - quantity;
            if (remaining <= 0) _inventory.Remove(itemId);
            else _inventory[itemId] = remaining;
            OnInventoryChanged?.Invoke();
            return true;
        }

        public int GetItemCount(string itemId)
        {
            return _inventory.TryGetValue(itemId, out int count) ? count : 0;
        }

        public IReadOnlyDictionary<string, int> GetAllItems() => _inventory;

        public void ClaimVehicle(string vehicleId)
        {
            if (!string.IsNullOrEmpty(vehicleId))
                _ownedVehicleIds.Add(vehicleId);
        }

        public bool IsVehicleOwned(string vehicleId) => _ownedVehicleIds.Contains(vehicleId);

        public IEnumerable<string> GetOwnedVehicles() => _ownedVehicleIds;

        public void WriteToSave(SaveData data)
        {
            data.Money = Money;
            data.Reputation = Reputation;
            data.Inventory.Clear();
            foreach (var kv in _inventory)
            {
                data.Inventory.Add(new InventoryEntry { ItemId = kv.Key, Quantity = kv.Value });
            }
            data.OwnedVehicleIds.Clear();
            foreach (var vid in _ownedVehicleIds)
            {
                data.OwnedVehicleIds.Add(vid);
            }
        }

        public void ReadFromSave(SaveData data)
        {
            Money = data.Money;
            Reputation = data.Reputation;
            _inventory.Clear();
            if (data.Inventory != null)
            {
                foreach (var entry in data.Inventory)
                {
                    if (!string.IsNullOrEmpty(entry.ItemId) && entry.Quantity > 0)
                        _inventory[entry.ItemId] = entry.Quantity;
                }
            }
            _ownedVehicleIds.Clear();
            if (data.OwnedVehicleIds != null)
            {
                foreach (var vid in data.OwnedVehicleIds)
                {
                    if (!string.IsNullOrEmpty(vid))
                        _ownedVehicleIds.Add(vid);
                }
            }
            OnMoneyChanged?.Invoke(Money);
            OnInventoryChanged?.Invoke();
        }
    }
}
