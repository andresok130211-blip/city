using System.Collections;
using UnityEngine;

/// <summary>
/// Точка входа. Создаётся автоматически при запуске любой сцены — сцену настраивать не нужно:
/// грузит город Майами, строит интерьеры, ставит маркеры зданий, игрока, камеру, время суток и симуляцию жизни.
/// </summary>
public class GameBootstrap : MonoBehaviour
{
    public const int Seed = 20261124;
    public static readonly Vector3 IslandOrigin = new Vector3(20000f, 0f, 20000f);   // «остров интерьеров»

    bool ready;
    string status = "Загрузка…";
    GUIStyle big;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindObjectOfType<GameBootstrap>() != null) return;
        new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
    }

    IEnumerator Start()
    {
        bool mobile = Application.isMobilePlatform;
        CityGenerator.Mobile = mobile;
        ProceduralTextures.Size = mobile ? 256 : 512;
        Application.targetFrameRate = mobile ? 60 : 120;
        QualitySettings.vSyncCount = 0;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;
        if (mobile) Screen.orientation = ScreenOrientation.LandscapeLeft;

        foreach (var c in FindObjectsOfType<Camera>()) Destroy(c.gameObject);
        foreach (var l in FindObjectsOfType<Light>()) Destroy(l.gameObject);

        status = "Строю интерьеры зданий…";
        yield return null;
        var gen = new CityGenerator();
        gen.GenerateInteriors(Seed, transform, IslandOrigin);

        status = "Загружаю город Майами…";
        yield return null;
        var streamer = CityStreamer.Create(transform, mobile);
        MiamiPois.Apply(streamer, transform);

        status = "Почти готово…";
        yield return null;
        var camGo = new GameObject("MainCamera");
        camGo.tag = "MainCamera";
        var cam = camGo.AddComponent<Camera>();
        cam.allowHDR = !mobile;
        cam.nearClipPlane = 0.15f;
        cam.farClipPlane = mobile ? 1800f : 3000f;
        cam.fieldOfView = 65f;
        cam.clearFlags = CameraClearFlags.Skybox;
        camGo.AddComponent<AudioListener>();

        var home = PoiRegistry.Find(PoiKind.Home);
        Vector3 spawn = home != null ? home.entrance + Vector3.up * 1.2f : new Vector3(555f, 2f, 1507f);
        streamer.Prime(spawn);
        var player = PlayerController.Create(spawn);
        player.cameraTransform = camGo.transform;
        var tp = camGo.AddComponent<ThirdPersonCamera>();
        tp.target = player.transform;
        streamer.target = player.transform;

        var dayNight = DayNightCycle.Create(gen.Materials);
        if (mobile)
        {
            QualitySettings.shadowDistance = 90f;
            QualitySettings.shadowCascades = 2;
            QualitySettings.antiAliasing = 0;
            QualitySettings.anisotropicFiltering = AnisotropicFiltering.Disable;
        }
        Pedestrians.Create(transform, player.transform, mobile);
        Traffic.Create(transform, player.transform, mobile);
        GameAudio.Create(transform, player);
        TouchControls.Create();
        InteractionSystem.Create();
        GameUI.Create(camGo.transform);
        LifeSim.Create(dayNight, player);
        ready = true;
    }

    void OnGUI()
    {
        if (ready) return;
        if (big == null) big = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(20, Screen.height / 20), alignment = TextAnchor.MiddleCenter };
        big.normal.textColor = Color.white;
        GUI.color = Color.black; GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture); GUI.color = Color.white;
        GUI.Label(new Rect(0, 0, Screen.width, Screen.height), "Майами: жизнь\n" + status, big);
    }
}
