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
    /// Сенсорное взаимодействие с оборудованием рабочего места.
    /// Для MoveObject используется перенос перед камерой и размещение на поверхности.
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
        private Vector3 homeScale;
        private Transform homeParent;
        private Renderer visual;
        private MaterialPropertyBlock propertyBlock;
        private Color originalColor = Color.white;
        private bool activated;
        private bool moving;
        private float buttonPulseTimer;

        private bool isCarried;
        private Transform carryOriginalParent;
        private Vector3 carryOriginalScale;
        private Quaternion carryOriginalRotation;
        private Collider[] carryColliders;
        private bool[] carryColliderStates;
        private Collider requiredPlacementSurface;

        private const float MoveSpeed = 2.8f;
        private const float RotateSpeed = 210f;
        private const float CarryDistance = 4.2f;
        private const float PlacementDistance = 7f;

        public bool IsCarryable => action == WorkplacePropAction.MoveObject;
        public bool IsCarried => isCarried;

        public void Configure(WorkplacePropAction propAction, string label,
            Vector3 positionOffset, Vector3 rotationOffset, Renderer renderer,
            Collider placementSurface = null)
        {
            action = propAction;
            displayName = string.IsNullOrEmpty(label) ? "Объект" : label;
            homeParent = transform.parent;
            homePosition = transform.localPosition;
            homeRotation = transform.localRotation;
            homeScale = transform.localScale;
            targetPosition = homePosition + positionOffset;
            targetRotation = homeRotation * Quaternion.Euler(rotationOffset);
            desiredPosition = homePosition;
            desiredRotation = homeRotation;
            visual = renderer;
            requiredPlacementSurface = placementSurface;
            propertyBlock = new MaterialPropertyBlock();
            if (visual != null && visual.sharedMaterial != null)
            {
                if (visual.sharedMaterial.HasProperty("_BaseColor"))
                    originalColor = visual.sharedMaterial.GetColor("_BaseColor");
                else if (visual.sharedMaterial.HasProperty("_Color"))
                    originalColor = visual.sharedMaterial.color;
            }
        }

        public bool TryCarryOrPlace(Transform player, Camera viewCamera,
            Transform carryAnchor, out string message, out bool placedSuccessfully)
        {
            placedSuccessfully = false;
            message = "Не удалось взаимодействовать с предметом.";
            if (!IsCarryable) return false;
            if (player == null || viewCamera == null || carryAnchor == null)
            {
                message = "Камера или точка переноса ещё не готовы.";
                return false;
            }

            if (isCarried)
                return TryPlaceOnFocusedSurface(player, viewCamera, out message, out placedSuccessfully);

            if (Vector3.Distance(player.position, transform.position) > CarryDistance)
            {
                message = "Подойди ближе к " + displayName.ToLowerInvariant() + ", чтобы взять его.";
                return false;
            }
            if (moving)
            {
                message = "Дождись завершения движения предмета.";
                return false;
            }

            carryOriginalParent = transform.parent;
            carryOriginalScale = transform.localScale;
            carryOriginalRotation = transform.rotation;
            carryColliders = GetComponentsInChildren<Collider>(true);
            carryColliderStates = new bool[carryColliders.Length];
            for (int i = 0; i < carryColliders.Length; i++)
            {
                carryColliderStates[i] = carryColliders[i] != null && carryColliders[i].enabled;
                if (carryColliders[i] != null) carryColliders[i].enabled = false;
            }

            transform.SetParent(carryAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            Vector3 parentScale = carryAnchor.lossyScale;
            transform.localScale = new Vector3(
                carryOriginalScale.x / Mathf.Max(.001f, parentScale.x),
                carryOriginalScale.y / Mathf.Max(.001f, parentScale.y),
                carryOriginalScale.z / Mathf.Max(.001f, parentScale.z));
            isCarried = true;
            message = displayName + " взят. Наведи камеру на полку, тележку или другую поверхность и нажми «ПОЛОЖИТЬ ПРЕДМЕТ».";
            return true;
        }

        private bool TryPlaceOnFocusedSurface(Transform player, Camera viewCamera, out string message, out bool placedSuccessfully)
        {
            placedSuccessfully = false;
            message = requiredPlacementSurface != null
                ? "Наведи камеру точно на платформу тележки и нажми ещё раз."
                : "Наведи центр камеры на верхнюю поверхность и нажми ещё раз.";
            RaycastHit[] hits = Physics.RaycastAll(viewCamera.transform.position,
                viewCamera.transform.forward, PlacementDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            RaycastHit bestHit = new RaycastHit();
            bool found = false;
            float nearest = PlacementDistance;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider hitCollider = hits[i].collider;
                if (hitCollider == null || hits[i].distance >= nearest) continue;
                if (requiredPlacementSurface != null && hitCollider != requiredPlacementSurface) continue;
                Transform hitTransform = hitCollider.transform;
                if (hitTransform == transform || hitTransform.IsChildOf(transform)) continue;
                if (hitTransform == player || hitTransform.IsChildOf(player)) continue;
                if (hitCollider.GetComponentInParent<WorkplacePropInteractable>() != null) continue;
                if (hitCollider.GetComponentInParent<WorkplaceNpcController>() != null) continue;
                if (hits[i].normal.y < .45f) continue;
                if (Vector3.Distance(player.position, hits[i].point) > PlacementDistance) continue;
                bestHit = hits[i];
                nearest = hits[i].distance;
                found = true;
            }

            if (!found)
            {
                message = requiredPlacementSurface != null
                    ? "Это не зона погрузки. Наведи камеру на платформу тележки."
                    : "Не вижу подходящую поверхность. Наведи камеру на пол, стол или платформу тележки.";
                return false;
            }

            Vector3 placedPosition;
            if (requiredPlacementSurface != null)
            {
                Bounds platform = requiredPlacementSurface.bounds;
                Vector3 extents = visual != null ? visual.bounds.extents : new Vector3(.2f, .2f, .2f);
                float minX = platform.min.x + extents.x;
                float maxX = platform.max.x - extents.x;
                float minZ = platform.min.z + extents.z;
                float maxZ = platform.max.z - extents.z;
                float placeX = minX <= maxX ? Mathf.Clamp(bestHit.point.x, minX, maxX) : platform.center.x;
                float placeZ = minZ <= maxZ ? Mathf.Clamp(bestHit.point.z, minZ, maxZ) : platform.center.z;
                placedPosition = new Vector3(placeX, platform.max.y + extents.y + .012f, placeZ);
            }
            else
            {
                float verticalExtent = .22f;
                if (visual != null)
                {
                    Bounds bounds = visual.bounds;
                    Vector3 extents = bounds.extents;
                    verticalExtent = Mathf.Abs(bestHit.normal.x) * extents.x +
                        Mathf.Abs(bestHit.normal.y) * extents.y +
                        Mathf.Abs(bestHit.normal.z) * extents.z;
                }
                placedPosition = bestHit.point + bestHit.normal * (verticalExtent + .025f);
            }
            transform.SetParent(carryOriginalParent, false);
            transform.localScale = carryOriginalScale;
            transform.SetPositionAndRotation(placedPosition, carryOriginalRotation);
            RestoreCarryColliders();
            isCarried = false;
            carryOriginalParent = null;
            placedSuccessfully = true;
            message = requiredPlacementSurface != null
                ? displayName + " правильно размещён на платформе тележки."
                : displayName + " размещён на поверхности.";
            return true;
        }

        public void CancelCarry()
        {
            if (!isCarried) return;
            transform.SetParent(homeParent, false);
            transform.localPosition = homePosition;
            transform.localRotation = homeRotation;
            transform.localScale = homeScale;
            RestoreCarryColliders();
            isCarried = false;
            carryOriginalParent = null;
        }

        private void RestoreCarryColliders()
        {
            if (carryColliders == null || carryColliderStates == null) return;
            for (int i = 0; i < carryColliders.Length; i++)
                if (carryColliders[i] != null)
                    carryColliders[i].enabled = carryColliderStates[i];
            carryColliders = null;
            carryColliderStates = null;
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
                    message = "Возьми предмет кнопкой взаимодействия, затем наведи камеру на поверхность для размещения.";
                    return false;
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

            if (!moving || isCarried) return;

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