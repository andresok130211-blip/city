using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FirstDay.Mobile;

namespace FirstDay.Clinic
{
    /// <summary>Быстро собирает тестовую клинику из примитивов. Для первого запуска достаточно добавить компонент на пустой объект сцены.</summary>
    public sealed class ClinicPrototypeBootstrap : MonoBehaviour
    {
        private Font font;
        private Canvas canvas;
        private VirtualJoystick joystick;
        private ThirdPersonPlayer player;
        private Camera sceneCamera;
        private ClinicTaskDirector director;
        private ClinicInteraction interaction;
        private ClinicDialogueController dialogue;
        private ClinicMobileSettings mobileSettings;
        private Transform uiRoot;
        private readonly Dictionary<int, Material> colorMaterials = new Dictionary<int, Material>();

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildRoom();
            BuildPlayer();
            BuildInterface();
            BuildTasks();
        }

        private void BuildRoom()
        {
            // Основная геометрия помещения.
            MakeCube("Пол клиники", new Vector3(0, -0.15f, 0), new Vector3(12, .3f, 12), new Color(.78f, .82f, .84f));
            MakeCube("Потолок", new Vector3(0, 4.05f, 0), new Vector3(12, .18f, 12), new Color(.91f, .93f, .94f));
            MakeCube("Стена задняя", new Vector3(0, 2, 6), new Vector3(12, 4, .25f), new Color(.88f, .91f, .93f));
            MakeCube("Стена левая", new Vector3(-6, 2, 0), new Vector3(.25f, 4, 12), new Color(.88f, .91f, .93f));
            MakeCube("Стена правая", new Vector3(6, 2, 0), new Vector3(.25f, 4, 12), new Color(.88f, .91f, .93f));

            // Плинтусы и настенные панели добавляют масштаб и визуальную структуру.
            MakeCube("Плинтус задний", new Vector3(0, .12f, 5.84f), new Vector3(11.7f, .22f, .06f), new Color(.68f, .75f, .79f));
            MakeCube("Плинтус левый", new Vector3(-5.84f, .12f, 0), new Vector3(.06f, .22f, 11.7f), new Color(.68f, .75f, .79f));
            MakeCube("Плинтус правый", new Vector3(5.84f, .12f, 0), new Vector3(.06f, .22f, 11.7f), new Color(.68f, .75f, .79f));
            MakeCube("Настенная защитная панель", new Vector3(0, 1.05f, 5.82f), new Vector3(11.5f, .035f, .035f), new Color(.55f, .72f, .78f));

            MakeCube("Стойка регистрации", new Vector3(-3.8f, .55f, -2.5f), new Vector3(2.4f, 1.1f, .7f), new Color(.22f, .42f, .58f));
            MakeCube("Столешница стойки", new Vector3(-3.8f, 1.13f, -2.5f), new Vector3(2.55f, .12f, .78f), new Color(.83f, .87f, .89f));
            MakeCube("Медицинский стол", new Vector3(2.8f, .8f, 1.8f), new Vector3(2.2f, .12f, 1.1f), new Color(.72f, .75f, .78f));
            MakeCube("Основание кушетки", new Vector3(0, .45f, 2.4f), new Vector3(2.1f, .35f, .9f), new Color(.25f, .48f, .62f));
            MakeCube("Матрас кушетки", new Vector3(0, .68f, 2.4f), new Vector3(2.05f, .18f, .86f), new Color(.88f, .92f, .94f));

            // Окно с рамой и подоконником.
            MakeCube("Окно", new Vector3(-2, 2.2f, 5.84f), new Vector3(2.2f, 1.5f, .04f), new Color(.35f, .72f, .85f));
            MakeCube("Рама окна верх", new Vector3(-2, 2.98f, 5.79f), new Vector3(2.35f, .09f, .12f), new Color(.93f, .95f, .96f));
            MakeCube("Рама окна низ", new Vector3(-2, 1.42f, 5.79f), new Vector3(2.35f, .09f, .12f), new Color(.93f, .95f, .96f));
            MakeCube("Рама окна левая", new Vector3(-3.17f, 2.2f, 5.79f), new Vector3(.09f, 1.65f, .12f), new Color(.93f, .95f, .96f));
            MakeCube("Рама окна правая", new Vector3(-.83f, 2.2f, 5.79f), new Vector3(.09f, 1.65f, .12f), new Color(.93f, .95f, .96f));
            MakeCube("Перемычка окна", new Vector3(-2, 2.2f, 5.77f), new Vector3(.055f, 1.5f, .12f), new Color(.93f, .95f, .96f));
            MakeCube("Подоконник", new Vector3(-2, 1.36f, 5.68f), new Vector3(2.5f, .1f, .35f), new Color(.82f, .86f, .88f));

            // Два потолочных светильника и мягкий общий свет.
            for (int i = 0; i < 2; i++)
            {
                float z = -2.2f + i * 4.2f;
                MakeCube("Корпус потолочного светильника " + i, new Vector3(0, 3.92f, z), new Vector3(2.2f, .06f, .72f), new Color(.96f, .98f, 1f));
                var lampObject = new GameObject("Светильник клиники " + i);
                lampObject.transform.position = new Vector3(0, 3.65f, z);
                var lamp = lampObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 7f;
                lamp.intensity = .75f;
                lamp.color = new Color(.82f, .9f, 1f);
            }

            var lightObject = new GameObject("Основной свет клиники");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = .85f;
            light.shadows = LightShadows.Soft;
            light.transform.rotation = Quaternion.Euler(48, -28, 0);
            MakeCube("Шкаф медицинский левый", new Vector3(-4.75f, 1.15f, 2.5f), new Vector3(1.25f, 2.3f, .62f), new Color(.83f, .88f, .9f));
            MakeCube("Дверца шкафа левая", new Vector3(-4.75f, 1.2f, 2.16f), new Vector3(1.12f, 2.05f, .035f), new Color(.91f, .94f, .95f));
            MakeCube("Ручка шкафа", new Vector3(-4.25f, 1.2f, 2.12f), new Vector3(.045f, .22f, .045f), new Color(.42f, .52f, .57f));
            MakeCube("Шкаф медицинский правый", new Vector3(4.7f, 1.1f, 4.65f), new Vector3(1.35f, 2.2f, .65f), new Color(.82f, .87f, .9f));
            MakeCube("Дверца шкафа правая", new Vector3(4.7f, 1.12f, 4.3f), new Vector3(1.2f, 1.95f, .035f), new Color(.93f, .95f, .96f));
            MakeCube("Раковина", new Vector3(-4.45f, .92f, -.1f), new Vector3(1.15f, .16f, .62f), new Color(.9f, .94f, .96f));
            MakeCube("Тумба под раковиной", new Vector3(-4.45f, .48f, -.1f), new Vector3(1.02f, .78f, .55f), new Color(.78f, .84f, .87f));
            MakeCube("Смеситель", new Vector3(-4.45f, 1.12f, -.28f), new Vector3(.08f, .28f, .08f), new Color(.58f, .66f, .7f));
            MakeCube("Настенный монитор корпус", new Vector3(3.9f, 2.45f, 5.78f), new Vector3(1.35f, .86f, .12f), new Color(.18f, .25f, .3f));
            MakeCube("Экран настенного монитора", new Vector3(3.9f, 2.45f, 5.7f), new Vector3(1.2f, .7f, .025f), new Color(.2f, .65f, .72f));
            MakeCube("Настенная полка", new Vector3(1.45f, 2.05f, 5.72f), new Vector3(1.25f, .08f, .38f), new Color(.72f, .79f, .82f));
            MakeCube("Дверной проём — левая стойка", new Vector3(-2.1f, 1.45f, -5.82f), new Vector3(.16f, 2.9f, .18f), new Color(.9f, .93f, .95f));
            MakeCube("Дверной проём — правая стойка", new Vector3(.15f, 1.45f, -5.82f), new Vector3(.16f, 2.9f, .18f), new Color(.9f, .93f, .95f));
            MakeCube("Дверной проём — верх", new Vector3(-.98f, 2.9f, -5.82f), new Vector3(2.4f, .16f, .18f), new Color(.9f, .93f, .95f));
            MakeCube("Сиденье посетителя", new Vector3(-3.7f, .55f, .1f), new Vector3(.85f, .14f, .75f), new Color(.2f, .42f, .56f));
            MakeCube("Спинка сиденья", new Vector3(-3.7f, .98f, .43f), new Vector3(.85f, .78f, .14f), new Color(.2f, .42f, .56f));
            MakeCube("Корзина для отходов", new Vector3(4.8f, .35f, -2.7f), new Vector3(.48f, .7f, .48f), new Color(.45f, .53f, .57f));
            RenderSettings.ambientLight = new Color(.62f, .66f, .71f);
        }

        private void BuildPlayer()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Игрок";
            body.layer = LayerMask.NameToLayer("Ignore Raycast");
            body.transform.position = new Vector3(0, 1.05f, -3.2f);
            SetObjectColor(body.GetComponent<Renderer>(), new Color(.16f, .35f, .68f));
            Destroy(body.GetComponent<CapsuleCollider>());
            var cc = body.AddComponent<CharacterController>();
            cc.height = 1.8f; cc.radius = .34f; cc.center = new Vector3(0, .9f, 0);
            player = body.AddComponent<ThirdPersonPlayer>();

            var cameraObject = new GameObject("Камера игрока");
            sceneCamera = cameraObject.AddComponent<Camera>();
            sceneCamera.tag = "MainCamera";
            sceneCamera.fieldOfView = 65;
            cameraObject.AddComponent<AudioListener>();
        }

        private void BuildInterface()
        {
            var canvasObject = new GameObject("Мобильный интерфейс", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var safeAreaObject = new GameObject("Безопасная область", typeof(RectTransform));
            safeAreaObject.transform.SetParent(canvas.transform, false);
            var safeAreaRect = safeAreaObject.GetComponent<RectTransform>();
            safeAreaRect.anchorMin = Vector2.zero;
            safeAreaRect.anchorMax = Vector2.one;
            safeAreaRect.offsetMin = Vector2.zero;
            safeAreaRect.offsetMax = Vector2.zero;
            safeAreaObject.AddComponent<FirstDay.Mobile.ClinicSafeArea>();
            uiRoot = safeAreaObject.transform;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            if (FindObjectOfType<UnityEngine.EventSystems.EventSystem>() == null)
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));

            var joyBase = MakePanel("Джойстик", new Vector2(0, 0), new Vector2(0, 0), new Vector2(190, 190), new Vector2(150, 150), new Color(.1f, .15f, .2f, .42f));
            var knob = MakePanel("Ручка джойстика", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(92, 92), Vector2.zero, new Color(.85f, .9f, 1f, .8f));
            knob.transform.SetParent(joyBase.transform, false);
            joystick = joyBase.AddComponent<VirtualJoystick>();
            joystick.Configure(knob.GetComponent<RectTransform>(), 72f);
            player.Initialize(joystick, sceneCamera);

            var look = MakePanel("Область вращения камеры", new Vector2(.42f, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero, new Color(1, 1, 1, .015f));
            look.AddComponent<TouchCameraLook>().Bind(player);

            var action = MakeButton("Действие", new Vector2(1, 0), new Vector2(1, 0), new Vector2(220, 100), new Vector2(-165, 105), "ДЕЙСТВИЕ");
            interaction = gameObject.AddComponent<ClinicInteraction>();
            interaction.Initialize(sceneCamera, action, action.GetComponentInChildren<Text>());

            var view = MakeButton("Вид", new Vector2(1, 1), new Vector2(1, 1), new Vector2(150, 70), new Vector2(-105, -55), "ВИД");
            view.onClick.AddListener(player.ToggleView);

            var pause = MakeButton("Пауза", new Vector2(1, 1), new Vector2(1, 1),
                new Vector2(150, 68), new Vector2(-105, -135), "ПАУЗА");

            var settingsPanel = MakePanel("Затемнение паузы",
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, new Color(.015f, .025f, .04f, .82f));
            var settingsCard = MakePanel("Панель паузы и настроек",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(760, 760), Vector2.zero, new Color(.035f, .075f, .12f, .99f));
            settingsCard.transform.SetParent(settingsPanel, false);
            var settingsTitle = MakeText("Заголовок настроек", "ПАУЗА И НАСТРОЙКИ", 32,
                new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(680, 75), new Vector2(0, -55));
            settingsTitle.transform.SetParent(settingsCard, false);

            var sensitivityLabel = MakeText("Чувствительность камеры", "", 23,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(500, 55), new Vector2(0, 205));
            sensitivityLabel.transform.SetParent(settingsCard, false);
            var sensitivityDown = MakeButton("Чувствительность меньше",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(170, 72), new Vector2(-145, 130), "−");
            sensitivityDown.transform.SetParent(settingsCard, false);
            var sensitivityUp = MakeButton("Чувствительность больше",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(170, 72), new Vector2(145, 130), "+");
            sensitivityUp.transform.SetParent(settingsCard, false);

            var speedLabel = MakeText("Скорость движения", "", 23,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(500, 55), new Vector2(0, 20));
            speedLabel.transform.SetParent(settingsCard, false);
            var speedDown = MakeButton("Скорость меньше",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(170, 72), new Vector2(-145, -55), "−");
            speedDown.transform.SetParent(settingsCard, false);
            var speedUp = MakeButton("Скорость больше",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(170, 72), new Vector2(145, -55), "+");
            speedUp.transform.SetParent(settingsCard, false);

            var resetCamera = MakeButton("Сброс камеры",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(470, 72), new Vector2(0, -165), "СБРОСИТЬ КАМЕРУ");
            resetCamera.transform.SetParent(settingsCard, false);
            var resume = MakeButton("Продолжить игру",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(470, 82), new Vector2(0, -275), "ПРОДОЛЖИТЬ");
            resume.transform.SetParent(settingsCard, false);

            mobileSettings = gameObject.AddComponent<ClinicMobileSettings>();
            mobileSettings.Initialize(player, settingsPanel.gameObject, pause, resume,
                sensitivityDown, sensitivityUp, speedDown, speedUp, resetCamera,
                sensitivityLabel, speedLabel);

            var header = MakeText("Заголовок", "ПЕРВАЯ СМЕНА · КЛИНИКА", 30, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(600, 70), new Vector2(0, -42));
            header.color = Color.white;
            var bg = header.gameObject.AddComponent<Shadow>();
            bg.effectColor = Color.black;

            var dialoguePanel = MakePanel("Затемнение диалога", Vector2.zero, Vector2.one,
                Vector2.zero, Vector2.zero, new Color(.015f, .025f, .04f, .82f));
            var dialogueCard = MakePanel("Карточка диалога", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(900, 430), Vector2.zero, new Color(.06f, .12f, .18f, .99f));
            dialogueCard.transform.SetParent(dialoguePanel, false);
            var dialogueTitle = MakeText("Заголовок диалога", "", 30, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(820, 65), new Vector2(0, -42));
            dialogueTitle.transform.SetParent(dialogueCard, false);
            var dialogueBody = MakeText("Текст диалога", "", 24, new Vector2(.5f, .65f), new Vector2(.5f, .65f),
                new Vector2(820, 100), Vector2.zero);
            dialogueBody.transform.SetParent(dialogueCard, false);
            var dialogueFeedback = MakeText("Подсказка диалога", "", 20, new Vector2(.5f, .42f), new Vector2(.5f, .42f),
                new Vector2(820, 55), Vector2.zero);
            dialogueFeedback.transform.SetParent(dialogueCard, false);
            var choiceA = MakeButton("Ответ 1", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(800, 82), new Vector2(0, -105), "Вариант 1");
            choiceA.transform.SetParent(dialogueCard, false);
            var choiceB = MakeButton("Ответ 2", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(800, 82), new Vector2(0, -205), "Вариант 2");
            choiceB.transform.SetParent(dialogueCard, false);
            dialogue = gameObject.AddComponent<ClinicDialogueController>();
            dialogue.Initialize(dialoguePanel.gameObject, dialogueTitle, dialogueBody, dialogueFeedback,
                choiceA, choiceA.GetComponentInChildren<Text>(), choiceB, choiceB.GetComponentInChildren<Text>());
        }

        private void BuildTasks()
        {
            director = gameObject.AddComponent<ClinicTaskDirector>();
            var task = MakeText("Текущая задача", "", 25, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(850, 90), new Vector2(0, -112));
            var result = MakeText("Результат", "", 21, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(850, 55), new Vector2(0, -165));
            var progress = MakeText("Прогресс смены", "0 / 3 ЗАДАНИЙ", 20, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(600, 42), new Vector2(0, -205));
            director.Bind(task, result, dialogue, progress);
            CreatePatient();
            CreateMedicalChart();
            CreateEquipmentCart();
        }

        private void CreateMedicalChart()
        {
            var chart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            chart.name = "Планшет медицинской карты";
            chart.transform.position = new Vector3(2.8f, 1.12f, 1.8f);
            chart.transform.rotation = Quaternion.Euler(0, 0, -7);
            chart.transform.localScale = Vector3.one;
            chart.GetComponent<Renderer>().enabled = false;
            chart.GetComponent<BoxCollider>().size = new Vector3(.72f, .1f, .48f);
            chart.AddComponent<ClinicTaskTarget>().Initialize(director, "Изучение медицинской карты", dialogue);

            MakeDetailCube("Основа планшета", chart.transform,
                Vector3.zero, new Vector3(.72f, .1f, .48f), new Color(.2f, .34f, .43f));
            MakeDetailCube("Лист учебной карты", chart.transform,
                new Vector3(0, .058f, 0), new Vector3(.64f, .018f, .4f), new Color(.96f, .97f, .94f));
            MakeDetailCube("Полоса заголовка карты", chart.transform,
                new Vector3(0, .071f, -.12f), new Vector3(.5f, .008f, .035f), new Color(.25f, .55f, .68f));
            for (int i = 0; i < 3; i++)
                MakeDetailCube("Строка карты " + i, chart.transform,
                    new Vector3(0, .071f, -.02f + i * .09f), new Vector3(.42f, .008f, .012f), new Color(.58f, .65f, .68f));
            MakeDetailCube("Зажим планшета", chart.transform,
                new Vector3(0, .075f, -.22f), new Vector3(.22f, .025f, .06f), new Color(.68f, .73f, .76f));
        }

        private void CreateEquipmentCart()
        {
            var cart = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cart.name = "Тележка оборудования";
            cart.transform.position = new Vector3(-2.8f, .62f, 1.3f);
            cart.transform.localScale = Vector3.one;
            cart.GetComponent<Renderer>().enabled = false;
            cart.GetComponent<BoxCollider>().size = new Vector3(.92f, .12f, .66f);
            cart.AddComponent<ClinicTaskTarget>().Initialize(director, "Проверка оборудования", dialogue);

            MakeDetailCube("Нижняя полка тележки", cart.transform,
                new Vector3(0, -.4f, 0), new Vector3(.95f, .08f, .68f), new Color(.78f, .82f, .84f));
            MakeDetailCube("Средняя полка тележки", cart.transform,
                new Vector3(0, -.02f, 0), new Vector3(.95f, .08f, .68f), new Color(.78f, .82f, .84f));
            MakeDetailCube("Верхний лоток тележки", cart.transform,
                new Vector3(0, .35f, 0), new Vector3(1.02f, .08f, .74f), new Color(.82f, .87f, .89f));

            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                MakeDetailCube("Стойка тележки", cart.transform,
                    new Vector3(x * .43f, -.04f, z * .42f), new Vector3(.055f, .82f, .055f), new Color(.68f, .74f, .77f));

            MakeDetailCube("Учебный прибор на тележке", cart.transform,
                new Vector3(-.18f, .58f, 0), new Vector3(.32f, .38f, .3f), new Color(.22f, .31f, .37f));
            MakeDetailCube("Экран учебного прибора", cart.transform,
                new Vector3(-.18f, .59f, -.155f), new Vector3(.22f, .18f, .018f), new Color(.25f, .72f, .78f));
            MakeDetailCube("Коробка расходных материалов", cart.transform,
                new Vector3(.22f, .53f, .05f), new Vector3(.28f, .28f, .28f), new Color(.9f, .93f, .94f));
            MakeDetailCube("Ручка тележки", cart.transform,
                new Vector3(0, .55f, .56f), new Vector3(.58f, .06f, .06f), new Color(.58f, .65f, .68f));
        }

        private GameObject MakeDetailCube(string title, Transform parent, Vector3 localPosition, Vector3 localScale, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = title;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = localPosition;
            obj.transform.localScale = localScale;
            SetObjectColor(obj.GetComponent<Renderer>(), color);
            var collider = obj.GetComponent<Collider>();
            if (collider != null) Destroy(collider);
            return obj;
        }

        private void CreatePatient()
        {
            var patient = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            patient.name = "Учебный пациент";
            patient.transform.position = new Vector3(0, 1.02f, 2.4f);
            patient.transform.rotation = Quaternion.Euler(0, 0, 90);
            patient.transform.localScale = new Vector3(.48f, .72f, .42f);
            SetObjectColor(patient.GetComponent<Renderer>(), new Color(.82f, .68f, .57f));
            patient.AddComponent<ClinicTaskTarget>().Initialize(director, "Осмотр учебного пациента", dialogue);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Голова учебного манекена";
            head.transform.position = new Vector3(-.78f, 1.13f, 2.4f);
            head.transform.localScale = new Vector3(.42f, .36f, .38f);
            SetObjectColor(head.GetComponent<Renderer>(), new Color(.88f, .73f, .62f));
            head.transform.SetParent(patient.transform, true);
            Destroy(head.GetComponent<Collider>());

            var pillow = MakeCube("Подушка", new Vector3(-.92f, .84f, 2.4f),
                new Vector3(.62f, .16f, .72f), new Color(.91f, .94f, .96f));
            Destroy(pillow.GetComponent<Collider>());
        }

        private void CreateTarget(string title, Vector3 position, Vector3 scale, Color color, string taskId, ClinicDialogueController dialogueController = null)
        {
            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            target.name = title;
            target.transform.position = position;
            target.transform.localScale = scale;
            SetObjectColor(target.GetComponent<Renderer>(), color);
            target.AddComponent<ClinicTaskTarget>().Initialize(director, taskId, dialogueController);
        }

        private void SetObjectColor(Renderer renderer, Color color)
        {
            if (renderer == null) return;
            Material shared = GetColorMaterial(color);
            if (shared != null) renderer.sharedMaterial = shared;
        }

        private Material GetColorMaterial(Color color)
        {
            Color32 c = color;
            int key = (c.r << 24) | (c.g << 16) | (c.b << 8) | c.a;
            if (colorMaterials.TryGetValue(key, out Material cached)) return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            if (shader == null) return null;

            var material = new Material(shader);
            material.color = color;
            material.enableInstancing = true;
            colorMaterials.Add(key, material);
            return material;
        }

        private void OnDestroy()
        {
            foreach (Material material in colorMaterials.Values)
                if (material != null) Destroy(material);
            colorMaterials.Clear();
        }

        private GameObject MakeCube(string title, Vector3 position, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = title; obj.transform.position = position; obj.transform.localScale = scale;
            SetObjectColor(obj.GetComponent<Renderer>(), color);
            return obj;
        }

        private RectTransform MakePanel(string title, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset, Color color)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(uiRoot != null ? uiRoot : canvas.transform, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.sizeDelta = size; rt.anchoredPosition = offset;
            obj.GetComponent<Image>().color = color;
            return rt;
        }

        private Button MakeButton(string title, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset, string caption)
        {
            var rect = MakePanel(title, anchorMin, anchorMax, size, offset, new Color(.12f, .39f, .65f, .95f));
            var button = rect.gameObject.AddComponent<Button>();
            var text = MakeText(title + " текст", caption, 24, new Vector2(.5f, .5f), new Vector2(.5f, .5f), size, Vector2.zero);
            text.transform.SetParent(rect, false);
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            return button;
        }

        private Text MakeText(string title, string value, int size, Vector2 anchorMin, Vector2 anchorMax, Vector2 dimensions, Vector2 offset)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Text));
            obj.transform.SetParent(uiRoot != null ? uiRoot : canvas.transform, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.sizeDelta = dimensions; rt.anchoredPosition = offset;
            var text = obj.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.text = value; text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false;
            text.color = Color.white; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
