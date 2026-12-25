using System;
using UnityEngine;
using FirstDay.Career;

namespace FirstDay.Shifts
{
    [Serializable]
    public sealed class ShiftSkillData
    {
        public int people, technology, data, creativity, nature, precision, management;
    }

    [Serializable]
    public sealed class ShiftTaskData
    {
        public string type, title, description, interaction, success;
        public ShiftSkillData skills;
    }

    [Serializable]
    public sealed class ProfessionShiftData
    {
        public string id, name, workplace;
        public ShiftTaskData[] tasks;
    }

    [Serializable]
    public sealed class ShiftScenarioDatabase
    {
        public int schemaVersion, shiftLengthMinutes;
        public ProfessionShiftData[] professions;
    }

    /// <summary>Универсальный последовательный исполнитель смен из JSON-сценариев.</summary>
    public sealed class ProfessionShiftRunner : MonoBehaviour
    {
        [SerializeField, Min(0)] private int rewardCoins = 120;
        [SerializeField, Min(0)] private int rewardExperience = 35;

        private ProfessionShiftData activeProfession;
        private int completedTasks;
        private int mistakeCount;
        private int shiftStars;
        private int bonusCoins;
        private int bonusExperience;
        private bool isRunning;
        private bool rewardGranted;

        public event Action<ShiftTaskData, int, int> TaskChanged;
        public event Action<ProfessionShiftData> ShiftCompleted;
        public event Action<int> MistakesChanged;

        public ProfessionShiftData ActiveProfession => activeProfession;
        public ShiftTaskData CurrentTask =>
            activeProfession != null && activeProfession.tasks != null &&
            completedTasks >= 0 && completedTasks < activeProfession.tasks.Length
                ? activeProfession.tasks[completedTasks] : null;
        public int CompletedTasks => completedTasks;
        public int TotalTasks => activeProfession == null || activeProfession.tasks == null ? 0 : activeProfession.tasks.Length;
        public int MistakeCount => mistakeCount;
        public int ShiftStars => shiftStars;
        public int BonusCoins => bonusCoins;
        public int BonusExperience => bonusExperience;
        public bool IsRunning => isRunning;
        public int RewardCoins => rewardCoins;
        public int RewardExperience => rewardExperience;
        public bool IsComplete => activeProfession != null && TotalTasks > 0 && completedTasks >= TotalTasks;

        public bool BeginShift(TextAsset scenarioJson, string professionId)
        {
            if (scenarioJson == null || string.IsNullOrEmpty(professionId)) return false;

            ShiftScenarioDatabase database;
            try
            {
                database = JsonUtility.FromJson<ShiftScenarioDatabase>(scenarioJson.text);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Не удалось прочитать сценарии смен: " + exception.Message, this);
                return false;
            }

            if (database == null || database.schemaVersion != 1 || database.professions == null) return false;

            ProfessionShiftData selected = null;
            for (int i = 0; i < database.professions.Length; i++)
            {
                ProfessionShiftData candidate = database.professions[i];
                if (candidate != null && candidate.id == professionId && candidate.tasks != null && candidate.tasks.Length > 0)
                {
                    selected = candidate;
                    break;
                }
            }

            if (selected == null) return false;

            activeProfession = selected;
            completedTasks = 0;
            mistakeCount = 0;
            shiftStars = 0;
            bonusCoins = 0;
            bonusExperience = 0;
            rewardGranted = false;
            isRunning = true;
            CareerProgression.Load();
            MistakesChanged?.Invoke(mistakeCount);
            TaskChanged?.Invoke(CurrentTask, completedTasks, TotalTasks);
            return true;
        }

        public void RegisterMistake()
        {
            if (!isRunning || IsComplete) return;
            mistakeCount++;
            MistakesChanged?.Invoke(mistakeCount);
        }

        private void CalculateShiftQuality()
        {
            shiftStars = mistakeCount == 0 ? 3 : (mistakeCount <= 2 ? 2 : 1);
            bonusCoins = shiftStars == 3 ? 60 : (shiftStars == 2 ? 25 : 0);
            bonusExperience = shiftStars == 3 ? 20 : (shiftStars == 2 ? 10 : 0);
        }

        /// <summary>Вызывайте только после успешной проверки мини-игры.</summary>
        public bool CompleteCurrentTask()
        {
            if (!isRunning || IsComplete || CurrentTask == null) return false;

            ShiftSkillData skill = CurrentTask.skills;
            if (skill != null)
                CareerProgression.AddTaskProfile(skill.people, skill.technology, skill.data,
                    skill.creativity, skill.nature, skill.precision, skill.management);

            completedTasks++;
            if (IsComplete)
            {
                isRunning = false;
                if (!rewardGranted)
                {
                    rewardGranted = true;
                    CalculateShiftQuality();
                    CareerProgression.CompleteProfessionShift(activeProfession.id, rewardCoins,
                        rewardExperience, shiftStars, bonusCoins, bonusExperience);
                }
                TaskChanged?.Invoke(null, completedTasks, TotalTasks);
                ShiftCompleted?.Invoke(activeProfession);
            }
            else TaskChanged?.Invoke(CurrentTask, completedTasks, TotalTasks);

            return true;
        }

        public void CancelShift()
        {
            isRunning = false;
            activeProfession = null;
            completedTasks = 0;
            mistakeCount = 0;
            shiftStars = 0;
            bonusCoins = 0;
            bonusExperience = 0;
            rewardGranted = false;
        }
    }
}
