using UnityEngine;

namespace FirstDay.Shifts
{
    /// <summary>Маркер 3D-объекта, который требуется осмотреть в текущем задании.</summary>
    public sealed class WorkplaceInteractionTarget : MonoBehaviour
    {
        private string taskType;
        private TextMesh label;

        private void Awake()
        {
            label = GetComponentInChildren<TextMesh>();
        }

        public void Configure(string requiredTaskType, string caption)
        {
            taskType = requiredTaskType;
            if (label == null) label = GetComponentInChildren<TextMesh>();
            if (label != null) label.text = caption;
        }

        public bool Matches(string requestedTaskType)
        {
            return !string.IsNullOrEmpty(taskType) && taskType == requestedTaskType;
        }
    }
}
