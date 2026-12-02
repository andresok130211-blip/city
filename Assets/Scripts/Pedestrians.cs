using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Прохожие: простые фигурки, гуляющие по городу рядом с игроком. Без физики и ИИ-навигации:
/// идут прямо, на препятствии или обрыве разворачиваются. Появляются/исчезают вокруг игрока, так что стоят копейки.
/// </summary>
public class Pedestrians : MonoBehaviour
{
    class Ped { public Transform t; public Vector3 dir; public float speed, turnAt; }

    readonly List<Ped> peds = new List<Ped>();
    Transform player;
    int count;
    const float SpawnMin = 25f, SpawnMax = 110f, DespawnDist = 150f;
    static readonly Color[] Shirts = { new Color(0.8f,0.25f,0.2f), new Color(0.2f,0.45f,0.8f), new Color(0.25f,0.65f,0.35f), new Color(0.9f,0.75f,0.2f), new Color(0.6f,0.3f,0.7f), new Color(0.9f,0.9f,0.9f), new Color(0.15f,0.15f,0.2f) };
    static readonly Color[] Skins = { new Color(0.95f,0.8f,0.65f), new Color(0.8f,0.6f,0.45f), new Color(0.55f,0.38f,0.28f), new Color(0.35f,0.24f,0.18f) };
    Material mat;

    public static Pedestrians Create(Transform parent, Transform player, bool mobile)
    {
        var go = new GameObject("Pedestrians");
        go.transform.SetParent(parent, false);
        var p = go.AddComponent<Pedestrians>();
        p.player = player;
        p.count = mobile ? 14 : 30;
        var sh = Shader.Find("Standard");
        p.mat = new Material(sh);
        p.mat.SetFloat("_Glossiness", 0.1f);
        return p;
    }

    void Update()
    {
        if (player == null) return;
        Vector3 pp = player.position;
        if (pp.x >= CityStreamer.IslandX) { SetActive(false); return; }
        SetActive(true);

        // добираем до нужного количества (не больше одного за кадр)
        if (peds.Count < count) TrySpawn(pp);

        float dt = Time.deltaTime;
        for (int i = peds.Count - 1; i >= 0; i--)
        {
            var p = peds[i];
            Vector3 pos = p.t.position;
            if ((pos - pp).sqrMagnitude > DespawnDist * DespawnDist) { Destroy(p.t.gameObject); peds.RemoveAt(i); continue; }

            p.turnAt -= dt;
            Vector3 step = p.dir * p.speed * dt;
            Vector3 chest = pos + Vector3.up * 0.9f;
            bool blocked = Physics.Raycast(chest, p.dir, 1.2f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 ahead = pos + p.dir * 1.0f + Vector3.up * 1.5f;
            bool ground = Physics.Raycast(ahead, Vector3.down, out RaycastHit gh, 4f, ~0, QueryTriggerInteraction.Ignore);
            if (blocked || !ground || p.turnAt <= 0f)
            {
                float a = Random.Range(blocked || !ground ? 100f : 20f, blocked || !ground ? 260f : 70f) * (Random.value < 0.5f ? -1f : 1f);
                p.dir = Quaternion.Euler(0, a, 0) * p.dir;
                p.turnAt = Random.Range(4f, 12f);
                continue;
            }
            Vector3 np = pos + step;
            np.y = Mathf.Lerp(pos.y, gh.point.y, 0.2f);
            p.t.position = np;
            p.t.rotation = Quaternion.Slerp(p.t.rotation, Quaternion.LookRotation(p.dir), 6f * dt);
            // лёгкое покачивание при ходьбе
            p.t.GetChild(0).localPosition = new Vector3(0, 0.95f + Mathf.Abs(Mathf.Sin(Time.time * p.speed * 3f + i)) * 0.03f, 0);
        }
    }

    void SetActive(bool on)
    {
        foreach (var p in peds) if (p.t != null) p.t.gameObject.SetActive(on);
    }

    void TrySpawn(Vector3 pp)
    {
        float ang = Random.value * Mathf.PI * 2f;
        float d = Random.Range(SpawnMin, SpawnMax);
        float x = pp.x + Mathf.Cos(ang) * d, z = pp.z + Mathf.Sin(ang) * d;
        // нужны построенные коллайдеры в этой точке (радиус стрима ~230 м) — иначе луч не найдёт землю
        if (!Physics.Raycast(new Vector3(x, pp.y + 60f, z), Vector3.down, out RaycastHit h, 150f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (h.normal.y < 0.9f) return;
        // не на крышах и не внутри зданий: земля должна быть примерно на уровне игрока
        if (Mathf.Abs(h.point.y - pp.y) > 3f) return;
        if (Physics.CheckSphere(h.point + Vector3.up * 1f, 0.4f, ~0, QueryTriggerInteraction.Ignore)) return;
        // не на виду у камеры вплотную: пусть появляются дальше 25 м (уже обеспечено SpawnMin)

        var root = new GameObject("Ped");
        root.transform.SetParent(transform, false);
        root.transform.position = h.point;
        var body = new GameObject("Body"); body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.95f, 0);
        Part(body.transform, PrimitiveType.Capsule, new Vector3(0, 0f, 0), new Vector3(0.42f, 0.45f, 0.3f), Shirts[Random.Range(0, Shirts.Length)]);
        Part(body.transform, PrimitiveType.Sphere, new Vector3(0, 0.62f, 0), new Vector3(0.24f, 0.26f, 0.24f), Skins[Random.Range(0, Skins.Length)]);
        Part(body.transform, PrimitiveType.Capsule, new Vector3(0, -0.62f, 0), new Vector3(0.3f, 0.3f, 0.22f), new Color(0.15f, 0.17f, 0.3f));

        var ped = new Ped { t = root.transform, speed = Random.Range(1.0f, 1.6f), turnAt = Random.Range(3f, 10f) };
        float yaw = Random.value * 360f;
        ped.dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
        root.transform.rotation = Quaternion.LookRotation(ped.dir);
        peds.Add(ped);
    }

    void Part(Transform parent, PrimitiveType type, Vector3 pos, Vector3 scale, Color c)
    {
        var g = GameObject.CreatePrimitive(type);
        Destroy(g.GetComponent<Collider>());   // без коллайдеров: игрок проходит сквозь, физику не нагружаем
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos;
        g.transform.localScale = scale;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        var mpb = new MaterialPropertyBlock();
        mpb.SetColor("_Color", c);
        r.SetPropertyBlock(mpb);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
