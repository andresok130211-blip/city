using System;
using System.Collections.Generic;
using UnityEngine;

public enum LifeStage { Kindergarten, School, College, Work, Retired }

/// <summary>Всё, что сохраняется между запусками.</summary>
[Serializable]
public class LifeState
{
    public const int DaysPerYear = 7;     // 1 игровой год = 7 игровых дней (5 учебных/рабочих + 2 выходных)
    public int day;
    public float hour = 7f;
    public float health = 100f, energy = 80f, hunger = 70f, mood = 70f;
    public float money;
    public LifeStage stage = LifeStage.Kindergarten;
    public int startAge = 3;
    public int grade;                     // сколько классов школы пройдено
    public int collegeYear;
    public int education;                 // 0 — нет, 1 — школа, 2 — техникум
    public float gpa = 60f;               // успеваемость за текущий год (0..100)
    public int absences;
    public string jobId = "";
    public int rank = 1;
    public int workdays;
    public int strikes;
    public bool inRetirementHome;
    public bool askedRetirementHome;
    public int meals;                     // запас еды дома
    public bool alive = true;
    public float totalEarned;
    public int jobsHeld;

    public int Age { get { return startAge + day / DaysPerYear; } }
}

public class JobDef
{
    public string id, title;
    public PoiKind kind;
    public string[] stations;
    public int edu;          // требуемое образование: 0, 1 (школа), 2 (техникум)
    public int wage;         // оплата за смену на 1 уровне
    public int start, end;   // смена

    public JobDef(string id, string title, PoiKind kind, string[] stations, int edu, int wage, int start, int end)
    {
        this.id = id; this.title = title; this.kind = kind; this.stations = stations; this.edu = edu; this.wage = wage; this.start = start; this.end = end;
    }
}

public static class Jobs
{
    public static readonly List<JobDef> All = new List<JobDef>
    {
        new JobDef("kind",   "Воспитатель",        PoiKind.Kindergarten, new[] { "Группа", "Спальня", "Воспитатель" }, 2, 110, 8, 16),
        new JobDef("teach",  "Учитель",            PoiKind.School,       new[] { "Стол учителя", "Парта", "Охрана" }, 2, 130, 8, 15),
        new JobDef("doctor", "Врач",               PoiKind.Hospital,     new[] { "Кабинет врача", "Операционная" }, 2, 220, 8, 16),
        new JobDef("nurse",  "Медсестра",          PoiKind.Hospital,     new[] { "Палата", "Аптека", "Регистратура" }, 2, 140, 8, 16),
        new JobDef("shop",   "Продавец",           PoiKind.Shop,         new[] { "Касса", "Торговый зал" }, 0, 90, 10, 18),
        new JobDef("grocer", "Кассир в магазине",  PoiKind.Supermarket,  new[] { "Касса", "Торговый зал" }, 0, 85, 9, 17),
        new JobDef("cook",   "Повар",              PoiKind.Cafe,         new[] { "Кухня", "Раздача" }, 0, 90, 9, 17),
        new JobDef("worker", "Рабочий на заводе",  PoiKind.Factory,      new[] { "Станок", "Склад" }, 0, 120, 8, 16),
        new JobDef("clerk",  "Офисный сотрудник",  PoiKind.Office,       new[] { "Рабочее место", "Ресепшен" }, 1, 140, 9, 17),
        new JobDef("bank",   "Банковский кассир",  PoiKind.Bank,         new[] { "Касса", "Хранилище" }, 1, 150, 9, 17),
        new JobDef("post",   "Почтальон",          PoiKind.PostOffice,   new[] { "Окно выдачи" }, 0, 80, 9, 17),
        new JobDef("police", "Полицейский",        PoiKind.Police,       new[] { "Дежурный", "Рабочее место" }, 1, 160, 8, 16),
        new JobDef("fire",   "Пожарный",           PoiKind.FireStation,  new[] { "Пожарная машина", "Диспетчер" }, 1, 150, 8, 16),
        new JobDef("care",   "Работник дома престарелых", PoiKind.Retirement, new[] { "Медсестра", "Гостиная" }, 0, 90, 9, 17),
    };

    public static JobDef Get(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        foreach (var j in All) if (j.id == id) return j;
        return null;
    }

    public static List<JobDef> At(PoiKind k)
    {
        var l = new List<JobDef>();
        foreach (var j in All) if (j.kind == k) l.Add(j);
        return l;
    }

    public static string EduName(int e) { return e >= 2 ? "техникум" : (e == 1 ? "школа" : "нет"); }
}

public static class Names
{
    public static readonly string[] Days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
    public static string Stage(LifeStage s)
    {
        switch (s)
        {
            case LifeStage.Kindergarten: return "Детский сад";
            case LifeStage.School: return "Школьник";
            case LifeStage.College: return "Студент техникума";
            case LifeStage.Work: return "Взрослая жизнь";
            default: return "Пенсионер";
        }
    }
    public static string Hm(float h) { int hh = Mathf.FloorToInt(h) % 24, mm = Mathf.FloorToInt((h - Mathf.Floor(h)) * 60f); return hh.ToString("00") + ":" + mm.ToString("00"); }
}
