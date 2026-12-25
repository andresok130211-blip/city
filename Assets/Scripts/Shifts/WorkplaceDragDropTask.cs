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
        private readonly List<int> expectedTargetIndices = new List<int>();
        private readonly List<Renderer> targetRenderers = new List<Renderer>();
        private readonly HashSet<int> completedItems = new HashSet<int>();
        private readonly HashSet<int> occupiedTargetIndices = new HashSet<int>();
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
            int[] targetMap;
            if (!GetTaskContent(taskType, out itemLabels, out zoneLabels, out targetMap)) return false;
            if (itemLabels == null || zoneLabels == null || targetMap == null ||
                itemLabels.Length == 0 || itemLabels.Length != targetMap.Length ||
                zoneLabels.Length != itemLabels.Length) return false;
            HashSet<int> uniqueTargets = new HashSet<int>();
            for (int i = 0; i < targetMap.Length; i++)
                if (targetMap[i] < 0 || targetMap[i] >= zoneLabels.Length || !uniqueTargets.Add(targetMap[i]))
                    return false;

            taskCamera = camera;
            completedCallback = onCompleted;
            taskRoot = new GameObject("3D-перетаскивание — " + taskType).transform;
            taskRoot.SetParent(parent, false);

            for (int i = 0; i < itemLabels.Length; i++)
            {
                float x = -2.5f + i * 2.5f;
                Vector3 start = new Vector3(x, .62f, -4.2f);
                Vector3 target = new Vector3(x, .12f, -3.0f);
                startPositions.Add(taskRoot.TransformPoint(start));
                targetPositions.Add(taskRoot.TransformPoint(target));
                expectedTargetIndices.Add(targetMap[i]);
                CreateItem(i, itemLabels[i], start, taskType);
                CreateTarget(i, zoneLabels[i], target);
            }

            taskCamera.transform.LookAt(taskRoot.TransformPoint(new Vector3(0f, .8f, -3.6f)));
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
            expectedTargetIndices.Clear();
            targetRenderers.Clear();
            completedItems.Clear();
            occupiedTargetIndices.Clear();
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

            int nearestTarget = -1;
            float nearestDistance = float.MaxValue;
            for (int targetIndex = 0; targetIndex < targetPositions.Count; targetIndex++)
            {
                Vector3 delta = draggedItem.position - targetPositions[targetIndex];
                float distance = new Vector2(delta.x, delta.z).magnitude;
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearestTarget = targetIndex;
                }
            }

            bool correctTarget = nearestTarget >= 0 &&
                nearestDistance <= 1.1f &&
                expectedTargetIndices[draggedIndex] == nearestTarget &&
                !occupiedTargetIndices.Contains(nearestTarget);

            if (correctTarget)
            {
                draggedItem.position = targetPositions[nearestTarget] + Vector3.up * .5f;
                Collider itemCollider = draggedItem.GetComponent<Collider>();
                if (itemCollider != null) itemCollider.enabled = false;
                completedItems.Add(draggedIndex);
                occupiedTargetIndices.Add(nearestTarget);
                SetTargetCompleted(nearestTarget);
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

        private void CreateItem(int index, string caption, Vector3 position, string taskType)
        {
            PrimitiveType shape = GetItemShape(taskType, index);
            GameObject item = GameObject.CreatePrimitive(shape);
            item.name = "Перетаскиваемый предмет " + (index + 1);
            item.transform.SetParent(taskRoot, false);
            item.transform.localPosition = position;
            item.transform.localScale = shape == PrimitiveType.Cylinder
                ? new Vector3(.58f, .52f, .58f)
                : (shape == PrimitiveType.Sphere
                    ? new Vector3(.78f, .78f, .78f)
                    : new Vector3(.9f, .9f, .9f));
            ApplyColor(item, GetItemColor(index));
            Collider collider = item.GetComponent<Collider>();
            if (collider != null) itemIndices[collider] = index;
            items.Add(item.transform);
            CreateLabel(item.transform, caption, new Vector3(0f, .58f, -.47f), 23);
        }

        private PrimitiveType GetItemShape(string taskType, int index)
        {
            if (taskType == "sample_label" || taskType == "lab_sequence")
                return PrimitiveType.Cylinder;
            if (taskType == "species_sort" || taskType == "habitat_match")
                return PrimitiveType.Sphere;
            if (taskType == "shot_selection" && index == 1)
                return PrimitiveType.Sphere;
            if (taskType == "audio_sync")
                return PrimitiveType.Cylinder;
            return PrimitiveType.Cube;
        }

        private void SetTargetCompleted(int targetIndex)
        {
            if (targetIndex < 0 || targetIndex >= targetRenderers.Count) return;
            Renderer targetRenderer = targetRenderers[targetIndex];
            if (targetRenderer == null) return;
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            targetRenderer.GetPropertyBlock(block);
            Color completedColor = new Color(.15f, .62f, .39f);
            block.SetColor("_BaseColor", completedColor);
            block.SetColor("_Color", completedColor);
            targetRenderer.SetPropertyBlock(block);
        }

        private void CreateTarget(int index, string caption, Vector3 position)
        {
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = "Целевая зона " + (index + 1);
            target.transform.SetParent(taskRoot, false);
            target.transform.localPosition = position;
            target.transform.localScale = new Vector3(1.65f, .16f, 1.15f);
            ApplyColor(target, new Color(.16f, .27f, .33f));
            targetRenderers.Add(target.GetComponent<Renderer>());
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

        private bool GetTaskContent(string taskType, out string[] itemLabels,
            out string[] zoneLabels, out int[] targetMap)
        {
            switch (taskType)
            {
                case "parcel_sort":
                    itemLabels = new[] { "СЕВЕР", "ВОСТОК", "ЗАПАД" };
                    zoneLabels = new[] { "ЗОНА СЕВЕР", "ЗОНА ВОСТОК", "ЗОНА ЗАПАД" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "safe_circuit_assembly":
                    itemLabels = new[] { "МОДУЛЬ A", "РОМБ ◇", "МОДУЛЬ B" };
                    zoneLabels = new[] { "СЛОТ A", "СЛОТ ◇", "СЛОТ B" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "recipe_sequence":
                    itemLabels = new[] { "ЧАШКА", "ОСНОВА", "СМЕШАТЬ" };
                    zoneLabels = new[] { "ШАГ 1", "ШАГ 2", "ШАГ 3" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "flowchart_build":
                    itemLabels = new[] { "СТАРТ", "УСЛОВИЕ", "ФИНИШ" };
                    zoneLabels = new[] { "ПОЗИЦИЯ 1", "ПОЗИЦИЯ 2", "ПОЗИЦИЯ 3" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "load_cart":
                    itemLabels = new[] { "ПОСЫЛКА 1", "ПОСЫЛКА 2", "ПОСЫЛКА 3" };
                    zoneLabels = new[] { "МЕСТО 1", "МЕСТО 2", "МЕСТО 3" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "sample_label":
                    itemLabels = new[] { "ПРОБА C-3", "ПРОБА A-1", "ПРОБА B-2" };
                    zoneLabels = new[] { "СТЕЛЛАЖ A", "СТЕЛЛАЖ B", "СТЕЛЛАЖ C" };
                    targetMap = new[] { 2, 0, 1 };
                    return true;
                case "lab_sequence":
                    itemLabels = new[] { "ЗАПИСЬ", "СВЕРКА", "ИНСТРУКЦИЯ" };
                    zoneLabels = new[] { "ШАГ 1", "ШАГ 2", "ШАГ 3" };
                    targetMap = new[] { 2, 1, 0 };
                    return true;
                case "quality_control":
                    itemLabels = new[] { "ПОЛЕ СТАТУС", "ПОЛЕ КОД", "ПОЛЕ ДАТА" };
                    zoneLabels = new[] { "КОД", "ДАТА", "СТАТУС" };
                    targetMap = new[] { 2, 0, 1 };
                    return true;
                case "species_sort":
                    itemLabels = new[] { "МХИ", "ЗЛАКИ", "ПАПОРОТНИКИ" };
                    zoneLabels = new[] { "ТЕНЬ ЛЕСА", "СОЛНЕЧНАЯ ПОЛЯНА", "ВЛАЖНОЕ МЕСТО" };
                    targetMap = new[] { 2, 1, 0 };
                    return true;
                case "habitat_match":
                    itemLabels = new[] { "ЛЯГУШКА", "ЯЩЕРИЦА", "ФОРЕЛЬ" };
                    zoneLabels = new[] { "РЕКА", "СУХАЯ СКАЛА", "БОЛОТО" };
                    targetMap = new[] { 2, 1, 0 };
                    return true;
                case "field_log":
                    itemLabels = new[] { "ПРИЗНАКИ", "ДАТА", "МЕСТО" };
                    zoneLabels = new[] { "ДАТА", "МЕСТО", "НАБЛЮДЕНИЯ" };
                    targetMap = new[] { 2, 0, 1 };
                    return true;
                case "clip_order":
                    itemLabels = new[] { "ФИНАЛ", "ВСТУПЛЕНИЕ", "ОСНОВНАЯ СЦЕНА" };
                    zoneLabels = new[] { "ШАГ 1", "ШАГ 2", "ШАГ 3" };
                    targetMap = new[] { 2, 0, 1 };
                    return true;
                case "audio_sync":
                    itemLabels = new[] { "ЗВУК РЕЧИ", "ЭФФЕКТ", "МУЗЫКА" };
                    zoneLabels = new[] { "ГОЛОС", "ЭФФЕКТЫ", "МУЗЫКА" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "layout_design":
                    itemLabels = new[] { "ЗАГОЛОВОК", "ТЕКСТ", "ИЛЛЮСТРАЦИЯ" };
                    zoneLabels = new[] { "ВЕРХНИЙ БЛОК", "НИЖНИЙ ТЕКСТ", "ЦЕНТРАЛЬНЫЙ ВИЗУАЛ" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "composition":
                    itemLabels = new[] { "ОБЪЕКТ", "СВЕТ", "ФОН" };
                    zoneLabels = new[] { "ЦЕНТР КАДРА", "ЗОНА СВЕТА", "ЗАДНИЙ ПЛАН" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                case "shot_selection":
                    itemLabels = new[] { "РЕЗКИЙ КАДР", "ТЁМНЫЙ КАДР", "ОБРЕЗАННЫЙ КАДР" };
                    zoneLabels = new[] { "ВЫБРАТЬ", "ПЕРЕДЕЛАТЬ", "НЕ ИСПОЛЬЗОВАТЬ" };
                    targetMap = new[] { 0, 1, 2 };
                    return true;
                default:
                    itemLabels = null;
                    zoneLabels = null;
                    targetMap = null;
                    return false;
            }
        }

        private void OnDestroy()
        {
            Stop();
        }
    }
}
