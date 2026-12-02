using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Ядро симуляции жизни: время, потребности, посещаемость, зарплата, возраст, стадии жизни, сон, обморок, конец жизни, сохранение.</summary>
public class LifeSim : MonoBehaviour
{
    public static LifeSim I;
    public LifeState S = new LifeState();
    public bool sleeping;
    public float attendHours;
    public int tasksToday, studyToday;
    public readonly List<string> Log = new List<string>();

    DayNightCycle dn;
    PlayerController player;
    bool fainting;
    const string SaveKey = "CityRunnerSave";

    public int Age { get { return S.Age; } }

    public static LifeSim Create(DayNightCycle dayNight, PlayerController p)
    {
        var go = new GameObject("LifeSim");
        var l = go.AddComponent<LifeSim>();
        l.dn = dayNight; l.player = p; I = l;
        l.Begin();
        return l;
    }

    void Begin()
    {
        dn.dayLengthMinutes = 6f;
        bool loaded = Load();
        if (!loaded) S = new LifeState();
        dn.day = S.day; dn.hour = S.hour;
        dn.OnTick += Tick;
        dn.OnNewDay += NewDay;
        ApplyAge();
        PlaceAtResidence();
        if (loaded) GameUI.Toast("Жизнь продолжается. Тебе " + Age + " " + YearWord(Age) + ".");
        else GameUI.Say("Твоя жизнь", "Тебе 3 года, и ты живёшь в своём доме. По будням в 08:00–13:00 тебя ждёт детский сад.\n\nСтрелка и расстояние внизу экрана показывают дорогу к нужному месту. Подойди к точке внутри здания — появится кнопка действия.");
    }

    public static string YearWord(int n)
    {
        int a = n % 100, b = n % 10;
        if (a >= 11 && a <= 14) return "лет";
        if (b == 1) return "год";
        if (b >= 2 && b <= 4) return "года";
        return "лет";
    }

    public Poi Residence() { return PoiRegistry.Find(S.inRetirementHome ? PoiKind.Retirement : PoiKind.Home); }

    void PlaceAtResidence()
    {
        var r = Residence();
        if (r != null && player != null) player.Teleport(r.entrance + new Vector3(0, 1.2f, 0));
    }

    void ApplyAge() { if (player != null) player.SetAge(Age); }

    public void Note(string text) { Log.Add("Д" + (S.day + 1) + " " + Names.Hm(dn.hour) + "  " + text); if (Log.Count > 40) Log.RemoveAt(0); GameUI.Toast(text); }

    // ---------- обязательства (садик / школа / работа) ----------
    public bool GetObligation(out PoiKind kind, out int start, out int end, out string label)
    {
        kind = PoiKind.Home; start = 0; end = 0; label = "";
        if (S.day % 7 >= 5) return false;
        switch (S.stage)
        {
            case LifeStage.Kindergarten: kind = PoiKind.Kindergarten; start = 8; end = 13; label = "Детский сад"; return true;
            case LifeStage.School: kind = PoiKind.School; start = 8; end = 14; label = "Школа"; return true;
            case LifeStage.College: kind = PoiKind.College; start = 8; end = 15; label = "Техникум"; return true;
            case LifeStage.Work:
                var j = Jobs.Get(S.jobId);
                if (j == null) return false;
                kind = j.kind; start = j.start; end = j.end; label = j.title; return true;
        }
        return false;
    }

    // ---------- тик времени ----------
    void Tick(float dh)
    {
        var s = S;
        if (!s.alive) return;
        if (sleeping) { s.energy += 10f * dh; s.hunger -= 1.5f * dh; }
        else { s.energy -= 3f * dh; s.hunger -= (Age >= 65 ? 3f : 4f) * dh; }

        float diff = 50f - s.mood;
        if (Mathf.Abs(diff) > 1f) s.mood += Mathf.Sign(diff) * 0.5f * dh;
        if (s.hunger < 20f) s.mood -= 3f * dh;
        if (s.energy < 20f) s.mood -= 2f * dh;

        if (s.hunger <= 5f || s.energy <= 3f) s.health -= 3f * dh;
        else if (s.hunger > 40f && s.energy > 30f) s.health += 0.4f * dh;
        if (Age > 60) s.health -= (Age - 60) * 0.01f * dh;

        s.energy = Mathf.Clamp(s.energy, 0f, 100f);
        s.hunger = Mathf.Clamp(s.hunger, 0f, 100f);
        s.mood = Mathf.Clamp(s.mood, 0f, 100f);
        s.health = Mathf.Clamp(s.health, 0f, 100f);
        s.hour = dn.hour;

        if (!sleeping && player != null)
        {
            PoiKind k; int a, b; string lbl;
            if (GetObligation(out k, out a, out b, out lbl))
            {
                float h = dn.hour - dh * 0.5f;
                if (h >= a && h < b)
                {
                    var p = PoiRegistry.Find(k);
                    if (p != null && p.interior.size.x > 0f && p.interior.Contains(player.transform.position + Vector3.up)) attendHours += dh;
                }
            }
        }
        if (s.health <= 0f && !fainting) StartCoroutine(Faint());
    }

    // ---------- конец дня ----------
    void NewDay()
    {
        if (!S.alive) return;
        ResolveDay();
        S.day = dn.day; S.hour = dn.hour;
        attendHours = 0f; tasksToday = 0; studyToday = 0;

        if (S.stage == LifeStage.Retired) S.money += 60f;
        else if (Age >= 18 && !S.inRetirementHome) S.money -= 25f;

        if (S.day % LifeState.DaysPerYear == 0) Birthday();
        Save();
    }

    void ResolveDay()
    {
        PoiKind k; int a, b; string lbl;
        if (!GetObligation(out k, out a, out b, out lbl)) return;
        float ratio = attendHours / Mathf.Max(1, b - a);
        bool ok = ratio >= 0.7f;
        switch (S.stage)
        {
            case LifeStage.Kindergarten:
                if (ok) S.mood = Mathf.Min(100f, S.mood + 3f);
                else { S.absences++; S.mood -= 5f; Note("Ты пропустил детский сад."); }
                break;
            case LifeStage.School:
            case LifeStage.College:
                if (ok) { S.gpa = Mathf.Min(100f, S.gpa + 2f + studyToday * 3f); Note("День учёбы засчитан. Успеваемость " + Mathf.RoundToInt(S.gpa) + "."); }
                else { S.absences++; S.gpa = Mathf.Max(0f, S.gpa - 8f); S.mood -= 8f; Note("Прогул! Успеваемость упала до " + Mathf.RoundToInt(S.gpa) + "."); }
                break;
            case LifeStage.Work:
                var j = Jobs.Get(S.jobId);
                if (j == null) break;
                if (ok)
                {
                    float pay = Mathf.Round(j.wage * (1f + 0.15f * (S.rank - 1)) * (1f + 0.1f * Mathf.Min(tasksToday, 3)));
                    S.money += pay; S.totalEarned += pay; S.workdays++;
                    Note("Смена закончена: +" + pay + " монет.");
                    if (S.workdays % 12 == 0 && S.rank < 5) { S.rank++; Note("Повышение! Уровень " + S.rank + "."); }
                }
                else
                {
                    S.strikes++; S.mood -= 8f;
                    if (S.strikes >= 3) { S.jobId = ""; S.rank = 1; Say("Уволен", "Ты слишком часто прогуливал работу — тебя уволили. Найди новую работу."); }
                    else Note("Прогул на работе (" + S.strikes + "/3).");
                }
                break;
        }
    }

    void Say(string t, string m) { GameUI.Say(t, m); Log.Add(t + ": " + m); }

    // ---------- день рождения / смена этапа ----------
    void Birthday()
    {
        int age = Age;
        ApplyAge();
        GameUI.Toast("День рождения! Тебе " + age + " " + YearWord(age) + ".");
        switch (S.stage)
        {
            case LifeStage.Kindergarten:
                if (age >= 7)
                {
                    S.stage = LifeStage.School; S.grade = 0; S.gpa = 60f; S.absences = 0;
                    Say("Первый класс!", "Тебе 7 — пора в школу. По будням 08:00–14:00 будь в здании школы, за партой можно учиться.");
                }
                break;
            case LifeStage.School:
                if (S.gpa >= 40f) { S.grade++; Note("Класс закончен (" + S.grade + "/10)."); }
                else Say("Повторный год", "Успеваемость слишком низкая — этот класс придётся пройти заново.");
                S.gpa = 60f; S.absences = 0;
                if (S.grade >= 10)
                {
                    S.education = 1;
                    GameUI.Ask("Выпускной!", "Ты закончил школу. Что дальше?", new[] { "Поступить в техникум (3 года)", "Искать работу" }, i =>
                    {
                        if (i == 0) { S.stage = LifeStage.College; S.collegeYear = 0; S.gpa = 60f; Note("Ты студент техникума: будни 08:00–15:00."); }
                        else { S.stage = LifeStage.Work; Note("Взрослая жизнь: найди работу — подойди к стойке в любом здании с вакансиями."); }
                    });
                }
                break;
            case LifeStage.College:
                if (S.gpa >= 40f) S.collegeYear++; else Say("Повторный год", "Курс придётся повторить.");
                S.gpa = 60f;
                if (S.collegeYear >= 3)
                {
                    S.education = 2; S.stage = LifeStage.Work;
                    Say("Диплом!", "Ты окончил техникум. Теперь доступны все профессии, включая врача и учителя.");
                }
                break;
            case LifeStage.Work:
                if (age >= 65)
                {
                    S.stage = LifeStage.Retired; S.jobId = ""; S.rank = 1;
                    Say("Пенсия", "Ты вышел на пенсию: +60 монет в день, коммуналку платить не нужно. Отдыхай, гуляй, лечись.");
                }
                break;
        }
        if (S.stage == LifeStage.Retired && age >= 75 && !S.askedRetirementHome)
        {
            GameUI.Ask("Дом престарелых", "Тебе уже тяжело вести хозяйство. Переехать в дом престарелых? Там бесплатное питание и уход.", new[] { "Переехать", "Остаться дома" }, i =>
            {
                S.askedRetirementHome = true;
                if (i == 0) { S.inRetirementHome = true; PlaceAtResidence(); Note("Ты переехал в дом престарелых."); }
            });
        }
        if (age >= 80)
        {
            float chance = age >= 95 ? 1f : (age - 79) * 0.06f;
            if (Random.value < chance) EndLife(age >= 90 ? "прожил долгую жизнь" : "ушёл тихо, в окружении близких");
        }
    }

    // ---------- обморок ----------
    IEnumerator Faint()
    {
        fainting = true;
        GameUI.FadeTo(1f);
        yield return new WaitForSecondsRealtime(0.8f);
        var h = PoiRegistry.Find(PoiKind.Hospital);
        if (h != null) player.Teleport(h.entrance + Vector3.up * 1.2f);
        dn.Advance(6f);
        S.health = 50f; S.hunger = Mathf.Max(S.hunger, 50f); S.energy = Mathf.Max(S.energy, 50f); S.money -= 120f;
        GameUI.FadeTo(0f);
        Say("Скорая помощь", "Ты потерял сознание от голода или усталости. Тебя доставили в больницу. Лечение: -120 монет. Береги себя: ешь и спи вовремя.");
        fainting = false;
    }

    // ---------- сон ----------
    public void Sleep()
    {
        if (sleeping || fainting) return;
        StartCoroutine(SleepRoutine());
    }

    IEnumerator SleepRoutine()
    {
        sleeping = true;
        GameUI.FadeTo(1f);
        yield return new WaitForSecondsRealtime(0.8f);
        float h = dn.hour;
        bool night = h >= 21f || h < 7f;
        float hours = night ? ((7f - h + 24f) % 24f) : 8f;
        if (hours < 0.5f) hours = 8f;
        float slept = 0f;
        while (slept < hours)
        {
            dn.Advance(0.5f); slept += 0.5f;
            if (!night && S.energy >= 100f) break;
        }
        sleeping = false;
        S.mood = Mathf.Min(100f, S.mood + 5f);
        GameUI.FadeTo(0f);
        GameUI.Toast("Ты выспался: " + Names.Hm(dn.hour));
    }

    // ---------- работа ----------
    public void QuitJob()
    {
        if (string.IsNullOrEmpty(S.jobId)) return;
        var j = Jobs.Get(S.jobId);
        S.jobId = ""; S.rank = 1; S.strikes = 0;
        Note("Ты уволился" + (j != null ? " с должности «" + j.title + "»" : "") + ".");
    }

    public bool CanTake(JobDef j, out string why)
    {
        why = "";
        if (S.stage != LifeStage.Work) { why = "Сейчас не время для работы"; return false; }
        if (Age < 16) { why = "Слишком молод"; return false; }
        if (S.education < j.edu) { why = "Нужно образование: " + Jobs.EduName(j.edu); return false; }
        return true;
    }

    public void TakeJob(JobDef j)
    {
        S.jobId = j.id; S.rank = 1; S.strikes = 0; S.workdays = 0; S.jobsHeld++;
        Note("Ты устроился: " + j.title + ". Смена " + j.start + ":00–" + j.end + ":00, будни.");
    }

    // ---------- конец жизни, новая жизнь ----------
    public void EndLife(string reason)
    {
        S.alive = false;
        PlayerPrefs.DeleteKey(SaveKey);
        string sum = "Ты " + reason + " в возрасте " + Age + " " + YearWord(Age) + ".\n\n" +
            "Образование: " + Jobs.EduName(S.education) + "\n" +
            "Всего заработано: " + Mathf.RoundToInt(S.totalEarned) + " монет\n" +
            "Сменил профессий: " + S.jobsHeld + "\n" +
            "Накоплено: " + Mathf.RoundToInt(S.money) + " монет";
        GameUI.GameOver(sum);
    }

    public void NewLife()
    {
        PlayerPrefs.DeleteKey(SaveKey);
        S = new LifeState();
        dn.day = 0; dn.hour = 7f;
        attendHours = 0f; tasksToday = 0; studyToday = 0; sleeping = false; fainting = false;
        Log.Clear();
        ApplyAge(); PlaceAtResidence();
        GameUI.Say("Новая жизнь", "Тебе снова 3 года. Дом, детский сад, весь город — всё ждёт тебя.");
    }

    public void Save()
    {
        if (!S.alive) return;
        S.hour = dn.hour; S.day = dn.day;
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(S));
        PlayerPrefs.Save();
    }

    bool Load()
    {
        if (!PlayerPrefs.HasKey(SaveKey)) return false;
        try
        {
            var loaded = JsonUtility.FromJson<LifeState>(PlayerPrefs.GetString(SaveKey));
            if (loaded == null || !loaded.alive) return false;
            S = loaded;
            return true;
        }
        catch { return false; }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }
}
