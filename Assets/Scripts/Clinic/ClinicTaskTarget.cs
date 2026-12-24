using UnityEngine;

namespace FirstDay.Clinic
{
    public sealed class ClinicTaskTarget : MonoBehaviour
    {
        [SerializeField] private string taskId = "Осмотр";
        private ClinicTaskDirector director;
        private ClinicDialogueController dialogue;
        private bool completed;

        public void Initialize(ClinicTaskDirector owner, string id, ClinicDialogueController dialogueController = null)
        {
            director = owner;
            taskId = id;
            dialogue = dialogueController;
        }

        public void Interact()
        {
            if (completed || director == null) return;

            if (dialogue != null && taskId == "Осмотр учебного пациента")
            {
                dialogue.Show(
                    "Разговор с пациентом",
                    "Пациент говорит: «Я немного волнуюсь. Что будет дальше?»",
                    "Спокойно объяснить учебный порядок осмотра и выслушать пациента",
                    "Не обращать внимания и сразу закончить разговор",
                    OnDialogueChoice);
                return;
            }

            Complete();
        }

        private void OnDialogueChoice(int choice)
        {
            if (choice != 0)
            {
                dialogue.SetFeedback("Попробуй выбрать ответ, который учитывает переживания пациента.");
                return;
            }

            dialogue.Hide();
            Complete();
        }

        private void Complete()
        {
            if (completed || director == null) return;
            completed = true;
            director.CompleteTask(taskId);
            var renderer = GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.35f, 0.78f, 0.48f);
        }
    }
}