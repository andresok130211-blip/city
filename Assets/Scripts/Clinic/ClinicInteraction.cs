using UnityEngine;
using UnityEngine.UI;
using FirstDay.Mobile;

namespace FirstDay.Clinic
{
    public sealed class ClinicInteraction : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private Button actionButton;
        [SerializeField] private Text actionLabel;
        [SerializeField] private float reach = 3.2f;

        public void Initialize(Camera cameraRef, Button button, Text label)
        {
            viewCamera = cameraRef;
            actionButton = button;
            actionLabel = label;
            if (actionButton != null) actionButton.onClick.AddListener(UseTarget);
        }

        private void Update()
        {
            bool found = TryGetTarget(out _);
            if (actionButton != null) actionButton.interactable = found;
            if (actionLabel != null) actionLabel.text = found ? "ДЕЙСТВИЕ" : "ПОДОЙДИ БЛИЖЕ";
        }

        private bool TryGetTarget(out ClinicTaskTarget target)
        {
            target = null;
            if (viewCamera == null) return false;
            if (!Physics.Raycast(viewCamera.transform.position, viewCamera.transform.forward, out var hit, reach)) return false;
            target = hit.collider.GetComponentInParent<ClinicTaskTarget>();
            return target != null;
        }

        private void UseTarget()
        {
            if (TryGetTarget(out var target)) target.Interact();
        }
    }
}
