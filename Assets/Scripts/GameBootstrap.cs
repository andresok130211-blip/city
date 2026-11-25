using UnityEngine;

/// <summary>
/// Точка входа. Создаётся автоматически при запуске любой сцены — сцену настраивать не нужно.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public const int Seed = 20261124;

    CityGenerator city;
    PlayerController player;
    DayNightCycle dayNight;
    Camera cam;
    bool showHelp = true;
    float fps;
    GUIStyle style, shadow;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindObjectOfType<GameBootstrap>() != null) return;
        new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
    }

    void Start()
    {
        Application.targetFrameRate = 120;
        QualitySettings.vSyncCount = 0;

        // убрать камеры/свет сцены по умолчанию
        foreach (var c in FindObjectsOfType<Camera>()) Destroy(c.gameObject);
        foreach (var l in FindObjectsOfType<Light>()) Destroy(l.gameObject);

        city = new CityGenerator();
        city.Generate(Seed, transform);

        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        cam = camGo.AddComponent<Camera>();
        cam.allowHDR = true;
        cam.nearClipPlane = 0.15f;
        cam.farClipPlane = 1800f;
        cam.fieldOfView = 65f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();

        player = PlayerController.Create(city.SpawnPoint);
        player.cameraTransform = camGo.transform;
        var tp = camGo.AddComponent<ThirdPersonCamera>();
        tp.target = player.transform;

        dayNight = DayNightCycle.Create(city.Materials);
    }

    void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
        if (GameInput.HelpPressed) showHelp = !showHelp;
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true };
            style.normal.textColor = Color.white;
            shadow = new GUIStyle(style);
            shadow.normal.textColor = new Color(0, 0, 0, 0.8f);
        }
        string t = "Время " + (dayNight != null ? dayNight.TimeString() : "") + "   FPS " + Mathf.RoundToInt(fps);
        if (showHelp)
            t += "\n\nWASD — ходьба    Shift — бег    Пробел — прыжок\nМышь — камера    Колесо — зум    Esc — курсор\n" +
                 "T — +3 часа    Y — пауза времени    F1 — скрыть подсказки";
        GUI.Label(new Rect(17, 17, 800, 200), t, shadow);
        GUI.Label(new Rect(16, 16, 800, 200), t, style);
    }
}
