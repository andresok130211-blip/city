using System;
using UnityEngine;

namespace FirstDay.Career
{
    [Serializable]
    public sealed class CareerSaveData
    {
        public int coins;
        public int experience;
        public int completedShifts;
        public int people;
        public int technology;
        public int data;
        public int creativity;
        public int nature;
        public int precision;
        public int management;
    }

    /// <summary>Локальное сохранение прогресса карьеры на устройстве.</summary>
    public static class CareerProgression
    {
        private const string SaveKey = "firstday_career_save_v1";
        private static CareerSaveData cached;

        public static CareerSaveData Data
        {
            get
            {
                if (cached == null) Load();
                return cached;
            }
        }

        public static void Load()
        {
            string json = PlayerPrefs.GetString(SaveKey, string.Empty);
            cached = string.IsNullOrEmpty(json) ? new CareerSaveData() : JsonUtility.FromJson<CareerSaveData>(json);
            if (cached == null) cached = new CareerSaveData();
        }

        public static void AddTaskProfile(int taskIndex)
        {
            switch (taskIndex)
            {
                case 0: Data.people += 2; Data.precision += 2; break;
                case 1: Data.data += 3; Data.precision += 1; break;
                case 2: Data.people += 2; Data.data += 1; Data.management += 1; break;
            }
            Save();
        }

        public static void CompleteShift(int coins, int experience)
        {
            Data.coins += Mathf.Max(0, coins);
            Data.experience += Mathf.Max(0, experience);
            Data.completedShifts++;
            Save();
        }

        public static void Save()
        {
            if (cached == null) cached = new CareerSaveData();
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(cached));
            PlayerPrefs.Save();
        }

        public static void ResetProgress()
        {
            cached = new CareerSaveData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}