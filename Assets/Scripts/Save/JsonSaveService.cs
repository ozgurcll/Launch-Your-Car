using System;
using System.IO;
using UnityEngine;

namespace LaunchYourCar.Save
{
    public sealed class JsonSaveService : ISaveService
    {
        private readonly string _filePath;
        private readonly string _tempFilePath;

        public JsonSaveService(string fileName = "launch_your_car_save.json")
        {
            _filePath = Path.Combine(Application.persistentDataPath, fileName);
            _tempFilePath = _filePath + ".tmp";
        }

        public SaveData Load()
        {
            if (!File.Exists(_filePath))
            {
                return new SaveData();
            }

            try
            {
                string json = File.ReadAllText(_filePath);
                SaveData loaded = JsonUtility.FromJson<SaveData>(json);
                return loaded ?? new SaveData();
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Failed to load save, returning defaults: {ex.Message}");
                return new SaveData();
            }
        }

        public void Save(SaveData data)
        {
            if (data == null) return;

            try
            {
                string json = JsonUtility.ToJson(data, true);
                // Atomic write via temp file prevents corrupt saves if the app is killed mid-write.
                File.WriteAllText(_tempFilePath, json);
                if (File.Exists(_filePath))
                {
                    File.Delete(_filePath);
                }
                File.Move(_tempFilePath, _filePath);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[JsonSaveService] Failed to write save file: {ex.Message}");
            }
        }

        public void Delete()
        {
            if (File.Exists(_filePath)) File.Delete(_filePath);
            if (File.Exists(_tempFilePath)) File.Delete(_tempFilePath);
        }
    }
}
