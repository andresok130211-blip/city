using UnityEngine;

/// <summary>
/// Привязка игровых зданий к реальным зданиям модели Майами: у каждого есть маркер на улице.
/// Подойди к маркеру и нажми «Войти» — попадёшь в интерьер (он строится на «острове интерьеров» далеко от города).
/// Координаты выбраны скриптом Tools/ (по реальным боксам модели: свободная земля перед зданием, лицом к ближайшей дороге).
/// </summary>
public static class MiamiPois
{
    struct Row { public PoiKind kind; public float x, z, nx, nz; public Color col; public Row(PoiKind k, float x, float z, float nx, float nz, Color c) { kind = k; this.x = x; this.z = z; this.nx = nx; this.nz = nz; col = c; } }

    // нормаль (nx,nz) — от здания в сторону улицы
    static readonly Row[] Table =
    {
        new Row(PoiKind.Home,         555.7f, 1507.6f, -1,  0, new Color(0.30f, 0.80f, 0.35f)),
        new Row(PoiKind.Kindergarten, 635.6f, 1542.3f,  0,  1, new Color(1.00f, 0.75f, 0.20f)),
        new Row(PoiKind.School,       523.2f, 1328.4f,  0, -1, new Color(0.25f, 0.55f, 1.00f)),
        new Row(PoiKind.College,      461.8f, 1250.7f,  0, -1, new Color(0.55f, 0.35f, 0.95f)),
        new Row(PoiKind.Supermarket,  870.6f, 1305.0f,  0, -1, new Color(0.95f, 0.55f, 0.15f)),
        new Row(PoiKind.Hospital,     251.7f, 1511.9f, -1,  0, new Color(1.00f, 0.25f, 0.25f)),
        new Row(PoiKind.Police,       473.1f, 1761.3f,  0, -1, new Color(0.20f, 0.30f, 0.85f)),
        new Row(PoiKind.Shop,         288.2f, 1386.8f,  1,  0, new Color(0.95f, 0.35f, 0.75f)),
        new Row(PoiKind.Cafe,         275.3f, 1317.3f,  0, -1, new Color(0.70f, 0.45f, 0.25f)),
        new Row(PoiKind.Bank,         936.1f, 1433.4f, -1,  0, new Color(0.20f, 0.75f, 0.70f)),
        new Row(PoiKind.PostOffice,   874.6f, 1277.4f, -1,  0, new Color(0.90f, 0.85f, 0.25f)),
        new Row(PoiKind.FireStation,  507.5f, 1803.1f,  0, -1, new Color(0.90f, 0.15f, 0.10f)),
        new Row(PoiKind.Retirement,   544.3f, 1872.9f, -1,  0, new Color(0.65f, 0.80f, 0.90f)),
        new Row(PoiKind.Factory,      335.7f, 1742.0f,  1,  0, new Color(0.55f, 0.55f, 0.60f)),
        new Row(PoiKind.Office,       643.1f, 1136.1f, -1,  0, new Color(0.60f, 0.70f, 0.85f)),
    };

    /// <summary>Подменяет вход каждого Poi на маркер в Майами и ставит маркеры в мир.</summary>
    public static void Apply(CityStreamer streamer, Transform parent)
    {
        var root = new GameObject("MiamiMarkers").transform;
        root.SetParent(parent, false);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        foreach (var row in Table)
        {
            var poi = PoiRegistry.Find(row.kind);
            if (poi == null) continue;
            streamer.Prime(new Vector3(row.x, 0f, row.z));
            float y = CityStreamer.GroundY(row.x, row.z, 0f);
            poi.entrance = new Vector3(row.x, y, row.z);
            poi.color = row.col;
            poi.outerYaw = Mathf.Atan2(row.nx, row.nz) * Mathf.Rad2Deg;
            BuildMarker(root, poi, font);
        }
    }

    static void BuildMarker(Transform root, Poi poi, Font font)
    {
        var go = new GameObject("Marker_" + poi.kind);
        go.transform.SetParent(root, false);
        go.transform.position = poi.entrance;
        var mat = ProceduralTextures.Solid(poi.color, 0.3f, 0f);
        mat.EnableKeyword("_EMISSION");
        mat.SetColor("_EmissionColor", poi.color * 0.8f);

        // столб-маяк и шар (виден издалека)
        var pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(pole.GetComponent<Collider>());
        pole.transform.SetParent(go.transform, false);
        pole.transform.localPosition = new Vector3(0, 3f, 0);
        pole.transform.localScale = new Vector3(0.35f, 3f, 0.35f);
        pole.GetComponent<Renderer>().sharedMaterial = mat;

        var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Object.Destroy(ball.GetComponent<Collider>());
        ball.transform.SetParent(go.transform, false);
        ball.transform.localPosition = new Vector3(0, 6.4f, 0);
        ball.transform.localScale = Vector3.one * 1.3f;
        ball.GetComponent<Renderer>().sharedMaterial = mat;

        var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Object.Destroy(ring.GetComponent<Collider>());
        ring.transform.SetParent(go.transform, false);
        ring.transform.localPosition = new Vector3(0, 0.03f, 0);
        ring.transform.localScale = new Vector3(3.2f, 0.02f, 3.2f);
        ring.GetComponent<Renderer>().sharedMaterial = mat;

        var tgo = new GameObject("Label");
        tgo.transform.SetParent(go.transform, false);
        tgo.transform.localPosition = new Vector3(0, 8.2f, 0);
        var tm = tgo.AddComponent<TextMesh>();
        tm.text = poi.name;
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 0.18f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        tgo.GetComponent<MeshRenderer>().sharedMaterial = font.material;
        tgo.AddComponent<Billboard>();
    }
}

/// <summary>Поворачивает подпись к камере и увеличивает её на расстоянии, чтобы читалась издалека.</summary>
public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        transform.rotation = cam.transform.rotation;
        float d = Vector3.Distance(cam.transform.position, transform.position);
        transform.localScale = Vector3.one * Mathf.Clamp(d / 40f, 1f, 8f);
    }
}
