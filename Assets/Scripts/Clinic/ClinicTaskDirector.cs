using UnityEngine;
using UnityEngine.UI;
using FirstDay.Career;

namespace FirstDay.Clinic
{
    public sealed class ClinicTaskDirector : MonoBehaviour
    {
        [SerializeField] private Text taskText;
        [SerializeField] private Text resultText;
        [SerializeField] private Text progressText;
        private ClinicDialogueController dialogue;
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

        public void Bind(Text task, Text result, ClinicDialogueController dialogueController = null, Text progress = null)
        {
            taskText = task;
            resultText = result;
            progressText = progress;
            dialogue = dialogueController;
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
                CareerProgression.CompleteProfessionShift("doctor", 120, 35);
                var save = CareerProgression.Data;
                var doctorProgress = CareerProgression.GetProfessionProgress("doctor");
                string profile = CareerProgression.BuildProfileSummary();
                if (taskText != null) taskText.text = "Смена завершена!";
                if (progressText != null) progressText.text = tasks.Length + " / " + tasks.Length + " · СМЕНА ЗАВЕРШЕНА";
                if (resultText != null)
                    resultText.text = "Баланс: " + save.coins + " монет · Опыт: " + save.experience + " · Смен: " + save.completedShifts + "\n" + profile;

                if (dialogue != null)
                {
                    string summary = "Все три учебные задачи выполнены.\n\n" +
                        "Награда за смену: +120 монет и +35 опыта.\n" +
                        "Всего монет: " + save.coins + "\n" +
                        "Всего опыта: " + save.experience + "\n" +
                        "Завершено смен: " + save.completedShifts + "\n" +
                        "Уровень врача: " + (doctorProgress == null ? 1 : doctorProgress.level) +
                        " · Опыт уровня: " + (doctorProgress == null ? 0 : doctorProgress.experience % 100) + "/100" +
                        " · Смен врача: " + (doctorProgress == null ? 0 : doctorProgress.completedShifts) +
                        "\n\n" + profile + "\n\nПрогресс сохранён на устройстве.";
                    dialogue.Show("ИТОГИ ПЕРВОЙ СМЕНЫ", summary,
                        "Вернуться в клинику", "Закрыть итоги", OnSummaryChoice);
                }
            }
        }

        private void OnSummaryChoice(int choice)
        {
            if (dialogue != null) dialogue.Hide();
        }

        private void Refresh()
        {
            if (taskText != null && !IsComplete) taskText.text = tasks[completed];
            if (progressText != null)
                progressText.text = completed + " / " + tasks.Length + " ЗАДАНИЙ ВЫПОЛНЕНО";
        }
    }
}