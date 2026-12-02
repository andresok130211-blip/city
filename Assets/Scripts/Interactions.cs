using System;
using System.Collections.Generic;
using UnityEngine;

public class ActionDef
{
    public string label;
    public Action run;
    public bool enabled = true;
    public string why = "";
    public ActionDef(string label, Action run, bool enabled = true, string why = "") { this.label = label; this.run = run; this.enabled = enabled; this.why = why; }
}

/// <summary>Находит ближайшую «станцию» (кровать, парта, касса…) и предлагает действия по текущему этапу жизни.</summary>
public class InteractionSystem : MonoBehaviour
{
    public static InteractionSystem I;
    public readonly List<ActionDef> actions = new List<ActionDef>();
    public Poi nearPoi;
    public Poi nearMarker;        // маркер здания в городе, рядом с которым стоит игрок
    public Poi insidePoi;         // здание, в котором игрок сейчас (интерьер)
    float teleCooldown;
    public string nearStation = "";

    // текущая задача с прогрессом
    public bool busy;
    public string taskLabel = "";
    public float taskProgress;
    float taskDuration;
    Vector3 taskStart;
    Action taskDone;

    const float Reach = 2.4f;

    public static InteractionSystem Create()
    {
        var go = new GameObject("Interactions");
        I = go.AddComponent<InteractionSystem>();
        return I;
    }

    void Update()
    {
        var pl = PlayerController.Instance;
        var life = LifeSim.I;
        if (pl == null || life == null) return;

        if (busy)
        {
            Vector3 d = pl.transform.position - taskStart; d.y = 0;
            if (d.magnitude > 1.4f || GameUI.Blocking) { CancelTask("Действие прервано."); return; }
            taskProgress += Time.deltaTime / taskDuration;
            if (taskProgress >= 1f)
            {
                busy = false;
                var done = taskDone; taskDone = null;
                if (done != null) done();
            }
            return;
        }

        FindNearest(pl.transform.position);
        actions.Clear();
        UpdateEnterExit(pl, life);
        if (nearPoi != null && !life.sleeping && life.S.alive && !GameUI.Blocking) Resolve(nearPoi, nearStation, life);
        if (nearMarker != null && !life.sleeping && life.S.alive && !GameUI.Blocking)
        {
            var mk = nearMarker;
            actions.Insert(0, new ActionDef("Войти: " + mk.name, () => Enter(mk)));
        }

#if ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.E) && actions.Count > 0 && actions[0].enabled) actions[0].run();
#endif
    }

    const float MarkerReach = 4f;

    void UpdateEnterExit(PlayerController pl, LifeSim life)
    {
        Vector3 pos = pl.transform.position;
        nearMarker = null; insidePoi = null;
        if (pos.x >= CityStreamer.IslandX)
        {
            foreach (var p in PoiRegistry.All)
            {
                var e = p.interior; e.Expand(new Vector3(6f, 6f, 6f));
                if (e.size.x > 0f && e.Contains(pos)) { insidePoi = p; break; }
            }
            if (insidePoi != null && Time.time > teleCooldown && !life.sleeping)
            {
                var ex = new Bounds(insidePoi.exitCenter, insidePoi.exitHalf * 2f);
                if (ex.Contains(pos)) Exit(insidePoi);
            }
            return;
        }
        float best = MarkerReach;
        foreach (var p in PoiRegistry.All)
        {
            Vector3 d = p.entrance - pos; d.y = 0;
            if (d.magnitude < best) { best = d.magnitude; nearMarker = p; }
        }
    }

    public void Enter(Poi p)
    {
        if (Time.time < teleCooldown) return;
        teleCooldown = Time.time + 1.5f;
        GameUI.Flash();
        PlayerController.Instance.Teleport(p.interiorSpawn + Vector3.up * 0.3f, 0f);
    }

    public void Exit(Poi p)
    {
        teleCooldown = Time.time + 1.5f;
        GameUI.Flash();
        float yaw = p.outerYaw;
        Vector3 dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        PlayerController.Instance.Teleport(p.entrance + dir * 2f + Vector3.up * 0.4f, yaw);
    }

    void FindNearest(Vector3 pos)
    {
        nearPoi = null; nearStation = "";
        float best = Reach;
        foreach (var p in PoiRegistry.All)
        {
            if (p.stations.Count == 0) continue;
            var e = p.interior; e.Expand(new Vector3(3f, 2f, 3f));
            if (!e.Contains(pos)) continue;
            foreach (var kv in p.stations)
            {
                Vector3 d = kv.Value - pos; d.y = 0;
                float m = d.magnitude;
                if (m < best) { best = m; nearPoi = p; nearStation = kv.Key; }
            }
        }
    }

    public void StartTask(string label, float seconds, Action done)
    {
        busy = true; taskLabel = label; taskProgress = 0f; taskDuration = Mathf.Max(0.5f, seconds); taskDone = done;
        taskStart = PlayerController.Instance.transform.position;
    }

    void CancelTask(string msg)
    {
        busy = false; taskDone = null;
        GameUI.Toast(msg);
    }

    static bool Has(string[] arr, string s) { return Array.IndexOf(arr, s) >= 0; }

    // ---------- какие действия доступны ----------
    void Resolve(Poi p, string st, LifeSim L)
    {
        var S = L.S; int age = L.Age;
        var job = Jobs.Get(S.jobId);
        bool employedHere = job != null && job.kind == p.kind;

        // работа
        if (employedHere && Has(job.stations, st))
        {
            PoiKind k; int a, b; string lbl;
            bool onShift = L.GetObligation(out k, out a, out b, out lbl);
            actions.Add(new ActionDef("Работать: " + job.title, () => Work(job, L), L.S.energy > 10f, "Нет сил"));
            if (!onShift) actions[actions.Count - 1].why = "Сегодня выходной — но можно подработать";
        }

        // трудоустройство
        if (S.stage == LifeStage.Work && job == null)
        {
            var js = Jobs.At(p.kind);
            if (js.Count > 0)
            {
                var poi = p;
                actions.Add(new ActionDef("Устроиться на работу", () => OfferJobs(poi, js, L)));
            }
        }

        bool resHome = !S.inRetirementHome && p.kind == PoiKind.Home;
        bool resRet = S.inRetirementHome && p.kind == PoiKind.Retirement;

        switch (st)
        {
            case "Кровать":
                if (resHome || resRet) actions.Add(new ActionDef("Спать", () => L.Sleep()));
                break;
            case "Кухня":
                if (p.kind == PoiKind.Home && resHome)
                {
                    bool free = age < 18;
                    bool can = free || S.meals > 0;
                    actions.Add(new ActionDef(free ? "Поесть (приготовили родители)" : "Поесть дома (еды: " + S.meals + ")", () => Eat(free ? 0 : 1, 45f, 3f, "Ты поел."), can, "Нет еды — купи продукты в магазине"));
                }
                break;
            case "Гостиная":
                if (resHome || resRet) actions.Add(new ActionDef("Отдохнуть", () => StartTask("Отдых…", 4f, () => { S.mood = Mathf.Min(100f, S.mood + 12f); L.Note("Ты отдохнул. Настроение лучше."); })));
                break;
            case "Раздача":
                if (p.kind == PoiKind.Cafe && !employedHere)
                    actions.Add(new ActionDef("Купить обед (25)", () => BuyMeal(25f, 55f, 6f, L), S.money >= 25f, "Не хватает монет"));
                if (p.kind == PoiKind.Retirement && resRet)
                    actions.Add(new ActionDef("Поесть (бесплатно)", () => Eat(0, 50f, 3f, "Ты поел в столовой.")));
                break;
            case "Касса":
            case "Торговый зал":
                if (p.kind == PoiKind.Supermarket && !employedHere)
                    actions.Add(new ActionDef("Купить продукты (60)", () => { S.money -= 60f; S.meals += 5; L.Note("Куплено 5 порций еды."); }, S.money >= 60f, "Не хватает монет"));
                if (p.kind == PoiKind.Shop && !employedHere)
                    actions.Add(new ActionDef("Развлечься в магазинах (40)", () => StartTask("Покупки…", 4f, () => { S.money -= 40f; S.mood = Mathf.Min(100f, S.mood + 18f); L.Note("Приятные покупки: настроение выросло."); }), S.money >= 40f, "Не хватает монет"));
                break;
            case "Кабинет врача":
                if (p.kind == PoiKind.Hospital && !employedHere)
                    actions.Add(new ActionDef("Лечиться (40)", () => StartTask("Приём врача…", 5f, () => { S.money -= 40f; S.health = Mathf.Min(100f, S.health + 40f); L.Note("Врач помог: здоровье +40."); }), S.money >= 40f, "Не хватает монет"));
                break;
            case "Палата":
                if (p.kind == PoiKind.Hospital && !employedHere)
                    actions.Add(new ActionDef("Полежать в палате (20)", () => StartTask("Отдых в палате…", 5f, () => { S.money -= 20f; S.health = Mathf.Min(100f, S.health + 15f); S.energy = Mathf.Min(100f, S.energy + 25f); L.Note("Ты отдохнул в палате."); }), S.money >= 20f, "Не хватает монет"));
                break;
            case "Парта":
            case "Библиотека":
            case "Верстак":
                if ((p.kind == PoiKind.School && S.stage == LifeStage.School) || (p.kind == PoiKind.College && S.stage == LifeStage.College))
                    actions.Add(new ActionDef("Учиться", () => Study(L), L.studyToday < 3 && S.energy > 10f, L.studyToday >= 3 ? "На сегодня достаточно" : "Нет сил"));
                break;
            case "Группа":
                if (p.kind == PoiKind.Kindergarten && S.stage == LifeStage.Kindergarten)
                    actions.Add(new ActionDef("Играть", () => StartTask("Играешь…", 4f, () => { S.mood = Mathf.Min(100f, S.mood + 10f); S.energy -= 3f; L.Note("Весело поиграл!"); })));
                break;
            case "Спальня":
                if (p.kind == PoiKind.Kindergarten && S.stage == LifeStage.Kindergarten)
                    actions.Add(new ActionDef("Вздремнуть", () => StartTask("Тихий час…", 5f, () => { S.energy = Mathf.Min(100f, S.energy + 25f); L.Note("Ты вздремнул."); })));
                break;
        }
    }

    // ---------- действия ----------
    void Eat(int cost, float hunger, float mood, string msg)
    {
        var S = LifeSim.I.S;
        StartTask("Ешь…", 3f, () => { S.meals -= cost; S.hunger = Mathf.Min(100f, S.hunger + hunger); S.mood = Mathf.Min(100f, S.mood + mood); LifeSim.I.Note(msg); });
    }

    void BuyMeal(float price, float hunger, float mood, LifeSim L)
    {
        StartTask("Обедаешь…", 3f, () => { L.S.money -= price; L.S.hunger = Mathf.Min(100f, L.S.hunger + hunger); L.S.mood = Mathf.Min(100f, L.S.mood + mood); L.Note("Вкусный обед в кафе."); });
    }

    void Study(LifeSim L)
    {
        StartTask("Учёба…", 5f, () => { L.studyToday++; L.S.gpa = Mathf.Min(100f, L.S.gpa + 3f); L.S.energy -= 6f; L.S.mood -= 2f; L.Note("Ты позанимался: успеваемость " + Mathf.RoundToInt(L.S.gpa) + "."); });
    }

    void Work(JobDef job, LifeSim L)
    {
        StartTask("Работа: " + job.title + "…", 6f, () =>
        {
            L.tasksToday++; L.S.energy -= 8f; L.S.mood -= 1f; L.S.money += 5f; L.S.totalEarned += 5f;
            L.Note("Задача выполнена (+5 монет, бонус к зарплате за смену).");
        });
    }

    void OfferJobs(Poi p, List<JobDef> js, LifeSim L)
    {
        var labels = new List<string>();
        foreach (var j in js)
        {
            string why;
            bool ok = L.CanTake(j, out why);
            float wage = j.wage;
            labels.Add(j.title + " — " + wage + "/смена, " + j.start + ":00–" + j.end + ":00" + (ok ? "" : "  (" + why + ")"));
        }
        labels.Add("Отмена");
        GameUI.Ask("Вакансии: " + p.name, "Выбери должность. Зарплата растёт с уровнем (повышение каждые 12 смен).", labels.ToArray(), i =>
        {
            if (i >= js.Count) return;
            string why;
            if (!L.CanTake(js[i], out why)) { GameUI.Toast("Не подходит: " + why); return; }
            L.TakeJob(js[i]);
        });
    }
}
