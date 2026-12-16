using System;
using System.IO;
using UnityEngine;

namespace LaunchYourCar.Save
{
    public sealed class JsonSaveService : ISaveService
    {
        private readonly string _filePath;
        private readonly string _tempFilePath;
        private readonly string _backupFilePath;

        public JsonSaveService(string fileName = "launch_your_car_save.json")
        {
            _filePath = Path.Combine(Application.persistentDataPath, fileName);
            _tempFilePath = _filePath + ".tmp";
            _backupFilePath = _filePath + ".bak";
        }

        public SaveData Load()
        {
            // Try primary save first, then fall back to backup or pending temp file if interrupted mid-write (QA O-4).
            SaveData loaded = TryReadFile(_filePath)
                ?? TryReadFile(_backupFilePath)
                ?? TryReadFile(_tempFilePath)
                ?? new SaveData();

            loaded.EnsureInitialized();
            return loaded;
        }

        public void Save(SaveData data)
        {
            if (data == null) return;
            data.EnsureInitialized();

            try
            {
                string json = JsonUtility.ToJson(data, true);
                File.WriteAllText(_tempFilePath, json);

                if (File.Exists(_filePath))
                {
                    // File.Replace atomically swaps temp into primary and keeps the previous valid copy in .bak.
                    File.Replace(_tempFilePath, _filePath, _backupFilePath, ignoreMetadataErrors: true);
                }
                else
                {
                    File.Move(_tempFilePath, _filePath);
                }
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
            if (File.Exists(_backupFilePath)) File.Delete(_backupFilePath);
        }

        private static SaveData TryReadFile(string path)
        {
            if (!File.Exists(path)) return null;

            try
            {
                string json = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(json)) return null;
                return JsonUtility.FromJson<SaveData>(json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[JsonSaveService] Failed to parse '{Path.GetFileName(path)}': {ex.Message}");
                return null;
            }
        }
    }
}
