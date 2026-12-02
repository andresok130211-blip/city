using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Простой трафик: машины едут прямо по свободным коридорам (улицам) вокруг игрока, на препятствии поворачивают или
/// разворачиваются. Появляются/исчезают рядом с игроком. Без коллайдеров (игрока не сбивают).
/// </summary>
public class Traffic : MonoBehaviour
{
    class CarObj { public Transform t; public Vector3 dir; public float speed, wait; public AudioSource engine; }

    readonly List<CarObj> cars = new List<CarObj>();
    Transform player;
    int count;
    Material bodyMat, glassMat, tireMat;
    const float SpawnMin = 60f, SpawnMax = 190f, DespawnDist = 260f;
    static readonly Color[] Paints = { new Color(0.8f,0.15f,0.15f), new Color(0.15f,0.3f,0.7f), new Color(0.9f,0.9f,0.92f), new Color(0.1f,0.1f,0.12f), new Color(0.85f,0.7f,0.15f), new Color(0.2f,0.55f,0.35f), new Color(0.5f,0.52f,0.55f) };

    public static Traffic Create(Transform parent, Transform player, bool mobile)
    {
        var go = new GameObject("Traffic");
        go.transform.SetParent(parent, false);
        var t = go.AddComponent<Traffic>();
        t.player = player;
        t.count = mobile ? 6 : 14;
        var sh = Shader.Find("Standard");
        t.bodyMat = new Material(sh); t.bodyMat.SetFloat("_Glossiness", 0.6f);
        t.glassMat = new Material(sh) { color = new Color(0.1f, 0.14f, 0.2f) }; t.glassMat.SetFloat("_Glossiness", 0.9f);
        t.tireMat = new Material(sh) { color = new Color(0.05f, 0.05f, 0.05f) }; t.tireMat.SetFloat("_Glossiness", 0.05f);
        return t;
    }

    void Update()
    {
        if (player == null) return;
        Vector3 pp = player.position;
        bool inCity = pp.x < CityStreamer.IslandX;
        foreach (var c in cars) if (c.t != null) c.t.gameObject.SetActive(inCity);
        if (!inCity) return;
        if (cars.Count < count) TrySpawn(pp);

        float dt = Time.deltaTime;
        for (int i = cars.Count - 1; i >= 0; i--)
        {
            var c = cars[i];
            Vector3 pos = c.t.position;
            if ((pos - pp).sqrMagnitude > DespawnDist * DespawnDist) { Destroy(c.t.gameObject); cars.RemoveAt(i); continue; }

            if (c.wait > 0f) { c.wait -= dt; continue; }

            Vector3 origin0 = pos + Vector3.up * 0.8f;
            bool blocked = Physics.BoxCast(origin0, new Vector3(1.0f, 0.5f, 0.3f), c.dir, Quaternion.LookRotation(c.dir), 7f, ~0, QueryTriggerInteraction.Ignore);
            Vector3 ahead = pos + c.dir * 3.5f + Vector3.up * 1.5f;
            bool ground = Physics.Raycast(ahead, Vector3.down, out RaycastHit gh, 4f, ~0, QueryTriggerInteraction.Ignore);
            bool nearPlayer = (pos + c.dir * 6f - pp).sqrMagnitude < 25f && Vector3.Dot(c.dir, (pp - pos)) > 0f;
            if (blocked || !ground || nearPlayer)
            {
                c.speed = Mathf.MoveTowards(c.speed, 0f, 18f * dt);
                if (c.speed < 0.3f)
                {
                    // сначала пробуем повернуть направо/налево, иначе разворот
                    Vector3[] opts = { Quaternion.Euler(0, 90, 0) * c.dir, Quaternion.Euler(0, -90, 0) * c.dir, -c.dir };
                    int start = Random.Range(0, 2);
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 d = opts[(k + start) % 3];
                        if (!Physics.BoxCast(origin0, new Vector3(1.0f, 0.5f, 0.3f), d, Quaternion.LookRotation(d), 7f, ~0, QueryTriggerInteraction.Ignore)) { c.dir = d; break; }
                        if (k == 2) c.dir = d;
                    }
                    c.wait = Random.Range(0.2f, 0.8f);
                }
            }
            else c.speed = Mathf.MoveTowards(c.speed, 9f, 3.5f * dt);

            Vector3 np = pos + c.dir * c.speed * dt;
            if (ground) np.y = Mathf.Lerp(pos.y, gh.point.y, 0.3f);
            c.t.position = np;
            c.t.rotation = Quaternion.Slerp(c.t.rotation, Quaternion.LookRotation(c.dir), 4f * dt);
            if (c.engine != null) { c.engine.pitch = 0.7f + c.speed * 0.05f; c.engine.volume = Mathf.Clamp01(c.speed / 9f) * 0.5f; }
        }
    }

    void TrySpawn(Vector3 pp)
    {
        float ang = Random.value * Mathf.PI * 2f;
        float d = Random.Range(SpawnMin, SpawnMax);
        float x = pp.x + Mathf.Cos(ang) * d, z = pp.z + Mathf.Sin(ang) * d;
        if (!Physics.Raycast(new Vector3(x, pp.y + 60f, z), Vector3.down, out RaycastHit h, 150f, ~0, QueryTriggerInteraction.Ignore)) return;
        if (h.normal.y < 0.9f || Mathf.Abs(h.point.y - pp.y) > 3f) return;
        // коридор: свободное место для машины
        if (Physics.CheckBox(h.point + Vector3.up * 1f, new Vector3(1.1f, 0.6f, 2.4f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore)) return;
        // и в сторону движения (вдоль осей) должно быть свободно хотя бы 20 м — иначе это не улица
        Vector3[] axes = { Vector3.forward, Vector3.back, Vector3.left, Vector3.right };
        var dirs = new List<Vector3>();
        foreach (var a in axes)
            if (!Physics.Raycast(h.point + Vector3.up * 1f, a, 25f, ~0, QueryTriggerInteraction.Ignore)) dirs.Add(a);
        if (dirs.Count == 0) return;
        Vector3 dir = dirs[Random.Range(0, dirs.Count)];

        var root = new GameObject("Car");
        root.transform.SetParent(transform, false);
        root.transform.position = h.point;
        root.transform.rotation = Quaternion.LookRotation(dir);
        Color paint = Paints[Random.Range(0, Paints.Length)];
        Box(root.transform, new Vector3(0, 0.55f, 0), new Vector3(1.8f, 0.7f, 4.3f), bodyMat, paint);
        Box(root.transform, new Vector3(0, 1.1f, -0.2f), new Vector3(1.6f, 0.55f, 2.2f), glassMat, Color.white);
        foreach (float wx in new[] { -0.9f, 0.9f })
            foreach (float wz in new[] { -1.4f, 1.4f })
                Box(root.transform, new Vector3(wx, 0.32f, wz), new Vector3(0.25f, 0.64f, 0.64f), tireMat, Color.white);
        var car = new CarObj { t = root.transform, dir = dir, speed = Random.Range(4f, 9f) };
        car.engine = GameAudio.AddEngine(root);
        cars.Add(car);
    }

    void Box(Transform parent, Vector3 pos, Vector3 scale, Material mat, Color tint)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        var r = g.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        var mpb = new MaterialPropertyBlock(); mpb.SetColor("_Color", tint); r.SetPropertyBlock(mpb);
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
