using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FirstDay.Shifts
{
    /// <summary>
    /// Универсальная безопасная 3D-механика перетаскивания учебных предметов в целевые зоны.
    /// Использует Input System Pointer, поэтому работает с мышью и сенсорным указателем.
    /// </summary>
    public sealed class WorkplaceDragDropTask : MonoBehaviour
    {
        public event Action MistakeRecorded;

        private Transform taskRoot;
        private Camera taskCamera;
        private readonly List<Material> ownedMaterials = new List<Material>();
        private readonly Dictionary<Collider, int> itemIndices = new Dictionary<Collider, int>();
        private readonly List<Transform> items = new List<Transform>();
        private readonly List<Vector3> startPositions = new List<Vector3>();
        private readonly List<Vector3> targetPositions = new List<Vector3>();
        private readonly HashSet<int> completedItems = new HashSet<int>();
        private Transform draggedItem;
        private int draggedIndex = -1;
        private Plane dragPlane;
        private Action completedCallback;
        private bool running;

        public bool IsRunning => running;

        public bool Begin(Transform parent, Camera camera, string taskType, Action onCompleted)
        {
            Stop();
            if (parent == null || camera == null) return false;

            string[] itemLabels;
            string[] zoneLabels;
            if (!GetTaskContent(taskType, out itemLabels, out zoneLabels)) return false;

            taskCamera = camera;
            completedCallback = onCompleted;
            taskRoot = new GameObject("3D-перетаскивание — " + taskType).transform;
            taskRoot.SetParent(parent, false);

            for (int i = 0; i < itemLabels.Length; i++)
            {
                float x = -2.5f + i * 2.5f;
                Vector3 start = new Vector3(x, .62f, -4.2f);
                Vector3 target = new Vector3(x, .12f, -3.0f);
                startPositions.Add(start);
                targetPositions.Add(target);
                CreateItem(i, itemLabels[i], start);
                CreateTarget(i, zoneLabels[i], target);
            }

            taskCamera.transform.LookAt(new Vector3(0f, .8f, -3.6f));
            running = true;
            return true;
        }

        public void Stop()
        {
            running = false;
            draggedItem = null;
            draggedIndex = -1;
            completedCallback = null;
            itemIndices.Clear();
            items.Clear();
            startPositions.Clear();
            targetPositions.Clear();
            completedItems.Clear();
            if (taskRoot != null) Destroy(taskRoot.gameObject);
            taskRoot = null;
            taskCamera = null;
            for (int i = 0; i < ownedMaterials.Count; i++)
                if (ownedMaterials[i] != null) Destroy(ownedMaterials[i]);
            ownedMaterials.Clear();
        }

        private void Update()
        {
            if (!running || taskCamera == null) return;
            Pointer pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 screenPosition = pointer.position.ReadValue();
            if (pointer.press.wasPressedThisFrame)
                TryBeginDrag(screenPosition);

            if (draggedItem != null && pointer.press.isPressed)
                UpdateDrag(screenPosition);

            if (draggedItem != null && pointer.press.wasReleasedThisFrame)
                FinishDrag();
        }

        private void TryBeginDrag(Vector2 screenPosition)
        {
            Ray ray = taskCamera.ScreenPointToRay(screenPosition);
            RaycastHit hit;
            if (!Physics.Raycast(ray, out hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return;

            int index;
            if (!itemIndices.TryGetValue(hit.collider, out index) || completedItems.Contains(index))
                return;

            draggedIndex = index;
            draggedItem = items[index];
            dragPlane = new Plane(Vector3.up, new Vector3(0f, startPositions[index].y, 0f));
            UpdateDrag(screenPosition);
        }

        private void UpdateDrag(Vector2 screenPosition)
        {
            Ray ray = taskCamera.ScreenPointToRay(screenPosition);
            float distance;
            if (dragPlane.Raycast(ray, out distance))
                draggedItem.position = ray.GetPoint(distance);
        }

        private void FinishDrag()
        {
            if (draggedIndex < 0 || draggedItem == null) return;

            Vector3 delta = draggedItem.position - targetPositions[draggedIndex];
            float horizontalDistance = new Vector2(delta.x, delta.z).magnitude;
            if (horizontalDistance <= 1.05f)
            {
                draggedItem.position = targetPositions[draggedIndex] + Vector3.up * .5f;
                Collider itemCollider = draggedItem.GetComponent<Collider>();
                if (itemCollider != null) itemCollider.enabled = false;
                completedItems.Add(draggedIndex);
                if (completedItems.Count == items.Count)
                {
                    running = false;
                    Action callback = completedCallback;
                    completedCallback = null;
                    if (callback != null) callback();
                }
            }
            else
            {
                draggedItem.position = startPositions[draggedIndex];
                MistakeRecorded?.Invoke();
            }

            draggedItem = null;
            draggedIndex = -1;
        }

        private void CreateItem(int index, string caption, Vector3 position)
        {
            GameObject item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = "Перетаскиваемый предмет " + (index + 1);
            item.transform.SetParent(taskRoot, false);
            item.transform.localPosition = position;
            item.transform.localScale = new Vector3(.9f, .9f, .9f);
            ApplyColor(item, GetItemColor(index));
            Collider collider = item.GetComponent<Collider>();
            if (collider != null) itemIndices[collider] = index;
            items.Add(item.transform);
            CreateLabel(item.transform, caption, new Vector3(0f, .58f, -.47f), 23);
        }

        private void CreateTarget(int index, string caption, Vector3 position)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "Целевая зона " + (index + 1);
            target.transform.SetParent(taskRoot, false);
            target.transform.localPosition = position;
            target.transform.localScale = new Vector3(1.65f, .16f, 1.15f);
            ApplyColor(target, new Color(.16f, .27f, .33f));
            CreateLabel(target.transform, caption, new Vector3(0f, .75f, -.62f), 22);
        }

        private void CreateLabel(Transform parent, string caption, Vector3 localPosition, int fontSize)
        {
            GameObject labelObject = new GameObject("Подпись");
            labelObject.transform.SetParent(parent, false);
            labelObject.transform.localPosition = localPosition;
            labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = caption;
            label.fontSize = fontSize;
            label.characterSize = .035f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
        }

        private void ApplyColor(GameObject target, Color color)
        {
            Renderer renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) return;
            Material material = new Material(shader);
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
            material.enableInstancing = true;
            renderer.sharedMaterial = material;
            ownedMaterials.Add(material);
        }

        private Color GetItemColor(int index)
        {
            Color[] colors =
            {
                new Color(.82f, .49f, .28f),
                new Color(.25f, .62f, .76f),
                new Color(.75f, .69f, .38f)
            };
            return colors[index % colors.Length];
        }

        private bool GetTaskContent(string taskType, out string[] itemLabels, out string[] zoneLabels)
        {
            switch (taskType)
            {
                case "parcel_sort":
                    itemLabels = new[] { "СЕВЕР", "ВОСТОК", "ЗАПАД" };
                    zoneLabels = new[] { "ЗОНА СЕВЕР", "ЗОНА ВОСТОК", "ЗОНА ЗАПАД" };
                    return true;
                case "safe_circuit_assembly":
                    itemLabels = new[] { "МОДУЛЬ A", "РОМБ ◇", "МОДУЛЬ B" };
                    zoneLabels = new[] { "СЛОТ A", "СЛОТ ◇", "СЛОТ B" };
                    return true;
                case "recipe_sequence":
                    itemLabels = new[] { "ЧАШКА", "ОСНОВА", "СМЕШАТЬ" };
                    zoneLabels = new[] { "ШАГ 1", "ШАГ 2", "ШАГ 3" };
                    return true;
                case "flowchart_build":
                    itemLabels = new[] { "СТАРТ", "УСЛОВИЕ", "ФИНИШ" };
                    zoneLabels = new[] { "ПОЗИЦИЯ 1", "ПОЗИЦИЯ 2", "ПОЗИЦИЯ 3" };
                    return true;
                case "load_cart":
                    itemLabels = new[] { "ПОСЫЛКА 1", "ПОСЫЛКА 2", "ПОСЫЛКА 3" };
                    zoneLabels = new[] { "МЕСТО 1", "МЕСТО 2", "МЕСТО 3" };
                    return true;
                default:
                    itemLabels = null;
                    zoneLabels = null;
                    return false;
            }
        }

        private void OnDestroy()
        {
            Stop();
        }
    }
}
