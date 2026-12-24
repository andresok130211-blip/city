using UnityEngine;
using UnityEngine.UI;
using FirstDay.Career;

namespace FirstDay.Clinic
{
    public sealed class ClinicTaskDirector : MonoBehaviour
    {
        [SerializeField] private Text taskText;
        [SerializeField] private Text resultText;
        private readonly string[] tasks =
        {
            "Задание 1/3: подойди к пациенту и нажми «Действие».",
            "Задание 2/3: изучи медицинскую карту на столе.",
            "Задание 3/3: проверь оборудование на тележке."
        };
        private readonly string[] taskIds =
        {
            "Осмотр учебного пациента",
            "Изучение медицинской карты",
            "Проверка оборудования"
        };
        private int completed;
        private bool rewardGranted;
        public bool IsComplete => completed >= tasks.Length;

        private void Awake()
        {
            CareerProgression.Load();
        }

        public void Bind(Text task, Text result)
        {
            taskText = task;
            resultText = result;
            Refresh();
            if (resultText != null)
            {
                var save = CareerProgression.Data;
                resultText.text = "Баланс: " + save.coins + " монет · Опыт: " + save.experience + " · Смен: " + save.completedShifts;
            }
        }

        public void CompleteTask(string taskId)
        {
            if (IsComplete || taskId != taskIds[completed]) return;

            CareerProgression.AddTaskProfile(completed);
            completed++;
            if (resultText != null) resultText.text = "Выполнено: " + taskId;
            Refresh();

            if (IsComplete && !rewardGranted)
            {
                rewardGranted = true;
                CareerProgression.CompleteShift(120, 35);
                var save = CareerProgression.Data;
                if (taskText != null) taskText.text = "Смена завершена! +120 монет, +35 опыта.";
                if (resultText != null)
                    resultText.text = "Баланс: " + save.coins + " монет · Опыт: " + save.experience + " · Смен: " + save.completedShifts + "\\n" + CareerProgression.BuildProfileSummary();
            }
        }

        private void Refresh()
        {
            if (taskText != null && !IsComplete) taskText.text = tasks[completed];
        }
    }
}