using UnityEngine;

namespace FirstDay.Clinic
{
    public sealed class ClinicTaskTarget : MonoBehaviour
    {
        [SerializeField] private string taskId = "Осмотр";
        private ClinicTaskDirector director;
        private bool completed;

        public void Initialize(ClinicTaskDirector owner, string id)
        {
            director = owner;
            taskId = id;
        }

        public void Interact()
        {
            if (completed || director == null) return;
            completed = true;
            director.CompleteTask(taskId);
            var renderer = GetComponent<Renderer>();
            if (renderer != null) renderer.material.color = new Color(0.35f, 0.78f, 0.48f);
        }
    }
}
