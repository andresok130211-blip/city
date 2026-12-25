using System;
using UnityEngine;

namespace FirstDay.Career
{
    [Serializable]
    public sealed class CareerSaveData
    {
        public int schemaVersion = 1;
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
            try
            {
                cached = string.IsNullOrEmpty(json) ? new CareerSaveData() : JsonUtility.FromJson<CareerSaveData>(json);
            }
            catch (Exception)
            {
                cached = new CareerSaveData();
            }
            if (cached == null) cached = new CareerSaveData();
            cached.schemaVersion = 1;
            cached.coins = Mathf.Max(0, cached.coins);
            cached.experience = Mathf.Max(0, cached.experience);
            cached.completedShifts = Mathf.Max(0, cached.completedShifts);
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

        public static void AddTaskProfile(int people, int technology, int data, int creativity, int nature, int precision, int management)
        {
            Data.people += Mathf.Max(0, people);
            Data.technology += Mathf.Max(0, technology);
            Data.data += Mathf.Max(0, data);
            Data.creativity += Mathf.Max(0, creativity);
            Data.nature += Mathf.Max(0, nature);
            Data.precision += Mathf.Max(0, precision);
            Data.management += Mathf.Max(0, management);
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

        public static string BuildProfileSummary()
        {
            var d = Data;
            int[] scores = { d.people, d.technology, d.data, d.creativity, d.nature, d.precision, d.management };
            string[] names = { "общение", "техника", "работа с данными", "творчество", "природа", "точность", "управление" };
            int first = -1, second = -1, third = -1;
            for (int i = 0; i < scores.Length; i++)
            {
                if (first < 0 || scores[i] > scores[first]) { third = second; second = first; first = i; }
                else if (second < 0 || scores[i] > scores[second]) { third = second; second = i; }
                else if (third < 0 || scores[i] > scores[third]) { third = i; }
            }
            if (d.completedShifts < 2) return "Профиль склонностей формируется — сыграй ещё несколько смен.";
            return "Твои сильные стороны: " + names[first] + ", " + names[second] + ", " + names[third] + ".";
        }

        public static void ResetProgress()
        {
            cached = new CareerSaveData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}