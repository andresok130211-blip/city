using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using GLTFast;
using FirstDay.Mobile;

namespace FirstDay.Urban
{
    /// <summary>Небольшой открытый городской район из лёгких CC0 GLB-моделей.</summary>
    public sealed class UrbanDistrictBootstrap : MonoBehaviour
    {
        private VirtualJoystick joystick;
        private ThirdPersonPlayer player;
        private Camera sceneCamera;
        private Font uiFont;

        private void Start()
        {
            Time.timeScale = 1f;
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            uiFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
            ConfigureLighting();
            BuildGround();
            BuildRoadNetwork();
            BuildBuildings();
            BuildStreetFurniture();
            BuildPlayer();
            BuildMobileInterface();
        }

        private void ConfigureLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.56f, .68f, .78f);
            RenderSettings.ambientEquatorColor = new Color(.42f, .48f, .43f);
            RenderSettings.ambientGroundColor = new Color(.22f, .25f, .20f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.65f, .72f, .75f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 65f;
            RenderSettings.fogEndDistance = 145f;

            var sunObject = new GameObject("Солнце района");
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.15f;
            sun.color = new Color(1f, .94f, .82f);
            sun.shadows = LightShadows.Soft;
        }

        private void BuildGround()
        {
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Основание городского района";
            ground.transform.position = new Vector3(0f, -.22f, 0f);
            ground.transform.localScale = new Vector3(100f, .4f, 100f);
            SetColor(ground, new Color(.32f, .42f, .29f));
        }

        private void BuildRoadNetwork()
        {
            // В исходном наборе дорожные плитки 2×2 м; масштаб 3 даёт проезжую часть около 3,9 м.
            Vector3 tile = new Vector3(3f, 3f, 3f);
            SpawnModel("ruas/asfalto_cruzamento.glb", "Перекрёсток с разметкой", new Vector3(0f, .01f, 0f), tile);
            SpawnModel("ruas/asfalto_reta.glb", "Главная улица — север", new Vector3(0f, .01f, 6f), tile);
            SpawnModel("ruas/asfalto_reta.glb", "Главная улица — юг", new Vector3(0f, .01f, -6f), tile);
            SpawnModel("ruas/asfalto_faixa_pedestre.glb", "Пешеходный переход", new Vector3(0f, .01f, 12f), tile);
            SpawnModel("ruas/avenida_canteiro.glb", "Проспект с разделительным островком", new Vector3(0f, .01f, -12f), tile);
            SpawnModel("ruas/asfalto_reta.glb", "Поперечная улица — восток", new Vector3(6f, .01f, 0f), tile, 90f);
            SpawnModel("ruas/asfalto_reta.glb", "Поперечная улица — запад", new Vector3(-6f, .01f, 0f), tile, 90f);
            SpawnModel("ruas/asfalto_t.glb", "Т-образное примыкание", new Vector3(-12f, .01f, 0f), tile, 90f);
            SpawnModel("ruas/asfalto_curva.glb", "Поворот улицы", new Vector3(6f, .01f, 6f), tile);
            SpawnModel("ruas/rotatoria.glb", "Круговое движение", new Vector3(18f, .01f, 0f), tile);
            SpawnModel("ruas/calcada.glb", "Площадка из тротуарной плитки", new Vector3(-16f, .02f, 8f), tile);
        }

        private void BuildBuildings()
        {
            Vector3 scale = new Vector3(3f, 3f, 3f);
            SpawnModel("residencial/casa_simples.glb", "Жилой дом — одноэтажный", new Vector3(-11f, 0f, -8f), scale);
            SpawnModel("residencial/casa_media.glb", "Жилой дом — средний", new Vector3(-11f, 0f, 0f), scale);
            SpawnModel("residencial/casa_sobrado.glb", "Жилой дом — два этажа", new Vector3(-11f, 0f, 8f), scale);
            SpawnModel("residencial/predio_apartamentos.glb", "Многоквартирный дом", new Vector3(11f, 0f, -8f), scale);
            SpawnModel("residencial/predio_alto.glb", "Жилой высотный дом", new Vector3(11f, 0f, 0f), scale);
            SpawnModel("comercial/loja_esquina.glb", "Магазин на углу", new Vector3(11f, 0f, 8f), scale);
            SpawnModel("comercial/loja_simples.glb", "Небольшой магазин", new Vector3(11f, 0f, 16f), scale);
            SpawnModel("comercial/mercado.glb", "Продуктовый рынок", new Vector3(19f, 0f, -8f), scale);
            SpawnModel("comercial/posto_combustivel.glb", "Автозаправочная станция", new Vector3(19f, 0f, 8f), scale);
            SpawnModel("comercial/predio_misto.glb", "Жилое здание с магазинами", new Vector3(-19f, 0f, -8f), scale);
        }

        private void BuildStreetFurniture()
        {
            Vector3 scale = new Vector3(2.5f, 2.5f, 2.5f);
            SpawnModel("mobiliario/semaforo.glb", "Светофор автомобильный — 1", new Vector3(4.5f, 0f, 4.5f), scale, 180f);
            SpawnModel("mobiliario/semaforo.glb", "Светофор автомобильный — 2", new Vector3(-4.5f, 0f, -4.5f), scale);
            SpawnModel("mobiliario/semaforo_pedestre.glb", "Светофор пешеходный", new Vector3(4.8f, 0f, -4.2f), scale, 180f);
            SpawnModel("mobiliario/placa_pare.glb", "Знак обязательной остановки", new Vector3(-4.5f, 0f, 4.5f), scale, 90f);
            SpawnModel("mobiliario/placa_educativa.glb", "Информационный знак", new Vector3(-15f, 0f, 8f), scale);
            SpawnModel("mobiliario/poste_luz.glb", "Фонарь улицы — север", new Vector3(5.2f, 0f, 8f), scale);
            SpawnModel("mobiliario/poste_luz.glb", "Фонарь улицы — юг", new Vector3(-5.2f, 0f, -8f), scale);
            SpawnModel("mobiliario/banco_praca.glb", "Скамейка", new Vector3(-16f, 0f, 13f), scale, 90f);
            SpawnModel("mobiliario/lixeira.glb", "Уличная урна", new Vector3(-13f, 0f, 13f), scale);
        }

        private void SpawnModel(string path, string objectName, Vector3 position, Vector3 scale, float yaw = 0f)
        {
            var root = new GameObject(objectName);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            root.transform.localScale = scale;
            var gltf = root.AddComponent<GltfAsset>();
            gltf.Url = "Urban/Models/" + path;
            gltf.StreamingAsset = true;
            gltf.LoadOnStartup = true;
            gltf.PlayAutomatically = false;
        }

        private void BuildPlayer()
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Игрок района";
            body.layer = LayerMask.NameToLayer("Ignore Raycast");
            body.transform.position = new Vector3(0f, 1.1f, -8.5f);
            SetColor(body, new Color(.15f, .34f, .68f));
            Destroy(body.GetComponent<CapsuleCollider>());
            var controller = body.AddComponent<CharacterController>();
            controller.height = 1.8f;
            controller.radius = .34f;
            controller.center = new Vector3(0f, .9f, 0f);
            player = body.AddComponent<ThirdPersonPlayer>();

            var cameraObject = new GameObject("Камера городского района");
            sceneCamera = cameraObject.AddComponent<Camera>();
            sceneCamera.tag = "MainCamera";
            sceneCamera.fieldOfView = 65f;
            cameraObject.AddComponent<AudioListener>();
        }

        private void BuildMobileInterface()
        {
            var canvasObject = new GameObject("Управление городским районом", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

            var look = MakeImage(canvas.transform, "Область поворота камеры",
                new Vector2(.38f, 0f), Vector2.one, Vector2.zero, Vector2.zero, new Color(1f, 1f, 1f, .001f));
            look.AddComponent<TouchCameraLook>().Bind(player);

            var joyBase = MakeImage(canvas.transform, "Основа джойстика",
                Vector2.zero, Vector2.zero, new Vector2(190f, 190f), new Vector2(145f, 145f), new Color(.06f, .12f, .18f, .48f));
            joystick = joyBase.AddComponent<VirtualJoystick>();
            var handle = MakeImage(joyBase.transform, "Ручка джойстика",
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(66f, 66f), Vector2.zero, new Color(.28f, .75f, .86f, .92f));
            joystick.Configure(handle.GetComponent<RectTransform>(), 62f);

            MakeButton(canvas.transform, "Вернуться в меню", "МЕНЮ", new Vector2(0f, 1f), new Vector2(0f, 1f),
                new Vector2(180f, 64f), new Vector2(112f, -56f), () => SceneManager.LoadScene("MainMenu"));
            MakeButton(canvas.transform, "Сменить вид", "ВИД КАМЕРЫ", new Vector2(1f, 1f), new Vector2(1f, 1f),
                new Vector2(225f, 64f), new Vector2(-140f, -56f), () => player.ToggleView());

            player.Initialize(joystick, sceneCamera);
        }

        private GameObject MakeImage(Transform parent, string name, Vector2 min, Vector2 max, Vector2 size, Vector2 position, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.anchorMin = min; rect.anchorMax = max; rect.sizeDelta = size; rect.anchoredPosition = position;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private void MakeButton(Transform parent, string name, string caption, Vector2 min, Vector2 max,
            Vector2 size, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            var go = MakeImage(parent, name, min, max, size, position, new Color(.08f, .34f, .48f, .92f));
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.normalColor = new Color(.08f, .34f, .48f, .92f);
            colors.highlightedColor = new Color(.13f, .49f, .62f, .98f);
            colors.pressedColor = new Color(.05f, .25f, .36f, 1f);
            button.colors = colors;
            var textObject = new GameObject(name + " — текст", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(go.transform, false);
            var rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var label = textObject.GetComponent<Text>();
            label.font = uiFont; label.text = caption; label.fontSize = 25; label.fontStyle = FontStyle.Bold;
            label.color = Color.white; label.alignment = TextAnchor.MiddleCenter; label.raycastTarget = false;
            button.onClick.AddListener(action);
        }

        private void SetColor(GameObject target, Color color)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            if (shader == null) return;
            var material = new Material(shader);
            material.color = color;
            renderer.material = material;
        }
    }
}