using System;
using System.IO;
using UnityEngine;
using Dangal.Core;

namespace Dangal.SaveSystem
{
    [Serializable]
    public class MatchSaveData
    {
        public int Round;
        public int MapSeed;
        public GameMode Mode;
        public MapMode Map;
        public AIDifficulty Difficulty;
        public CommanderType P1Commander;
        public CommanderType P2Commander;
        public int P1CP;
        public int P2CP;
    }

    public static class SaveManager
    {
        private static string SavePath => Path.Combine(Application.persistentDataPath, "dangal_save.json");

        public static bool HasSaveFile() => File.Exists(SavePath);

        public static void Save(MatchSaveData data)
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
        }

        public static MatchSaveData Load()
        {
            if (!File.Exists(SavePath)) return null;
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<MatchSaveData>(json);
        }

        public static void DeleteSave()
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
    }
}
