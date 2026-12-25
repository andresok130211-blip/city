using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace FirstDay.Shifts
{
    /// <summary>Лёгкие 3D-блок-ауты рабочих мест для учебного центра.</summary>
    public sealed class ProfessionWorkspaceBuilder : MonoBehaviour
    {
        private Transform workspaceRoot;
        private Camera workspaceCamera;
        private Transform carryAnchor;
        private WorkplacePropInteractable carriedProp;
        private WorkplaceInteractionTarget interactionTarget;
        private WorkplaceActionTarget currentActionTarget;
        private WorkplaceDragDropTask dragDropTask;
        private readonly Dictionary<string, WorkplaceInteractionTarget> taskStations = new Dictionary<string, WorkplaceInteractionTarget>();
        private readonly Dictionary<int, Material> materials = new Dictionary<int, Material>();
        private readonly List<WorkplaceNpcController> baristaQueue = new List<WorkplaceNpcController>();
        private Transform coffeeMachineLever;
        private Renderer coffeeMachineIndicator;
        private GameObject preparedDrinkCup;
        private bool coffeeMachineBusy;
        private string activeProfessionId;

        public event System.Action DragDropMistake;
        public event System.Action CarryPlacementCompleted;

        private void ForwardDragDropMistake()
        {
            DragDropMistake?.Invoke();
        }

        private void Awake()
        {
            CreateCameraAndLight();
        }

        public void Build(string professionId)
        {
            StopAllCoroutines();
            activeProfessionId = professionId;
            if (preparedDrinkCup != null) Destroy(preparedDrinkCup);
            if (carriedProp != null) carriedProp.CancelCarry();
            carriedProp = null;
            preparedDrinkCup = null;
            coffeeMachineBusy = false;
            coffeeMachineLever = null;
            coffeeMachineIndicator = null;
            StopDragDropTask();
            baristaQueue.Clear();
            if (workspaceRoot != null) Destroy(workspaceRoot.gameObject);
            workspaceRoot = new GameObject("3D рабочее место — " + professionId).transform;
            BuildRoomShell();

            switch (professionId)
            {
                case "programmer": BuildProgrammerWorkplace(); break;
                case "electrician": BuildElectricianWorkplace(); break;
                case "logistician": BuildLogisticianWorkplace(); break;
                case "barista": BuildBaristaWorkplace(); break;
                case "nurse": BuildNurseWorkplace(); break;
                case "architect": BuildArchitectWorkplace(); break;
                case "pharmacist": BuildPharmacistWorkplace(); break;
                case "chef": BuildChefWorkplace(); break;
                case "photographer": BuildPhotographerWorkplace(); break;
                case "accountant": BuildAccountantWorkplace(); break;
                case "graphic_designer": BuildGraphicDesignerWorkplace(); break;
                case "lab_technician": BuildLabTechnicianWorkplace(); break;
                case "biologist": BuildBiologistWorkplace(); break;
                case "video_editor": BuildVideoEditorWorkplace(); break;
                default: BuildTrainingCenter(); break;
            }

            taskStations.Clear();
            interactionTarget = null;
            currentActionTarget = null;
            if (professionId != "training_hub")
                CreateTaskStations(professionId);
            if (professionId != "training_hub")
                SpawnWorkplaceNpcs(professionId);
        }

        public void SetTaskTarget(string taskType)
        {
            StopDragDropTask();
            interactionTarget = null;
            currentActionTarget = null;
            foreach (KeyValuePair<string, WorkplaceInteractionTarget> item in taskStations)
                if (item.Value != null) item.Value.gameObject.SetActive(item.Key == taskType);

            WorkplaceInteractionTarget station;
            if (!taskStations.TryGetValue(taskType, out station) || station == null) return;
            interactionTarget = station;
            currentActionTarget = station.GetComponentInChildren<WorkplaceActionTarget>(true);
            // Камеру больше не переводим автоматически: игрок сам подходит к станции и наводится на неё.
        }

        public bool TryGetNearbyNpc(Transform player, out WorkplaceNpcController nearestNpc)
        {
            nearestNpc = null;
            if (workspaceRoot == null || player == null) return false;
            WorkplaceNpcController[] npcs = workspaceRoot.GetComponentsInChildren<WorkplaceNpcController>(true);
            float bestDistance = 3.2f;
            for (int i = 0; i < npcs.Length; i++)
            {
                if (npcs[i] == null) continue;
                float distance = Vector3.Distance(player.position, npcs[i].transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    nearestNpc = npcs[i];
                }
            }
            return nearestNpc != null;
        }

        public void NotifyNpcShiftProgress(bool completed, string taskTitle)
        {
            if (workspaceRoot == null) return;
            WorkplaceNpcController[] npcs = workspaceRoot.GetComponentsInChildren<WorkplaceNpcController>(true);
            for (int i = 0; i < npcs.Length; i++)
                if (npcs[i] != null) npcs[i].NotifyShiftProgress(completed, taskTitle);
        }

        public void UpdateNpcShiftProgress(int completedSteps, int totalSteps, string nextTask)
        {
            if (workspaceRoot == null) return;
            WorkplaceNpcController[] npcs = workspaceRoot.GetComponentsInChildren<WorkplaceNpcController>(true);
            for (int i = 0; i < npcs.Length; i++)
                if (npcs[i] != null) npcs[i].SetShiftProgress(completedSteps, totalSteps, nextTask);
        }

        public string GetCurrentCustomerOrder()
        {
            return baristaQueue.Count > 0 && baristaQueue[0] != null
                ? baristaQueue[0].CurrentCustomerOrder : string.Empty;
        }

        public bool ServeCurrentCustomer()
        {
            if (baristaQueue.Count == 0 || baristaQueue[0] == null) return false;
            WorkplaceNpcController served = baristaQueue[0];
            if (preparedDrinkCup != null)
            {
                GameObject cupToDeliver = preparedDrinkCup;
                preparedDrinkCup = null;
                StartCoroutine(DeliverPreparedCup(cupToDeliver, served.transform));
            }
            else if (coffeeMachineBusy)
                StartCoroutine(DeliverCupWhenReady(served.transform));
            served.MarkOrderServed();
            baristaQueue.RemoveAt(0);
            Vector3[] queueSlots =
            {
                new Vector3(0f, 0f, -2.2f),
                new Vector3(-.85f, 0f, -2.85f),
                new Vector3(-1.7f, 0f, -3.5f)
            };
            for (int i = 0; i < baristaQueue.Count; i++)
                if (baristaQueue[i] != null)
                    baristaQueue[i].SetQueueSlot(i, queueSlots[Mathf.Min(i, queueSlots.Length - 1)]);
            return true;
        }


        public void PrepareCurrentDrink(string order)
        {
            if (coffeeMachineBusy || workspaceRoot == null) return;
            if (preparedDrinkCup != null) Destroy(preparedDrinkCup);
            StartCoroutine(AnimateDrinkPreparation(string.IsNullOrEmpty(order) ? "напиток" : order));
        }

        private IEnumerator AnimateDrinkPreparation(string order)
        {
            coffeeMachineBusy = true;
            SetMachineIndicator(new Color(1f, .68f, .22f));
            Quaternion leverStart = coffeeMachineLever != null ? coffeeMachineLever.localRotation : Quaternion.identity;
            if (coffeeMachineLever != null)
                coffeeMachineLever.localRotation = Quaternion.Euler(-38f, 0f, 0f);
            yield return new WaitForSeconds(.65f);

            if (activeProfessionId == "chef")
            {
                GameObject plate = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                plate.name = "Учебная подача — " + order;
                plate.transform.SetParent(workspaceRoot, false);
                plate.transform.localPosition = new Vector3(-1.8f, .62f, .1f);
                plate.transform.localScale = new Vector3(.62f, .07f, .62f);
                ApplyMaterial(plate, new Color(.91f, .92f, .88f));
                GameObject meal = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                meal.name = "Условное блюдо — муляж";
                meal.transform.SetParent(plate.transform, false);
                meal.transform.localPosition = new Vector3(0f, .9f, 0f);
                meal.transform.localScale = new Vector3(.72f, .18f, .72f);
                ApplyMaterial(meal, new Color(.58f, .36f, .2f));
                for (int i = 0; i < 3; i++)
                {
                    GameObject garnish = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    garnish.name = "Декор блюда " + i;
                    garnish.transform.SetParent(plate.transform, false);
                    garnish.transform.localPosition = new Vector3(-.22f + i * .22f, 1.05f, .08f);
                    garnish.transform.localScale = Vector3.one * .12f;
                    ApplyMaterial(garnish, new Color(.35f, .62f, .3f));
                }
                Vector3 plateStart = plate.transform.localPosition;
                Vector3 plateFinish = new Vector3(.25f, 1.08f, .45f);
                float plateTime = 0f;
                while (plateTime < .9f)
                {
                    plateTime += Time.deltaTime;
                    float blend = Mathf.Clamp01(plateTime / .9f);
                    plate.transform.localPosition = Vector3.Lerp(plateStart, plateFinish, blend * blend * (3f - 2f * blend));
                    yield return null;
                }
                plate.transform.localPosition = plateFinish;
                preparedDrinkCup = plate;
                if (coffeeMachineLever != null) coffeeMachineLever.localRotation = leverStart;
                SetMachineIndicator(new Color(.28f, .82f, .55f));
                coffeeMachineBusy = false;
                yield break;
            }

            Color drinkColor = order.Contains("чай") ? new Color(.65f, .42f, .16f) :
                (order.Contains("какао") ? new Color(.3f, .16f, .1f) : new Color(.48f, .27f, .16f));
            GameObject cup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cup.name = "Приготовленный напиток — " + order;
            cup.transform.SetParent(workspaceRoot, false);
            cup.transform.localPosition = new Vector3(-1.8f, .62f, .1f);
            cup.transform.localScale = new Vector3(.2f, .24f, .2f);
            ApplyMaterial(cup, new Color(.94f, .95f, .92f));
            GameObject drink = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drink.name = "Напиток в чашке";
            drink.transform.SetParent(cup.transform, false);
            drink.transform.localPosition = new Vector3(0f, .78f, 0f);
            drink.transform.localScale = new Vector3(.78f, .035f, .78f);
            ApplyMaterial(drink, drinkColor);
            GameObject saucer = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            saucer.name = "Блюдце приготовленного напитка";
            saucer.transform.SetParent(cup.transform, false);
            saucer.transform.localPosition = new Vector3(0f, -.82f, 0f);
            saucer.transform.localScale = new Vector3(1.45f, .08f, 1.45f);
            ApplyMaterial(saucer, new Color(.78f, .82f, .84f));

            Vector3 start = cup.transform.localPosition;
            Vector3 finish = new Vector3(.35f, 1.12f, .5f);
            float elapsed = 0f;
            while (elapsed < .9f)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / .9f);
                cup.transform.localPosition = Vector3.Lerp(start, finish, t * t * (3f - 2f * t));
                yield return null;
            }
            cup.transform.localPosition = finish;
            preparedDrinkCup = cup;
            if (coffeeMachineLever != null) coffeeMachineLever.localRotation = leverStart;
            SetMachineIndicator(new Color(.28f, .82f, .55f));
            coffeeMachineBusy = false;
        }

        private IEnumerator DeliverCupWhenReady(Transform customer)
        {
            while (coffeeMachineBusy && preparedDrinkCup == null)
                yield return null;
            if (preparedDrinkCup == null) yield break;
            GameObject cup = preparedDrinkCup;
            preparedDrinkCup = null;
            yield return StartCoroutine(DeliverPreparedCup(cup, customer));
        }

        private IEnumerator DeliverPreparedCup(GameObject cup, Transform customer)
        {
            if (cup == null) yield break;
            Vector3 start = cup.transform.position;
            Vector3 finish = customer != null ? customer.position + Vector3.up * 1.05f : workspaceRoot.TransformPoint(new Vector3(0f, 1.1f, -1.6f));
            float elapsed = 0f;
            while (elapsed < .85f && cup != null)
            {
                elapsed += Time.deltaTime;
                cup.transform.position = Vector3.Lerp(start, finish, Mathf.Clamp01(elapsed / .85f));
                yield return null;
            }
            if (cup != null) Destroy(cup);
        }

        private void SetMachineIndicator(Color color)
        {
            if (coffeeMachineIndicator == null) return;
            Material material = coffeeMachineIndicator.material;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            else material.color = color;
        }

        public Camera WorkspaceCamera => workspaceCamera;
        public bool IsCarryingObject => carriedProp != null && carriedProp.IsCarried;
        public string GetCurrentActionLabel()
        {
            return currentActionTarget == null ? "ИСПОЛЬЗОВАТЬ ОБЪЕКТ" : currentActionTarget.ActionLabel;
        }

        public bool BeginDragDropTask(string taskType, System.Action onCompleted)
        {
            if (workspaceRoot == null || workspaceCamera == null) return false;

            foreach (KeyValuePair<string, WorkplaceInteractionTarget> item in taskStations)
                if (item.Value != null) item.Value.gameObject.SetActive(false);
            interactionTarget = null;

            if (dragDropTask == null) dragDropTask = GetComponent<WorkplaceDragDropTask>();
            if (dragDropTask == null) dragDropTask = gameObject.AddComponent<WorkplaceDragDropTask>();
            dragDropTask.MistakeRecorded -= ForwardDragDropMistake;
            dragDropTask.MistakeRecorded += ForwardDragDropMistake;
            return dragDropTask.Begin(workspaceRoot, workspaceCamera, taskType, onCompleted);
        }

        public void StopDragDropTask()
        {
            if (dragDropTask != null) dragDropTask.Stop();
        }

        public bool TryInteract(string taskType, Transform player)
        {
            if (workspaceCamera == null || interactionTarget == null || player == null ||
                !interactionTarget.Matches(taskType)) return false;

            RaycastHit hit;
            if (!TryGetFocusedHit(player, 30f, out hit)) return false;

            WorkplaceInteractionTarget target = hit.collider.GetComponentInParent<WorkplaceInteractionTarget>();
            if (target == null || target != interactionTarget || !target.Matches(taskType))
                return false;

            return Vector3.Distance(player.position, target.transform.position) <= 3.5f;
        }

        private bool TryGetFocusedHit(Transform player, float maxDistance, out RaycastHit selectedHit)
        {
            selectedHit = new RaycastHit();
            if (workspaceCamera == null || player == null) return false;
            Ray ray = workspaceCamera.ViewportPointToRay(new Vector3(.5f, .5f, 0f));
            RaycastHit[] hits = Physics.RaycastAll(ray, maxDistance,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float nearest = maxDistance;
            bool found = false;
            for (int i = 0; i < hits.Length; i++)
            {
                Collider candidate = hits[i].collider;
                if (candidate == null || hits[i].distance >= nearest) continue;
                Transform candidateTransform = candidate.transform;
                if (candidateTransform == player || candidateTransform.IsChildOf(player)) continue;
                selectedHit = hits[i];
                nearest = hits[i].distance;
                found = true;
            }
            return found;
        }

        public bool TryUseFocusedProp(Transform player, out string message)
        {
            message = "Наведи центр камеры на интерактивный предмет.";
            if (workspaceCamera == null || player == null) return false;

            if (carriedProp != null && carriedProp.IsCarried)
            {
                bool placed;
                carriedProp.TryCarryOrPlace(player, workspaceCamera, carryAnchor, out message, out placed);
                if (!carriedProp.IsCarried) carriedProp = null;
                if (placed) CarryPlacementCompleted?.Invoke();
                return true;
            }

            RaycastHit hit;
            if (!TryGetFocusedHit(player, 30f, out hit)) return false;
            WorkplacePropInteractable prop = hit.collider.GetComponentInParent<WorkplacePropInteractable>();
            if (prop == null) return false;

            if (prop.IsCarryable)
            {
                carriedProp = prop;
                bool placed;
                prop.TryCarryOrPlace(player, workspaceCamera, carryAnchor, out message, out placed);
                if (!prop.IsCarried) carriedProp = null;
                if (placed) CarryPlacementCompleted?.Invoke();
            }
            else
                prop.TryInteract(player, out message);
            return true;
        }

        public bool TryUseCurrentTask(string taskType, Transform player, out string message)
        {
            message = "Подойди к нужной станции и наведи на неё центр камеры.";
            if (workspaceCamera == null || currentActionTarget == null || player == null)
                return false;

            RaycastHit hit;
            if (!TryGetFocusedHit(player, 30f, out hit)) return false;

            WorkplaceActionTarget target = hit.collider.GetComponentInParent<WorkplaceActionTarget>();
            if (target == null || target != currentActionTarget)
                return false;

            if (Vector3.Distance(player.position, target.transform.position) > 3.5f)
            {
                message = "Подойди ближе к объекту — не дальше 3,5 метра.";
                return false;
            }

            return target.TryComplete(taskType, out message);
        }

        private void CreateTaskStations(string professionId)
        {
            string[] taskTypes;
            switch (professionId)
            {
                case "programmer":
                    taskTypes = new[] { "logic_debug", "flowchart_build", "test_checklist" };
                    break;
                case "electrician":
                    taskTypes = new[] { "read_diagram", "safe_circuit_assembly", "diagnostics" };
                    break;
                case "logistician":
                    taskTypes = new[] { "parcel_sort", "route_planning", "load_cart" };
                    break;
                case "barista":
                    taskTypes = new[] { "customer_dialogue", "recipe_sequence", "order_delivery" };
                    break;
                case "nurse":
                    taskTypes = new[] { "diagnostics", "read_diagram", "customer_dialogue" };
                    break;
                case "architect":
                    taskTypes = new[] { "read_diagram", "flowchart_build", "test_checklist" };
                    break;
                case "pharmacist":
                    taskTypes = new[] { "parcel_sort", "diagnostics", "test_checklist" };
                    break;
                case "chef":
                    taskTypes = new[] { "customer_dialogue", "recipe_sequence", "order_delivery" };
                    break;
                case "photographer":
                    taskTypes = new[] { "camera_setup", "composition", "shot_selection" };
                    break;
                case "accountant":
                    taskTypes = new[] { "record_check", "number_compare", "report" };
                    break;
                case "graphic_designer":
                    taskTypes = new[] { "layout_design", "color_matching", "design_review" };
                    break;
                case "lab_technician":
                    taskTypes = new[] { "sample_label", "lab_sequence", "quality_control" };
                    break;
                case "biologist":
                    taskTypes = new[] { "species_sort", "habitat_match", "field_log" };
                    break;
                case "video_editor":
                    taskTypes = new[] { "clip_order", "audio_sync", "export_review" };
                    break;
                default:
                    return;
            }

            Vector3[] positions =
            {
                new Vector3(-2.45f, 1.05f, -3.6f),
                new Vector3(0f, 1.05f, -3.6f),
                new Vector3(2.45f, 1.05f, -3.6f)
            };

            for (int i = 0; i < taskTypes.Length; i++)
            {
                string taskType = taskTypes[i];
                GameObject station = new GameObject("Станция задания — " + taskType);
                station.transform.SetParent(workspaceRoot, false);
                station.transform.localPosition = positions[i];

                Color accent = GetStationAccent(professionId, i);
                GameObject body = CreateStationPart(station.transform, "Основной корпус",
                    Vector3.zero, new Vector3(1.65f, 1.15f, .28f), accent);
                BoxCollider collider = body.AddComponent<BoxCollider>();
                collider.size = Vector3.one;
                GameObject statusLight = SpherePart(station.transform, "Индикатор состояния",
                    new Vector3(.69f, .43f, -.25f), .095f, new Color(.95f, .68f, .2f));
                WorkplaceActionTarget actionTarget = station.AddComponent<WorkplaceActionTarget>();
                actionTarget.Configure(taskType, GetTaskActionLabel(taskType),
                    GetTaskActionSuccessMessage(taskType), statusLight.GetComponent<Renderer>());

                if (professionId == "programmer")
                {
                    CreateStationPart(station.transform, "Экран монитора", new Vector3(0f, .08f, -.17f),
                        new Vector3(1.38f, .78f, .035f), new Color(.07f, .16f, .22f));
                    for (int k = 0; k < 3; k++)
                        CreateStationPart(station.transform, "Строка кода " + k,
                            new Vector3(-.38f, .24f - k * .2f, -.2f),
                            new Vector3(.72f, .035f, .018f), k == i ? new Color(.3f, .9f, .75f) : new Color(.25f, .55f, .8f));
                    CreateStationPart(station.transform, "Подставка", new Vector3(0f, -.68f, .02f),
                        new Vector3(.24f, .22f, .28f), new Color(.17f, .21f, .25f));
                }
                else if (professionId == "electrician")
                {
                    for (int k = 0; k < 4; k++)
                        CreateStationPart(station.transform, "Индикатор макета " + k,
                            new Vector3(-.55f + k * .36f, .08f, -.18f),
                            new Vector3(.17f, .17f, .06f),
                            k == i ? new Color(.25f, .9f, .63f) : new Color(.25f, .48f, .62f));
                    CreateStationPart(station.transform, "Карточка условной схемы",
                        new Vector3(0f, -.38f, -.18f), new Vector3(1.05f, .25f, .035f),
                        new Color(.82f, .88f, .89f));
                }
                else if (professionId == "logistician")
                {
                    CreateStationPart(station.transform, "Посылка",
                        new Vector3(0f, .04f, -.23f), new Vector3(.78f, .65f, .42f),
                        new Color(.72f, .48f, .27f));
                    CreateStationPart(station.transform, "Этикетка отправления",
                        new Vector3(0f, .06f, -.455f), new Vector3(.42f, .2f, .025f),
                        new Color(.94f, .91f, .8f));
                    if (i == 1)
                        CreateStationPart(station.transform, "Экран маршрута",
                            new Vector3(0f, -.43f, -.2f), new Vector3(.9f, .24f, .035f),
                            new Color(.15f, .62f, .7f));
                    else
                        CreateStationPart(station.transform, "Опорная полка",
                            new Vector3(0f, -.68f, .05f), new Vector3(1.35f, .12f, .5f),
                            new Color(.22f, .31f, .38f));
                }
                else if (professionId == "photographer")
                {
                    CreateStationPart(station.transform, "Экран настроек камеры",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .045f), new Color(.12f, .25f, .32f));
                    CreateStationPart(station.transform, "Объектив камеры",
                        new Vector3(0f, -.48f, -.28f), new Vector3(.48f, .32f, .36f), new Color(.09f, .16f, .22f));
                    CreateStationPart(station.transform, "Карточка кадра",
                        new Vector3(.55f, -.2f, -.19f), new Vector3(.45f, .35f, .035f), new Color(.82f, .84f, .78f));
                }
                else if (professionId == "accountant")
                {
                    CreateStationPart(station.transform, "Учебный документ",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .04f), new Color(.86f, .87f, .82f));
                    for (int k = 0; k < 3; k++)
                        CreateStationPart(station.transform, "Строка документа " + k,
                            new Vector3(-.2f, .28f - k * .18f, -.21f), new Vector3(.62f, .025f, .02f), new Color(.29f, .4f, .47f));
                    CreateStationPart(station.transform, "Калькулятор",
                        new Vector3(.55f, -.47f, -.2f), new Vector3(.42f, .25f, .08f), new Color(.16f, .2f, .22f));
                }
                else if (professionId == "graphic_designer")
                {
                    CreateStationPart(station.transform, "Экран макета",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .045f), new Color(.18f, .28f, .42f));
                    Color[] designSwatches = { new Color(.9f, .35f, .28f), new Color(.22f, .58f, .76f), new Color(.94f, .75f, .32f) };
                    for (int k = 0; k < designSwatches.Length; k++)
                        CreateStationPart(station.transform, "Образец палитры " + k,
                            new Vector3(-.4f + k * .38f, -.48f, -.2f), new Vector3(.28f, .2f, .04f), designSwatches[k]);
                }
                else if (professionId == "lab_technician")
                {
                    CreateStationPart(station.transform, "Экран лабораторного журнала",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .045f), new Color(.12f, .3f, .34f));
                    for (int k = 0; k < 3; k++)
                        CylinderPart(station.transform, "Запечатанная пробирка-макет " + k,
                            new Vector3(-.42f + k * .42f, -.48f, -.28f), new Vector3(.12f, .3f, .12f),
                            k == i ? new Color(.28f, .78f, .68f) : new Color(.52f, .68f, .72f));
                }
                else if (professionId == "biologist")
                {
                    CreateStationPart(station.transform, "Панель наблюдения природы",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .045f), new Color(.17f, .33f, .22f));
                    for (int k = 0; k < 3; k++)
                        SpherePart(station.transform, "Природный образец-макет " + k,
                            new Vector3(-.42f + k * .42f, -.48f, -.24f), .2f,
                            k == i ? new Color(.3f, .72f, .38f) : new Color(.65f, .58f, .32f));
                }
                else if (professionId == "video_editor")
                {
                    CreateStationPart(station.transform, "Монитор видеомонтажа",
                        new Vector3(0f, .12f, -.18f), new Vector3(1.1f, .7f, .045f), new Color(.08f, .18f, .28f));
                    for (int k = 0; k < 3; k++)
                        CreateStationPart(station.transform, "Дорожка таймлайна " + k,
                            new Vector3(-.32f, -.32f - k * .12f, -.22f), new Vector3(.72f, .055f, .025f),
                            k == i ? new Color(.3f, .82f, .77f) : new Color(.48f, .51f, .66f));
                }
                else
                {
                    CreateStationPart(station.transform, "Панель кофемашины",
                        new Vector3(0f, .15f, -.18f), new Vector3(.75f, .46f, .045f),
                        new Color(.11f, .19f, .22f));
                    CreateStationPart(station.transform, "Дисплей заказа",
                        new Vector3(0f, -.3f, -.19f), new Vector3(.9f, .24f, .035f),
                        new Color(.28f, .7f, .72f));
                    CreateStationPart(station.transform, "Чашка",
                        new Vector3(.52f, -.63f, -.1f), new Vector3(.28f, .35f, .28f),
                        new Color(.91f, .94f, .95f));
                }

                AddDetailedEquipment(station.transform, professionId, taskType, i);

                GameObject labelObject = new GameObject("Название станции");
                labelObject.transform.SetParent(station.transform, false);
                labelObject.transform.localPosition = new Vector3(0f, .78f, -.22f);
                labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                TextMesh label = labelObject.AddComponent<TextMesh>();
                label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                label.text = GetTaskTargetLabel(taskType);
                label.fontSize = 25;
                label.characterSize = .032f;
                label.anchor = TextAnchor.MiddleCenter;
                label.alignment = TextAlignment.Center;
                label.color = Color.white;

                WorkplaceInteractionTarget target = station.AddComponent<WorkplaceInteractionTarget>();
                target.Configure(taskType, GetTaskTargetLabel(taskType));
                station.SetActive(false);
                taskStations[taskType] = target;
            }
        }

        private void AddDetailedEquipment(Transform station, string professionId, string taskType, int index)
        {
            if (professionId == "programmer")
            {
                CreateStationPart(station, "Клавиатура — корпус", new Vector3(0f, -.55f, -.34f),
                    new Vector3(1.08f, .075f, .34f), new Color(.12f, .15f, .18f));
                for (int row = 0; row < 3; row++)
                    for (int key = 0; key < 10; key++)
                        CreateStationPart(station, "Клавиша " + row + "-" + key,
                            new Vector3(-.46f + key * .102f, -.5f, -.47f + row * .095f),
                            new Vector3(.075f, .035f, .065f),
                            (row == 0 && key == 0) ? new Color(.22f, .72f, .68f) : new Color(.43f, .49f, .55f));
                CreateStationPart(station, "Мышь", new Vector3(.72f, -.53f, -.38f),
                    new Vector3(.18f, .09f, .28f), new Color(.24f, .29f, .34f));
                CreateStationPart(station, "Индикатор питания", new Vector3(.66f, .42f, -.22f),
                    new Vector3(.09f, .09f, .035f), new Color(.2f, .92f, .66f));
            }
            else if (professionId == "electrician")
            {
                CreateStationPart(station, "Изолированная панель учебного стенда",
                    new Vector3(0f, -.48f, -.2f), new Vector3(1.35f, .36f, .1f),
                    new Color(.17f, .22f, .26f));
                for (int k = 0; k < 4; k++)
                {
                    float x = -.48f + k * .32f;
                    CreateStationPart(station, "Защищённый модуль " + k,
                        new Vector3(x, -.48f, -.27f), new Vector3(.22f, .23f, .1f),
                        new Color(.35f, .42f, .47f));
                    CreateStationPart(station, "Метка модуля " + k,
                        new Vector3(x, -.48f, -.33f), new Vector3(.08f, .055f, .025f),
                        k == index ? new Color(.25f, .92f, .64f) : new Color(.8f, .78f, .56f));
                }
                CreateStationPart(station, "Кнопка проверки учебного макета",
                    new Vector3(.63f, -.48f, -.27f), new Vector3(.16f, .16f, .1f),
                    new Color(.2f, .7f, .55f));
            }
            else if (professionId == "logistician")
            {
                CreateStationPart(station, "Основание сортировочной ленты",
                    new Vector3(0f, -.56f, -.28f), new Vector3(1.5f, .13f, .42f),
                    new Color(.19f, .24f, .28f));
                for (int roller = 0; roller < 7; roller++)
                {
                    GameObject roll = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    roll.name = "Ролик сортировочной ленты " + roller;
                    roll.transform.SetParent(station, false);
                    roll.transform.localPosition = new Vector3(-.62f + roller * .205f, -.47f, -.3f);
                    roll.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                    roll.transform.localScale = new Vector3(.075f, .09f, .075f);
                    ApplyMaterial(roll, new Color(.47f, .54f, .59f));
                }
                CreateStationPart(station, "Корпус ручного сканера",
                    new Vector3(.68f, -.12f, -.42f), new Vector3(.2f, .32f, .12f),
                    new Color(.12f, .17f, .2f));
                CreateStationPart(station, "Окно сканера",
                    new Vector3(.68f, -.18f, -.49f), new Vector3(.13f, .07f, .025f),
                    new Color(.22f, .86f, .76f));
                CreateStationPart(station, "Лента этикетки",
                    new Vector3(-.42f, .25f, -.24f), new Vector3(.38f, .23f, .025f),
                    new Color(.93f, .91f, .82f));
            }
            else if (professionId == "nurse")
            {
                SpawnNpc("Старшая медсестра","Наставник учебной палаты",new Color(.35f,.66f,.68f),
                    new[] { new Vector3(4.2f,0f,-1.2f),new Vector3(4.2f,0f,1.6f) },.38f);
                SpawnNpc("Пациент-манекен","Учебный пациент",new Color(.72f,.76f,.79f),
                    new[] { new Vector3(-2.25f,0f,1.25f) },0f);
            }
            else if (professionId == "architect")
            {
                SpawnNpc("Ведущий архитектор","Проверка проекта",new Color(.38f,.48f,.62f),
                    new[] { new Vector3(4.1f,0f,-1.5f),new Vector3(4.1f,0f,1.5f) },.42f);
            }
            else if (professionId == "pharmacist")
            {
                SpawnNpc("Наставник аптеки","Проверка каталога",new Color(.32f,.62f,.58f),
                    new[] { new Vector3(4.3f,0f,-1.4f),new Vector3(4.3f,0f,1.5f) },.36f);
            }
            else if (professionId == "chef")
            {
                SpawnNpc("Шеф-повар","Наставник кухни",new Color(.72f,.48f,.32f),
                    new[] { new Vector3(4.2f,0f,-1.4f),new Vector3(4.2f,0f,1.5f) },.4f);
                SpawnNpc("Помощник кухни","Подготовка ингредиентов",new Color(.38f,.56f,.43f),
                    new[] { new Vector3(-2.7f,0f,-1.4f),new Vector3(-2.7f,0f,1.5f) },.34f);
            }
            else if (professionId == "lab_technician")
            {
                CreateStationPart(station, "Подставка для учебных проб", new Vector3(0f, -.56f, -.28f),
                    new Vector3(1.3f, .12f, .42f), new Color(.26f, .34f, .38f));
                for (int k = 0; k < 4; k++)
                {
                    CylinderPart(station, "Запечатанная пробирка " + k,
                        new Vector3(-.48f + k * .32f, -.32f, -.34f), new Vector3(.1f, .24f, .1f),
                        k == index ? new Color(.3f, .82f, .68f) : new Color(.56f, .69f, .72f));
                    CreateStationPart(station, "Этикетка образца " + k,
                        new Vector3(-.48f + k * .32f, -.49f, -.4f), new Vector3(.13f, .055f, .025f),
                        new Color(.9f, .91f, .84f));
                }
            }
            else if (professionId == "biologist")
            {
                CreateStationPart(station, "Планшет полевого журнала", new Vector3(0f, -.52f, -.28f),
                    new Vector3(1.15f, .1f, .55f), new Color(.18f, .28f, .22f));
                for (int k = 0; k < 3; k++)
                    SpherePart(station, "Образец листа-макет " + k,
                        new Vector3(-.42f + k * .42f, -.28f, -.3f), .22f,
                        k == index ? new Color(.32f, .72f, .38f) : new Color(.62f, .58f, .32f));
                CreateStationPart(station, "Карточка участка наблюдения",
                    new Vector3(0f, -.65f, -.2f), new Vector3(.95f, .08f, .32f), new Color(.79f, .82f, .69f));
            }
            else if (professionId == "video_editor")
            {
                CreateStationPart(station, "Пульт монтажа", new Vector3(0f, -.55f, -.28f),
                    new Vector3(1.35f, .12f, .48f), new Color(.15f, .19f, .25f));
                for (int k = 0; k < 5; k++)
                    CreateStationPart(station, "Клавиша монтажа " + k,
                        new Vector3(-.48f + k * .24f, -.45f, -.37f), new Vector3(.15f, .065f, .12f),
                        k == index ? new Color(.25f, .82f, .75f) : new Color(.52f, .57f, .62f));
                CreateStationPart(station, "Полоса временной шкалы",
                    new Vector3(0f, -.22f, -.25f), new Vector3(1.1f, .18f, .04f), new Color(.3f, .45f, .65f));
            }
            else if (professionId == "barista")
            {
                CreateStationPart(station, "Корпус кофемашины",
                    new Vector3(-.2f, -.12f, -.28f), new Vector3(.88f, .75f, .4f),
                    new Color(.19f, .22f, .24f));
                CreateStationPart(station, "Передняя панель кофемашины",
                    new Vector3(-.2f, -.08f, -.5f), new Vector3(.72f, .38f, .035f),
                    new Color(.1f, .15f, .18f));
                for (int button = 0; button < 3; button++)
                    CreateStationPart(station, "Кнопка кофемашины " + button,
                        new Vector3(-.43f + button * .22f, -.08f, -.53f),
                        new Vector3(.11f, .1f, .035f),
                        button == index ? new Color(.28f, .86f, .67f) : new Color(.67f, .73f, .76f));
                CylinderPart(station, "Кофемолка", new Vector3(.58f, -.13f, -.3f),
                    new Vector3(.2f, .34f, .2f), new Color(.3f, .34f, .37f));
                CylinderPart(station, "Чашка для эспрессо", new Vector3(.4f, -.52f, -.38f),
                    new Vector3(.16f, .18f, .16f), new Color(.91f, .93f, .9f));
                CreateStationPart(station, "Поддон кофемашины",
                    new Vector3(-.18f, -.57f, -.42f), new Vector3(.82f, .07f, .34f),
                    new Color(.45f, .5f, .53f));
            }
        }

        private GameObject SpherePart(Transform parent, string partName,
            Vector3 localPosition, float size, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = Vector3.one * size;
            ApplyMaterial(part, color);
            return part;
        }

        private void CylinderPart(Transform parent, string partName, Vector3 localPosition,
            Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            ApplyMaterial(part, color);
        }

        private GameObject CreateStationPart(Transform parent, string partName,
            Vector3 localPosition, Vector3 localScale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = partName;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            ApplyMaterial(part, color);
            return part;
        }

        private Color GetStationAccent(string professionId, int index)
        {
            if (professionId == "programmer")
                return new[] { new Color(.13f, .43f, .57f), new Color(.12f, .36f, .65f), new Color(.16f, .48f, .58f) }[index];
            if (professionId == "electrician")
                return new[] { new Color(.34f, .43f, .47f), new Color(.27f, .39f, .45f), new Color(.24f, .36f, .42f) }[index];
            if (professionId == "logistician")
                return new[] { new Color(.49f, .34f, .22f), new Color(.28f, .43f, .5f), new Color(.2f, .4f, .53f) }[index];
            if (professionId == "photographer")
                return new[] { new Color(.26f, .36f, .48f), new Color(.32f, .4f, .52f), new Color(.22f, .3f, .4f) }[index];
            if (professionId == "accountant")
                return new[] { new Color(.34f, .42f, .45f), new Color(.29f, .38f, .35f), new Color(.38f, .34f, .28f) }[index];
            if (professionId == "graphic_designer")
                return new[] { new Color(.43f, .32f, .56f), new Color(.28f, .43f, .58f), new Color(.46f, .36f, .5f) }[index];
            if (professionId == "lab_technician")
                return new[] { new Color(.24f, .46f, .5f), new Color(.2f, .4f, .48f), new Color(.28f, .5f, .52f) }[index];
            if (professionId == "biologist")
                return new[] { new Color(.27f, .48f, .31f), new Color(.38f, .53f, .32f), new Color(.26f, .43f, .29f) }[index];
            if (professionId == "video_editor")
                return new[] { new Color(.27f, .35f, .55f), new Color(.36f, .3f, .55f), new Color(.22f, .42f, .55f) }[index];
            return new[] { new Color(.39f, .28f, .22f), new Color(.29f, .34f, .36f), new Color(.45f, .33f, .24f) }[index];
        }

        private string GetTaskActionLabel(string taskType)
        {
            switch (taskType)
            {
                case "logic_debug": return "ЗАПУСТИТЬ ПРОВЕРКУ";
                case "flowchart_build": return "ОТКРЫТЬ РЕДАКТОР";
                case "test_checklist": return "ЗАПУСТИТЬ ТЕСТ";
                case "read_diagram": return "СЧИТАТЬ СХЕМУ";
                case "safe_circuit_assembly": return "ПРОВЕРИТЬ МАКЕТ";
                case "diagnostics": return "СНЯТЬ ПОКАЗАНИЯ";
                case "parcel_sort": return "СЧИТАТЬ ЭТИКЕТКУ";
                case "route_planning": return "РАССЧИТАТЬ МАРШРУТ";
                case "load_cart": return "ПРОВЕРИТЬ ЗАГРУЗКУ";
                case "customer_dialogue": return "ОТКРЫТЬ ЗАКАЗ";
                case "recipe_sequence": return "ОТКРЫТЬ КАРТОЧКУ РЕЦЕПТА";
                case "order_delivery": return "ПОДТВЕРДИТЬ ВЫДАЧУ";
                case "camera_setup": return "НАСТРОИТЬ КАМЕРУ";
                case "composition": return "ПРОВЕРИТЬ КОМПОЗИЦИЮ";
                case "shot_selection": return "ОТКРЫТЬ КАДРЫ";
                case "record_check": return "СВЕРИТЬ ДОКУМЕНТЫ";
                case "number_compare": return "ПРОВЕРИТЬ СУММЫ";
                case "report": return "СОСТАВИТЬ ОТЧЁТ";
                case "layout_design": return "ОТКРЫТЬ МАКЕТ";
                case "color_matching": return "ПРОВЕРИТЬ ПАЛИТРУ";
                case "design_review": return "ПРОВЕСТИ ПРОВЕРКУ";
                case "sample_label": return "СВЕРИТЬ МАРКИРОВКУ";
                case "lab_sequence": return "ПРОВЕРИТЬ ПОРЯДОК";
                case "quality_control": return "ЗАПУСТИТЬ КОНТРОЛЬ";
                case "species_sort": return "РАСПОЗНАТЬ ОБРАЗЕЦ";
                case "habitat_match": return "СРАВНИТЬ СРЕДУ";
                case "field_log": return "ЗАПОЛНИТЬ ЖУРНАЛ";
                case "clip_order": return "СОБРАТЬ ПОСЛЕДОВАТЕЛЬНОСТЬ";
                case "audio_sync": return "СВЕРИТЬ ЗВУК";
                case "export_review": return "ПРОВЕРИТЬ ФИНАЛ";
                default: return "ИСПОЛЬЗОВАТЬ";
            }
        }

        private string GetTaskActionSuccessMessage(string taskType)
        {
            switch (taskType)
            {
                case "logic_debug": return "Рабочая станция выполнила первичную проверку. Теперь найди ошибку в логике.";
                case "flowchart_build": return "Редактор открыт. Теперь собери правильную последовательность алгоритма.";
                case "test_checklist": return "Тестовый стенд запущен. Теперь выбери корректные проверки.";
                case "read_diagram": return "Схема считана. Сверь условные обозначения с легендой.";
                case "safe_circuit_assembly": return "Учебный макет проверен. Теперь размести модули по маркировке.";
                case "diagnostics": return "Данные учебного датчика получены. Теперь составь диагностический вывод.";
                case "parcel_sort": return "Этикетка распознана. Теперь рассортируй отправления.";
                case "route_planning": return "Панель построила варианты. Теперь выбери подходящий маршрут.";
                case "load_cart": return "Тележка готова к проверке. Теперь правильно размести отправления.";
                case "customer_dialogue": return "Заказ открыт. Теперь выбери подходящий ответ посетителю.";
                case "recipe_sequence": return "Карточка рецепта открыта. Теперь собери последовательность приготовления.";
                case "order_delivery": return "Заказ проверен. Теперь выбери правильный порядок выдачи.";
                case "camera_setup": return "Камера готова к настройке. Проверь условия сцены и подготовь съёмку.";
                case "composition": return "Кадр открыт. Проверь расположение главного объекта и свободное пространство.";
                case "shot_selection": return "Серия кадров загружена. Выбери снимок, который лучше выполняет задание.";
                case "record_check": return "Документы открыты. Сверь реквизиты и отметь расхождения.";
                case "number_compare": return "Таблица загружена. Перепроверь вычисления и совпадение итогов.";
                case "report": return "Отчёт подготовлен к заполнению. Выбери точную и проверяемую формулировку.";
                case "layout_design": return "Макет открыт. Проверь иерархию заголовка и основного текста.";
                case "color_matching": return "Палитра открыта. Проверь контраст и читаемость элементов.";
                case "design_review": return "Предпросмотр готов. Проведи финальную проверку макета.";
                case "sample_label": return "Учебные образцы готовы к маркировке. Сверь их условные коды с карточкой.";
                case "lab_sequence": return "Учебный стенд открыт. Проверь логический порядок этапов и записи.";
                case "quality_control": return "Контрольный лист загружен. Проверь полноту и согласованность учебных данных.";
                case "species_sort": return "Набор природных макетов открыт. Сопоставь признаки с карточкой вида.";
                case "habitat_match": return "Макет экосистемы готов. Сравни условия среды с описанием.";
                case "field_log": return "Полевой журнал открыт. Запиши наблюдения без неподтверждённых выводов.";
                case "clip_order": return "Видеоряд загружен. Расположи фрагменты в заданной последовательности.";
                case "audio_sync": return "Звуковая дорожка открыта. Проверь совпадение звука с видеорядом.";
                case "export_review": return "Предпросмотр готов. Проверь настройки и полноту финального проекта.";
                default: return "Объект использован. Продолжай задание.";
            }
        }

        private string GetTaskTargetLabel(string taskType)
        {
            switch (taskType)
            {
                case "logic_debug": return "РАБОЧАЯ СТАНЦИЯ";
                case "flowchart_build": return "ЭКРАН АЛГОРИТМА";
                case "test_checklist": return "ТЕСТОВЫЙ МОНИТОР";
                case "read_diagram": return "УЧЕБНАЯ СХЕМА";
                case "safe_circuit_assembly": return "МОДУЛЬНЫЙ СТЕНД";
                case "diagnostics": return "ДИАГНОСТИКА";
                case "parcel_sort": return "ЗОНА ПОСЫЛОК";
                case "route_planning": return "ПАНЕЛЬ МАРШРУТОВ";
                case "load_cart": return "ТЕЛЕЖКА";
                case "customer_dialogue": return "СТОЙКА ЗАКАЗОВ";
                case "recipe_sequence": return "СТАНЦИЯ ПРИГОТОВЛЕНИЯ";
                case "order_delivery": return "ЗОНА ВЫДАЧИ";
                case "camera_setup": return "ПУЛЬТ КАМЕРЫ";
                case "composition": return "СЦЕНА КАДРА";
                case "shot_selection": return "АРХИВ СНИМКОВ";
                case "record_check": return "АРХИВ ДОКУМЕНТОВ";
                case "number_compare": return "ТАБЛИЦА УЧЁТА";
                case "report": return "ОТЧЁТНЫЙ МОНИТОР";
                case "layout_design": return "ЭКРАН МАКЕТА";
                case "color_matching": return "ПАЛИТРА ЦВЕТОВ";
                case "design_review": return "ПРЕДПРОСМОТР";
                case "sample_label": return "СТОЙКА ОБРАЗЦОВ";
                case "lab_sequence": return "УЧЕБНЫЙ СТЕНД";
                case "quality_control": return "КОНТРОЛЬНЫЙ ЛИСТ";
                case "species_sort": return "КОЛЛЕКЦИЯ ОБРАЗЦОВ";
                case "habitat_match": return "МАКЕТ ЭКОСИСТЕМЫ";
                case "field_log": return "ПОЛЕВОЙ ЖУРНАЛ";
                case "clip_order": return "ВИДЕОМОНТАЖНАЯ ШКАЛА";
                case "audio_sync": return "ЗВУКОВАЯ ДОРОЖКА";
                case "export_review": return "ЭКРАН ПРЕДПРОСМОТРА";
                default: return "ОБЪЕКТ ЗАДАНИЯ";
            }
        }

        private void CreateInteractionTarget()
        {
            GameObject targetObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            targetObject.name = "Интерактивный объект задания";
            targetObject.transform.SetParent(workspaceRoot, false);
            targetObject.transform.localPosition = new Vector3(0f, 1.49f, -1.1f);
            targetObject.transform.localScale = new Vector3(1.7f, .78f, .18f);
            ApplyMaterial(targetObject, new Color(.12f, .43f, .55f));

            BoxCollider oldCollider = targetObject.GetComponent<BoxCollider>();
            if (oldCollider != null) Destroy(oldCollider);
            BoxCollider collider = targetObject.AddComponent<BoxCollider>();
            collider.size = Vector3.one;

            interactionTarget = targetObject.AddComponent<WorkplaceInteractionTarget>();
            interactionTarget.Configure(string.Empty, "ОБЪЕКТ ЗАДАНИЯ");

            GameObject labelObject = new GameObject("Маркировка интерактивного объекта");
            labelObject.transform.SetParent(targetObject.transform, false);
            labelObject.transform.localPosition = new Vector3(0f, 0f, -.53f);
            labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.fontSize = 34;
            label.characterSize = .035f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
        }

        private void CreateCameraAndLight()
        {
            GameObject cameraObject = new GameObject("Камера 3D рабочего места");
            workspaceCamera = cameraObject.AddComponent<Camera>();
            workspaceCamera.tag = "MainCamera";
            workspaceCamera.clearFlags = CameraClearFlags.SolidColor;
            workspaceCamera.backgroundColor = new Color(.055f, .09f, .13f, 1f);
            workspaceCamera.fieldOfView = 48f;
            workspaceCamera.nearClipPlane = .1f;
            workspaceCamera.farClipPlane = 100f;
            cameraObject.transform.position = new Vector3(0, 4.7f, -11.5f);
            cameraObject.transform.LookAt(new Vector3(0, 1.15f, 0));
            carryAnchor = new GameObject("Точка переноса предмета").transform;
            carryAnchor.SetParent(workspaceCamera.transform, false);
            carryAnchor.localPosition = new Vector3(.42f, -.32f, 1.25f);
            carryAnchor.localRotation = Quaternion.identity;

            GameObject lightObject = new GameObject("Свет учебного центра");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = .9f;
            light.shadows = LightShadows.Soft;
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            RenderSettings.ambientLight = new Color(.57f, .61f, .66f, 1f);
        }

        private void BuildRoomShell()
        {
            Cube("Пол", new Vector3(0, -.16f, 0), new Vector3(13, .32f, 13), new Color(.28f, .33f, .37f));
            CreateRoomCollider("Коллайдер пола", new Vector3(0, -.16f, 0), new Vector3(13, .32f, 13));
            Cube("Стена задняя", new Vector3(0, 2.2f, 6.35f), new Vector3(13, 4.4f, .25f), new Color(.75f, .8f, .83f));
            CreateRoomCollider("Коллайдер задней стены", new Vector3(0, 2.2f, 6.35f), new Vector3(13, 4.4f, .25f));
            Cube("Стена левая", new Vector3(-6.35f, 2.2f, 0), new Vector3(.25f, 4.4f, 12.5f), new Color(.68f, .74f, .78f));
            CreateRoomCollider("Коллайдер левой стены", new Vector3(-6.35f, 2.2f, 0), new Vector3(.25f, 4.4f, 12.5f));
            Cube("Стена правая", new Vector3(6.35f, 2.2f, 0), new Vector3(.25f, 4.4f, 12.5f), new Color(.68f, .74f, .78f));
            CreateRoomCollider("Коллайдер правой стены", new Vector3(6.35f, 2.2f, 0), new Vector3(.25f, 4.4f, 12.5f));
            Cube("Плинтус задний", new Vector3(0, .13f, 6.18f), new Vector3(12.7f, .22f, .06f), new Color(.19f, .3f, .36f));
            Cube("Потолочная балка", new Vector3(0, 4.25f, 0), new Vector3(12.7f, .16f, 12.5f), new Color(.87f, .9f, .91f));
            for (int i = 0; i < 3; i++)
            {
                float x = -3.8f + i * 3.8f;
                Cube("Световая панель " + i, new Vector3(x, 4.12f, 0), new Vector3(1.7f, .035f, .65f), new Color(.95f, .98f, 1f));
            }
        }

        private BoxCollider CreateRoomCollider(string objectName, Vector3 position, Vector3 size)
        {
            GameObject colliderObject = new GameObject(objectName);
            colliderObject.transform.SetParent(workspaceRoot, false);
            colliderObject.transform.localPosition = position;
            BoxCollider collider = colliderObject.AddComponent<BoxCollider>();
            collider.size = size;
            return collider;
        }

        private void BuildTrainingCenter()
        {
            Label("ЦЕНТР ПРОФЕССИЙ", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            BuildDesk(new Vector3(-3.1f, 0, 1.65f), new Color(.18f, .35f, .5f));
            Monitor(new Vector3(-3.1f, 1.45f, 1.9f), new Color(.15f, .6f, .72f));
            Label("IT", new Vector3(-3.1f, 2.5f, 2.2f), 26, new Color(.3f, .85f, 1f));

            Workbench(new Vector3(3.1f, 0, 1.65f), new Color(.36f, .42f, .48f));
            TrainingPanel(new Vector3(3.1f, 1.65f, 2.1f));
            Label("СТЕНД", new Vector3(3.1f, 2.6f, 2.25f), 22, Color.white);

            Shelf(new Vector3(-3.1f, 0, -2.25f));
            Label("СКЛАД", new Vector3(-3.1f, 2.7f, -1.5f), 24, new Color(1f, .83f, .45f));

            Counter(new Vector3(3.1f, 0, -2.15f));
            CoffeeMachine(new Vector3(3.2f, 1.05f, -1.15f));
            Label("КАФЕ", new Vector3(3.1f, 2.55f, -1.0f), 24, new Color(1f, .82f, .56f));
        }

        private void BuildNurseWorkplace()
        {
            Label("УЧЕБНАЯ ПАЛАТА", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            Cube("Учебная кровать", new Vector3(-2.25f, .48f, 1.25f), new Vector3(3.1f, .42f, 1.25f), new Color(.72f, .79f, .84f));
            Cube("Изголовье", new Vector3(-3.75f, .9f, 1.25f), new Vector3(.16f, 1.15f, 1.3f), new Color(.42f, .55f, .65f));
            CreateRoomCollider("Коллайдер учебной кровати", new Vector3(-2.25f, .48f, 1.25f), new Vector3(3.1f, .42f, 1.25f));
            Workbench(new Vector3(2.5f, 0f, 1.4f), new Color(.68f, .75f, .78f));
            Cube("Монитор показателей манекена", new Vector3(2.5f, 1.65f, 1.75f), new Vector3(1.4f, .95f, .12f), new Color(.08f, .22f, .28f));
            for(int i=0;i<3;i++) Sphere("Индикатор учебного монитора "+i,new Vector3(2.05f+i*.42f,1.68f,1.65f),.12f,new Color(.25f,.78f,.65f));
            Cube("Шкаф карточек ухода",new Vector3(4.5f,1.2f,2.5f),new Vector3(.9f,2.4f,.65f),new Color(.78f,.83f,.85f));
            Label("ТОЛЬКО УЧЕБНЫЙ МАНЕКЕН",new Vector3(0,2.9f,2.7f),18,new Color(.35f,.82f,.75f));
        }

        private void BuildArchitectWorkplace()
        {
            Label("АРХИТЕКТУРНОЕ БЮРО",new Vector3(0,3.15f,5.95f),36,Color.white);
            BuildDesk(new Vector3(0,0,.8f),new Color(.42f,.39f,.34f));
            Cube("Большой чертёж",new Vector3(0,1.02f,.55f),new Vector3(2.65f,.035f,1.25f),new Color(.9f,.91f,.84f));
            for(int i=0;i<5;i++) Cube("Линия плана "+i,new Vector3(-.85f+i*.42f,1.045f,.25f),new Vector3(.035f,.012f,.72f),new Color(.18f,.42f,.58f));
            Cube("Архитектурный макет",new Vector3(3.15f,.95f,1.55f),new Vector3(1.65f,1.8f,1.35f),new Color(.72f,.78f,.8f));
            for(int i=0;i<4;i++) Cube("Окно макета "+i,new Vector3(2.45f+(i%2)*.7f, .7f+(i/2)*.55f,.84f),new Vector3(.28f,.3f,.035f),new Color(.22f,.55f,.72f));
            CreateRoomCollider("Коллайдер архитектурного стола",new Vector3(0,.95f,.8f),new Vector3(3.8f,.18f,1.7f));
            Label("ПЛАНИРОВАНИЕ • МАКЕТ • ПРОВЕРКА",new Vector3(0,2.8f,2.9f),18,new Color(.45f,.78f,.92f));
        }

        private void BuildPharmacistWorkplace()
        {
            Label("УЧЕБНАЯ АПТЕКА",new Vector3(0,3.15f,5.95f),38,Color.white);
            Counter(new Vector3(0,0,.8f));
            CreateRoomCollider("Коллайдер аптечной стойки",new Vector3(0,.58f,1.45f),new Vector3(4.8f,1.15f,1.2f));
            for(int row=0;row<2;row++)
            for(int col=0;col<4;col++)
            {
                Vector3 pos=new Vector3(-3.6f+col*2.4f,1.35f+row*1.15f,3.25f);
                Cube("Полка каталога "+row+"-"+col,pos,new Vector3(1.95f,.12f,.48f),new Color(.72f,.78f,.81f));
                Cube("Учебный муляж упаковки "+row+"-"+col,pos+new Vector3(0,.32f,-.12f),new Vector3(.42f,.55f,.3f),new Color(.42f+.08f*row,.68f,.76f));
            }
            Cube("Экран каталога",new Vector3(0,1.65f,.55f),new Vector3(1.4f,.9f,.08f),new Color(.08f,.22f,.28f));
            CreateInteractiveProp("Кнопка сканера каталога", new Vector3(.78f,1.32f,.48f),
                new Vector3(.2f,.13f,.16f), new Color(.22f,.66f,.62f),
                WorkplacePropAction.PressButton, "Кнопка сканера",
                Vector3.zero, Vector3.zero);
            CreateInteractiveProp("Ящик аптечной стойки", new Vector3(2.1f,.78f,.02f),
                new Vector3(.95f,.22f,.4f), new Color(.65f,.7f,.72f),
                WorkplacePropAction.SlideDrawer, "Ящик стойки",
                new Vector3(0f,0f,-.38f), Vector3.zero);
            Label("КАТАЛОГ • ЭТИКЕТКИ • СВЕРКА",new Vector3(0,2.8f,2.7f),18,new Color(.42f,.84f,.8f));
            Label("ТОЛЬКО ПУСТЫЕ УЧЕБНЫЕ МУЛЯЖИ",new Vector3(0,2.45f,2.7f),14,new Color(.85f,.82f,.62f));
        }

        private void BuildChefWorkplace()
        {
            Label("УЧЕБНАЯ КУХНЯ",new Vector3(0,3.15f,5.95f),38,Color.white);
            Counter(Vector3.zero);
            CreateRoomCollider("Коллайдер кухонной стойки",new Vector3(0,.58f,.7f),new Vector3(5.2f,1.15f,1.25f));
            Cube("Холодильный шкаф",new Vector3(-3.5f,1.25f,2.4f),new Vector3(1.1f,2.5f,.85f),new Color(.65f,.75f,.8f));
            CreateInteractiveProp("Дверца учебного холодильника", new Vector3(-3.5f,1.25f,1.94f),
                new Vector3(.92f,2.05f,.08f), new Color(.76f,.82f,.85f),
                WorkplacePropAction.HingedDoor, "Дверца холодильника",
                Vector3.zero, new Vector3(0f,-82f,0f));
            CreateInteractiveProp("Кнопка учебной плиты", new Vector3(.82f,1.28f,.12f),
                new Vector3(.22f,.12f,.16f), new Color(.72f,.42f,.25f),
                WorkplacePropAction.PressButton, "Кнопка плиты",
                Vector3.zero, Vector3.zero);
            CreateRoomCollider("Коллайдер холодильного шкафа",new Vector3(-3.5f,1.25f,2.4f),new Vector3(1.1f,2.5f,.85f));
            Cube("Учебная плита — муляж",new Vector3(0,1.12f,.65f),new Vector3(1.35f,.22f,.85f),new Color(.18f,.2f,.22f));
            for(int i=0;i<4;i++) Cylinder("Конфорка — декор "+i,new Vector3(-.42f+(i%2)*.84f,1.25f,.35f+(i/2)*.58f),new Vector3(.27f,.035f,.27f),new Color(.35f,.38f,.4f));
            Cube("Полка ингредиентов-муляжей",new Vector3(3.45f,1.45f,2.4f),new Vector3(1.15f,2.9f,.75f),new Color(.58f,.49f,.36f));
            for(int i=0;i<4;i++) Sphere("Ингредиент-муляж "+i,new Vector3(3.15f+(i%2)*.55f,.8f+(i/2)*.65f,1.98f),.18f,new Color(.75f,.48f,.32f));
            Label("РЕЦЕПТ • ПОРЯДОК • ПОДАЧА",new Vector3(0,2.8f,2.9f),18,new Color(1f,.82f,.56f));
            Label("ВСЁ ОБОРУДОВАНИЕ — ИГРОВЫЕ МАКЕТЫ",new Vector3(0,2.45f,2.9f),14,new Color(.8f,.84f,.82f));
        }

        private void BuildLabTechnicianWorkplace()
        {
            Label("УЧЕБНАЯ ЛАБОРАТОРИЯ", new Vector3(0, 3.15f, 5.95f), 36, Color.white);
            Workbench(new Vector3(-.7f, 0f, .65f), new Color(.48f, .55f, .58f));
            Monitor(new Vector3(-.7f, 1.65f, 1.15f), new Color(.12f, .3f, .34f));
            Cube("Корпус учебного микроскопа", new Vector3(2.8f, 1.15f, 1.1f), new Vector3(.72f, .16f, .62f), new Color(.19f, .24f, .28f));
            Cylinder("Стойка учебного микроскопа", new Vector3(2.8f, 1.68f, 1.12f), new Vector3(.12f, .58f, .12f), new Color(.58f, .64f, .68f));
            Cylinder("Окуляр учебного микроскопа", new Vector3(2.8f, 2.12f, 1.12f), new Vector3(.22f, .12f, .22f), new Color(.12f, .18f, .22f));
            Cube("Стойка закрытых учебных образцов", new Vector3(-4.35f, 1.2f, 2.55f), new Vector3(1.15f, 2.35f, .72f), new Color(.38f, .47f, .53f));
            CreateInteractiveProp("Дверца шкафа учебных образцов", new Vector3(-4.35f,1.2f,2.16f),
                new Vector3(.9f,2.05f,.08f), new Color(.52f,.62f,.66f),
                WorkplacePropAction.HingedDoor, "Дверца шкафа",
                Vector3.zero, new Vector3(0f,78f,0f));
            CreateInteractiveProp("Ящик лабораторного стола", new Vector3(-.7f,.78f,-.05f),
                new Vector3(1.0f,.2f,.42f), new Color(.38f,.46f,.48f),
                WorkplacePropAction.SlideDrawer, "Ящик лабораторного стола",
                new Vector3(0f,0f,-.42f), Vector3.zero);
            for (int i = 0; i < 5; i++)
            {
                Color sampleColor = i % 2 == 0 ? new Color(.32f, .72f, .68f) : new Color(.72f, .6f, .38f);
                Cylinder("Запечатанный учебный образец " + i,
                    new Vector3(-4.68f + (i % 2) * .62f, .7f + (i / 2) * .62f, 2.12f),
                    new Vector3(.13f, .24f, .13f), sampleColor);
            }
            Cube("Панель учебной маркировки", new Vector3(0f, 2.65f, 3.8f), new Vector3(3.6f, .55f, .12f), new Color(.16f, .28f, .32f));
            Label("ОБРАЗЦЫ-ИГРОВЫЕ МАКЕТЫ • БЕЗ РЕАЛЬНЫХ АНАЛИЗОВ", new Vector3(0, 2.4f, 3.65f), 13, new Color(.68f, .88f, .84f));
        }

        private void BuildBiologistWorkplace()
        {
            Label("ЭКОЛОГИЧЕСКАЯ СТАНЦИЯ", new Vector3(0, 3.15f, 5.95f), 36, Color.white);
            Workbench(new Vector3(-1.1f, 0f, .7f), new Color(.36f, .43f, .34f));
            Cube("Лоток полевых образцов", new Vector3(-1.1f, 1.05f, .55f), new Vector3(1.8f, .12f, 1.05f), new Color(.28f, .34f, .29f));
            for (int i = 0; i < 4; i++)
                Sphere("Учебный природный образец " + i,
                    new Vector3(-1.72f + (i % 2) * .8f, 1.24f, .25f + (i / 2) * .5f),
                    .18f, i % 2 == 0 ? new Color(.28f, .62f, .38f) : new Color(.64f, .55f, .3f));
            Cube("Макет участка экосистемы", new Vector3(3.2f, .34f, 1.75f), new Vector3(3.15f, .42f, 2.35f), new Color(.38f, .48f, .32f));
            Cylinder("Ствол декоративного дерева", new Vector3(3.2f, 1.15f, 1.55f), new Vector3(.18f, .85f, .18f), new Color(.39f, .28f, .19f));
            Sphere("Крона декоративного дерева", new Vector3(3.2f, 2.05f, 1.55f), .85f, new Color(.22f, .52f, .3f));
            for (int i = 0; i < 3; i++)
                Sphere("Куст учебного макета " + i, new Vector3(2.2f + i * .85f, .77f, 2.45f), .34f, new Color(.29f, .58f, .34f));
            Monitor(new Vector3(-4.2f, 1.55f, 2.4f), new Color(.16f, .36f, .28f));
            Label("НАБЛЮДЕНИЯ • СРЕДА • ПОЛЕВОЙ ЖУРНАЛ", new Vector3(0, 2.8f, 2.9f), 18, new Color(.72f, .86f, .66f));
        }

        private void BuildVideoEditorWorkplace()
        {
            Label("СТУДИЯ ВИДЕОМОНТАЖА", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            BuildDesk(new Vector3(0f, 0f, .8f), new Color(.23f, .29f, .38f));
            Monitor(new Vector3(-1.35f, 1.52f, 1.1f), new Color(.12f, .27f, .4f));
            Monitor(new Vector3(1.35f, 1.52f, 1.1f), new Color(.17f, .35f, .46f));
            Cube("Панель видеомонтажного контроллера", new Vector3(0f, 1.05f, -.65f), new Vector3(2.0f, .12f, .8f), new Color(.13f, .17f, .22f));
            for (int i = 0; i < 8; i++)
                Cube("Кнопка видеоконтроллера " + i,
                    new Vector3(-.78f + i * .22f, 1.14f, -.78f), new Vector3(.13f, .06f, .14f),
                    i % 3 == 0 ? new Color(.25f, .72f, .65f) : new Color(.48f, .54f, .62f));
            CreateInteractiveProp("Кнопка воспроизведения", new Vector3(1.25f,1.16f,-1.18f),
                new Vector3(.28f,.12f,.2f), new Color(.22f,.75f,.56f),
                WorkplacePropAction.PressButton, "Кнопка воспроизведения",
                Vector3.zero, Vector3.zero);
            CreateInteractiveProp("Рычаг монтажного контроллера", new Vector3(1.85f,1.22f,-.62f),
                new Vector3(.1f,.42f,.1f), new Color(.66f,.72f,.78f),
                WorkplacePropAction.RotateLever, "Рычаг контроллера",
                Vector3.zero, new Vector3(0f,0f,38f));
            Cube("Экран звуковой панели", new Vector3(0f, 2.35f, 3.95f), new Vector3(4.7f, 1.45f, .14f), new Color(.08f, .13f, .18f));
            Color[] trackColors = { new Color(.25f, .65f, .74f), new Color(.64f, .45f, .75f), new Color(.75f, .61f, .31f) };
            for (int row = 0; row < 3; row++)
                for (int clip = 0; clip < 4; clip++)
                    Cube("Клип временной шкалы " + row + "-" + clip,
                        new Vector3(-1.75f + clip * 1.05f, 2.75f - row * .42f, 3.84f),
                        new Vector3(.82f, .18f, .045f), trackColors[row]);
            Cube("Левый студийный монитор", new Vector3(-4.3f, 1.45f, 2.35f), new Vector3(.8f, 1.45f, .65f), new Color(.15f, .19f, .24f));
            Cube("Правый студийный монитор", new Vector3(4.3f, 1.45f, 2.35f), new Vector3(.8f, 1.45f, .65f), new Color(.15f, .19f, .24f));
            Label("ВИДЕОРЯД • ЗВУК • ФИНАЛЬНАЯ ПРОВЕРКА", new Vector3(0, 2.8f, 2.9f), 18, new Color(.65f, .82f, 1f));
        }

        private void BuildPhotographerWorkplace()
        {
            Label("ФОТОСТУДИЯ", new Vector3(0, 3.15f, 5.95f), 40, Color.white);
            BuildDesk(new Vector3(-1.7f, 0f, .8f), new Color(.2f, .25f, .32f));
            Monitor(new Vector3(-1.7f, 1.48f, 1.05f), new Color(.12f, .38f, .48f));
            Cube("Фон фотозоны", new Vector3(3.25f, 2.05f, 3.5f), new Vector3(2.9f, 3.9f, .16f), new Color(.48f, .52f, .58f));
            Cube("Подиум для предметной съёмки", new Vector3(3.05f, .38f, 1.65f), new Vector3(1.9f, .72f, 1.45f), new Color(.34f, .39f, .44f));
            Cube("Софтбокс слева", new Vector3(1.05f, 2.45f, 2.05f), new Vector3(.16f, 2.1f, .16f), new Color(.22f, .25f, .29f));
            Cube("Панель мягкого света слева", new Vector3(1.05f, 3.45f, 2.05f), new Vector3(.95f, .85f, .12f), new Color(.9f, .88f, .76f));
            Cube("Софтбокс справа", new Vector3(5.05f, 2.45f, 2.05f), new Vector3(.16f, 2.1f, .16f), new Color(.22f, .25f, .29f));
            Cube("Панель мягкого света справа", new Vector3(5.05f, 3.45f, 2.05f), new Vector3(.95f, .85f, .12f), new Color(.9f, .88f, .76f));
            Cube("Штатив фотокамеры", new Vector3(1.55f, 1.05f, -1.25f), new Vector3(.14f, 1.9f, .14f), new Color(.17f, .2f, .23f));
            Cube("Корпус фотокамеры", new Vector3(1.55f, 1.9f, -1.25f), new Vector3(.72f, .48f, .42f), new Color(.12f, .15f, .18f));
            Cylinder("Объектив фотокамеры", new Vector3(1.55f, 1.9f, -1.55f), new Vector3(.2f, .24f, .2f), new Color(.1f, .2f, .29f));
            Label("СВЕТ • КОМПОЗИЦИЯ • ОТБОР КАДРА", new Vector3(0, 2.8f, 2.9f), 18, new Color(.74f, .85f, 1f));
        }

        private void BuildAccountantWorkplace()
        {
            Label("БУХГАЛТЕРСКИЙ ОФИС", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            BuildDesk(new Vector3(0f, 0f, .65f), new Color(.36f, .31f, .25f));
            Monitor(new Vector3(0f, 1.48f, 1.05f), new Color(.12f, .34f, .42f));
            Cube("Папка документов A", new Vector3(-2.35f, 1.05f, .45f), new Vector3(.85f, .12f, .65f), new Color(.28f, .43f, .58f));
            Cube("Папка документов B", new Vector3(-2.25f, 1.2f, .45f), new Vector3(.85f, .12f, .65f), new Color(.53f, .39f, .27f));
            Cube("Стопка учебных бланков", new Vector3(2.25f, 1.08f, .5f), new Vector3(.92f, .18f, .72f), new Color(.83f, .84f, .79f));
            Cube("Шкаф архивных папок", new Vector3(4.45f, 1.3f, 2.65f), new Vector3(1.25f, 2.6f, .72f), new Color(.35f, .39f, .43f));
            CreateInteractiveProp("Дверца архива", new Vector3(4.45f,1.3f,2.24f),
                new Vector3(.92f,2.15f,.08f), new Color(.48f,.54f,.58f),
                WorkplacePropAction.HingedDoor, "Дверца архива",
                Vector3.zero, new Vector3(0f,82f,0f));
            CreateInteractiveProp("Выдвижной ящик документов", new Vector3(0f,.76f,-.08f),
                new Vector3(1.05f,.22f,.44f), new Color(.48f,.38f,.29f),
                WorkplacePropAction.SlideDrawer, "Ящик документов",
                new Vector3(0f,0f,-.48f), Vector3.zero);
            for (int i = 0; i < 4; i++)
                Cube("Корешок папки архива " + i, new Vector3(4.05f + i * .25f, .75f + (i % 2) * .9f, 2.24f),
                    new Vector3(.18f, .62f, .07f), i % 2 == 0 ? new Color(.25f, .48f, .58f) : new Color(.68f, .49f, .3f));
            Cube("Учебный калькулятор", new Vector3(.1f, 1.03f, -.45f), new Vector3(.55f, .1f, .7f), new Color(.13f, .17f, .19f));
            for (int i = 0; i < 6; i++)
                Cube("Кнопка калькулятора " + i, new Vector3(-.08f + (i % 3) * .18f, 1.09f, -.65f + (i / 3) * .25f),
                    new Vector3(.11f, .035f, .12f), new Color(.57f, .66f, .67f));
            Label("ДОКУМЕНТЫ • СВЕРКА • ОТЧЁТ", new Vector3(0, 2.8f, 2.9f), 18, new Color(.75f, .86f, .78f));
            Label("УЧЕБНЫЕ ДАННЫЕ", new Vector3(0, 2.48f, 2.9f), 15, new Color(.84f, .84f, .72f));
        }

        private void BuildGraphicDesignerWorkplace()
        {
            Label("СТУДИЯ ГРАФИЧЕСКОГО ДИЗАЙНА", new Vector3(0, 3.15f, 5.95f), 33, Color.white);
            BuildDesk(new Vector3(-.4f, 0f, .65f), new Color(.25f, .28f, .36f));
            Monitor(new Vector3(-1.25f, 1.48f, 1.05f), new Color(.2f, .32f, .56f));
            Monitor(new Vector3(1.15f, 1.48f, 1.05f), new Color(.25f, .45f, .58f));
            Cube("Планшет для эскизов", new Vector3(0f, 1.02f, -.7f), new Vector3(1.65f, .08f, .92f), new Color(.13f, .16f, .2f));
            CreateInteractiveProp("Выдвижной ящик дизайн-стола", new Vector3(-.4f,.76f,-.02f),
                new Vector3(1.05f,.2f,.42f), new Color(.28f,.31f,.4f),
                WorkplacePropAction.SlideDrawer, "Ящик дизайн-стола",
                new Vector3(0f,0f,-.42f), Vector3.zero);
            CreateInteractiveProp("Кнопка света студии", new Vector3(2.35f,1.25f,.48f),
                new Vector3(.18f,.18f,.12f), new Color(.82f,.72f,.38f),
                WorkplacePropAction.PressButton, "Кнопка освещения",
                Vector3.zero, Vector3.zero);
            Cube("Доска цветовых образцов", new Vector3(3.65f, 2.15f, 3.9f), new Vector3(3.1f, 2.2f, .16f), new Color(.18f, .22f, .27f));
            Color[] swatches = { new Color(.9f, .35f, .28f), new Color(.22f, .58f, .76f), new Color(.94f, .75f, .32f), new Color(.31f, .68f, .49f), new Color(.68f, .45f, .75f), new Color(.88f, .88f, .83f) };
            for (int i = 0; i < swatches.Length; i++)
                Cube("Цветовой образец " + i, new Vector3(2.55f + (i % 3) * .95f, 1.55f + (i / 3) * .95f, 3.78f),
                    new Vector3(.72f, .62f, .08f), swatches[i]);
            Cube("Постер композиции", new Vector3(-4.15f, 2.1f, 3.85f), new Vector3(1.55f, 2.35f, .12f), new Color(.82f, .83f, .77f));
            Cube("Заголовок постера", new Vector3(-4.15f, 2.75f, 3.76f), new Vector3(1.05f, .2f, .04f), new Color(.17f, .28f, .42f));
            Cube("Иллюстрация постера", new Vector3(-4.15f, 1.95f, 3.76f), new Vector3(1.05f, .95f, .04f), new Color(.31f, .58f, .66f));
            Label("СЕТКА • ЦВЕТ • ПРОВЕРКА МАКЕТА", new Vector3(0, 2.8f, 2.9f), 18, new Color(.82f, .78f, 1f));
        }

        private void BuildProgrammerWorkplace()
        {
            Label("IT-ЛАБОРАТОРИЯ", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            BuildDesk(Vector3.zero, new Color(.2f, .34f, .48f));
            CreateRoomCollider("Коллайдер рабочего стола", new Vector3(0f, .9f, 0f), new Vector3(3.8f, .16f, 1.5f));
            Monitor(new Vector3(-1.25f, 1.45f, .25f), new Color(.12f, .72f, .78f));
            Monitor(new Vector3(1.15f, 1.45f, .25f), new Color(.2f, .48f, .82f));
            Cube("Клавиатура", new Vector3(0, .92f, -.65f), new Vector3(1.45f, .07f, .42f), new Color(.15f, .18f, .22f));
            Cube("Системный блок", new Vector3(2.5f, .85f, .65f), new Vector3(.55f, 1.25f, .75f), new Color(.12f, .16f, .2f));
            CreateRoomCollider("Коллайдер системного блока", new Vector3(2.5f, .85f, .65f), new Vector3(.55f, 1.25f, .75f));
            for (int i = 0; i < 4; i++)
                Cube("Индикатор системного блока " + i, new Vector3(2.5f, .55f + i * .17f, .26f),
                    new Vector3(.08f, .08f, .025f), i % 2 == 0 ? new Color(.2f, .85f, .65f) : new Color(.25f, .55f, .95f));
            Cube("Стеллаж серверов", new Vector3(-3.2f, 1.3f, 2.4f), new Vector3(1.15f, 2.6f, .8f), new Color(.16f, .21f, .26f));
            CreateRoomCollider("Коллайдер серверного стеллажа", new Vector3(-3.2f, 1.3f, 2.4f), new Vector3(1.15f, 2.6f, .8f));
            Label("РАБОЧАЯ СТАНЦИЯ", new Vector3(0, 2.8f, 2.9f), 22, new Color(.4f, .85f, 1f));
        }

        private void BuildElectricianWorkplace()
        {
            Label("УЧЕБНАЯ МАСТЕРСКАЯ", new Vector3(0, 3.15f, 5.95f), 36, Color.white);
            Workbench(new Vector3(0, 0, .7f), new Color(.34f, .39f, .43f));
            CreateRoomCollider("Коллайдер учебного верстака", new Vector3(0f, .92f, .7f), new Vector3(4.2f, .2f, 1.45f));
            TrainingPanel(new Vector3(0, 1.75f, 1.2f));
            Cube("Закрытый корпус учебного стенда", new Vector3(0, 1.05f, .35f), new Vector3(2.8f, 1.15f, .35f), new Color(.16f, .2f, .24f));
            for (int i = 0; i < 4; i++)
            {
                Color indicator = i % 2 == 0 ? new Color(.24f, .83f, .63f) : new Color(.26f, .58f, .94f);
                Sphere("Виртуальный индикатор " + i, new Vector3(-.9f + i * .6f, 1.25f, .14f), .16f, indicator);
            }
            Cube("Шкаф учебных модулей", new Vector3(-3.3f, 1.2f, 2.3f), new Vector3(1.1f, 2.4f, .72f), new Color(.48f, .54f, .58f));
            CreateRoomCollider("Коллайдер шкафа учебных модулей", new Vector3(-3.3f, 1.2f, 2.3f), new Vector3(1.1f, 2.4f, .72f));
            Label("ТОЛЬКО УЧЕБНЫЙ МАКЕТ", new Vector3(0, 2.95f, 2.15f), 22, new Color(.35f, .82f, .75f));
        }

        private void BuildLogisticianWorkplace()
        {
            Label("СКЛАД ОТПРАВЛЕНИЙ", new Vector3(0, 3.15f, 5.95f), 37, Color.white);
            Shelf(new Vector3(-3.1f, 0, 1.4f));
            Shelf(new Vector3(3.1f, 0, 1.4f));
            CreateRoomCollider("Коллайдер левого стеллажа", new Vector3(-3.1f, 1.55f, 1.4f), new Vector3(2.5f, 3.2f, .8f));
            CreateRoomCollider("Коллайдер правого стеллажа", new Vector3(3.1f, 1.55f, 1.4f), new Vector3(2.5f, 3.2f, .8f));
            for (int i = 0; i < 5; i++)
            {
                float x = -2f + i * .85f;
                Cube("Посылка " + i, new Vector3(x, .48f, -1.4f), new Vector3(.62f, .62f, .62f),
                    i % 2 == 0 ? new Color(.72f, .48f, .27f) : new Color(.83f, .68f, .42f));
            }
            BoxCollider cartDeckSurface = CreateRoomCollider("Коллайдер платформы тележки",
                new Vector3(0f, .55f, -2.75f), new Vector3(1.7f, .15f, .9f));
            CreateInteractiveProp("Крупная коробка для перемещения", new Vector3(2.35f, .52f, -1.45f),
                new Vector3(.82f, .82f, .82f), new Color(.72f, .48f, .27f),
                WorkplacePropAction.MoveObject, "Коробка на тележку",
                new Vector3(-2.0f, .515f, -1.25f), Vector3.zero, cartDeckSurface);
            CreateInteractiveProp("Дверца стеллажа склада", new Vector3(3.1f, 1.7f, .92f),
                new Vector3(1.05f, 1.35f, .08f), new Color(.42f, .5f, .56f),
                WorkplacePropAction.HingedDoor, "Дверца стеллажа",
                Vector3.zero, new Vector3(0f, 78f, 0f));
            Cube("Основание тележки", new Vector3(0, .55f, -2.75f), new Vector3(1.7f, .15f, .9f), new Color(.2f, .4f, .55f));
            Cube("Левая ограничительная планка тележки", new Vector3(-.78f, .72f, -2.75f), new Vector3(.08f, .22f, .9f), new Color(.28f, .43f, .55f));
            Cube("Правая ограничительная планка тележки", new Vector3(.78f, .72f, -2.75f), new Vector3(.08f, .22f, .9f), new Color(.28f, .43f, .55f));
            Cube("Передняя планка тележки", new Vector3(0f, .72f, -3.17f), new Vector3(1.65f, .22f, .07f), new Color(.28f, .43f, .55f));
            Cube("Задняя планка тележки", new Vector3(0f, .72f, -2.33f), new Vector3(1.65f, .22f, .07f), new Color(.28f, .43f, .55f));
            Label("ЗОНА ПОГРУЗКИ", new Vector3(0f, 1.1f, -2.75f), 16, new Color(.65f, .9f, 1f));
            for (int i = 0; i < 4; i++)
                Cylinder("Колесо тележки " + i,
                    new Vector3(i < 2 ? -.65f : .65f, .22f, i % 2 == 0 ? -3.05f : -2.45f),
                    new Vector3(.14f, .13f, .14f), new Color(.15f, .18f, .2f));
            Cube("Стойка сканера", new Vector3(0, 1.35f, 1.9f), new Vector3(.75f, 1.8f, .55f), new Color(.28f, .37f, .44f));
            Cube("Экран сканера", new Vector3(0, 1.75f, 1.59f), new Vector3(.62f, .45f, .035f), new Color(.18f, .65f, .72f));
        }

        private void BuildBaristaWorkplace()
        {
            Label("УЧЕБНАЯ КОФЕЙНЯ", new Vector3(0, 3.15f, 5.95f), 38, Color.white);
            Counter(Vector3.zero);
            CreateRoomCollider("Коллайдер стойки кофейни", new Vector3(0f, .58f, .65f), new Vector3(5.2f, 1.15f, 1.25f));
            CoffeeMachine(new Vector3(-1.8f, 1.05f, .55f));
            CreateRoomCollider("Коллайдер кофемашины", new Vector3(-1.8f, 1.05f, .55f), new Vector3(1.2f, 1.15f, .75f));
            GameObject lever = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lever.name = "Подвижный рычаг кофемашины";
            lever.transform.SetParent(workspaceRoot, false);
            lever.transform.localPosition = new Vector3(-1.8f, 1.63f, .08f);
            lever.transform.localScale = new Vector3(.13f, .38f, .13f);
            ApplyMaterial(lever, new Color(.72f, .76f, .79f));
            coffeeMachineLever = lever.transform;
            GameObject status = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            status.name = "Индикатор кофемашины";
            status.transform.SetParent(workspaceRoot, false);
            status.transform.localPosition = new Vector3(-1.35f, 1.43f, .12f);
            status.transform.localScale = Vector3.one * .14f;
            ApplyMaterial(status, new Color(.28f, .82f, .55f));
            coffeeMachineIndicator = status.GetComponent<Renderer>();
            for (int i = 0; i < 3; i++)
            {
                Cylinder("Чашка " + i, new Vector3(.35f + i * .68f, 1.12f, .5f),
                    new Vector3(.22f, .28f, .22f), new Color(.92f, .94f, .96f));
                Cylinder("Блюдце " + i, new Vector3(.35f + i * .68f, .86f, .5f),
                    new Vector3(.33f, .035f, .33f), new Color(.82f, .87f, .9f));
            }
            Cube("Меню на стене", new Vector3(0, 2.45f, 5.95f), new Vector3(3.4f, 1.55f, .12f), new Color(.14f, .2f, .24f));
            Label("МЕНЮ КОФЕЙНИ", new Vector3(0, 2.78f, 5.85f), 24, new Color(1f, .85f, .62f));
            Label("КАПУЧИНО • ЧАЙ С ЛИМОНОМ • КАКАО", new Vector3(0, 2.43f, 5.85f), 15, Color.white);
            Label("УТОЧНЯЙТЕ ДОБАВКИ И ПОЖЕЛАНИЯ ГОСТЯ", new Vector3(0, 2.13f, 5.85f), 12, new Color(.72f, .86f, .82f));
            Cube("Витрина", new Vector3(3.1f, 1.1f, 1.5f), new Vector3(1.3f, 1.25f, .85f), new Color(.55f, .7f, .75f));
            CreateRoomCollider("Коллайдер витрины", new Vector3(3.1f, 1.1f, 1.5f), new Vector3(1.3f, 1.25f, .85f));
            Cube("Стеклянная полка витрины", new Vector3(3.1f, 1.78f, 1.5f), new Vector3(1.35f, .06f, .9f), new Color(.78f, .87f, .9f));
        }

        private void BuildDesk(Vector3 position, Color color)
        {
            Cube("Столешница", position + new Vector3(0, .9f, 0), new Vector3(3.8f, .16f, 1.5f), color);
            for (int i = 0; i < 4; i++)
                Cube("Опора стола " + i,
                    position + new Vector3(i < 2 ? -1.65f : 1.65f, .42f, i % 2 == 0 ? -.58f : .58f),
                    new Vector3(.13f, .85f, .13f), new Color(.18f, .23f, .27f));
            Cube("Сиденье стула", position + new Vector3(0, .55f, -1.6f), new Vector3(1.05f, .15f, .85f), new Color(.2f, .32f, .42f));
            Cube("Спинка стула", position + new Vector3(0, 1.05f, -2f), new Vector3(1.05f, .9f, .15f), new Color(.2f, .32f, .42f));
        }

        private void Workbench(Vector3 position, Color color)
        {
            Cube("Верстак", position + new Vector3(0, .92f, 0), new Vector3(4.2f, .2f, 1.45f), color);
            for (int i = 0; i < 4; i++)
                Cube("Ножка верстака " + i,
                    position + new Vector3(i < 2 ? -1.85f : 1.85f, .42f, i % 2 == 0 ? -.58f : .58f),
                    new Vector3(.15f, .85f, .15f), new Color(.18f, .23f, .27f));
        }

        private void Monitor(Vector3 position, Color screenColor)
        {
            Cube("Монитор корпус", position, new Vector3(1.45f, .95f, .15f), new Color(.1f, .14f, .18f));
            Cube("Экран монитора", position + new Vector3(0, 0, -.09f), new Vector3(1.28f, .78f, .025f), screenColor);
            Cube("Подставка монитора", position + new Vector3(0, -.58f, .03f), new Vector3(.18f, .2f, .18f), new Color(.16f, .2f, .24f));
        }

        private void TrainingPanel(Vector3 position)
        {
            Cube("Панель учебных символов", position, new Vector3(3.7f, 1.25f, .18f), new Color(.13f, .19f, .24f));
            for (int i = 0; i < 4; i++)
            {
                Color c = i % 2 == 0 ? new Color(.27f, .82f, .68f) : new Color(.32f, .61f, .91f);
                Cube("Модуль символа " + i, position + new Vector3(-1.25f + i * .83f, 0, -.13f),
                    new Vector3(.48f, .55f, .08f), c);
            }
        }

        private void Shelf(Vector3 position)
        {
            for (int level = 0; level < 3; level++)
                Cube("Полка склада " + level, position + new Vector3(0, .65f + level * .85f, 0),
                    new Vector3(2.5f, .12f, .8f), new Color(.24f, .32f, .39f));
            for (int side = 0; side < 2; side++)
                Cube("Стойка стеллажа " + side, position + new Vector3(side == 0 ? -1.15f : 1.15f, 1.55f, 0),
                    new Vector3(.12f, 3.2f, .85f), new Color(.3f, .4f, .46f));
            for (int i = 0; i < 4; i++)
                Cube("Коробка на стеллаже " + i,
                    position + new Vector3(-.72f + (i % 2) * 1.15f, .99f + (i / 2) * .85f, -.02f),
                    new Vector3(.78f, .55f, .58f), new Color(.74f, .51f, .3f));
        }

        private void Counter(Vector3 position)
        {
            Cube("Стойка обслуживания", position + new Vector3(0, .58f, .65f),
                new Vector3(5.2f, 1.15f, 1.25f), new Color(.35f, .25f, .2f));
            Cube("Столешница стойки", position + new Vector3(0, 1.19f, .65f),
                new Vector3(5.35f, .12f, 1.38f), new Color(.79f, .72f, .62f));
        }

        private void CoffeeMachine(Vector3 position)
        {
            Cube("Корпус учебной кофемашины", position, new Vector3(1.2f, 1.15f, .75f), new Color(.24f, .28f, .31f));
            Cube("Экран кофемашины", position + new Vector3(0, .2f, -.39f),
                new Vector3(.48f, .28f, .025f), new Color(.25f, .7f, .74f));
            Cylinder("Основание чашки", position + new Vector3(0, -.48f, -.4f),
                new Vector3(.42f, .06f, .32f), new Color(.68f, .72f, .75f));
        }

        private void Label(string value, Vector3 position, int size, Color color)
        {
            GameObject go = new GameObject("Надпись — " + value);
            go.transform.SetParent(workspaceRoot, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0, 180f, 0f);
            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.text = value;
            mesh.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            mesh.fontSize = size;
            mesh.characterSize = .035f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
        }

        private WorkplacePropInteractable CreateInteractiveProp(string objectName,
            Vector3 position, Vector3 scale, Color color, WorkplacePropAction action,
            string caption, Vector3 positionOffset, Vector3 rotationOffset,
            Collider placementSurface = null)
        {
            GameObject propRoot;
            GameObject visualObject;

            if (action == WorkplacePropAction.HingedDoor)
            {
                // Pivot at the left edge makes the panel swing like a real cabinet door.
                propRoot = new GameObject(objectName + " — петля");
                propRoot.transform.SetParent(workspaceRoot, false);
                propRoot.transform.localPosition = position + new Vector3(scale.x * .5f, 0f, 0f);
                propRoot.transform.localRotation = Quaternion.identity;

                visualObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
                visualObject.name = objectName + " — полотно";
                visualObject.transform.SetParent(propRoot.transform, false);
                visualObject.transform.localPosition = new Vector3(-scale.x * .5f, 0f, 0f);
                visualObject.transform.localScale = scale;
                ApplyMaterial(visualObject, color);
            }
            else
            {
                propRoot = GameObject.CreatePrimitive(PrimitiveType.Cube);
                propRoot.name = objectName;
                propRoot.transform.SetParent(workspaceRoot, false);
                propRoot.transform.localPosition = position;
                propRoot.transform.localScale = scale;
                visualObject = propRoot;
                ApplyMaterial(visualObject, color);
            }

            BoxCollider hitCollider = visualObject.AddComponent<BoxCollider>();
            hitCollider.size = Vector3.one;
            hitCollider.isTrigger = false;

            WorkplacePropInteractable interactable = propRoot.AddComponent<WorkplacePropInteractable>();
            interactable.Configure(action, caption, positionOffset, rotationOffset,
                visualObject.GetComponent<Renderer>(), placementSurface);

            GameObject labelObject = new GameObject("Подпись интерактивного объекта");
            labelObject.transform.SetParent(visualObject.transform, false);
            labelObject.transform.localPosition = new Vector3(
                0f, .5f + .2f / Mathf.Max(.01f, scale.y),
                -.5f - .05f / Mathf.Max(.01f, scale.z));
            labelObject.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            labelObject.transform.localScale = new Vector3(
                1f / Mathf.Max(.01f, scale.x),
                1f / Mathf.Max(.01f, scale.y),
                1f / Mathf.Max(.01f, scale.z));
            TextMesh label = labelObject.AddComponent<TextMesh>();
            label.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            label.text = caption.ToUpperInvariant();
            label.fontSize = 20;
            label.characterSize = .026f;
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.color = Color.white;
            return interactable;
        }

        private void Cube(string name, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(workspaceRoot, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            ApplyMaterial(go, color);
        }

        private void Cylinder(string name, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(workspaceRoot, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            ApplyMaterial(go, color);
        }

        private void Sphere(string name, Vector3 position, float scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            go.transform.SetParent(workspaceRoot, false);
            go.transform.localPosition = position;
            go.transform.localScale = Vector3.one * scale;
            ApplyMaterial(go, color);
        }

        private void ApplyMaterial(GameObject go, Color color)
        {
            Collider collider = go.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;

            Color32 c = color;
            int key = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
            Material material;
            if (!materials.TryGetValue(key, out material))
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null) shader = Shader.Find("Standard");
                if (shader == null) shader = Shader.Find("Unlit/Color");
                material = new Material(shader);
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                else material.color = color;
                material.enableInstancing = true;
                materials[key] = material;
            }
            renderer.sharedMaterial = material;
        }

        private void SpawnWorkplaceNpcs(string professionId)
        {
            if (professionId == "programmer")
            {
                SpawnNpc("Миша", "Коллега по команде", new Color(.24f, .56f, .72f),
                    new[] { new Vector3(3.8f, 0f, -1.2f), new Vector3(3.8f, 0f, 1.5f) }, .48f);
            }
            else if (professionId == "electrician")
            {
                SpawnNpc("Инструктор", "Учебный стенд", new Color(.76f, .55f, .22f),
                    new[] { new Vector3(-5.05f, 0f, -1.3f) }, .4f);
            }
            else if (professionId == "logistician")
            {
                WorkplaceNpcController receiver = SpawnNpc("Сотрудник склада", "Приём отправлений", new Color(.22f, .48f, .58f),
                    new[] { new Vector3(4.4f, 0f, -2.6f), new Vector3(4.4f, 0f, .8f) }, .62f);
                WorkplaceNpcController picker = SpawnNpc("Комплектовщик", "Складская зона", new Color(.65f, .43f, .25f),
                    new[] { new Vector3(3.0f, 0f, .8f), new Vector3(3.0f, 0f, -2.6f) }, .58f);
                receiver.LinkCollaborator(picker, true);
                picker.LinkCollaborator(receiver, false);
            }
            else if (professionId == "photographer")
            {
                SpawnNpc("Ассистент", "Помощник фотостудии", new Color(.33f, .52f, .66f),
                    new[] { new Vector3(4.7f, 0f, -1.8f), new Vector3(4.7f, 0f, 1.8f) }, .42f);
            }
            else if (professionId == "accountant")
            {
                SpawnNpc("Коллега", "Коллега бухгалтерии", new Color(.43f, .53f, .48f),
                    new[] { new Vector3(-4.5f, 0f, -1.4f), new Vector3(-4.5f, 0f, 1.6f) }, .36f);
            }
            else if (professionId == "graphic_designer")
            {
                SpawnNpc("Заказчик", "Заказчик макета", new Color(.53f, .4f, .64f),
                    new[] { new Vector3(4.4f, 0f, -2f), new Vector3(4.4f, 0f, 1.5f) }, .38f);
            }
            else if (professionId == "lab_technician")
            {
                SpawnNpc("Наставник лаборатории", "Наставник учебной лаборатории", new Color(.3f, .62f, .66f),
                    new[] { new Vector3(4.5f, 0f, -1.5f), new Vector3(4.5f, 0f, 1.6f) }, .34f);
            }
            else if (professionId == "biologist")
            {
                SpawnNpc("Научный сотрудник", "Сотрудник станции наблюдений", new Color(.34f, .62f, .38f),
                    new[] { new Vector3(4.3f, 0f, -1.6f), new Vector3(4.3f, 0f, 1.6f) }, .36f);
            }
            else if (professionId == "video_editor")
            {
                SpawnNpc("Монтажёр", "Коллега монтажной студии", new Color(.42f, .48f, .72f),
                    new[] { new Vector3(4.5f, 0f, -1.6f), new Vector3(4.5f, 0f, 1.6f) }, .38f);
            }
            else if (professionId == "barista")
            {
                WorkplaceNpcController visitor = SpawnNpc("Посетитель 1", "Ожидает заказ", new Color(.38f, .43f, .58f),
                    new[] { new Vector3(0f, 0f, -2.2f) }, .35f);
                visitor.ConfigureQueueCustomer("капучино без сахара", 0, 68f);
                baristaQueue.Add(visitor);
                WorkplaceNpcController visitorTwo = SpawnNpc("Посетитель 2", "Очередь посетителей", new Color(.48f, .39f, .55f),
                    new[] { new Vector3(-.85f, 0f, -2.85f) }, .32f);
                visitorTwo.ConfigureQueueCustomer("чай с лимоном, без мёда", 1, 82f);
                baristaQueue.Add(visitorTwo);
                WorkplaceNpcController visitorThree = SpawnNpc("Посетитель 3", "Очередь посетителей", new Color(.58f, .45f, .32f),
                    new[] { new Vector3(-1.7f, 0f, -3.5f) }, .3f);
                visitorThree.ConfigureQueueCustomer("какао на овсяном напитке", 2, 96f);
                baristaQueue.Add(visitorThree);
                WorkplaceNpcController assistant = SpawnNpc("Сотрудник", "Помощник бариста", new Color(.32f, .57f, .43f),
                    new[] { new Vector3(1.5f, 0f, -1.3f), new Vector3(1.5f, 0f, 1.4f) }, .4f);
                assistant.LinkCollaborator(visitor, false);
                visitor.LinkCollaborator(assistant, true);
            }
        }

        private WorkplaceNpcController SpawnNpc(string objectName, string role, Color uniform,
            Vector3[] route, float speed)
        {
            GameObject npc = new GameObject("NPC — " + objectName);
            npc.transform.SetParent(workspaceRoot, false);
            WorkplaceNpcController controller = npc.AddComponent<WorkplaceNpcController>();
            controller.Configure(objectName, role, uniform, route, speed, workspaceCamera);
            return controller;
        }

        private void OnDestroy()
        {
            foreach (Material material in materials.Values)
                if (material != null) Destroy(material);
        }
    }
}
