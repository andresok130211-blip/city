using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

/// <summary>
/// Потоковая загрузка города Майами из Resources/City/city.bytes (см. Tools/convert_city.py).
/// Город режется на квадраты 200×200 м; вокруг игрока строятся меши (цвет в вершинах) и,
/// поблизости, коллайдеры. Далёкие квадраты выгружаются.
/// </summary>
public class CityStreamer : MonoBehaviour
{
    public const float Cell = 200f;
    public const float Origin = -4100f;      // начало сетки
    public const int Grid = 42;              // 42*200 = 8400 м
    public const float IslandX = 10000f;     // всё, что правее — «остров интерьеров»

    public Transform target;
    public float viewRadius = 1000f;
    public float colliderRadius = 230f;
    public Material material;

    struct Piece { public byte m; public Vector3 lo, hi; }
    struct Tri { public byte m; public Vector3 a, b, c; }

    class CellObj { public GameObject go; public GameObject col; public int collidersFor = -1; }

    Color[] matColor;
    string[] matName;
    byte[] glowKind;       // 0 — нет, 1 — окна (случайно), 2 — неон
    bool[] solid;          // даёт ли коллайдер
    readonly List<Piece> pieces = new List<Piece>();
    readonly List<Tri> tris = new List<Tri>();
    readonly Dictionary<int, List<int>> cellPieces = new Dictionary<int, List<int>>();
    readonly Dictionary<int, List<int>> cellTris = new Dictionary<int, List<int>>();
    readonly Dictionary<int, CellObj> live = new Dictionary<int, CellObj>();
    Vector3 lastCity;
    float timer;
    bool loaded;

    // буферы построения
    readonly List<Vector3> vp = new List<Vector3>(), vn = new List<Vector3>();
    readonly List<Color32> vc = new List<Color32>();
    readonly List<int> ix = new List<int>();

    public static CityStreamer Create(Transform parent, bool mobile)
    {
        var go = new GameObject("CityStreamer");
        go.transform.SetParent(parent, false);
        var s = go.AddComponent<CityStreamer>();
        s.viewRadius = mobile ? 1000f : 1400f;
        var shader = Resources.Load<Shader>("CityVertexLit");
        if (shader == null) shader = Shader.Find("Standard");
        s.material = new Material(shader);
        s.Load();
        return s;
    }

    static int Key(int cx, int cz) { return cx * 1000 + cz; }
    static int CellOf(float v) { return Mathf.Clamp(Mathf.FloorToInt((v - Origin) / Cell), 0, Grid - 1); }

    void Load()
    {
        var ta = Resources.Load<TextAsset>("City/city");
        if (ta == null) { Debug.LogError("Нет Resources/City/city.bytes"); return; }
        using (var br = new BinaryReader(new MemoryStream(ta.bytes)))
        {
            string magic = Encoding.ASCII.GetString(br.ReadBytes(4));
            if (magic != "CTY1") { Debug.LogError("Неверный формат city.bytes"); return; }
            int nm = br.ReadInt32();
            matColor = new Color[nm]; matName = new string[nm]; glowKind = new byte[nm]; solid = new bool[nm];
            for (int i = 0; i < nm; i++)
            {
                int len = br.ReadByte();
                matName[i] = Encoding.UTF8.GetString(br.ReadBytes(len));
                matColor[i] = new Color(br.ReadSingle(), br.ReadSingle(), br.ReadSingle(), 1f);
                string n = matName[i];
                glowKind[i] = (byte)(n.StartsWith("glass") ? 1 : (n.StartsWith("neon") ? 2 : 0));
                solid[i] = !(n == "line" || n == "leaf" || n == "ocean" || n.StartsWith("neon") || n == "water_light");
            }
            int nb = br.ReadInt32(), nt = br.ReadInt32();
            var bm = br.ReadBytes(nb);
            var lo = ReadVec3(br, nb); var hi = ReadVec3(br, nb);
            var tm = br.ReadBytes(nt);
            var tv = new float[nt * 9];
            for (int i = 0; i < tv.Length; i++) tv[i] = br.ReadSingle();

            for (int i = 0; i < nb; i++) AddPiece(bm[i], lo[i], hi[i]);
            for (int i = 0; i < nt; i++)
            {
                var t = new Tri { m = tm[i], a = new Vector3(tv[i * 9], tv[i * 9 + 1], tv[i * 9 + 2]), b = new Vector3(tv[i * 9 + 3], tv[i * 9 + 4], tv[i * 9 + 5]), c = new Vector3(tv[i * 9 + 6], tv[i * 9 + 7], tv[i * 9 + 8]) };
                tris.Add(t);
                int key = Key(CellOf(t.a.x), CellOf(t.a.z));
                List<int> l; if (!cellTris.TryGetValue(key, out l)) { l = new List<int>(); cellTris[key] = l; }
                l.Add(tris.Count - 1);
            }
        }
        loaded = true;
    }

    static Vector3[] ReadVec3(BinaryReader br, int n)
    {
        var r = new Vector3[n];
        for (int i = 0; i < n; i++) r[i] = new Vector3(br.ReadSingle(), br.ReadSingle(), br.ReadSingle());
        return r;
    }

    // бокс режется по границам квадратов, чтобы огромные плоскости (земля, тротуары) не попадали в один квадрат
    void AddPiece(byte m, Vector3 lo, Vector3 hi)
    {
        int x0 = CellOf(lo.x), x1 = CellOf(hi.x - 0.001f), z0 = CellOf(lo.z), z1 = CellOf(hi.z - 0.001f);
        for (int cx = x0; cx <= x1; cx++)
            for (int cz = z0; cz <= z1; cz++)
            {
                float minX = Origin + cx * Cell, maxX = minX + Cell, minZ = Origin + cz * Cell, maxZ = minZ + Cell;
                var p = new Piece { m = m };
                p.lo = new Vector3(cx == x0 ? lo.x : minX, lo.y, cz == z0 ? lo.z : minZ);
                p.hi = new Vector3(cx == x1 ? hi.x : maxX, hi.y, cz == z1 ? hi.z : maxZ);
                pieces.Add(p);
                int key = Key(cx, cz);
                List<int> l; if (!cellPieces.TryGetValue(key, out l)) { l = new List<int>(); cellPieces[key] = l; }
                l.Add(pieces.Count - 1);
            }
    }

    // ---------- обновление ----------
    void Update()
    {
        if (!loaded || target == null) return;
        if (target.position.x < IslandX) lastCity = target.position;
        timer -= Time.deltaTime;
        if (timer > 0f) return;
        timer = 0.25f;
        Stream(false);
    }

    /// <summary>Синхронно построить всё вокруг точки (на старте и после телепорта).</summary>
    public void Prime(Vector3 pos)
    {
        if (!loaded) return;
        lastCity = pos;
        Stream(true);
    }

    void Stream(bool all)
    {
        int pcx = CellOf(lastCity.x), pcz = CellOf(lastCity.z);
        int r = Mathf.CeilToInt(viewRadius / Cell);
        int built = 0, budget = all ? 100000 : 2;

        // ближние квадраты по возрастанию расстояния: сначала с коллайдерами
        var need = new List<int>();
        for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
            {
                int cx = pcx + dx, cz = pcz + dz;
                if (cx < 0 || cz < 0 || cx >= Grid || cz >= Grid) continue;
                if (dx * dx + dz * dz > r * r + 1) continue;
                need.Add(Key(cx, cz));
            }
        Vector3 pc = lastCity;
        need.Sort((a, b) => CellDist(a, pc).CompareTo(CellDist(b, pc)));

        var keep = new HashSet<int>();
        foreach (int key in need)
        {
            keep.Add(key);
            CellObj co;
            bool exists = live.TryGetValue(key, out co);
            float d = CellDist(key, pc);
            bool wantCol = d < colliderRadius;
            if (!exists)
            {
                if (built >= budget) continue;
                co = BuildCell(key); built++;
                if (co == null) { live[key] = null; continue; }
                live[key] = co;
            }
            if (co == null) continue;
            if (wantCol && co.col == null) BuildColliders(key, co);
            else if (!wantCol && co.col != null && d > colliderRadius + 120f) { Destroy(co.col); co.col = null; }
        }
        // выгрузка
        var drop = new List<int>();
        foreach (var kv in live)
            if (!keep.Contains(kv.Key)) drop.Add(kv.Key);
        foreach (int key in drop)
        {
            var co = live[key];
            if (co != null)
            {
                var mf = co.go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null) Destroy(mf.sharedMesh);
                Destroy(co.go);
            }
            live.Remove(key);
        }
    }

    static float CellDist(int key, Vector3 p)
    {
        int cx = key / 1000, cz = key % 1000;
        float minX = Origin + cx * Cell, minZ = Origin + cz * Cell;
        float dx = Mathf.Max(minX - p.x, 0f, p.x - (minX + Cell));
        float dz = Mathf.Max(minZ - p.z, 0f, p.z - (minZ + Cell));
        return Mathf.Sqrt(dx * dx + dz * dz);
    }

    // ---------- построение квадрата ----------
    static float Hash(float x, float y, float z)
    {
        float h = Mathf.Sin(x * 12.9898f + y * 78.233f + z * 37.719f) * 43758.5453f;
        return h - Mathf.Floor(h);
    }

    CellObj BuildCell(int key)
    {
        List<int> pl, tl;
        cellPieces.TryGetValue(key, out pl);
        cellTris.TryGetValue(key, out tl);
        if ((pl == null || pl.Count == 0) && (tl == null || tl.Count == 0)) return null;

        vp.Clear(); vn.Clear(); vc.Clear(); ix.Clear();
        if (pl != null)
            foreach (int i in pl)
            {
                var p = pieces[i];
                byte alpha = 0;
                if (glowKind[p.m] == 2) alpha = 255;
                else if (glowKind[p.m] == 1)
                {
                    // «зажигаем» окна только на части стёкол и только на небольших панелях
                    Vector3 sz = p.hi - p.lo;
                    if (Hash(p.lo.x, p.lo.y, p.lo.z) < 0.38f && sz.y < 12f) alpha = 128;
                }
                AddBox(p.lo, p.hi, matColor[p.m], alpha);
            }
        if (tl != null)
            foreach (int i in tl)
            {
                var t = tris[i];
                Vector3 n = Vector3.Cross(t.b - t.a, t.c - t.a).normalized;
                if (n.y < 0f) n = -n;
                var c32 = (Color32)matColor[t.m];
                int o = vp.Count;
                vp.Add(t.a); vp.Add(t.b); vp.Add(t.c);
                vn.Add(n); vn.Add(n); vn.Add(n);
                vc.Add(c32); vc.Add(c32); vc.Add(c32);
                ix.Add(o); ix.Add(o + 1); ix.Add(o + 2);
            }

        var mesh = new Mesh { name = "cell" + key };
        mesh.indexFormat = vp.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
        mesh.SetVertices(vp); mesh.SetNormals(vn); mesh.SetColors(vc); mesh.SetTriangles(ix, 0, true);
        mesh.UploadMeshData(true);

        var go = new GameObject("cell_" + key);
        go.transform.SetParent(transform, false);
        go.isStatic = true;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        return new CellObj { go = go };
    }

    // нижняя грань не рисуется: снизу город никто не видит
    void AddBox(Vector3 lo, Vector3 hi, Color col, byte alpha)
    {
        var c = (Color32)col; c.a = alpha;
        Vector3 a = new Vector3(lo.x, lo.y, lo.z), b = new Vector3(hi.x, lo.y, lo.z), cc = new Vector3(hi.x, lo.y, hi.z), d = new Vector3(lo.x, lo.y, hi.z);
        Vector3 e = new Vector3(lo.x, hi.y, lo.z), f = new Vector3(hi.x, hi.y, lo.z), g = new Vector3(hi.x, hi.y, hi.z), h = new Vector3(lo.x, hi.y, hi.z);
        Quad(e, h, g, f, Vector3.up, c);          // верх
        Quad(a, e, f, b, Vector3.back, c);        // юг (-z)
        Quad(cc, g, h, d, Vector3.forward, c);    // север (+z)
        Quad(d, h, e, a, Vector3.left, c);        // запад (-x)
        Quad(b, f, g, cc, Vector3.right, c);      // восток (+x)
    }

    void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector3 n, Color32 c)
    {
        int o = vp.Count;
        vp.Add(p0); vp.Add(p1); vp.Add(p2); vp.Add(p3);
        vn.Add(n); vn.Add(n); vn.Add(n); vn.Add(n);
        vc.Add(c); vc.Add(c); vc.Add(c); vc.Add(c);
        ix.Add(o); ix.Add(o + 1); ix.Add(o + 2); ix.Add(o); ix.Add(o + 2); ix.Add(o + 3);
    }

    void BuildColliders(int key, CellObj co)
    {
        var col = new GameObject("col_" + key);
        col.transform.SetParent(co.go.transform, false);
        col.isStatic = true;
        List<int> pl;
        if (cellPieces.TryGetValue(key, out pl))
            foreach (int i in pl)
            {
                var p = pieces[i];
                if (!solid[p.m] || p.lo.y > 2.5f) continue;
                Vector3 size = p.hi - p.lo;
                if (size.y < 0.05f) continue;
                var bc = col.AddComponent<BoxCollider>();
                bc.center = (p.lo + p.hi) * 0.5f;
                bc.size = size;
            }
        co.col = col;
    }

    /// <summary>Высота поверхности под точкой (после Prime), либо fallback.</summary>
    public static float GroundY(float x, float z, float fallback)
    {
        RaycastHit hit;
        if (Physics.Raycast(new Vector3(x, 400f, z), Vector3.down, out hit, 800f, ~0, QueryTriggerInteraction.Ignore)) return hit.point.y;
        return fallback;
    }
}
