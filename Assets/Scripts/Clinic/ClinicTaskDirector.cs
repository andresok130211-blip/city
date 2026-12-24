using UnityEngine;
using UnityEngine.UI;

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
        private int completed;
        public bool IsComplete => completed >= tasks.Length;

        public void Bind(Text task, Text result)
        {
            taskText = task;
            resultText = result;
            Refresh();
        }

        public void CompleteTask(string taskId)
        {
            if (IsComplete) return;
            completed++;
            if (resultText != null) resultText.text = "Выполнено: " + taskId;
            Refresh();
            if (IsComplete && taskText != null)
                taskText.text = "Смена завершена! Получено: 120 монет и 35 опыта.";
        }

        private void Refresh()
        {
            if (taskText != null && !IsComplete) taskText.text = tasks[completed];
        }
    }
}
