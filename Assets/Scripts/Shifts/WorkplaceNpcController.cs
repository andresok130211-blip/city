using System.Collections.Generic;
using UnityEngine;

namespace FirstDay.Shifts
{
    /// <summary>Лёгкий NPC учебного рабочего места: простая геометрия, патруль и табличка роли.</summary>
    public sealed class WorkplaceNpcController : MonoBehaviour
    {
        private Transform[] waypoints;
        private Transform label;
        private Camera viewCamera;
        private float speed = 0.7f;
        private float idlePhase;
        private int waypointIndex;
        private bool moving;
        private Vector3 baseScale;
        private readonly Dictionary<int, Material> npcMaterials = new Dictionary<int, Material>();
        private string displayName;
        private string role;
        private string[] dialogueLines;
        private int dialogueIndex;
        private Transform leftArm;
        private Transform rightArm;
        private Transform head;
        private TextMesh nameText;
        private float stopTimer;
        private float workPhase;
        private float reactionTimer;
        private string baseLabel;
        private bool reacting;
        private string[] workActivities;
        private int workActivityIndex;
        private float activityTimer;
        private string activityLabel;
        private WorkplaceNpcController collaborator;
        private bool collaborating;
        private bool collaborationReceiver;
        private float collaborationTimer;
        private float collaborationCooldown;
        private GameObject handoffProp;
        private Material handoffMaterial;
        private bool ownsHandoffProp;
        private bool isQueueCustomer;
        private string customerOrder;
        private int customerQueuePosition;
        private float customerPatience;
        private float customerPatienceTotal;
        private bool patienceWarned;
        private bool patienceExpired;
        private bool servedCustomer;
        private int observedCompletedSteps;
        private int observedTotalSteps;
        private string currentTaskTitle;
        private bool queueMoveActive;
        private Vector3 queueMoveTarget;


        public void Configure(string displayName, string role, Color uniformColor,
            Vector3[] localWaypoints, float moveSpeed, Camera cameraToFace)
        {
            viewCamera = cameraToFace;
            this.displayName = displayName;
            this.role = role;
            dialogueLines = BuildDialogue(role);
            workActivities = BuildWorkActivities(role);
            activityTimer = 4f;
            activityLabel = workActivities != null && workActivities.Length > 0 ? workActivities[0] : "На рабочем месте";
            speed = Mathf.Clamp(moveSpeed, 0.25f, 1.2f);
            moving = localWaypoints != null && localWaypoints.Length > 1;
            baseScale = transform.localScale;
            BuildCharacter(displayName, role, uniformColor);
            if (localWaypoints != null && localWaypoints.Length > 0)
                transform.localPosition = localWaypoints[0];
            if (moving)
            {
                waypoints = new Transform[localWaypoints.Length];
                for (int i = 0; i < localWaypoints.Length; i++)
                {
                    GameObject marker = new GameObject("Маршрутная точка NPC " + i);
                    marker.transform.SetParent(transform.parent, false);
                    marker.transform.localPosition = localWaypoints[i];
                    waypoints[i] = marker.transform;
                }
                waypointIndex = 1;
            }
        }

        private string[] BuildDialogue(string npcRole)
        {
            if (npcRole.Contains("Разработчик") || npcRole.Contains("команде"))
                return new[] { "Привет! Я проверяю соседний модуль. Если найдёшь ошибку — сначала воспроизведи её, а потом проверь исправление.", "Совет: разбивай большую задачу на маленькие шаги и проверяй каждый отдельно.", "После исправления не забудь прогнать тесты ещё раз." };
            if (npcRole.Contains("Учебный стенд"))
                return new[] { "Добро пожаловать! Здесь всё учебное и виртуальное. Работай только с обозначениями на экране.", "Сначала внимательно изучи условие задания, затем выбери подходящий учебный модуль.", "Не торопись: в этой тренировке важнее аккуратность и проверка результата." };
            if (npcRole.Contains("склада") || npcRole.Contains("Складская"))
                return new[] { "Привет! Сверяй маркировку посылок с заданием и не путай зоны отправки.", "Перед перемещением груза проверь, что маршрут свободен и пункт назначения указан верно.", "Хорошая сортировка начинается с внимательной проверки этикетки." };
            if (npcRole.Contains("Приём"))
                return new[] { "Здравствуйте! Новые отправления нужно проверить и распределить по направлениям.", "Если маркировка не совпадает с накладной, отложи отправление для повторной проверки.", "После сортировки убедись, что все посылки учтены." };
            if (npcRole.Contains("Ожидает"))
                return new[] { "Здравствуйте! Можно, пожалуйста, посмотреть меню? Я пока выбираю напиток.", "Спасибо! Я подожду здесь, пока заказ будет готов.", "У меня всё, спасибо за помощь!" };
            if (npcRole.Contains("бариста"))
                return new[] { "Привет! Я помогу подготовить стойку. Следи за порядком этапов рецепта.", "Перед выдачей проверь, что заказ соответствует запросу посетителя.", "Чистая рабочая зона помогает не перепутать заказы." };
            if (npcRole.Contains("фотостудии"))
                return new[] { "Привет! Перед съёмкой проверь фокус, экспозицию и свет на площадке.", "Для предметного кадра следи, чтобы важные детали не обрезались.", "Перед передачей серии выбери только кадры, которые соответствуют заданию." };
            if (npcRole.Contains("бухгалтерии"))
                return new[] { "Привет! Сверяй учебные документы с реестром, а несовпадения отмечай отдельно.", "Не исправляй цифры наугад — сначала найди исходную запись.", "В отчёте разделяй подтверждённые данные и то, что ещё нужно уточнить." };
            if (npcRole.Contains("макета"))
                return new[] { "Привет! Начни с главного сообщения — зритель должен сразу понять идею.", "Проверь контраст текста и фона, чтобы макет оставался читаемым.", "Перед сдачей обязательно открой предпросмотр и проверь отступы." };
            if (npcRole.Contains("учебной лаборатории"))
                return new[] { "В этой тренировке используются только виртуальные макеты образцов.", "Внимательно сверяй маркировку с карточкой, а несовпадения отмечай отдельно.", "В конце проверь, что все записи учебного журнала заполнены." };
            if (npcRole.Contains("станции наблюдений"))
                return new[] { "Записывай только те признаки природы, которые действительно видны в макете.", "Для определения образца сверяй несколько признаков с учебной карточкой.", "Не делай выводов, которых не подтверждают наблюдения." };
            if (npcRole.Contains("монтажной студии"))
                return new[] { "Сначала собери логичную последовательность сцен, а затем проверь переходы.", "Сверяй звуковые события с изображением на временной шкале.", "Перед сдачей посмотри готовый ролик целиком в предпросмотре." };
            return new[] { "Привет! Если нужна помощь, внимательно прочитай описание текущего задания.", "Сначала осмотрись, а затем приступай к работе.", "Удачной смены!" };
        }

        public string GetNextDialogue(string taskType)
        {
            string dialogue = GetNextDialogue();
            if (isQueueCustomer) return dialogue;

            string progress;
            if (observedTotalSteps > 0 && observedCompletedSteps >= observedTotalSteps)
                progress = "\nСтатус смены: все " + observedTotalSteps + " этапа завершены. Отличная работа!";
            else if (observedTotalSteps > 0)
                progress = "\nСтатус смены: завершено " + observedCompletedSteps + " из " + observedTotalSteps + ".";
            else
                progress = "\nЯ буду следить за твоим прогрессом в этой смене.";

            if (!string.IsNullOrEmpty(currentTaskTitle) && observedCompletedSteps < observedTotalSteps)
                progress += "\nСледующий этап: " + currentTaskTitle + ".";
            return dialogue + progress + "\nСовет по заданию: " + GetTaskHint(taskType);
        }

        public void SetShiftProgress(int completedSteps, int totalSteps, string nextTask)
        {
            observedTotalSteps = Mathf.Max(0, totalSteps);
            observedCompletedSteps = Mathf.Clamp(completedSteps, 0, observedTotalSteps);
            currentTaskTitle = nextTask ?? string.Empty;
        }

        private string GetTaskHint(string taskType)
        {
            switch (taskType)
            {
                case "logic_debug": return "Сначала воспроизведи проблему, затем меняй только одну часть алгоритма и проверь результат.";
                case "flowchart_build": return "Начни с входных данных, затем обозначь действия и все развилки решения.";
                case "test_checklist": return "Проверь обычный сценарий, граничный случай и то, что результат можно повторить.";
                case "read_diagram": return "Сверь обозначения и подписи до начала работы. На учебном стенде не работай с реальными электросетями.";
                case "safe_circuit_assembly": return "Используй только виртуальные элементы тренажёра и сверяй каждый шаг со схемой.";
                case "diagnostics": return "Сравни показания с контрольными значениями и не делай вывод по одному признаку.";
                case "parcel_sort": return "Сверь код направления на каждой посылке с накладной, прежде чем выбирать зону.";
                case "route_planning": return "Сгруппируй отправления по направлению и избегай повторных пересечений маршрута.";
                case "load_cart": return "Сначала размести тяжёлые коробки устойчиво, затем проверь свободный доступ к остальным.";
                case "customer_dialogue": return "Уточни запрос посетителя и повтори его своими словами, прежде чем подтверждать заказ.";
                case "recipe_sequence": return "Соблюдай порядок рецепта и проверяй состав заказа перед финальным этапом.";
                case "order_delivery": return "Перед выдачей сверь готовый заказ с запросом посетителя.";
                case "camera_setup": return "Проверь фокус, экспозицию и направление света до съёмки.";
                case "composition": return "Оставь главный объект в визуальном центре и проверь края кадра.";
                case "shot_selection": return "Выбирай кадры по резкости, композиции и соответствию заданию.";
                case "record_check": return "Сверяй реквизиты документа с реестром и отмечай несовпадения отдельно.";
                case "number_compare": return "Пересчитай итог другим способом и проверь единицы измерения.";
                case "report": return "Раздели подтверждённые данные, промежуточные итоги и то, что ещё требует проверки.";
                case "layout_design": return "Начни с главного сообщения, затем расставь второстепенные элементы и отступы.";
                case "color_matching": return "Сохраняй достаточный контраст текста и фона, а палитру ограничь несколькими согласованными цветами.";
                case "design_review": return "Открой предпросмотр и проверь читаемость, выравнивание и края макета.";
                case "sample_label": return "Сверяй идентификатор каждого учебного образца с карточкой и не меняй подписи наугад.";
                case "lab_sequence": return "Следуй учебному протоколу по порядку и отмечай каждый завершённый этап.";
                case "quality_control": return "Проверь комплектность записей и отметь все несоответствия до завершения.";
                case "species_sort": return "Сравни несколько наблюдаемых признаков и не опирайся только на один.";
                case "habitat_match": return "Сопоставь условия среды с особенностями вида, которые указаны в карточке.";
                case "field_log": return "Записывай только наблюдаемые факты, дату и место учебного наблюдения.";
                case "clip_order": return "Собери последовательность так, чтобы начало, развитие и финал истории были понятны.";
                case "audio_sync": return "Сверь звуковые маркеры с движением и проверь синхронизацию в нескольких точках.";
                case "export_review": return "Проверь предпросмотр, длительность и целостность финального файла до сдачи.";
                case "inspect_patient": return "Это учебная симуляция: следуй экранному сценарию и передавай медицинские решения преподавателю.";
                case "review_record": return "Сверь учебную карту по разделам и не добавляй неподтверждённые сведения.";
                case "choose_safe_recommendation": return "Выбирай только вариант, который соответствует условиям учебного сценария.";
                default: return "Сначала прочитай условие, выполни этап по порядку и проверь результат перед сдачей.";
            }
        }

        public string GetNextDialogue()
        {
            if (isQueueCustomer)
            {
                if (patienceExpired)
                    return displayName + ": " + customerOrder + ". Похоже, ожидание слишком затянулось. Уточните, пожалуйста, статус заказа.";
                if (patienceWarned)
                    return displayName + ": Я всё ещё жду " + customerOrder + ". Подскажите, пожалуйста, сколько ещё осталось?";
                if (customerQueuePosition == 0)
                    return displayName + ": Здравствуйте! Я закажу " + customerOrder + ". Пожалуйста, проверьте заказ перед выдачей.";
                return displayName + ": Я в очереди, хочу " + customerOrder + ". Подожду своей очереди.";
            }
            if (dialogueLines == null || dialogueLines.Length == 0)
                return displayName + ": Привет! Удачной смены.";
            string line = displayName + ": " + dialogueLines[dialogueIndex];
            dialogueIndex = (dialogueIndex + 1) % dialogueLines.Length;
            return line;
        }

        public void ConfigureQueueCustomer(string order, int queuePosition, float patienceSeconds)
        {
            isQueueCustomer = true;
            customerOrder = string.IsNullOrEmpty(order) ? "напиток" : order;
            customerQueuePosition = Mathf.Max(0, queuePosition);
            customerPatience = Mathf.Max(20f, patienceSeconds);
            customerPatienceTotal = customerPatience;
            patienceWarned = false;
            patienceExpired = false;
            activityLabel = customerQueuePosition == 0 ? "Ожидает заказ" : "Стоит в очереди";
            if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                "\nЗаказ: " + customerOrder;
        }

        public void SetQueueSlot(int position, Vector3 localPosition)
        {
            if (!isQueueCustomer || servedCustomer) return;
            customerQueuePosition = Mathf.Max(0, position);
            queueMoveTarget = localPosition;
            queueMoveActive = true;
            activityLabel = customerQueuePosition == 0 ? "Следующий у стойки" : "Стоит в очереди";
            if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                "\nЗаказ: " + customerOrder;
        }

        public void MarkOrderServed()
        {
            if (!isQueueCustomer || servedCustomer) return;
            if (collaborating) EndCollaboration();
            if (collaborator != null)
            {
                WorkplaceNpcController partner = collaborator;
                collaborator = null;
                if (partner.collaborator == this) partner.collaborator = null;
                if (partner.collaborating) partner.EndCollaboration();
            }
            bool wasLate = patienceExpired;
            bool waitWasLong = patienceWarned;
            isQueueCustomer = false;
            servedCustomer = true;
            queueMoveActive = false;
            activityLabel = wasLate ? "Заказ выдан с задержкой" :
                (waitWasLong ? "Заказ выдан — спасибо за ожидание!" : "Заказ выдан быстро — отлично!");
            reacting = true;
            reactionTimer = 3.5f;
            if (nameText != null) nameText.text = baseLabel + "\n" +
                (wasLate ? "Спасибо, что всё-таки помогли." :
                    (waitWasLong ? "Спасибо за заказ и за помощь!" : "Спасибо за быстрое обслуживание!"));
        }

        public string CurrentCustomerOrder => isQueueCustomer ? customerOrder : string.Empty;
        public string DisplayName => displayName;
        public string Role => role;

        public void LinkCollaborator(WorkplaceNpcController partner, bool isReceiver)
        {
            if (partner == null || partner == this) return;
            collaborator = partner;
            collaborationReceiver = isReceiver;
        }

        private void BeginCollaboration()
        {
            if (collaborating || collaborationCooldown > 0f) return;
            collaborating = true;
            collaborationTimer = 2.4f;
            activityLabel = collaborationReceiver ? "Принимает передачу" : "Передаёт предмет";
            if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel;
        }

        private void CreateHandoffProp()
        {
            if (ownsHandoffProp || collaborator == null) return;
            bool coffeeOrder = role.Contains("бариста") || role.Contains("Ожидает") ||
                collaborator.role.Contains("бариста") || collaborator.role.Contains("Ожидает");
            GameObject item = GameObject.CreatePrimitive(coffeeOrder ? PrimitiveType.Cylinder : PrimitiveType.Cube);
            item.name = coffeeOrder ? "Визуальная чашка для передачи" : "Визуальная посылка для передачи";
            Collider itemCollider = item.GetComponent<Collider>();
            if (itemCollider != null) Destroy(itemCollider);
            item.transform.localScale = coffeeOrder ? new Vector3(.13f, .09f, .13f) : new Vector3(.24f, .18f, .2f);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader != null)
            {
                handoffMaterial = new Material(shader);
                Color itemColor = coffeeOrder ? new Color(.78f, .68f, .48f) : new Color(.62f, .39f, .2f);
                if (handoffMaterial.HasProperty("_BaseColor")) handoffMaterial.SetColor("_BaseColor", itemColor);
                else handoffMaterial.color = itemColor;
                item.GetComponent<Renderer>().sharedMaterial = handoffMaterial;
            }
            handoffProp = item;
            collaborator.handoffProp = item;
            ownsHandoffProp = true;
        }

        private void EndCollaboration()
        {
            collaborating = false;
            collaborationCooldown = 8f;
            if (ownsHandoffProp && handoffProp != null)
            {
                Destroy(handoffProp);
                if (handoffMaterial != null) Destroy(handoffMaterial);
                if (collaborator != null) collaborator.handoffProp = null;
                handoffProp = null;
                handoffMaterial = null;
                ownsHandoffProp = false;
            }
            activityLabel = isQueueCustomer
                ? (patienceExpired ? "Ожидание затянулось" : (customerQueuePosition == 0 ? "Ожидает заказ" : "Стоит в очереди"))
                : (workActivities != null && workActivities.Length > 0
                    ? workActivities[workActivityIndex] : "На рабочем месте");
            if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                (isQueueCustomer ? "\nЗаказ: " + customerOrder : "");
        }

        private string[] BuildWorkActivities(string npcRole)
        {
            if (npcRole.Contains("Разработчик") || npcRole.Contains("команде"))
                return new[] { "Печатает код", "Проверяет интерфейс", "Изучает задачу" };
            if (npcRole.Contains("Учебный стенд"))
                return new[] { "Объясняет задание", "Проверяет стенд", "Готовит следующий этап" };
            if (npcRole.Contains("склада") || npcRole.Contains("Складская"))
                return new[] { "Сканирует отправления", "Сверяет маркировку", "Готовит посылки" };
            if (npcRole.Contains("Приём"))
                return new[] { "Принимает отправления", "Проверяет накладные", "Распределяет посылки" };
            if (npcRole.Contains("Ожидает"))
                return new[] { "Выбирает напиток", "Ожидает заказ", "Осматривает меню" };
            if (npcRole.Contains("бариста"))
                return new[] { "Готовит заказ", "Проверяет чашки", "Убирает стойку" };
            if (npcRole.Contains("фотостудии"))
                return new[] { "Проверяет свет", "Готовит фон", "Отбирает кадры" };
            if (npcRole.Contains("бухгалтерии"))
                return new[] { "Сверяет документы", "Проверяет таблицу", "Готовит отчёт" };
            if (npcRole.Contains("макета"))
                return new[] { "Изучает бриф", "Проверяет палитру", "Смотрит предпросмотр" };
            if (npcRole.Contains("учебной лаборатории"))
                return new[] { "Сверяет маркировку", "Обновляет журнал", "Проверяет макеты" };
            if (npcRole.Contains("станции наблюдений"))
                return new[] { "Изучает образцы", "Записывает наблюдения", "Сравнивает среду" };
            if (npcRole.Contains("монтажной студии"))
                return new[] { "Собирает видеоряд", "Сверяет аудио", "Смотрит предпросмотр" };
            return new[] { "Выполняет рабочую задачу", "Проверяет результат" };
        }

        private void BuildCharacter(string displayName, string role, Color uniformColor)
        {
            Part("Корпус", PrimitiveType.Capsule, new Vector3(0f, 1.05f, 0f),
                new Vector3(.48f, .62f, .34f), uniformColor);
            Part("Голова", PrimitiveType.Sphere, new Vector3(0f, 1.88f, 0f),
                new Vector3(.34f, .36f, .34f), new Color(.78f, .62f, .49f));
            Part("Волосы", PrimitiveType.Sphere, new Vector3(0f, 2.04f, .015f),
                new Vector3(.35f, .2f, .35f), new Color(.19f, .16f, .14f));
            Part("Левая рука", PrimitiveType.Capsule, new Vector3(-.34f, 1.1f, 0f),
                new Vector3(.15f, .48f, .15f), uniformColor);
            Part("Правая рука", PrimitiveType.Capsule, new Vector3(.34f, 1.1f, 0f),
                new Vector3(.15f, .48f, .15f), uniformColor);
            Part("Левая нога", PrimitiveType.Capsule, new Vector3(-.14f, .38f, 0f),
                new Vector3(.16f, .42f, .17f), new Color(.16f, .19f, .22f));
            Part("Правая нога", PrimitiveType.Capsule, new Vector3(.14f, .38f, 0f),
                new Vector3(.16f, .42f, .17f), new Color(.16f, .19f, .22f));

            GameObject textObject = new GameObject("Имя и роль NPC");
            textObject.transform.SetParent(transform, false);
            textObject.transform.localPosition = new Vector3(0f, 2.35f, 0f);
            TextMesh text = textObject.AddComponent<TextMesh>();
            text.text = displayName + "\n" + role + "\n" + activityLabel;
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.fontSize = 34;
            text.characterSize = .025f;
            text.anchor = TextAnchor.LowerCenter;
            text.alignment = TextAlignment.Center;
            text.color = Color.white;
            label = textObject.transform;
            nameText = text;
            baseLabel = displayName + "\n" + role;
            Transform[] parts = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].name == "Левая рука") leftArm = parts[i];
                else if (parts[i].name == "Правая рука") rightArm = parts[i];
                else if (parts[i].name == "Голова") head = parts[i];
            }
        }

        private void Part(string partName, PrimitiveType type, Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = partName;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            if (renderer != null)
            {
                Color32 c = color;
                int key = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
                Material material;
                if (!npcMaterials.TryGetValue(key, out material))
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                    if (shader == null) shader = Shader.Find("Standard");
                    if (shader == null) shader = Shader.Find("Unlit/Color");
                    material = new Material(shader);
                    if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
                    else material.color = color;
                    material.enableInstancing = true;
                    npcMaterials[key] = material;
                }
                renderer.sharedMaterial = material;
            }
        }

        public void NotifyShiftProgress(bool completed, string taskTitle)
        {
            if (servedCustomer) return;
            reacting = completed;
            reactionTimer = completed ? 2.8f : 1.4f;
            if (nameText != null)
            {
                string normalizedTask = string.IsNullOrEmpty(taskTitle) ? string.Empty : taskTitle.ToLowerInvariant();
                bool servedCustomer = completed && role.Contains("Ожидает") && normalizedTask.Contains("заказ");
                bool cargoAccepted = completed && role.Contains("Приём") && normalizedTask.Contains("погружен");
                nameText.text = baseLabel + (servedCustomer ? "\nСпасибо за заказ!" :
                    (cargoAccepted ? "\nГруз принят! Тележка готова к отправке." :
                    (completed ? "\n✓ Этап выполнен" : "\nНовая задача")));
            }
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            idlePhase += delta;
            activityTimer -= delta;
            if (isQueueCustomer && !patienceExpired)
            {
                customerPatience -= delta;
                if (!patienceWarned && customerPatience <= customerPatienceTotal * .5f)
                {
                    patienceWarned = true;
                    activityLabel = "Ожидание затянулось";
                    if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                        "\nЗаказ: " + customerOrder;
                }
                if (customerPatience <= 0f)
                {
                    patienceExpired = true;
                    activityLabel = "Ожидание затянулось";
                    if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                        "\nЗаказ: " + customerOrder;
                }
            }
            if (queueMoveActive)
            {
                transform.localPosition = Vector3.MoveTowards(transform.localPosition, queueMoveTarget, delta * 1.05f);
                if ((transform.localPosition - queueMoveTarget).sqrMagnitude < .0025f)
                {
                    transform.localPosition = queueMoveTarget;
                    queueMoveActive = false;
                }
            }
            if (collaborationCooldown > 0f) collaborationCooldown -= delta;
            if (collaborating)
            {
                collaborationTimer -= delta;
                if (collaborationTimer <= 0f) EndCollaboration();
            }
            else if (collaborator != null && collaborator != this && !collaborator.collaborating &&
                collaborationCooldown <= 0f && collaborator.collaborationCooldown <= 0f &&
                Vector3.Distance(transform.position, collaborator.transform.position) <= 2.25f)
            {
                BeginCollaboration();
                collaborator.BeginCollaboration();
                CreateHandoffProp();
            }
            if (activityTimer <= 0f && !collaborating && !isQueueCustomer && workActivities != null && workActivities.Length > 0)
            {
                workActivityIndex = (workActivityIndex + 1) % workActivities.Length;
                activityLabel = workActivities[workActivityIndex];
                activityTimer = 5f + Mathf.Abs(Mathf.Sin(idlePhase * .41f)) * 2f;
                if (!reacting && nameText != null) nameText.text = baseLabel + "\n" + activityLabel;
            }
            workPhase += delta;
            if (ownsHandoffProp && handoffProp != null && collaborator != null)
                handoffProp.transform.position = (transform.position + collaborator.transform.position) * .5f + Vector3.up * 1.15f;

            if (reacting)
            {
                reactionTimer -= delta;
                if (reactionTimer <= 0f)
                {
                    reacting = false;
                    if (servedCustomer)
                    {
                        gameObject.SetActive(false);
                        return;
                    }
                    if (nameText != null) nameText.text = baseLabel + "\n" + activityLabel +
                        (isQueueCustomer ? "\nЗаказ: " + customerOrder : "");
                }
            }

            bool walking = false;
            if (!queueMoveActive && !collaborating && moving && waypoints != null && waypoints.Length > 1)
            {
                if (stopTimer > 0f)
                {
                    stopTimer -= delta;
                }
                else
                {
                    Vector3 target = waypoints[waypointIndex].position;
                    Vector3 flat = target - transform.position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude < .09f)
                    {
                        waypointIndex = (waypointIndex + 1) % waypoints.Length;
                        stopTimer = 1.8f + Mathf.Abs(Mathf.Sin(idlePhase * .37f)) * 1.7f;
                    }
                    else
                    {
                        walking = true;
                        Quaternion desired = Quaternion.LookRotation(flat.normalized, Vector3.up);
                        transform.rotation = Quaternion.Slerp(transform.rotation, desired, delta * 4f);
                        transform.position = Vector3.MoveTowards(transform.position, target, speed * delta);
                    }
                }
            }

            float gesture = reacting ? Mathf.Sin(reactionTimer * 8f) * .48f :
                (walking ? Mathf.Sin(workPhase * 5f) * .22f : Mathf.Sin(workPhase * 2.2f) * .12f);
            float leftWork = 0f;
            float rightWork = 0f;
            if (!walking && !reacting)
            {
                float cycle = Mathf.Sin(workPhase * 3.2f);
                if (role.Contains("Разработчик") || role.Contains("команде"))
                {
                    leftWork = 28f + cycle * 13f;
                    rightWork = -28f - Mathf.Sin(workPhase * 3.2f + 1.1f) * 13f;
                }
                else if (role.Contains("склада") || role.Contains("Приём"))
                {
                    leftWork = 18f + cycle * 24f;
                    rightWork = -18f - Mathf.Sin(workPhase * 2.4f + 1.2f) * 28f;
                }
                else if (role.Contains("бариста"))
                {
                    leftWork = 22f + cycle * 18f;
                    rightWork = -35f - Mathf.Sin(workPhase * 2.7f) * 20f;
                }
                else if (role.Contains("Учебный стенд"))
                {
                    leftWork = 12f + cycle * 10f;
                    rightWork = -12f - cycle * 10f;
                }
                else
                {
                    leftWork = gesture * 18f;
                    rightWork = -gesture * 18f;
                }
            }
            if (collaborating)
            {
                float passGesture = Mathf.Sin((2.4f - collaborationTimer) * 5f) * 22f;
                leftWork = collaborationReceiver ? 24f + passGesture : -24f - passGesture;
                rightWork = collaborationReceiver ? -18f : 18f;
            }
            if (leftArm != null) leftArm.localRotation = Quaternion.Euler(0f, 0f, leftWork + gesture * 12f);
            if (rightArm != null) rightArm.localRotation = Quaternion.Euler(0f, 0f, rightWork - gesture * 12f);
            if (head != null)
            {
                float look = reacting ? -.16f : Mathf.Sin(idlePhase * 1.25f) * .035f;
                head.localRotation = Quaternion.Slerp(head.localRotation,
                    Quaternion.Euler(look * Mathf.Rad2Deg, 0f, 0f), delta * 3f);
            }

            float bob = walking ? Mathf.Abs(Mathf.Sin(idlePhase * 5f)) * .025f :
                Mathf.Sin(idlePhase * 1.7f) * .012f;
            Vector3 scale = baseScale;
            scale.y = 1f + bob;
            transform.localScale = scale;

            if (label != null && viewCamera != null)
            {
                Vector3 direction = label.position - viewCamera.transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude > .001f)
                    label.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            }
        }

        private void OnDestroy()
        {
            foreach (Material material in npcMaterials.Values)
                if (material != null) Destroy(material);
        }
    }
}
