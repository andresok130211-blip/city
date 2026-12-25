using UnityEngine;

namespace FirstDay.Shifts
{
    public enum WorkplacePropAction
    {
        HingedDoor,
        SlideDrawer,
        PressButton,
        RotateLever,
        MoveObject
    }

    /// <summary>
    /// Простое сенсорное взаимодействие с дверцами, ящиками, кнопками,
    /// рычагами и крупными учебными предметами.
    /// </summary>
    public sealed class WorkplacePropInteractable : MonoBehaviour
    {
        private WorkplacePropAction action;
        private string displayName;
        private Vector3 homePosition;
        private Vector3 targetPosition;
        private Quaternion homeRotation;
        private Quaternion targetRotation;
        private Vector3 desiredPosition;
        private Quaternion desiredRotation;
        private Renderer visual;
        private MaterialPropertyBlock propertyBlock;
        private Color originalColor = Color.white;
        private bool activated;
        private bool moving;
        private float buttonPulseTimer;

        private const float MoveSpeed = 2.8f;
        private const float RotateSpeed = 210f;

        public void Configure(WorkplacePropAction propAction, string label,
            Vector3 positionOffset, Vector3 rotationOffset, Renderer renderer)
        {
            action = propAction;
            displayName = string.IsNullOrEmpty(label) ? "Объект" : label;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            targetPosition = homePosition + positionOffset;
            targetRotation = homeRotation * Quaternion.Euler(rotationOffset);
            desiredPosition = homePosition;
            desiredRotation = homeRotation;
            visual = renderer;
            propertyBlock = new MaterialPropertyBlock();
            if (visual != null && visual.sharedMaterial != null)
            {
                if (visual.sharedMaterial.HasProperty("_BaseColor"))
                    originalColor = visual.sharedMaterial.GetColor("_BaseColor");
                else if (visual.sharedMaterial.HasProperty("_Color"))
                    originalColor = visual.sharedMaterial.color;
            }
        }

        public bool TryInteract(Transform player, out string message)
        {
            message = "Подойди ближе к объекту.";
            if (player == null) return false;
            if (Vector3.Distance(player.position, transform.position) > 4.2f)
            {
                message = "Подойди ближе к " + displayName.ToLowerInvariant() + ".";
                return false;
            }
            if (moving)
            {
                message = displayName + ": дождись завершения движения.";
                return false;
            }

            switch (action)
            {
                case WorkplacePropAction.HingedDoor:
                    activated = !activated;
                    desiredRotation = activated ? targetRotation : homeRotation;
                    message = activated ? displayName + " открыта." : displayName + " закрыта.";
                    break;

                case WorkplacePropAction.SlideDrawer:
                    activated = !activated;
                    desiredPosition = activated ? targetPosition : homePosition;
                    message = activated ? displayName + " выдвинут." : displayName + " задвинут.";
                    break;

                case WorkplacePropAction.PressButton:
                    activated = true;
                    desiredPosition = homePosition + new Vector3(0f, -.065f, 0f);
                    buttonPulseTimer = .22f;
                    message = displayName + " нажата. Индикатор обновлён.";
                    SetVisualColor(new Color(.18f, .78f, .52f));
                    break;

                case WorkplacePropAction.RotateLever:
                    activated = !activated;
                    desiredRotation = activated ? targetRotation : homeRotation;
                    message = activated ? displayName + " переведён в рабочее положение." :
                        displayName + " возвращён в исходное положение.";
                    break;

                case WorkplacePropAction.MoveObject:
                    activated = !activated;
                    desiredPosition = activated ? targetPosition : homePosition;
                    message = activated ? displayName + " перемещён на подготовленное место." :
                        displayName + " возвращён на исходное место.";
                    break;

                default:
                    message = "Это оборудование пока недоступно.";
                    return false;
            }

            moving = true;
            return true;
        }

        private void Update()
        {
            if (buttonPulseTimer > 0f)
            {
                buttonPulseTimer -= Time.deltaTime;
                if (buttonPulseTimer <= 0f)
                {
                    desiredPosition = homePosition;
                    activated = false;
                    SetVisualColor(originalColor);
                    moving = true;
                }
            }

            if (!moving) return;

            transform.localPosition = Vector3.MoveTowards(
                transform.localPosition, desiredPosition, MoveSpeed * Time.deltaTime);
            transform.localRotation = Quaternion.RotateTowards(
                transform.localRotation, desiredRotation, RotateSpeed * Time.deltaTime);

            bool positionReady = (transform.localPosition - desiredPosition).sqrMagnitude < .0004f;
            bool rotationReady = Quaternion.Angle(transform.localRotation, desiredRotation) < .8f;
            if (positionReady && rotationReady)
            {
                transform.localPosition = desiredPosition;
                transform.localRotation = desiredRotation;
                moving = false;
            }
        }

        private void SetVisualColor(Color color)
        {
            if (visual == null || propertyBlock == null) return;
            visual.GetPropertyBlock(propertyBlock);
            propertyBlock.SetColor("_BaseColor", color);
            propertyBlock.SetColor("_Color", color);
            visual.SetPropertyBlock(propertyBlock);
        }
    }
}
