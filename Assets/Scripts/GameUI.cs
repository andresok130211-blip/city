using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Весь интерфейс на IMGUI в виртуальном экране 720 по высоте: показатели, время, деньги, действия, диалоги, меню, стрелка к цели.
/// Статический API используют LifeSim и InteractionSystem: Toast / Say / Ask / GameOver / FadeTo / Flash.
/// </summary>
public class GameUI : MonoBehaviour
{
    public static GameUI I;

    class Dialog { public string title, text; public string[] buttons; public Action<int> cb; }
    class Toasts { public string text; public float left; }

    static readonly Queue<Dialog> queue = new Queue<Dialog>();
    static Dialog current;
    static readonly List<Toasts> toasts = new List<Toasts>();
    static float fadeTarget, fadeAlpha, flash;
    static bool gameOver;
    static string gameOverText = "";

    bool menu;
    int objectiveOverride = -1;
    GUIStyle label, shadow, bigLabel, button, box, small;
    Texture2D white;
    float fps;
    Transform camT;

    public static bool Blocking { get { return current != null || gameOver || (I != null && I.menu); } }
    public static bool PointerOverUi { get; private set; }

    public static GameUI Create(Transform cam)
    {
        var go = new GameObject("GameUI");
        I = go.AddComponent<GameUI>();
        I.camT = cam;
        I.white = Texture2D.whiteTexture;
        return I;
    }

    // ---------- API ----------
    public static void Toast(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        toasts.Add(new Toasts { text = text, left = 5f });
        if (toasts.Count > 4) toasts.RemoveAt(0);
    }

    public static void Say(string title, string text) { Ask(title, text, new[] { "Понятно" }, null); }

    public static void Ask(string title, string text, string[] buttons, Action<int> cb)
    {
        var d = new Dialog { title = title, text = text, buttons = buttons, cb = cb };
        if (current == null) current = d; else queue.Enqueue(d);
    }

    public static void GameOver(string summary) { gameOver = true; gameOverText = summary; }
    public static void FadeTo(float a) { fadeTarget = a; }
    public static void Flash() { flash = 1f; }

    // ---------- раскладка (виртуальные координаты) ----------
    float Scale { get { return Screen.height / 720f; } }
    float VW { get { return Screen.width / Scale; } }

    Rect MenuBtn() { return new Rect(VW - 64f, 8f, 56f, 44f); }
    Rect ArrowBar() { return new Rect(VW * 0.5f - 230f, 720f - 70f, 460f, 52f); }
    Rect ActionRect(int i) { return new Rect(VW - 360f, 250f + i * 62f, 340f, 54f); }

    public static bool IsOverUi(Vector2 px)
    {
        if (I == null) return false;
        float s = I.Scale;
        Vector2 v = px / s;
        if (I.MenuBtn().Contains(v) || I.ArrowBar().Contains(v)) return true;
        var it = InteractionSystem.I;
        if (it != null) for (int i = 0; i < Mathf.Min(3, it.actions.Count); i++) if (I.ActionRect(i).Contains(v)) return true;
        return false;
    }

    // ---------- обновление ----------
    void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
        fadeAlpha = Mathf.MoveTowards(fadeAlpha, fadeTarget, Time.unscaledDeltaTime * 2.5f);
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 2.5f);
        for (int i = toasts.Count - 1; i >= 0; i--) { toasts[i].left -= Time.unscaledDeltaTime; if (toasts[i].left <= 0f) toasts.RemoveAt(i); }
        if (current == null && queue.Count > 0) current = queue.Dequeue();
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.M) && current == null && !gameOver) menu = !menu;
#endif
        if (GameInput.EscPressed && menu) menu = false;
        if (GameInput.HelpPressed) showHelp = !showHelp;
#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Tab)) CycleObjective();
#endif
        Vector2 mp = Vector2.zero;
#if ENABLE_LEGACY_INPUT_MANAGER
        mp = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
#endif
        PointerOverUi = IsOverUi(mp);
    }

    bool showHelp = true;

    void CycleObjective()
    {
        if (PoiRegistry.All.Count == 0) return;
        objectiveOverride = (objectiveOverride + 1) % PoiRegistry.All.Count;
    }

    // ---------- рисование ----------
    void EnsureStyles()
    {
        if (label != null) return;
        label = new GUIStyle(GUI.skin.label) { fontSize = 20, richText = true, wordWrap = true };
        label.normal.textColor = Color.white;
        shadow = new GUIStyle(label); shadow.normal.textColor = new Color(0, 0, 0, 0.85f);
        small = new GUIStyle(label) { fontSize = 16 };
        bigLabel = new GUIStyle(label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
        button = new GUIStyle(GUI.skin.button) { fontSize = 22, wordWrap = true };
        box = new GUIStyle(GUI.skin.box);
    }

    void Shadowed(Rect r, string t, GUIStyle st)
    {
        var sh = new GUIStyle(st); sh.normal.textColor = new Color(0, 0, 0, 0.85f);
        GUI.Label(new Rect(r.x + 1.5f, r.y + 1.5f, r.width, r.height), t, sh);
        GUI.Label(r, t, st);
    }

    void Fill(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

    void Bar(Rect r, float v, Color c, string name)
    {
        Fill(r, new Color(0, 0, 0, 0.55f));
        Fill(new Rect(r.x + 2, r.y + 2, (r.width - 4) * Mathf.Clamp01(v / 100f), r.height - 4), c);
        GUI.Label(new Rect(r.x + 6, r.y - 2, r.width, r.height + 4), name, small);
    }

    void OnGUI()
    {
        EnsureStyles();
        float s = Scale;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
        float W = VW;

        var L = LifeSim.I; var dn = FindDayNight();
        if (L != null && dn != null) DrawHud(L, dn, W);
        DrawToasts();

        if (current != null) DrawDialog(W);
        else if (menu) DrawMenu(W);
        if (gameOver) DrawGameOver(W);

        if (fadeAlpha > 0.01f) Fill(new Rect(0, 0, W, 720), new Color(0, 0, 0, fadeAlpha));
        if (flash > 0.01f) Fill(new Rect(0, 0, W, 720), new Color(0, 0, 0, flash));
        GUI.matrix = old;
    }

    DayNightCycle dnCache;
    DayNightCycle FindDayNight() { if (dnCache == null) dnCache = FindObjectOfType<DayNightCycle>(); return dnCache; }

    void DrawHud(LifeSim L, DayNightCycle dn, float W)
    {
        var S = L.S;
        // левый верх: показатели
        float x = 14f, y = 12f, bw = 230f, bh = 22f;
        Bar(new Rect(x, y, bw, bh), S.health, new Color(0.9f, 0.25f, 0.25f), "Здоровье");
        Bar(new Rect(x, y + 26, bw, bh), S.energy, new Color(0.95f, 0.8f, 0.2f), "Энергия");
        Bar(new Rect(x, y + 52, bw, bh), S.hunger, new Color(0.35f, 0.8f, 0.35f), "Сытость");
        Bar(new Rect(x, y + 78, bw, bh), S.mood, new Color(0.45f, 0.6f, 1f), "Настроение");

        // верх по центру: время и этап
        string job = Jobs.Get(S.jobId) != null ? Jobs.Get(S.jobId).title : Names.Stage(S.stage);
        string head = Names.Days[dn.day % 7] + "  " + dn.TimeString() + "   |   " + L.Age + " " + LifeSim.YearWord(L.Age) + "   |   " + job + "   |   " + Mathf.RoundToInt(S.money) + " монет";
        Shadowed(new Rect(W * 0.5f - 400f, 10f, 800f, 30f), head, new GUIStyle(label) { alignment = TextAnchor.MiddleCenter });
        PoiKind k; int a, b; string lbl;
        string duty = L.GetObligation(out k, out a, out b, out lbl) ? "Сегодня: " + lbl + " " + a.ToString("00") + ":00–" + b.ToString("00") + ":00" : (S.stage == LifeStage.Retired ? "Ты на пенсии" : "Сегодня выходной");
        if (S.stage == LifeStage.Work && Jobs.Get(S.jobId) == null) duty = "Найди работу: подойди к зданию с вакансиями";
        Shadowed(new Rect(W * 0.5f - 400f, 38f, 800f, 28f), duty + (L.attendHours > 0f ? "  (на месте " + L.attendHours.ToString("0.0") + " ч)" : ""), new GUIStyle(small) { alignment = TextAnchor.MiddleCenter });

        // меню
        if (GUI.Button(MenuBtn(), "☰", button)) menu = true;

        // подсказки для ПК
        if (showHelp && !Application.isMobilePlatform && !TouchControls.Active)
            Shadowed(new Rect(190f, 112f, 520f, 90f), "WASD — ходьба, Shift — бег, Пробел — прыжок, мышь — камера\nE — действие, M — меню, Tab — след. цель, T — +3 ч, F1 — скрыть\nFPS " + Mathf.RoundToInt(fps), small);

        DrawRadar();
        DrawObjective(W);
        DrawActions(L);
    }

    /// <summary>Мини-радар: здания-локации вокруг игрока, повёрнутые по взгляду камеры.</summary>
    void DrawRadar()
    {
        var pl = PlayerController.Instance;
        if (pl == null || camT == null || pl.transform.position.x >= CityStreamer.IslandX) return;
        const float size = 160f, range = 450f;
        var box = new Rect(14f, 112f, size, size);
        Fill(box, new Color(0, 0, 0, 0.5f));
        Vector2 c = new Vector2(box.x + size * 0.5f, box.y + size * 0.5f);
        Fill(new Rect(c.x - 0.5f, box.y, 1f, size), new Color(1, 1, 1, 0.12f));
        Fill(new Rect(box.x, c.y - 0.5f, size, 1f), new Color(1, 1, 1, 0.12f));
        Vector3 f = Vector3.ProjectOnPlane(camT.forward, Vector3.up).normalized;
        if (f.sqrMagnitude < 0.01f) f = Vector3.forward;
        Vector3 r = Vector3.Cross(Vector3.up, f);
        foreach (var p in PoiRegistry.All)
        {
            Vector3 d = p.entrance - pl.transform.position; d.y = 0f;
            float px = Vector3.Dot(d, r) / range * (size * 0.5f);
            float py = Vector3.Dot(d, f) / range * (size * 0.5f);
            // за пределами радара — прижимаем к краю
            Vector2 v = new Vector2(px, py);
            float lim = size * 0.5f - 6f;
            if (Mathf.Abs(v.x) > lim || Mathf.Abs(v.y) > lim) v *= lim / Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y));
            bool far = d.magnitude > range;
            var col = p.color; col.a = far ? 0.45f : 1f;
            Fill(new Rect(c.x + v.x - 3f, c.y - v.y - 3f, 6f, 6f), col);
        }
        Fill(new Rect(c.x - 3f, c.y - 3f, 6f, 6f), Color.white);
        Fill(new Rect(c.x - 1f, c.y - 9f, 2f, 6f), Color.white);   // «нос» — направление вперёд
    }

    void DrawObjective(float W)
    {
        var pl = PlayerController.Instance;
        if (pl == null || camT == null) return;
        var ins = InteractionSystem.I;
        Poi target = null;
        if (objectiveOverride >= 0 && objectiveOverride < PoiRegistry.All.Count) target = PoiRegistry.All[objectiveOverride];
        else
        {
            PoiKind k; int a, b; string lbl;
            if (LifeSim.I.GetObligation(out k, out a, out b, out lbl)) target = PoiRegistry.Find(k);
            else if (LifeSim.I.S.stage == LifeStage.Work && Jobs.Get(LifeSim.I.S.jobId) == null) target = PoiRegistry.Find(PoiKind.Office);
        }
        var r = ArrowBar();
        Fill(r, new Color(0, 0, 0, 0.55f));
        if (pl.transform.position.x >= CityStreamer.IslandX)
        {
            string where = ins != null && ins.insidePoi != null ? "Ты внутри: " + ins.insidePoi.name + ". Выход — у двери (южная стена)" : "Выход — у двери";
            GUI.Label(new Rect(r.x + 8, r.y + 4, r.width - 16, r.height), where, small);
            return;
        }
        if (target == null) { GUI.Label(new Rect(r.x + 8, r.y + 12, r.width - 16, r.height), "Свободная прогулка. Tab / нажми сюда — выбрать цель", small); if (GUI.Button(r, GUIContent.none, GUIStyle.none)) CycleObjective(); return; }
        Vector3 dirW = target.entrance - pl.transform.position; dirW.y = 0;
        float rel = Vector3.SignedAngle(Vector3.ProjectOnPlane(camT.forward, Vector3.up), dirW, Vector3.up);
        string arrow = Mathf.Abs(rel) < 25f ? "↑" : (rel > 0 ? (rel > 135f ? "↓" : "→") : (rel < -135f ? "↓" : "←"));
        var st = new GUIStyle(label) { alignment = TextAnchor.MiddleCenter };
        GUI.Label(r, arrow + "  " + target.name + "  " + Mathf.RoundToInt(dirW.magnitude) + " м", st);
        if (GUI.Button(r, GUIContent.none, GUIStyle.none)) CycleObjective();
    }

    void DrawActions(LifeSim L)
    {
        var it = InteractionSystem.I;
        if (it == null) return;
        if (it.busy)
        {
            var r = new Rect(VW * 0.5f - 200f, 560f, 400f, 28f);
            Fill(r, new Color(0, 0, 0, 0.6f));
            Fill(new Rect(r.x + 2, r.y + 2, (r.width - 4) * it.taskProgress, r.height - 4), new Color(0.3f, 0.8f, 0.4f));
            GUI.Label(new Rect(r.x + 6, r.y - 2, r.width, r.height + 4), it.taskLabel, small);
            return;
        }
        if (Blocking) return;
        for (int i = 0; i < Mathf.Min(3, it.actions.Count); i++)
        {
            var act = it.actions[i];
            var r = ActionRect(i);
            var o = GUI.color; GUI.color = act.enabled ? Color.white : new Color(1, 1, 1, 0.5f);
            string txt = (i == 0 && !Application.isMobilePlatform ? "[E] " : "") + act.label;
            if (GUI.Button(r, txt, button))
            {
                if (act.enabled) act.run(); else Toast(string.IsNullOrEmpty(act.why) ? "Сейчас недоступно" : act.why);
            }
            GUI.color = o;
        }
    }

    void DrawToasts()
    {
        float y = 720f - 90f - toasts.Count * 30f;
        for (int i = 0; i < toasts.Count; i++)
        {
            float a = Mathf.Clamp01(toasts[i].left);
            var st = new GUIStyle(small); st.normal.textColor = new Color(1, 1, 1, a);
            Fill(new Rect(10f, y + i * 30f, 620f, 28f), new Color(0, 0, 0, 0.5f * a));
            GUI.Label(new Rect(16f, y + i * 30f + 2f, 610f, 28f), toasts[i].text, st);
        }
    }

    void DrawDialog(float W)
    {
        Fill(new Rect(0, 0, W, 720), new Color(0, 0, 0, 0.55f));
        var d = current;
        float h = 190f + d.buttons.Length * 62f;
        var r = new Rect(W * 0.5f - 340f, 360f - h * 0.5f, 680f, h);
        Fill(r, new Color(0.08f, 0.1f, 0.14f, 0.96f));
        GUI.Label(new Rect(r.x + 20, r.y + 12, r.width - 40, 40), d.title, bigLabel);
        GUI.Label(new Rect(r.x + 24, r.y + 62, r.width - 48, h - 80f - d.buttons.Length * 62f), d.text, label);
        for (int i = 0; i < d.buttons.Length; i++)
        {
            if (GUI.Button(new Rect(r.x + 24, r.yMax - 12f - (d.buttons.Length - i) * 62f + 4f, r.width - 48, 54f), d.buttons[i], button))
            {
                var cb = d.cb;
                current = queue.Count > 0 ? queue.Dequeue() : null;
                if (cb != null) cb(i);
                break;
            }
        }
    }

    void DrawMenu(float W)
    {
        Fill(new Rect(0, 0, W, 720), new Color(0, 0, 0, 0.55f));
        var L = LifeSim.I;
        var items = new List<string> { "Продолжить", "Журнал событий", "Сохранить игру" };
        bool hasJob = L != null && Jobs.Get(L.S.jobId) != null;
        if (hasJob) items.Add("Уволиться");
        items.Add("Начать новую жизнь");
        var r = new Rect(W * 0.5f - 250f, 360f - (items.Count * 62f + 80f) * 0.5f, 500f, items.Count * 62f + 80f);
        Fill(r, new Color(0.08f, 0.1f, 0.14f, 0.96f));
        GUI.Label(new Rect(r.x, r.y + 10, r.width, 40), "Меню", bigLabel);
        for (int i = 0; i < items.Count; i++)
        {
            if (!GUI.Button(new Rect(r.x + 24, r.y + 62 + i * 62f, r.width - 48, 54f), items[i], button)) continue;
            string it = items[i];
            if (it == "Продолжить") menu = false;
            else if (it == "Журнал событий")
            {
                menu = false;
                int from = Mathf.Max(0, L.Log.Count - 10);
                Say("Журнал", L.Log.Count == 0 ? "Пока пусто." : string.Join("\n", L.Log.GetRange(from, L.Log.Count - from).ToArray()));
            }
            else if (it == "Сохранить игру") { L.Save(); Toast("Игра сохранена."); menu = false; }
            else if (it == "Уволиться") { menu = false; L.QuitJob(); }
            else { menu = false; Ask("Новая жизнь?", "Текущая жизнь будет потеряна.", new[] { "Начать заново", "Отмена" }, n => { if (n == 0) L.NewLife(); }); }
        }
    }

    void DrawGameOver(float W)
    {
        Fill(new Rect(0, 0, W, 720), new Color(0, 0, 0, 0.8f));
        GUI.Label(new Rect(0, 120, W, 50), "Жизнь прожита", bigLabel);
        GUI.Label(new Rect(W * 0.5f - 300f, 190, 600, 300), gameOverText, label);
        if (GUI.Button(new Rect(W * 0.5f - 160f, 520, 320, 60), "Новая жизнь", button))
        {
            gameOver = false; current = null; queue.Clear();
            if (LifeSim.I != null) LifeSim.I.NewLife();
        }
    }
}
