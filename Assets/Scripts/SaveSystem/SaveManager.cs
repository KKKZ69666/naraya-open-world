using System;
using System.IO;
using UnityEngine;

namespace Naraya.SaveSystem
{
    /// <summary>
    /// Handles JSON save/load persistence with a backup file for safety on Android storage.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        public const string SaveFileName = "naraya_save.json";
        public const string BackupFileName = "naraya_save.bak";

        public static SaveManager Instance { get; private set; }

        public SaveData CurrentData { get; private set; } = new SaveData();

        public event Action<SaveData> OnBeforeSave;
        public event Action<SaveData> OnAfterLoad;

        public string SavePath => Path.Combine(Application.persistentDataPath, SaveFileName);
        public string BackupPath => Path.Combine(Application.persistentDataPath, BackupFileName);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        public bool HasSaveFile()
        {
            return File.Exists(SavePath) || File.Exists(BackupPath);
        }

        public bool SaveGame()
        {
            try
            {
                if (CurrentData == null)
                    CurrentData = new SaveData();

                OnBeforeSave?.Invoke(CurrentData);
                CurrentData.SavedAtUtc = DateTime.UtcNow.ToString("o");

                string json = JsonUtility.ToJson(CurrentData, true);
                if (File.Exists(SavePath))
                {
                    File.Copy(SavePath, BackupPath, true);
                }

                File.WriteAllText(SavePath, json);
                Debug.Log($"[NARAYA Save] Saved game to {SavePath} ({json.Length} bytes)");
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NARAYA Save] Failed to save game: {ex.Message}");
                return false;
            }
        }

        public bool LoadGame()
        {
            SaveData loaded = TryReadSave(SavePath);
            if (loaded == null)
            {
                Debug.LogWarning("[NARAYA Save] Primary save missing or invalid; trying backup.");
                loaded = TryReadSave(BackupPath);
            }

            if (loaded == null)
            {
                Debug.Log("[NARAYA Save] No valid save found; using defaults.");
                CurrentData = new SaveData();
                OnAfterLoad?.Invoke(CurrentData);
                return false;
            }

            CurrentData = loaded;
            OnAfterLoad?.Invoke(CurrentData);
            Debug.Log($"[NARAYA Save] Loaded game from {CurrentData.SavedAtUtc}");
            return true;
        }

        public void DeleteSave()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(BackupPath)) File.Delete(BackupPath);
                CurrentData = new SaveData();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NARAYA Save] Failed to delete save: {ex.Message}");
            }
        }

        private static SaveData TryReadSave(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                SaveData data = JsonUtility.FromJson<SaveData>(json);
                return data != null && data.Version >= 1 ? data : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[NARAYA Save] Failed to read {path}: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Pure helper used by automated tests to verify serialization round-trips.
        /// </summary>
        public static string SerializeToJson(SaveData data)
        {
            return JsonUtility.ToJson(data, false);
        }

        public static SaveData DeserializeFromJson(string json)
        {
            return JsonUtility.FromJson<SaveData>(json);
        }
    }
}
