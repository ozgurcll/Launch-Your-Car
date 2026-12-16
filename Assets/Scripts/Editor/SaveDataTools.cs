using System.IO;
using UnityEditor;
using UnityEngine;
using LaunchYourCar.Save;

namespace LaunchYourCar.Editor
{
    public static class SaveDataTools
    {
        private const string SaveFileName = "launch_your_car_save.json";

        [MenuItem("Tools/Launch Your Car/Delete Save Data (Reset Progress)", priority = 200)]
        public static void DeleteSaveData()
        {
            string savePath = Path.Combine(Application.persistentDataPath, SaveFileName);
            string bakPath = savePath + ".bak";
            string tmpPath = savePath + ".tmp";

            bool hasAnyFile = File.Exists(savePath) || File.Exists(bakPath) || File.Exists(tmpPath);
            if (!hasAnyFile)
            {
                EditorUtility.DisplayDialog(
                    "Delete Save Data",
                    "Silinecek kayıt dosyası bulunamadı.\n\nKonum:\n" + Application.persistentDataPath,
                    "Tamam");
                return;
            }

            bool confirmed = EditorUtility.DisplayDialog(
                "Delete Save Data",
                "Tüm oyun ilerlemesi (coin, en iyi mesafe, yükseltmeler, araçlar ve görevler) kalıcı olarak silinecek.\n\nDevam etmek istiyor musunuz?",
                "Evet, Sil",
                "İptal");

            if (!confirmed) return;

            var saveService = new JsonSaveService(SaveFileName);
            saveService.Delete();

            string extraNote = Application.isPlaying
                ? "\n\nNot: Play Mode açıksa değişikliğin etkili olması için Play'i durdurup yeniden başlatın."
                : string.Empty;

            Debug.Log($"[SaveDataTools] Save data deleted from: {Application.persistentDataPath}");
            EditorUtility.DisplayDialog(
                "Delete Save Data",
                "Kayıt dosyası başarıyla silindi." + extraNote,
                "Tamam");
        }

        [MenuItem("Tools/Launch Your Car/Open Save Folder", priority = 201)]
        public static void OpenSaveFolder()
        {
            string folder = Application.persistentDataPath;
            if (!Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }
            EditorUtility.RevealInFinder(folder);
        }
    }
}
