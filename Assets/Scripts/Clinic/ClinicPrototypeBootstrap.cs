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

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            BuildRoom();
            BuildPlayer();
            BuildInterface();
            BuildTasks();
        }

        private void BuildRoom()
        {
            MakeCube("Пол клиники", new Vector3(0, -0.15f, 0), new Vector3(12, .3f, 12), new Color(.78f, .82f, .84f));
            MakeCube("Стена задняя", new Vector3(0, 2, 6), new Vector3(12, 4, .25f), new Color(.88f, .91f, .93f));
            MakeCube("Стена левая", new Vector3(-6, 2, 0), new Vector3(.25f, 4, 12), new Color(.88f, .91f, .93f));
            MakeCube("Стена правая", new Vector3(6, 2, 0), new Vector3(.25f, 4, 12), new Color(.88f, .91f, .93f));
            MakeCube("Стойка регистрации", new Vector3(-3.8f, .55f, -2.5f), new Vector3(2.4f, 1.1f, .7f), new Color(.22f, .42f, .58f));
            MakeCube("Медицинский стол", new Vector3(2.8f, .8f, 1.8f), new Vector3(2.2f, .12f, 1.1f), new Color(.72f, .75f, .78f));
            MakeCube("Основание кушетки", new Vector3(0, .45f, 2.4f), new Vector3(2.1f, .35f, .9f), new Color(.25f, .48f, .62f));
            MakeCube("Матрас кушетки", new Vector3(0, .68f, 2.4f), new Vector3(2.05f, .18f, .86f), new Color(.88f, .92f, .94f));
            MakeCube("Окно", new Vector3(-2, 2.2f, 5.84f), new Vector3(2.2f, 1.5f, .04f), new Color(.35f, .72f, .85f));
            var lightObject = new GameObject("Свет клиники");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.transform.rotation = Quaternion.Euler(48, -28, 0);
            RenderSettings.ambientLight = new Color(.58f, .62f, .68f);
        }

        private void BuildPlayer()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Игрок";
            body.transform.position = new Vector3(0, 1.05f, -3.2f);
            body.GetComponent<Renderer>().material.color = new Color(.16f, .35f, .68f);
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

            var header = MakeText("Заголовок", "ПЕРВАЯ СМЕНА · КЛИНИКА", 30, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(600, 70), new Vector2(0, -42));
            header.color = Color.white;
            var bg = header.gameObject.AddComponent<Shadow>();
            bg.effectColor = Color.black;

            var dialoguePanel = MakePanel("Диалог с пациентом", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(900, 430), Vector2.zero, new Color(.06f, .12f, .18f, .97f));
            var dialogueTitle = MakeText("Заголовок диалога", "", 30, new Vector2(.5f, 1), new Vector2(.5f, 1),
                new Vector2(820, 65), new Vector2(0, -42));
            dialogueTitle.transform.SetParent(dialoguePanel, false);
            var dialogueBody = MakeText("Текст диалога", "", 24, new Vector2(.5f, .65f), new Vector2(.5f, .65f),
                new Vector2(820, 100), Vector2.zero);
            dialogueBody.transform.SetParent(dialoguePanel, false);
            var dialogueFeedback = MakeText("Подсказка диалога", "", 20, new Vector2(.5f, .42f), new Vector2(.5f, .42f),
                new Vector2(820, 55), Vector2.zero);
            dialogueFeedback.transform.SetParent(dialoguePanel, false);
            var choiceA = MakeButton("Ответ 1", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(800, 82), new Vector2(0, -105), "Вариант 1");
            choiceA.transform.SetParent(dialoguePanel, false);
            var choiceB = MakeButton("Ответ 2", new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(800, 82), new Vector2(0, -205), "Вариант 2");
            choiceB.transform.SetParent(dialoguePanel, false);
            dialogue = gameObject.AddComponent<ClinicDialogueController>();
            dialogue.Initialize(dialoguePanel.gameObject, dialogueTitle, dialogueBody, dialogueFeedback,
                choiceA, choiceA.GetComponentInChildren<Text>(), choiceB, choiceB.GetComponentInChildren<Text>());
        }

        private void BuildTasks()
        {
            director = gameObject.AddComponent<ClinicTaskDirector>();
            var task = MakeText("Текущая задача", "", 25, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(850, 90), new Vector2(0, -112));
            var result = MakeText("Результат", "", 21, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(850, 55), new Vector2(0, -165));
            director.Bind(task, result, dialogue);
            CreatePatient();
            CreateTarget("Медицинская карта", new Vector3(2.8f, 1.12f, 1.8f), new Vector3(.65f, .12f, .42f), new Color(.95f, .82f, .35f), "Изучение медицинской карты", dialogue);
            CreateTarget("Тележка оборудования", new Vector3(-2.8f, .65f, 1.3f), new Vector3(.8f, .9f, .6f), new Color(.38f, .68f, .72f), "Проверка оборудования", dialogue);
        }

        private void CreatePatient()
        {
            var patient = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            patient.name = "Учебный пациент";
            patient.transform.position = new Vector3(0, 1.02f, 2.4f);
            patient.transform.rotation = Quaternion.Euler(0, 0, 90);
            patient.transform.localScale = new Vector3(.48f, .72f, .42f);
            patient.GetComponent<Renderer>().material.color = new Color(.82f, .68f, .57f);
            patient.AddComponent<ClinicTaskTarget>().Initialize(director, "Осмотр учебного пациента", dialogue);

            var head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.name = "Голова учебного манекена";
            head.transform.position = new Vector3(-.78f, 1.13f, 2.4f);
            head.transform.localScale = new Vector3(.42f, .36f, .38f);
            head.GetComponent<Renderer>().material.color = new Color(.88f, .73f, .62f);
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
            target.GetComponent<Renderer>().material.color = color;
            target.AddComponent<ClinicTaskTarget>().Initialize(director, taskId, dialogueController);
        }

        private GameObject MakeCube(string title, Vector3 position, Vector3 scale, Color color)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.name = title; obj.transform.position = position; obj.transform.localScale = scale;
            obj.GetComponent<Renderer>().material.color = color;
            return obj;
        }

        private RectTransform MakePanel(string title, Vector2 anchorMin, Vector2 anchorMax, Vector2 size, Vector2 offset, Color color)
        {
            var obj = new GameObject(title, typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(canvas.transform, false);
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
            obj.transform.SetParent(canvas.transform, false);
            var rt = obj.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.sizeDelta = dimensions; rt.anchoredPosition = offset;
            var text = obj.GetComponent<Text>();
            text.font = font; text.fontSize = size; text.text = value; text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white; text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
