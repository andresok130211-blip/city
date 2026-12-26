using System;
using UnityEngine;

namespace FirstDay.Career
{
    [Serializable]
    public sealed class ProfessionCareerProgress
    {
        public string professionId;
        public int completedShifts;
        public int experience;
        public int level = 1;
        public int bestStars;
        public int totalStars;
        public int perfectShifts;
    }

    [Serializable]
    public sealed class CareerSaveData
    {
        public int schemaVersion = 3;
        public int coins;
        public int experience;
        public int completedShifts;
        public int totalStars;
        public int perfectShifts;
        public int people;
        public int technology;
        public int data;
        public int creativity;
        public int nature;
        public int precision;
        public int management;
        public ProfessionCareerProgress[] professionProgress = new ProfessionCareerProgress[0];
    }

    /// <summary>Локальное сохранение общего и профессионального прогресса карьеры.</summary>
    public static class CareerProgression
    {
        private const string SaveKey = "firstday_career_save_v1";
        private const int CurrentSchemaVersion = 3;
        private const int ExperiencePerProfessionLevel = 100;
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
            bool recoveredCorruptSave = false;
            try
            {
                cached = string.IsNullOrEmpty(json)
                    ? new CareerSaveData()
                    : JsonUtility.FromJson<CareerSaveData>(json);
            }
            catch (Exception)
            {
                cached = new CareerSaveData();
                recoveredCorruptSave = true;
            }

            if (cached == null)
            {
                cached = new CareerSaveData();
                recoveredCorruptSave = true;
            }
            int loadedVersion = cached.schemaVersion;

            cached.coins = Mathf.Max(0, cached.coins);
            cached.experience = Mathf.Max(0, cached.experience);
            cached.completedShifts = Mathf.Max(0, cached.completedShifts);
            cached.totalStars = Mathf.Max(0, cached.totalStars);
            cached.perfectShifts = Mathf.Max(0, cached.perfectShifts);
            cached.people = Mathf.Max(0, cached.people);
            cached.technology = Mathf.Max(0, cached.technology);
            cached.data = Mathf.Max(0, cached.data);
            cached.creativity = Mathf.Max(0, cached.creativity);
            cached.nature = Mathf.Max(0, cached.nature);
            cached.precision = Mathf.Max(0, cached.precision);
            cached.management = Mathf.Max(0, cached.management);

            NormalizeProfessionProgress();
            cached.schemaVersion = CurrentSchemaVersion;

            // Сохраняем миграцию v1 -> v2, не трогая накопленные общие данные.
            if (loadedVersion < CurrentSchemaVersion || string.IsNullOrEmpty(json) || recoveredCorruptSave)
                Save();
        }

        private static void NormalizeProfessionProgress()
        {
            if (cached.professionProgress == null)
            {
                cached.professionProgress = new ProfessionCareerProgress[0];
                return;
            }

            for (int i = 0; i < cached.professionProgress.Length; i++)
            {
                ProfessionCareerProgress progress = cached.professionProgress[i];
                if (progress == null)
                {
                    progress = new ProfessionCareerProgress();
                    cached.professionProgress[i] = progress;
                }

                progress.completedShifts = Mathf.Max(0, progress.completedShifts);
                progress.experience = Mathf.Max(0, progress.experience);
                progress.bestStars = Mathf.Clamp(progress.bestStars, 0, 3);
                progress.totalStars = Mathf.Max(0, progress.totalStars);
                progress.perfectShifts = Mathf.Max(0, progress.perfectShifts);
                progress.level = CalculateProfessionLevel(progress.experience);
            }
        }

        private static ProfessionCareerProgress FindOrCreateProfessionProgress(string professionId, out bool created)
        {
            created = false;
            if (string.IsNullOrEmpty(professionId)) return null;

            CareerSaveData save = Data;
            if (save.professionProgress == null)
                save.professionProgress = new ProfessionCareerProgress[0];

            for (int i = 0; i < save.professionProgress.Length; i++)
            {
                ProfessionCareerProgress existing = save.professionProgress[i];
                if (existing != null && existing.professionId == professionId)
                    return existing;
            }

            ProfessionCareerProgress newProgress = new ProfessionCareerProgress();
            newProgress.professionId = professionId;
            ProfessionCareerProgress[] expanded = new ProfessionCareerProgress[save.professionProgress.Length + 1];
            Array.Copy(save.professionProgress, expanded, save.professionProgress.Length);
            expanded[expanded.Length - 1] = newProgress;
            save.professionProgress = expanded;
            created = true;
            return newProgress;
        }

        public static ProfessionCareerProgress GetProfessionProgress(string professionId)
        {
            bool created;
            ProfessionCareerProgress progress = FindOrCreateProfessionProgress(professionId, out created);
            if (created) Save();
            return progress;
        }

        public static int CalculateProfessionLevel(int professionExperience)
        {
            return Mathf.Max(1, Mathf.Max(0, professionExperience) / ExperiencePerProfessionLevel + 1);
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

        public static void CompleteProfessionShift(string professionId, int coins, int experience)
        {
            CompleteProfessionShift(professionId, coins, experience, 1, 0, 0);
        }

        public static void CompleteProfessionShift(string professionId, int coins, int experience,
            int stars, int bonusCoins, int bonusExperience)
        {
            CareerSaveData save = Data;
            int safeCoins = Mathf.Max(0, coins);
            int safeExperience = Mathf.Max(0, experience);
            int safeStars = Mathf.Clamp(stars, 1, 3);
            int safeBonusCoins = Mathf.Max(0, bonusCoins);
            int safeBonusExperience = Mathf.Max(0, bonusExperience);
            ProfessionCareerProgress progress = FindOrCreateProfessionProgress(professionId, out _);

            save.coins += safeCoins + safeBonusCoins;
            save.experience += safeExperience + safeBonusExperience;
            save.completedShifts++;
            save.totalStars += safeStars;
            if (safeStars == 3) save.perfectShifts++;

            if (progress != null)
            {
                progress.completedShifts++;
                progress.experience += safeExperience + safeBonusExperience;
                progress.bestStars = Mathf.Max(progress.bestStars, safeStars);
                progress.totalStars += safeStars;
                if (safeStars == 3) progress.perfectShifts++;
                progress.level = CalculateProfessionLevel(progress.experience);
            }

            Save();
        }

        // Совместимость с более ранними вызовами без привязки к профессии.
        public static void CompleteShift(int coins, int experience)
        {
            CareerSaveData save = Data;
            save.coins += Mathf.Max(0, coins);
            save.experience += Mathf.Max(0, experience);
            save.completedShifts++;
            Save();
        }

        public static void GrantBonusReward(int coins, int experience)
        {
            Data.coins += Mathf.Max(0, coins);
            Data.experience += Mathf.Max(0, experience);
            Save();
        }

        public static void Save()
        {
            if (cached == null) cached = new CareerSaveData();
            cached.schemaVersion = CurrentSchemaVersion;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(cached));
            PlayerPrefs.Save();
        }

        public static string BuildProfileSummary()
        {
            CareerSaveData d = Data;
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

        public static string BuildAchievementsSummary()
        {
            CareerSaveData save = Data;
            int professionsStarted = 0;
            if (save.professionProgress != null)
            {
                for (int i = 0; i < save.professionProgress.Length; i++)
                {
                    ProfessionCareerProgress progress = save.professionProgress[i];
                    if (progress != null && progress.completedShifts > 0) professionsStarted++;
                }
            }

            string[] names =
            {
                "Первый рабочий день",
                "Опытный сотрудник",
                "Десять смен",
                "Пробую новое",
                "Работа без ошибок",
                "Коллекционер звёзд",
                "Мастер профессий"
            };
            bool[] unlocked =
            {
                save.completedShifts >= 1,
                save.completedShifts >= 5,
                save.completedShifts >= 10,
                professionsStarted >= 3,
                save.perfectShifts >= 1,
                save.totalStars >= 10,
                save.perfectShifts >= 5
            };

            int count = 0;
            for (int i = 0; i < unlocked.Length; i++) if (unlocked[i]) count++;
            string summary = "ДОСТИЖЕНИЯ " + count + "/" + unlocked.Length + ": ";
            for (int i = 0; i < names.Length; i++)
            {
                if (i > 0) summary += " · ";
                summary += (unlocked[i] ? "★ " : "☆ ") + names[i];
            }
            return summary;
        }

        public static void ResetProgress()
        {
            cached = new CareerSaveData();
            PlayerPrefs.DeleteKey(SaveKey);
            PlayerPrefs.Save();
        }
    }
}
