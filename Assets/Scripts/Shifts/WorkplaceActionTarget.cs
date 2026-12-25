using UnityEngine;

namespace FirstDay.Shifts
{
    /// <summary>Одноразовое учебное действие на физическом объекте рабочей станции.</summary>
    public sealed class WorkplaceActionTarget : MonoBehaviour
    {
        private string taskType;
        private string actionLabel;
        private string successMessage;
        private Renderer visualRenderer;
        private MaterialPropertyBlock propertyBlock;
        private bool completed;

        public bool IsCompleted => completed;
        public string ActionLabel => actionLabel;

        public void Configure(string type, string label, string message, Renderer visual)
        {
            taskType = type;
            actionLabel = label;
            successMessage = message;
            visualRenderer = visual;
            propertyBlock = new MaterialPropertyBlock();
            completed = false;
        }

        public bool Matches(string type)
        {
            return !completed && !string.IsNullOrEmpty(taskType) && taskType == type;
        }

        public bool TryComplete(string type, out string message)
        {
            if (!Matches(type))
            {
                message = "Это действие сейчас не требуется.";
                return false;
            }

            completed = true;
            if (visualRenderer != null)
            {
                visualRenderer.GetPropertyBlock(propertyBlock);
                propertyBlock.SetColor("_BaseColor", new Color(.18f, .72f, .48f));
                propertyBlock.SetColor("_Color", new Color(.18f, .72f, .48f));
                visualRenderer.SetPropertyBlock(propertyBlock);
            }

            message = successMessage;
            return true;
        }
    }
}
