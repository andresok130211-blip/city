using UnityEngine;

namespace FirstDay.Clinic
{
    public sealed class ClinicTaskTarget : MonoBehaviour
    {
        [SerializeField] private string taskId = "Осмотр";
        private ClinicTaskDirector director;
        private ClinicDialogueController dialogue;
        private bool completed;
        private Renderer targetRenderer;
        private Color originalColor = Color.white;

        public bool IsCompleted => completed;

        private void Awake()
        {
            targetRenderer = GetComponent<Renderer>();
            if (targetRenderer != null) originalColor = targetRenderer.material.color;
        }

        public void Initialize(ClinicTaskDirector owner, string id, ClinicDialogueController dialogueController = null)
        {
            director = owner;
            taskId = id;
            dialogue = dialogueController;
        }

        public void Interact()
        {
            if (completed || director == null) return;

            if (dialogue != null)
            {
                if (taskId == "Осмотр учебного пациента")
                {
                    dialogue.Show(
                        "Разговор с пациентом",
                        "Пациент говорит: «Я немного волнуюсь. Что будет дальше?»",
                        "Спокойно объяснить учебный порядок осмотра и выслушать пациента",
                        "Не обращать внимания и сразу закончить разговор",
                        OnDialogueChoice);
                    return;
                }

                if (taskId == "Изучение медицинской карты")
                {
                    dialogue.Show(
                        "Учебная медицинская карта",
                        "На экране вымышленная запись: Алексей, карта № 204. Как правильно завершить проверку документа?",
                        "Сверить имя и номер карты с заданием, затем подтвердить запись",
                        "Пропустить сверку и подтвердить любую запись",
                        OnDialogueChoice);
                    return;
                }

                if (taskId == "Проверка оборудования")
                {
                    dialogue.Show(
                        "Чек-лист учебного оборудования",
                        "Перед началом игровой смены нужно проверить комплектность виртуальной тележки.",
                        "Сверить все позиции с учебным чек-листом и отметить найденные предметы",
                        "Отметить весь список, не осматривая тележку",
                        OnDialogueChoice);
                    return;
                }
            }

            Complete();
        }

        private void OnDialogueChoice(int choice)
        {
            if (choice != 0)
            {
                string hint = taskId == "Осмотр учебного пациента"
                    ? "Выбери ответ, который учитывает переживания пациента."
                    : taskId == "Изучение медицинской карты"
                        ? "Сначала проверь, что данные учебной записи совпадают с заданием."
                        : "Проверка должна соответствовать реальному содержимому виртуального чек-листа.";
                dialogue.SetFeedback(hint);
                return;
            }

            dialogue.Hide();
            Complete();
        }

        public void SetFocused(bool focused)
        {
            if (completed || targetRenderer == null) return;
            targetRenderer.material.color = focused
                ? Color.Lerp(originalColor, new Color(.25f, .82f, 1f), .38f)
                : originalColor;
        }

        private void Complete()
        {
            if (completed || director == null) return;
            completed = true;
            director.CompleteTask(taskId);
            if (targetRenderer != null) targetRenderer.material.color = new Color(0.35f, 0.78f, 0.48f);
        }
    }
}