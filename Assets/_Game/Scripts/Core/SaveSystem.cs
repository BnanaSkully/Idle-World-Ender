using System;
using System.IO;
using UnityEngine;

namespace WorldEnder
{
    /// <summary>
    /// Saves to a JSON file in the app's private folder. Writes to a temp file first,
    /// so a crash mid-save never corrupts the real save.
    /// </summary>
    public static class SaveSystem
    {
        static string SavePath => Path.Combine(Application.persistentDataPath, "save.json");
        static string TempPath => SavePath + ".tmp";

        public static void Save(SaveData data)
        {
            data.lastSaveUnixSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(data));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(TempPath, SavePath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Save failed: " + e.Message);
            }
        }

        /// <summary>Returns null when there is no save yet or it cannot be read.</summary>
        public static SaveData Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return null;
                return JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("Load failed, starting a new game: " + e.Message);
                return null;
            }
        }

        public static void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
