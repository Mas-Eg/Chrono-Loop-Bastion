using System;
using System.IO;
using UnityEngine;
using ChronoLoop.Domain;

namespace ChronoLoop.Infrastructure
{
    public static class SaveService
    {
        private const string FileName = "chronoloop_save.json";
        private static string SavePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool TryLoad(out GameSaveData data)
        {
            data = null;
            try
            {
                if (!File.Exists(SavePath)) return false;
                string json = File.ReadAllText(SavePath);
                if (string.IsNullOrWhiteSpace(json)) return false;
                data = JsonUtility.FromJson<GameSaveData>(json);
                if (data == null) return false;
                data.Normalize();
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("ChronoLoop save load failed: " + e.Message);
                data = null;
                return false;
            }
        }

        public static bool Save(GameSaveData data)
        {
            if (data == null) return false;
            try
            {
                data.Normalize();
                string directory = Path.GetDirectoryName(SavePath);
                if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(data, true));
                if (File.Exists(SavePath)) File.Delete(SavePath);
                File.Move(temp, SavePath);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError("ChronoLoop save failed: " + e.Message);
                return false;
            }
        }

        public static void Delete()
        {
            try
            {
                if (File.Exists(SavePath)) File.Delete(SavePath);
                if (File.Exists(SavePath + ".tmp")) File.Delete(SavePath + ".tmp");
            }
            catch (Exception e) { Debug.LogError("ChronoLoop save deletion failed: " + e.Message); }
        }
    }
}
