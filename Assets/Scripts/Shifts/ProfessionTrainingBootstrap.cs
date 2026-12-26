using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.InputSystem.UI;
using FirstDay.Career;
using FirstDay.Mobile;

namespace FirstDay.Shifts
{
    /// <summary>Мобильный тренажёр профессий с прокручиваемым каталогом смен.</summary>
    public sealed class ProfessionTrainingBootstrap : MonoBehaviour
    {
        [SerializeField] private TextAsset scenarioDatabase;

        private Font font;
        private ProfessionShiftRunner runner;
        private ProfessionWorkspaceBuilder workspace;
        private GameObject selectionPanel, taskPanel, resultPanel;
        private Text selectionSummary, taskName, taskDescription, taskProgress;
        private Text puzzlePrompt, feedbackText, resultSummary;
        private Transform optionRoot;
        private Button interactButton;
        private Button useButton;
        private Button talkButton;
        private WorkplaceNpcController nearbyNpc;
        private float npcCheckTimer;
        private int puzzleIndex;
        private PuzzleStep[] puzzleSteps;
        private readonly Dictionary<string, Text> professionCardLabels = new Dictionary<string, Text>();
        private readonly Dictionary<string, string> professionCardBaseText = new Dictionary<string, string>();
        private VirtualJoystick movementJoystick;
        private TouchCameraLook cameraLook;
        private ThirdPersonPlayer activePlayer;
        private CharacterController activeCharacterController;
        private GameObject mobileControlsRoot;
        private Renderer playerVisualRenderer;
        private Text viewModeLabel;
        private bool sideRequestAccepted;
        private bool sideRequestCompleted;
        private const int SideRequestCoins = 40;
        private const int SideRequestExperience = 15;

        private sealed class PuzzleStep
        {
            public readonly string prompt;
            public readonly string[] options;
            public int correctIndex;

            public PuzzleStep(string prompt, string[] options, int correct)
            {
                this.prompt = prompt;
                this.options = options;
                correctIndex = correct;
            }
        }

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            runner = gameObject.AddComponent<ProfessionShiftRunner>();
            runner.TaskChanged += OnTaskChanged;
            runner.MistakesChanged += OnMistakesChanged;
            workspace = gameObject.AddComponent<ProfessionWorkspaceBuilder>();
            workspace.DragDropMistake += RegisterCurrentMistake;
            workspace.CarryPlacementCompleted += OnCarryPlacementCompleted;
            BuildInterface();
            ShowSelection();
        }

        private void OnDestroy()
        {
            if (runner != null)
            {
                runner.TaskChanged -= OnTaskChanged;
                runner.MistakesChanged -= OnMistakesChanged;
            }
            if (workspace != null)
            {
                workspace.DragDropMistake -= RegisterCurrentMistake;
                workspace.CarryPlacementCompleted -= OnCarryPlacementCompleted;
            }
            Time.timeScale = 1f;
        }

        private void Update()
        {
            npcCheckTimer -= Time.unscaledDeltaTime;
            if (npcCheckTimer > 0f) return;
            npcCheckTimer = .2f;
            WorkplaceNpcController found = null;
            bool canTalk = taskPanel != null && taskPanel.activeInHierarchy &&
                activePlayer != null && workspace != null &&
                (optionRoot == null || !optionRoot.gameObject.activeSelf) &&
                workspace.TryGetNearbyNpc(activePlayer.transform, out found);
            nearbyNpc = canTalk ? found : null;
            if (talkButton != null)
            {
                bool show = nearbyNpc != null;
                if (talkButton.gameObject.activeSelf != show)
                    talkButton.gameObject.SetActive(show);
            }
        }

        private void RegisterCurrentMistake()
        {
            if (runner != null) runner.RegisterMistake();
        }

        private void OnMistakesChanged(int count)
        {
            if (taskProgress == null || runner == null || runner.CurrentTask == null) return;
            taskProgress.text = "ЗАДАНИЕ " + (runner.CompletedTasks + 1) + " ИЗ " +
                runner.TotalTasks + " · ОШИБКИ: " + count;
        }

        private void TalkToNearbyNpc()
        {
            if (nearbyNpc == null || activePlayer == null || workspace == null)
            {
                if (feedbackText != null) feedbackText.text = "Персонаж уже отошёл. Подойди к нему ближе.";
                if (talkButton != null) talkButton.gameObject.SetActive(false);
                return;
            }
            if (Vector3.Distance(activePlayer.transform.position, nearbyNpc.transform.position) > 3.2f)
            {
                nearbyNpc = null;
                if (talkButton != null) talkButton.gameObject.SetActive(false);
                feedbackText.text = "Подойди к персонажу ближе, чтобы поговорить.";
                return;
            }
            if (!sideRequestAccepted)
            {
                sideRequestAccepted = true;
                feedbackText.text = nearbyNpc.DisplayName +
                    ": Есть небольшое поручение. Проведи смену аккуратно — допусти не больше одной ошибки. За выполнение начислю 40 монет и 15 опыта.";
                Text talkLabel = talkButton != null ? talkButton.GetComponentInChildren<Text>() : null;
                if (talkLabel != null) talkLabel.text = "ПОРУЧЕНИЕ ПРИНЯТО";
                return;
            }

            string taskType = runner != null && runner.CurrentTask != null ? runner.CurrentTask.type : string.Empty;
            feedbackText.text = nearbyNpc.GetNextDialogue(taskType);
        }

        private void BuildInterface()
        {
            GameObject canvasObject = new GameObject("Интерфейс тренажёра",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;

            GameObject safe = new GameObject("Безопасная область", typeof(RectTransform));
            safe.transform.SetParent(canvas.transform, false);
            RectTransform safeRect = safe.GetComponent<RectTransform>();
            safeRect.anchorMin = Vector2.zero;
            safeRect.anchorMax = Vector2.one;
            safeRect.offsetMin = Vector2.zero;
            safeRect.offsetMax = Vector2.zero;
            safe.AddComponent<ClinicSafeArea>();

            EventSystem eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            }
            else if (eventSystem.GetComponent<InputSystemUIInputModule>() == null)
            {
                StandaloneInputModule legacyModule = eventSystem.GetComponent<StandaloneInputModule>();
                if (legacyModule != null)
                {
                    legacyModule.enabled = false;
                    Destroy(legacyModule);
                }
                eventSystem.gameObject.AddComponent<InputSystemUIInputModule>();
            }

            MakePanel(safe.transform, "Фон", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero,
                new Color(.035f, .07f, .11f, .30f));
            MakeText(safe.transform, "Название", "УЧЕБНЫЙ ЦЕНТР ПРОФЕССИЙ", 42,
                new Vector2(.5f, .94f), new Vector2(.5f, .94f), new Vector2(1250, 75), Vector2.zero,
                Color.white, TextAnchor.MiddleCenter);
            MakeText(safe.transform, "Подзаголовок", "Выбери профессию в прокручиваемом списке и выполни три задания смены", 23,
                new Vector2(.5f, .875f), new Vector2(.5f, .875f), new Vector2(1250, 55), Vector2.zero,
                new Color(.68f, .82f, .9f), TextAnchor.MiddleCenter);

            Button back = MakeButton(safe.transform, "Назад в меню", "В ГЛАВНОЕ МЕНЮ",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(250, 64), new Vector2(155, -55));
            back.onClick.AddListener(() => SceneManager.LoadScene("MainMenu"));

            selectionPanel = MakePanel(safe.transform, "Выбор профессии", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.035f, .07f, .11f, 0f)).gameObject;
            selectionPanel.GetComponent<Image>().raycastTarget = false;
            selectionSummary = MakeText(selectionPanel.transform, "Сводка карьеры", "", 20,
                new Vector2(.5f, .775f), new Vector2(.5f, .775f), new Vector2(1450, 105), Vector2.zero,
                new Color(.75f, .86f, .92f), TextAnchor.MiddleCenter);

            Transform professionContent = CreateProfessionScroll(selectionPanel.transform);
            CreateProfessionButton(professionContent, "Программист", "Логика, алгоритмы и тестирование", "programmer");
            CreateProfessionButton(professionContent, "Электромонтажник", "Безопасный учебный стенд", "electrician");
            CreateProfessionButton(professionContent, "Логист", "Сортировка и маршруты", "logistician");
            CreateProfessionButton(professionContent, "Бариста", "Общение и кофейня", "barista");
            CreateProfessionButton(professionContent, "Медсестра", "Учебная палата", "nurse");
            CreateProfessionButton(professionContent, "Архитектор", "Чертежи и макет здания", "architect");
            CreateProfessionButton(professionContent, "Фармацевт", "Каталог учебных упаковок", "pharmacist");
            CreateProfessionButton(professionContent, "Повар", "Учебная кухня", "chef");
            CreateProfessionButton(professionContent, "Фотограф", "Свет, композиция и кадр", "photographer");
            CreateProfessionButton(professionContent, "Бухгалтер", "Документы, расчёты и отчёты", "accountant");
            CreateProfessionButton(professionContent, "Графический дизайнер", "Макет, цвет и проверка", "graphic_designer");
            CreateProfessionButton(professionContent, "Лаборант", "Учебные образцы и контроль качества", "lab_technician");
            CreateProfessionButton(professionContent, "Биолог", "Природа, экосистемы и наблюдения", "biologist");
            CreateProfessionButton(professionContent, "Видеомонтажёр", "Монтаж, звук и финальная проверка", "video_editor");

            taskPanel = MakePanel(safe.transform, "Экран задания", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.035f, .07f, .11f, .58f)).gameObject;
            taskPanel.GetComponent<Image>().raycastTarget = false;
            taskName = MakeText(taskPanel.transform, "Название задания", "", 35,
                new Vector2(.5f, .84f), new Vector2(.5f, .84f), new Vector2(1400, 70), Vector2.zero,
                Color.white, TextAnchor.MiddleCenter);
            taskProgress = MakeText(taskPanel.transform, "Прогресс задания", "", 21,
                new Vector2(.5f, .775f), new Vector2(.5f, .775f), new Vector2(1100, 48), Vector2.zero,
                new Color(.35f, .82f, .86f), TextAnchor.MiddleCenter);
            taskDescription = MakeText(taskPanel.transform, "Описание задания", "", 22,
                new Vector2(.5f, .69f), new Vector2(.5f, .69f), new Vector2(1350, 90), Vector2.zero,
                new Color(.76f, .85f, .9f), TextAnchor.MiddleCenter);
            puzzlePrompt = MakeText(taskPanel.transform, "Вопрос мини игры", "", 27,
                new Vector2(.5f, .56f), new Vector2(.5f, .56f), new Vector2(1450, 100), Vector2.zero,
                new Color(.95f, .97f, 1f), TextAnchor.MiddleCenter);
            optionRoot = new GameObject("Варианты ответа", typeof(RectTransform)).transform;
            optionRoot.SetParent(taskPanel.transform, false);
            RectTransform optionRect = optionRoot.GetComponent<RectTransform>();
            optionRect.anchorMin = new Vector2(.5f, .5f);
            optionRect.anchorMax = new Vector2(.5f, .5f);
            optionRect.sizeDelta = new Vector2(1000, 520);
            optionRect.anchoredPosition = new Vector2(0, -20);
            feedbackText = MakeText(taskPanel.transform, "Обратная связь", "", 20,
                new Vector2(.5f, .13f), new Vector2(.5f, .13f), new Vector2(1300, 65), Vector2.zero,
                new Color(.55f, .87f, .77f), TextAnchor.MiddleCenter);
            interactButton = MakeButton(taskPanel.transform, "Осмотреть объект", "ОСМОТРЕТЬ ОБЪЕКТ",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(460, 76), new Vector2(0, 150));
            interactButton.onClick.AddListener(InteractWithWorkplace);
            useButton = MakeButton(taskPanel.transform, "Использовать объект", "ИСПОЛЬЗОВАТЬ ОБЪЕКТ",
                new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(460, 76), new Vector2(0, 65));
            useButton.onClick.AddListener(UseWorkplaceObject);
            useButton.gameObject.SetActive(false);

            talkButton = MakeButton(taskPanel.transform, "Поговорить с персонажем", "СПРОСИТЬ СОВЕТ",
                new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(340, 76), new Vector2(-210, 145));
            talkButton.onClick.AddListener(TalkToNearbyNpc);
            talkButton.gameObject.SetActive(false);

            Button leave = MakeButton(taskPanel.transform, "Отмена смены", "К ВЫБОРУ ПРОФЕССИЙ",
                new Vector2(0, 1), new Vector2(0, 1), new Vector2(340, 68), new Vector2(180, -55));
            leave.onClick.AddListener(ReturnToSelection);

            resultPanel = MakePanel(safe.transform, "Итоги смены", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.035f, .07f, .11f, 1f)).gameObject;
            MakeText(resultPanel.transform, "Заголовок итогов", "СМЕНА ЗАВЕРШЕНА", 44,
                new Vector2(.5f, .68f), new Vector2(.5f, .68f), new Vector2(1200, 90), Vector2.zero,
                Color.white, TextAnchor.MiddleCenter);
            resultSummary = MakeText(resultPanel.transform, "Результат смены", "", 25,
                new Vector2(.5f, .48f), new Vector2(.5f, .48f), new Vector2(1250, 220), Vector2.zero,
                new Color(.78f, .88f, .93f), TextAnchor.MiddleCenter);
            Button again = MakeButton(resultPanel.transform, "Другая профессия", "ВЫБРАТЬ ДРУГУЮ ПРОФЕССИЮ",
                new Vector2(.5f, .28f), new Vector2(.5f, .28f), new Vector2(620, 90), Vector2.zero);
            again.onClick.AddListener(ShowSelection);

            BuildMobileControls(safe.transform);
            taskPanel.SetActive(false);
            resultPanel.SetActive(false);
            if (mobileControlsRoot != null) mobileControlsRoot.SetActive(false);
        }

        private void BuildMobileControls(Transform parent)
        {
            mobileControlsRoot = new GameObject("Мобильное управление", typeof(RectTransform));
            mobileControlsRoot.transform.SetParent(parent, false);
            RectTransform rootRect = mobileControlsRoot.GetComponent<RectTransform>();
            rootRect.anchorMin = Vector2.zero;
            rootRect.anchorMax = Vector2.one;
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;

            GameObject lookArea = MakePanel(mobileControlsRoot.transform, "Зона обзора камеры",
                new Vector2(.53f, 0f), Vector2.one, Vector2.zero, Vector2.zero,
                new Color(1f, 1f, 1f, .001f));
            Image lookImage = lookArea.GetComponent<Image>();
            lookImage.raycastTarget = true;
            cameraLook = lookArea.AddComponent<TouchCameraLook>();

            GameObject joystickBase = MakePanel(mobileControlsRoot.transform, "Основа джойстика",
                new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(190f, 190f),
                new Vector2(145f, 145f), new Color(.08f, .16f, .22f, .72f));
            Image baseImage = joystickBase.GetComponent<Image>();
            baseImage.raycastTarget = true;
            movementJoystick = joystickBase.AddComponent<VirtualJoystick>();

            GameObject handle = MakePanel(joystickBase.transform, "Ручка джойстика",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(78f, 78f),
                Vector2.zero, new Color(.35f, .75f, .82f, .95f));
            Image handleImage = handle.GetComponent<Image>();
            handleImage.raycastTarget = false;
            movementJoystick.Configure(handle.GetComponent<RectTransform>(), 76f);

            MakeText(mobileControlsRoot.transform, "Подсказка управления",
                "ДЖОЙСТИК — ДВИЖЕНИЕ     ПРАВАЯ ЧАСТЬ — ОБЗОР КАМЕРЫ", 17,
                new Vector2(.5f, .035f), new Vector2(.5f, .035f),
                new Vector2(1000f, 42f), Vector2.zero,
                new Color(.88f, .94f, .97f, .9f), TextAnchor.MiddleCenter);

            Button viewButton = MakeButton(mobileControlsRoot.transform, "Переключение камеры",
                "ВИД: ОТ 3-ГО ЛИЦА", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(300f, 64f), new Vector2(-175f, -55f));
            viewModeLabel = viewButton.GetComponentInChildren<Text>();
            viewButton.onClick.AddListener(TogglePlayerView);

            // Зона обзора находится под кнопками и панелями интерфейса.
            mobileControlsRoot.transform.SetSiblingIndex(3);
        }

        private void TogglePlayerView()
        {
            if (activePlayer == null) return;
            activePlayer.ToggleView();
            if (playerVisualRenderer != null)
                playerVisualRenderer.enabled = !activePlayer.IsFirstPerson;
            if (viewModeLabel != null)
                viewModeLabel.text = activePlayer.IsFirstPerson ? "ВИД: ОТ 1-ГО ЛИЦА" : "ВИД: ОТ 3-ГО ЛИЦА";
        }

        private void SpawnProfessionPlayer()
        {
            RemoveProfessionPlayer();
            if (workspace == null || workspace.WorkspaceCamera == null || movementJoystick == null) return;

            GameObject playerObject = new GameObject("Игрок учебного центра");
            playerObject.transform.position = new Vector3(0f, .04f, -5.15f);
            activeCharacterController = playerObject.AddComponent<CharacterController>();
            activeCharacterController.height = 1.8f;
            activeCharacterController.radius = .32f;
            activeCharacterController.center = new Vector3(0f, .9f, 0f);
            activeCharacterController.stepOffset = .3f;
            activeCharacterController.skinWidth = .06f;
            activeCharacterController.minMoveDistance = .001f;

            activePlayer = playerObject.AddComponent<ThirdPersonPlayer>();
            activePlayer.Initialize(movementJoystick, workspace.WorkspaceCamera);

            GameObject visual = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            visual.name = "Визуальная модель игрока";
            visual.transform.SetParent(playerObject.transform, false);
            visual.transform.localPosition = new Vector3(0f, .9f, 0f);
            visual.transform.localScale = new Vector3(.65f, .9f, .65f);
            Collider visualCollider = visual.GetComponent<Collider>();
            if (visualCollider != null) Destroy(visualCollider);
            playerVisualRenderer = visual.GetComponent<Renderer>();
            if (playerVisualRenderer != null)
                playerVisualRenderer.material.color = new Color(.18f, .62f, .72f);

            if (cameraLook != null) cameraLook.Bind(activePlayer);
            if (viewModeLabel != null) viewModeLabel.text = "ВИД: ОТ 3-ГО ЛИЦА";
        }

        private void RemoveProfessionPlayer()
        {
            if (movementJoystick != null)
            {
                movementJoystick.OnPointerUp(null);
            }
            if (activePlayer != null) Destroy(activePlayer.gameObject);
            activePlayer = null;
            activeCharacterController = null;
            playerVisualRenderer = null;
            if (cameraLook != null)
            {
                cameraLook.Bind(null);
                cameraLook.enabled = true;
            }
        }

        private Transform CreateProfessionScroll(Transform parent)
        {
            GameObject root = new GameObject("Прокручиваемый список профессий",
                typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            root.transform.SetParent(parent, false);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(.045f, .035f);
            rootRect.anchorMax = new Vector2(.955f, .70f);
            rootRect.offsetMin = Vector2.zero;
            rootRect.offsetMax = Vector2.zero;
            Image background = root.GetComponent<Image>();
            background.color = new Color(.035f, .07f, .11f, .16f);
            background.raycastTarget = true;

            GameObject viewport = new GameObject("Область прокрутки профессий",
                typeof(RectTransform), typeof(Image), typeof(Mask));
            viewport.transform.SetParent(root.transform, false);
            RectTransform viewportRect = viewport.GetComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = new Vector2(8f, 8f);
            viewportRect.offsetMax = new Vector2(-8f, -8f);
            Image viewportImage = viewport.GetComponent<Image>();
            viewportImage.color = new Color(1f, 1f, 1f, .01f);
            viewportImage.raycastTarget = true;
            viewport.GetComponent<Mask>().showMaskGraphic = false;

            GameObject content = new GameObject("Карточки профессий",
                typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(viewport.transform, false);
            RectTransform contentRect = content.GetComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(.5f, 1f);
            contentRect.anchoredPosition = Vector2.zero;
            contentRect.sizeDelta = Vector2.zero;

            GridLayoutGroup grid = content.GetComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(520f, 118f);
            grid.spacing = new Vector2(16f, 16f);
            grid.padding = new RectOffset(12, 12, 12, 12);
            grid.startCorner = GridLayoutGroup.Corner.UpperLeft;
            grid.startAxis = GridLayoutGroup.Axis.Horizontal;
            grid.childAlignment = TextAnchor.UpperCenter;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 3;

            ContentSizeFitter fitter = content.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ScrollRect scroll = root.GetComponent<ScrollRect>();
            scroll.viewport = viewportRect;
            scroll.content = contentRect;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.inertia = true;
            scroll.decelerationRate = .16f;
            scroll.scrollSensitivity = 42f;
            return content.transform;
        }

        private void CreateProfessionButton(Transform parent, string title, string subtitle,
            string professionId)
        {
            ProfessionCareerProgress progress = CareerProgression.GetProfessionProgress(professionId);
            string careerLine = progress == null ? "" :
                "\nУРОВЕНЬ " + progress.level + " · XP: " + (progress.experience % 100) +
                "/100 · СМЕН: " + progress.completedShifts +
                "\nРЕКОРД: " + (progress.bestStars > 0
                    ? new string('★', progress.bestStars) + new string('☆', 3 - progress.bestStars)
                    : "ещё не установлен");
            string baseText = title.ToUpperInvariant() + "\n" + subtitle;
            Button button = MakeButton(parent, "Профессия " + title,
                baseText + careerLine, Vector2.zero, Vector2.one, new Vector2(520, 118), Vector2.zero);
            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 17;
                professionCardLabels[professionId] = label;
                professionCardBaseText[professionId] = baseText;
            }
            button.onClick.AddListener(() => StartProfession(professionId));
        }

        private void StartProfession(string professionId)
        {
            if (scenarioDatabase == null)
            {
                selectionSummary.text = "Не найден файл сценариев. Пересоздай сцены через меню «Первая смена».";
                return;
            }

            sideRequestAccepted = false;
            sideRequestCompleted = false;
            if (talkButton != null)
            {
                Text talkLabel = talkButton.GetComponentInChildren<Text>();
                if (talkLabel != null) talkLabel.text = "СПРОСИТЬ СОВЕТ";
            }
            selectionPanel.SetActive(false);
            if (workspace != null) workspace.Build(professionId);
            if (mobileControlsRoot != null) mobileControlsRoot.SetActive(true);
            SpawnProfessionPlayer();
            taskPanel.SetActive(true);
            resultPanel.SetActive(false);
            feedbackText.text = "";
            if (!runner.BeginShift(scenarioDatabase, professionId))
            {
                taskPanel.SetActive(false);
                selectionPanel.SetActive(true);
                selectionSummary.text = "Не удалось запустить смену. Проверь ID профессии и JSON сценариев.";
            }
        }

        private void OnTaskChanged(ShiftTaskData task, int completed, int total)
        {
            if (workspace != null)
                workspace.UpdateNpcShiftProgress(completed, total, task != null ? task.title : "Смена завершена");

            if (task == null)
            {
                if (runner != null && runner.IsComplete)
                {
                    if (workspace != null) workspace.NotifyNpcShiftProgress(true, "Смена завершена");
                    ShowResults();
                }
                return;
            }

            if (completed > 0 && workspace != null)
                workspace.NotifyNpcShiftProgress(true, task.title);

            puzzleIndex = 0;
            string activeOrder = workspace != null ? workspace.GetCurrentCustomerOrder() : string.Empty;
            if (runner.ActiveProfession != null && runner.ActiveProfession.id == "chef" && string.IsNullOrEmpty(activeOrder))
                activeOrder = "овощное рагу";
            puzzleSteps = BuildPuzzle(task.type, activeOrder);
            ShufflePuzzleOptions();
            taskName.text = runner.ActiveProfession.name + " — " + task.title;
            taskDescription.text = task.description + "\n" + task.interaction +
                (!string.IsNullOrEmpty(activeOrder) &&
                 (task.type == "customer_dialogue" || task.type == "recipe_sequence" || task.type == "order_delivery")
                    ? (runner.ActiveProfession.id == "chef" ? "\nЗАКАЗ КУХНИ: " : "\nТЕКУЩИЙ ЗАКАЗ ПОСЕТИТЕЛЯ: ") + activeOrder : string.Empty);
            taskProgress.text = "ЗАДАНИЕ " + (completed + 1) + " ИЗ " + total +
                " · ОШИБКИ: " + (runner == null ? 0 : runner.MistakeCount);
            if (workspace != null) workspace.SetTaskTarget(task.type);
            if (interactButton != null)
            {
                interactButton.gameObject.SetActive(true);
                interactButton.interactable = true;
            }
            nearbyNpc = null;
            if (talkButton != null) talkButton.gameObject.SetActive(false);
            if (useButton != null)
            {
                useButton.gameObject.SetActive(false);
                useButton.interactable = true;
            }
            optionRoot.gameObject.SetActive(false);
            puzzlePrompt.text = "Камера наведена на нужную 3D-станцию. Осмотри её, чтобы открыть задание.";
            feedbackText.text = "Нажми «ОСМОТРЕТЬ ОБЪЕКТ», чтобы подтвердить осмотр станции.";
        }

        private void InteractWithWorkplace()
        {
            if (runner == null || runner.CurrentTask == null || workspace == null) return;

            if (activePlayer == null || !workspace.TryInteract(runner.CurrentTask.type, activePlayer.transform))
            {
                feedbackText.text = "Подойди ближе к станции и наведи на неё центр камеры, затем повтори осмотр.";
                return;
            }

            if (interactButton != null) interactButton.interactable = false;

            string taskType = runner.CurrentTask.type;
            bool logisticsCarryTask = taskType == "load_cart" && runner.ActiveProfession != null &&
                runner.ActiveProfession.id == "logistician";
            if (logisticsCarryTask)
            {
                if (interactButton != null) interactButton.gameObject.SetActive(false);
                if (useButton != null)
                {
                    useButton.gameObject.SetActive(true);
                    useButton.interactable = true;
                    Text label = useButton.GetComponentInChildren<Text>();
                    if (label != null) label.text = "ВЗЯТЬ КОРОБКУ";
                }
                puzzlePrompt.text = "ПОГРУЗИ КОРОБКУ НА ПЛАТФОРМУ ТЕЛЕЖКИ";
                feedbackText.text = "Подойди к большой коробке, наведи на неё камеру и нажми «ВЗЯТЬ КОРОБКУ». Затем наведи камеру на платформу тележки и положи груз.";
                return;
            }
            if (UsesDragDropTask(taskType))
            {
                puzzlePrompt.text = "РАЗМЕСТИ ПРЕДМЕТЫ ПО ПОДПИСАННЫМ ЗОНАМ";
                feedbackText.text = "Зажми каждый 3D-предмет и перетащи его в правильную зону. За неверное размещение начисляется ошибка.";
                if (cameraLook != null) cameraLook.enabled = false;
                bool started = workspace.BeginDragDropTask(taskType, () =>
                {
                    if (cameraLook != null) cameraLook.enabled = true;
                    optionRoot.gameObject.SetActive(true);
                    feedbackText.text = "Все предметы размещены правильно. Заверши проверку задания.";
                    RenderPuzzleStep();
                });
                if (!started)
                {
                    if (cameraLook != null) cameraLook.enabled = true;
                    workspace.SetTaskTarget(taskType);
                    if (interactButton != null) interactButton.interactable = true;
                    feedbackText.text = "Не удалось запустить 3D-упражнение. Проверь станцию и повтори осмотр.";
                }
                return;
            }

            if (interactButton != null) interactButton.gameObject.SetActive(false);
            if (useButton != null)
            {
                useButton.gameObject.SetActive(true);
                useButton.interactable = true;
                Text label = useButton.GetComponentInChildren<Text>();
                if (label != null) label.text = workspace.GetCurrentActionLabel();
            }
            puzzlePrompt.text = "СТАНЦИЯ ОСМОТРЕНА. ПОДОЙДИ К ОБЪЕКТУ И ИСПОЛЬЗУЙ ЕГО.";
            feedbackText.text = "Наведи центр камеры на станцию и нажми «ИСПОЛЬЗОВАТЬ ОБЪЕКТ».";
        }

        private bool UsesDragDropTask(string taskType)
        {
            switch (taskType)
            {
                case "parcel_sort":
                case "safe_circuit_assembly":
                case "recipe_sequence":
                case "flowchart_build":
                case "load_cart":
                case "sample_label":
                case "lab_sequence":
                case "quality_control":
                case "species_sort":
                case "habitat_match":
                case "field_log":
                case "clip_order":
                case "audio_sync":
                case "layout_design":
                case "composition":
                case "shot_selection":
                    return true;
                default:
                    return false;
            }
        }

        private void OnCarryPlacementCompleted()
        {
            if (runner == null || runner.CurrentTask == null || runner.ActiveProfession == null) return;
            if (runner.ActiveProfession.id != "logistician" || runner.CurrentTask.type != "load_cart") return;

            if (runner.CompleteCurrentTask())
            {
                if (workspace != null)
                    workspace.NotifyNpcShiftProgress(true, "Груз погружен на тележку");
                feedbackText.text = "Отлично! Коробка закреплена на платформе. Сотрудник склада принял груз.";
                if (resultSummary != null && resultPanel != null && resultPanel.activeInHierarchy)
                    resultSummary.text += "\n\nФинальное задание: груз правильно размещён на платформе тележки.";
            }
        }

        private void UseWorkplaceObject()
        {
            if (runner == null || runner.CurrentTask == null || workspace == null || activePlayer == null)
                return;

            string message;
            if (workspace.TryUseFocusedProp(activePlayer.transform, out message))
            {
                Text useLabel = useButton != null ? useButton.GetComponentInChildren<Text>() : null;
                if (useLabel != null) useLabel.text = workspace.IsCarryingObject ? "ПОЛОЖИТЬ ПРЕДМЕТ" : "ИСПОЛЬЗОВАТЬ ОБЪЕКТ";
                feedbackText.text = message;
                return;
            }

            if (runner.CurrentTask.type == "load_cart" && runner.ActiveProfession != null &&
                runner.ActiveProfession.id == "logistician")
            {
                feedbackText.text = "Сначала возьми большую коробку со склада. Поставить её нужно именно на платформу тележки.";
                return;
            }

            if (!workspace.TryUseCurrentTask(runner.CurrentTask.type, activePlayer.transform, out message))
            {
                feedbackText.text = message;
                return;
            }

            if (useButton != null)
            {
                useButton.interactable = false;
                useButton.gameObject.SetActive(false);
            }

            optionRoot.gameObject.SetActive(true);
            feedbackText.text = message;
            RenderPuzzleStep();
        }

        private void ShufflePuzzleOptions()
        {
            if (puzzleSteps == null) return;
            for (int stepIndex = 0; stepIndex < puzzleSteps.Length; stepIndex++)
            {
                PuzzleStep step = puzzleSteps[stepIndex];
                string answer = step.options[step.correctIndex];
                for (int i = step.options.Length - 1; i > 0; i--)
                {
                    int swapIndex = UnityEngine.Random.Range(0, i + 1);
                    string temporary = step.options[i];
                    step.options[i] = step.options[swapIndex];
                    step.options[swapIndex] = temporary;
                }
                for (int i = 0; i < step.options.Length; i++)
                {
                    if (step.options[i] == answer)
                    {
                        step.correctIndex = i;
                        break;
                    }
                }
            }
        }

        private void RenderPuzzleStep()
        {
            for (int i = optionRoot.childCount - 1; i >= 0; i--)
                Destroy(optionRoot.GetChild(i).gameObject);

            if (puzzleSteps == null || puzzleSteps.Length == 0)
            {
                feedbackText.text = "Для этого типа задания пока нет учебной механики.";
                return;
            }

            PuzzleStep step = puzzleSteps[puzzleIndex];
            puzzlePrompt.text = step.prompt + "  (" + (puzzleIndex + 1) + "/" + puzzleSteps.Length + ")";
            float startY = 190f;
            for (int i = 0; i < step.options.Length; i++)
            {
                int choice = i;
                Button option = MakeButton(optionRoot, "Вариант " + (i + 1), step.options[i],
                    new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                    new Vector2(960, 100), new Vector2(0, startY - i * 118f));
                option.onClick.AddListener(() => ChooseOption(choice));
            }
        }

        private void ChooseOption(int choice)
        {
            if (puzzleSteps == null || puzzleIndex < 0 || puzzleIndex >= puzzleSteps.Length) return;
            PuzzleStep step = puzzleSteps[puzzleIndex];
            if (choice != step.correctIndex)
            {
                if (runner != null) runner.RegisterMistake();
                feedbackText.text = "Это неверный вариант. Перечитай условие и попробуй ещё раз. Ошибок: " +
                    (runner == null ? 0 : runner.MistakeCount);
                return;
            }

            puzzleIndex++;
            if (puzzleIndex < puzzleSteps.Length)
            {
                feedbackText.text = "Верно! Следующий этап.";
                RenderPuzzleStep();
                return;
            }

            ShiftTaskData finishedTask = runner.CurrentTask;
            string finishedOrder = workspace != null ? workspace.GetCurrentCustomerOrder() : string.Empty;
            if (runner.ActiveProfession != null && runner.ActiveProfession.id == "chef" && string.IsNullOrEmpty(finishedOrder))
                finishedOrder = "овощное рагу";
            if (!runner.CompleteCurrentTask())
            {
                feedbackText.text = "Не удалось засчитать задачу. Проверь состояние смены.";
                return;
            }
            if (finishedTask != null && finishedTask.type == "recipe_sequence" && workspace != null)
            {
                workspace.PrepareCurrentDrink(finishedOrder);
                feedbackText.text = runner.ActiveProfession != null && runner.ActiveProfession.id == "chef"
                    ? "Учебное блюдо готовится. После появления подачи можно перейти к проверке тарелки."
                    : "Напиток готовится в кофемашине. Дождись зелёного индикатора и забери чашку.";
            }
            else if (finishedTask != null && finishedTask.type == "order_delivery" &&
                runner.ActiveProfession != null && runner.ActiveProfession.id == "chef")
                feedbackText.text = "Учебная подача сверена с карточкой блюда.";
            else if (finishedTask != null && finishedTask.type == "order_delivery" &&
                workspace != null && workspace.ServeCurrentCustomer())
                feedbackText.text = "Чашка передана посетителю. Следующий клиент подходит к стойке.";
        }

        private PuzzleStep[] BuildPuzzle(string type, string activeOrder)
        {
            switch (type)
            {
                case "logic_debug":
                    return new[]
                    {
                        new PuzzleStep("Какое правило не пропустит пустую заявку?",
                            new[] { "Проверить заполнение обязательных полей", "Принимать любую заявку без проверки" }, 0),
                        new PuzzleStep("Что сделать после исправления логики?",
                            new[] { "Повторно запустить тесты", "Удалить тесты" }, 0)
                    };
                case "flowchart_build":
                    return new[]
                    {
                        new PuzzleStep("Какой блок начинает алгоритм?",
                            new[] { "Старт", "Условие", "Результат" }, 0),
                        new PuzzleStep("Какой блок проверяет правило?",
                            new[] { "Завершение", "Условие", "Старт" }, 1),
                        new PuzzleStep("Что ставят после проверки, чтобы показать итог?",
                            new[] { "Результат / конец", "Ещё один старт" }, 0)
                    };
                case "test_checklist":
                    return new[]
                    {
                        new PuzzleStep("Какой тест проверяет край допустимого диапазона?",
                            new[] { "Проверка граничного значения", "Случайный цвет кнопки" }, 0),
                        new PuzzleStep("Что сравнивают при проверке?",
                            new[] { "Ожидаемый и фактический результат", "Два случайных названия" }, 0)
                    };
                case "read_diagram":
                    return new[]
                    {
                        new PuzzleStep("В условной легенде тренажёра круг с буквой «И» означает…",
                            new[] { "Индикатор", "Маршрут", "Архив" }, 0),
                        new PuzzleStep("Что нужно сделать с символом на стенде?",
                            new[] { "Найти точно такой же символ в легенде", "Выбрать похожий на глаз" }, 0)
                    };
                case "safe_circuit_assembly":
                    return new[]
                    {
                        new PuzzleStep("На карточке показан модуль с маркировкой A. Какой игровой элемент выбрать?",
                            new[] { "Модуль A", "Модуль B", "Модуль C" }, 0),
                        new PuzzleStep("Второй слот помечен символом ◇. Какой элемент подходит?",
                            new[] { "Круг ○", "Ромб ◇", "Треугольник △" }, 1),
                        new PuzzleStep("Что нажать после заполнения всех отмеченных слотов?",
                            new[] { "Проверить учебный макет", "Сбросить сцену" }, 0)
                    };
                case "diagnostics":
                    return new[]
                    {
                        new PuzzleStep("На панели тренажёра написано «Нет сигнала датчика». Что записать в отчёт?",
                            new[] { "Проверить статус учебного датчика", "Отметить систему исправной" }, 0),
                        new PuzzleStep("После проверки появился статус «Готово». Как завершить этап?",
                            new[] { "Сохранить результат проверки", "Изменить схему наугад" }, 0)
                    };
                case "parcel_sort":
                    return new[]
                    {
                        new PuzzleStep("На посылке указано направление «СЕВЕР». Куда её поместить?",
                            new[] { "В зону Севера", "В зону Юга", "В зону Запада" }, 0),
                        new PuzzleStep("На следующей посылке написано «ВОСТОК». Выбери зону.",
                            new[] { "Запад", "Восток", "Север" }, 1),
                        new PuzzleStep("Что проверить перед завершением сортировки?",
                            new[] { "Все направления совпадают с маркировкой", "Цвет коробки совпадает с формой стола" }, 0)
                    };
                case "route_planning":
                    return new[]
                    {
                        new PuzzleStep("Какой учебный маршрут короче: A (4 + 3 условные единицы) или B (5 + 5)?",
                            new[] { "Маршрут A — 7", "Маршрут B — 10" }, 0),
                        new PuzzleStep("Что важнее всего проверить перед подтверждением маршрута?",
                            new[] { "Порядок точек и временные ограничения", "Только цвет линии" }, 0)
                    };
                case "load_cart":
                    return new[]
                    {
                        new PuzzleStep("Куда в игровом складе помещают хрупкую коробку?",
                            new[] { "На отмеченную верхнюю полку", "В случайное место" }, 0),
                        new PuzzleStep("Что проверить перед отправкой тележки?",
                            new[] { "Маркировку и список отправлений", "Только внешний цвет тележки" }, 0)
                    };
                case "customer_dialogue":
                    bool isNurseDialogue = runner.ActiveProfession != null && runner.ActiveProfession.id == "nurse";
                    return new[]
                    {
                        new PuzzleStep(isNurseDialogue
                                ? "Пациенту нужно объяснить следующий учебный этап. Что важно сделать?"
                                : "Гость заказал: " + (string.IsNullOrEmpty(activeOrder) ? "позицию по меню" : activeOrder) +
                                  ". Что важно сделать перед подтверждением?",
                            isNurseDialogue
                                ? new[] { "Объяснить простыми словами и уточнить, всё ли понятно", "Использовать непонятные сокращения" }
                                : new[] { "Уточнить и повторить все пожелания гостя", "Самостоятельно заменить состав" }, 0),
                        new PuzzleStep(isNurseDialogue ? "Как убедиться, что объяснение понятно?" : "Как подтвердить заказ?",
                            isNurseDialogue
                                ? new[] { "Попросить пациента своими словами повторить следующий шаг", "Не задавать уточняющих вопросов" }
                                : new[] { "Повторить позицию и особые пожелания", "Завершить диалог без проверки" }, 0)
                    };
                case "recipe_sequence":
                    string recipeAction = activeOrder.Contains("рагу") ? "Подготовить овощи и собрать рагу" :
                        (activeOrder.Contains("чай") ? "Заварить чай и добавить лимон" :
                        (activeOrder.Contains("какао") ? "Смешать какао с указанной основой" :
                            "Приготовить эспрессо и вспенить молоко"));
                    return new[]
                    {
                        new PuzzleStep("Готовим заказ: " + (string.IsNullOrEmpty(activeOrder) ? "напиток" : activeOrder) +
                            ". С чего начать?",
                            new[] { "Подготовить чистую чашку и нужную основу", "Сразу передать пустой поднос" }, 0),
                        new PuzzleStep("Какой этап соответствует этому заказу?",
                            new[] { recipeAction, "Добавить случайные ингредиенты" }, 0),
                        new PuzzleStep("Что проверить перед выдачей?",
                            new[] { "Сверить напиток и пожелания с карточкой заказа", "Выбрать случайный состав" }, 0)
                    };
                case "order_delivery":
                    return new[]
                    {
                        new PuzzleStep("На подносе должен быть заказ: " +
                            (string.IsNullOrEmpty(activeOrder) ? "напиток по карточке" : activeOrder) +
                            ". Что выбрать?",
                            new[] { "Поднос с нужным напитком и салфеткой", "Поднос с другой чашкой" }, 0),
                        new PuzzleStep("Гость получил именно свой заказ. Что сделать дальше?",
                            new[] { "Вежливо передать чашку и подтвердить выдачу", "Заменить заказ без согласования" }, 0)
                    };
                case "camera_setup":
                    return new[]
                    {
                        new PuzzleStep("Перед предметной съёмкой что следует проверить в первую очередь?",
                            new[] { "Фокус, экспозицию и условия освещения", "Сразу включить максимальный цифровой зум" }, 0),
                        new PuzzleStep("Как уменьшить риск смазанного кадра?",
                            new[] { "Надёжно зафиксировать камеру и проверить выдержку по условиям сцены", "Двигать камеру во время снимка" }, 0)
                    };
                case "composition":
                    return new[]
                    {
                        new PuzzleStep("Как лучше расположить главный объект в учебном кадре?",
                            new[] { "Использовать направляющие и оставить объекту визуальное пространство", "Прижать объект к самому краю без причины" }, 0),
                        new PuzzleStep("Что стоит проверить по краям кадра?",
                            new[] { "Нет ли случайно обрезанных важных деталей", "Только цвет рамки камеры" }, 0)
                    };
                case "shot_selection":
                    return new[]
                    {
                        new PuzzleStep("Заказ требует чёткий снимок предмета. Какой кадр выбрать?",
                            new[] { "Резкий кадр с верной экспозицией и полным объектом", "Размытый кадр с обрезанной частью предмета" }, 0),
                        new PuzzleStep("Перед передачей серии что нужно сделать?",
                            new[] { "Проверить соответствие каждого выбранного кадра заданию", "Выбрать снимки только по яркости" }, 0)
                    };
                case "record_check":
                    return new[]
                    {
                        new PuzzleStep("В учебном документе номер записи отличается от реестра. Что сделать?",
                            new[] { "Отметить расхождение и сверить исходные документы", "Изменить номер наугад" }, 0),
                        new PuzzleStep("Как проверить комплект документов?",
                            new[] { "Сопоставить даты, номера и обязательные поля", "Проверить только цвет папки" }, 0)
                    };
                case "number_compare":
                    return new[]
                    {
                        new PuzzleStep("В учебной таблице две строки: 120 и 80. Какова их сумма?",
                            new[] { "200", "190", "210" }, 0),
                        new PuzzleStep("В реестре указано 250 вместо рассчитанных 200. Что правильно?",
                            new[] { "Зафиксировать расхождение и перепроверить исходные записи", "Сразу заменить значение без проверки" }, 0)
                    };
                case "report":
                    return new[]
                    {
                        new PuzzleStep("Что должно быть в итоговом учебном отчёте?",
                            new[] { "Проверенные данные, найденные расхождения и понятный вывод", "Предположения без источников" }, 0),
                        new PuzzleStep("Как обозначить непроверенное значение?",
                            new[] { "Отдельно пометить его как требующее уточнения", "Представить его как подтверждённый факт" }, 0)
                    };
                case "layout_design":
                    return new[]
                    {
                        new PuzzleStep("Как помочь зрителю быстро понять главный смысл макета?",
                            new[] { "Создать ясную иерархию заголовка и основного текста", "Сделать все элементы одинаково заметными" }, 0),
                        new PuzzleStep("Что важно сохранить при размещении элементов?",
                            new[] { "Выравнивание, отступы и читаемость", "Случайные размеры и интервалы" }, 0)
                    };
                case "color_matching":
                    return new[]
                    {
                        new PuzzleStep("Как выбрать цвета для текста и фона?",
                            new[] { "Проверить достаточный контраст и читаемость", "Сделать текст и фон почти одного оттенка" }, 0),
                        new PuzzleStep("Как не полагаться только на цветовую разницу?",
                            new[] { "Добавить подписи, форму или значки", "Убрать все подписи и обозначения" }, 0)
                    };
                case "design_review":
                    return new[]
                    {
                        new PuzzleStep("Что проверить перед сдачей макета?",
                            new[] { "Текст, отступы, выравнивание и соответствие заданию", "Только название файла" }, 0),
                        new PuzzleStep("Что сделать после исправлений?",
                            new[] { "Повторно открыть предпросмотр и проверить итог", "Сразу закрыть редактор без проверки" }, 0)
                    };
                case "sample_label":
                    return new[]
                    {
                        new PuzzleStep("На учебной пробе код L-204. Какую карточку выбрать?",
                            new[] { "L-204", "L-240", "L-024" }, 0),
                        new PuzzleStep("Что делать, если маркировка на контейнере не совпадает с журналом?",
                            new[] { "Отложить запись и запросить повторную сверку", "Самостоятельно угадать правильный код" }, 0)
                    };
                case "lab_sequence":
                    return new[]
                    {
                        new PuzzleStep("Какой порядок описывает безопасную учебную работу с макетами?",
                            new[] { "Прочитать инструкцию тренажёра, сверить карточку, записать результат", "Сначала смешать неизвестные материалы" }, 0),
                        new PuzzleStep("Что делать после завершения учебной серии?",
                            new[] { "Проверить журнал и отметить пропущенные поля", "Оставить журнал пустым" }, 0)
                    };
                case "quality_control":
                    return new[]
                    {
                        new PuzzleStep("В контрольном листе не заполнено обязательное поле. Что верно?",
                            new[] { "Отметить запись как неполную до уточнения", "Считать проверку успешной без данных" }, 0),
                        new PuzzleStep("Как подтвердить качество учебной записи?",
                            new[] { "Сопоставить её с исходной карточкой и журналом", "Выбрать результат наугад" }, 0)
                    };
                case "species_sort":
                    return new[]
                    {
                        new PuzzleStep("У образца широкие листья и зелёная окраска. Что лучше сделать?",
                            new[] { "Сравнить все признаки с учебным справочником", "Определить вид только по одному признаку" }, 0),
                        new PuzzleStep("Два образца похожи. Как действовать?",
                            new[] { "Сверить дополнительные признаки и оставить сомнение отмеченным", "Выбрать любой вариант без проверки" }, 0)
                    };
                case "habitat_match":
                    return new[]
                    {
                        new PuzzleStep("Для какого участка в тренажёре характерны влажная почва и тенистая среда?",
                            new[] { "Лесная опушка у ручья", "Сухая каменистая площадка" }, 0),
                        new PuzzleStep("Что важно учитывать при сравнении местообитаний?",
                            new[] { "Набор условий среды, а не один отдельный признак", "Только цвет макета" }, 0)
                    };
                case "field_log":
                    return new[]
                    {
                        new PuzzleStep("Как записывать наблюдение, если вид определить не удалось?",
                            new[] { "Записать видимые признаки и отметить неопределённость", "Придумать название вида" }, 0),
                        new PuzzleStep("Какая запись полезнее для дальнейшего анализа?",
                            new[] { "Дата, место и конкретные наблюдаемые признаки", "Только фраза «что-то видел»" }, 0)
                    };
                case "clip_order":
                    return new[]
                    {
                        new PuzzleStep("Какой фрагмент обычно открывает короткий учебный ролик?",
                            new[] { "Вступление, которое знакомит с темой", "Финальные титры" }, 0),
                        new PuzzleStep("Что проверить при сборке последовательности?",
                            new[] { "Логические переходы между соседними сценами", "Только номера файлов" }, 0)
                    };
                case "audio_sync":
                    return new[]
                    {
                        new PuzzleStep("Что помогает проверить синхронизацию речи и видео?",
                            new[] { "Совпадение заметных звуковых событий с движением в кадре", "Цвет дорожки на таймлайне" }, 0),
                        new PuzzleStep("Если звук начинается раньше нужного момента, что сделать?",
                            new[] { "Скорректировать положение клипа на временной шкале", "Увеличить громкость вместо сдвига" }, 0)
                    };
                case "export_review":
                    return new[]
                    {
                        new PuzzleStep("Что проверить перед условным экспортом проекта?",
                            new[] { "Формат, размер кадра, длительность и наличие нужных дорожек", "Только название папки" }, 0),
                        new PuzzleStep("Как понять, что финальный файл готов?",
                            new[] { "Открыть предпросмотр и проверить начало, середину и конец", "Считать готовым сразу после нажатия кнопки" }, 0)
                    };
                default:
                    return new[]
                    {
                        new PuzzleStep("Какой следующий шаг лучше всего подтверждает результат задания?",
                            new[] { "Проверить результат по условию", "Пропустить проверку" }, 0)
                    };
            }
        }

        private void ShowResults()
        {
            RemoveProfessionPlayer();
            if (mobileControlsRoot != null) mobileControlsRoot.SetActive(false);
            selectionPanel.SetActive(false);
            taskPanel.SetActive(false);
            resultPanel.SetActive(true);
            sideRequestCompleted = sideRequestAccepted && runner.MistakeCount <= 1;
            if (sideRequestCompleted)
                CareerProgression.GrantBonusReward(SideRequestCoins, SideRequestExperience);
            CareerSaveData save = CareerProgression.Data;
            ProfessionCareerProgress professionProgress =
                CareerProgression.GetProfessionProgress(runner.ActiveProfession.id);
            string stars = new string('★', runner.ShiftStars) + new string('☆', 3 - runner.ShiftStars);
            resultSummary.text = "Профессия: " + runner.ActiveProfession.name + "\n" +
                "ОЦЕНКА СМЕНЫ: " + stars + " · Ошибок: " + runner.MistakeCount + "\n" +
                "Уровень: " + (professionProgress == null ? 1 : professionProgress.level) +
                " · Опыт уровня: " + (professionProgress == null ? 0 : professionProgress.experience % 100) + "/100" +
                " · Смен по профессии: " + (professionProgress == null ? 0 : professionProgress.completedShifts) + "\n" +
                "Поручение NPC: " + (sideRequestAccepted ? (sideRequestCompleted ? "ВЫПОЛНЕНО · +" + SideRequestCoins + " монет, +" + SideRequestExperience + " опыта" : "НЕ ВЫПОЛНЕНО · нужно не больше 1 ошибки") : "не принято") + "\n" +
                "Награда: +" + runner.RewardCoins + " монет и +" + runner.RewardExperience + " опыта" +
                " · Бонус: +" + runner.BonusCoins + " монет, +" + runner.BonusExperience + " опыта\n" +
                "Всего: " + save.coins + " монет · " + save.experience + " опыта · " +
                save.completedShifts + " смен\n" +
                "Всего звёзд: " + save.totalStars + " · Идеальных смен: " + save.perfectShifts + "\n\n" +
                CareerProgression.BuildProfileSummary() + "\n\n" +
                CareerProgression.BuildAchievementsSummary();
        }

        private void ReturnToSelection()
        {
            if (workspace != null) workspace.StopDragDropTask();
            RemoveProfessionPlayer();
            if (mobileControlsRoot != null) mobileControlsRoot.SetActive(false);
            if (runner != null) runner.CancelShift();
            taskPanel.SetActive(false);
            resultPanel.SetActive(false);
            optionRoot.gameObject.SetActive(false);
            ShowSelection();
        }

        private void ShowSelection()
        {
            RemoveProfessionPlayer();
            if (mobileControlsRoot != null) mobileControlsRoot.SetActive(false);
            if (workspace != null) workspace.Build("training_hub");
            taskPanel.SetActive(false);
            resultPanel.SetActive(false);
            selectionPanel.SetActive(true);
            RefreshProfessionCards();
            CareerSaveData save = CareerProgression.Data;
            selectionSummary.text = "Монеты: " + save.coins + "   Опыт: " + save.experience +
                "   Смен: " + save.completedShifts + "   Звёзды: " + save.totalStars +
                "   Идеальных: " + save.perfectShifts + "\n" +
                CareerProgression.BuildProfileSummary() + "\n" +
                CareerProgression.BuildAchievementsSummary();
        }

        private void RefreshProfessionCards()
        {
            foreach (KeyValuePair<string, Text> item in professionCardLabels)
            {
                if (item.Value == null) continue;
                ProfessionCareerProgress progress = CareerProgression.GetProfessionProgress(item.Key);
                string baseText = professionCardBaseText[item.Key];
                item.Value.text = baseText + (progress == null ? "" :
                    "\nУРОВЕНЬ " + progress.level + " · XP: " + (progress.experience % 100) +
                    "/100 · СМЕН: " + progress.completedShifts +
                    "\nРЕКОРД: " + (progress.bestStars > 0
                        ? new string('★', progress.bestStars) + new string('☆', 3 - progress.bestStars)
                        : "ещё не установлен"));
            }
        }

        private GameObject MakePanel(Transform parent, string name, Vector2 anchorMin,
            Vector2 anchorMax, Vector2 size, Vector2 position, Color color)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = size;
            rect.anchoredPosition = position;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private Text MakeText(Transform parent, string name, string value, int size,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions, Vector2 position,
            Color color, TextAnchor alignment)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.sizeDelta = dimensions;
            rect.anchoredPosition = position;
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private Button MakeButton(Transform parent, string name, string caption,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions, Vector2 position)
        {
            GameObject go = MakePanel(parent, name, anchorMin, anchorMax, dimensions,
                position, new Color(.12f, .48f, .62f, 1f));
            Button button = go.AddComponent<Button>();
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.12f, .48f, .62f, 1f);
            colors.highlightedColor = new Color(.17f, .58f, .7f, 1f);
            colors.pressedColor = new Color(.08f, .34f, .46f, 1f);
            colors.disabledColor = new Color(.16f, .23f, .28f, 1f);
            button.colors = colors;
            Text label = MakeText(go.transform, name + " текст", caption, 23,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Color.white, TextAnchor.MiddleCenter);
            label.fontStyle = FontStyle.Bold;
            return button;
        }
    }
}
