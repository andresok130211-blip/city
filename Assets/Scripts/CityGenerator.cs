using System;
using UnityEngine;

/// <summary>
/// Город Майами — это статичная модель (см. CityStreamer). Здесь строятся только ИНТЕРЬЕРЫ зданий-локаций:
/// они лежат в отдельной зоне далеко от города («остров интерьеров»), игрок попадает туда через вход в здание.
/// </summary>
public partial class CityGenerator
{
    public const float B = 80f;         // размер участка под одно здание-локацию
    public const float R = 18f;
    public const float Pitch = B + R;
    public const float Curb = 0.15f;
    public const float Walk = 4f;

    public static bool Mobile;
    public CityMaterials Materials { get; private set; }

    CityBatcher b;
    CityProps props;
    Transform colRoot;
    System.Random rng;

    public GameObject GenerateInteriors(int seed, Transform parent, Vector3 origin)
    {
        rng = new System.Random(seed);
        Materials = new CityMaterials(seed);
        b = new CityBatcher(160f);
        var root = new GameObject("Interiors");
        root.transform.SetParent(parent, false);
        colRoot = new GameObject("Colliders").transform;
        colRoot.SetParent(root.transform, false);
        props = new CityProps(b, Materials, colRoot);
        InitLandmarks();

        var kinds = (PoiKind[])Enum.GetValues(typeof(PoiKind));
        float width = kinds.Length * Pitch;
        b.AddGround(Materials.grass, origin.x - 300f, origin.z - 300f, origin.x + width + 300f, origin.z + B + 300f, -0.03f, 8f);
        AddBoxCollider(new Vector3(origin.x + width / 2f, -1f, origin.z + B / 2f), new Vector3(width + 600f, 2f, B + 600f));

        for (int k = 0; k < kinds.Length; k++)
        {
            float x0 = origin.x + k * Pitch, z0 = origin.z;
            b.AddGround(Materials.pavement, x0, z0, x0 + B, z0 + B, Curb, 8f);
            b.AddCurbs(Materials.stone, x0, z0, x0 + B, z0 + B, Curb, 4f);
            AddBoxCollider(new Vector3(x0 + B / 2, Curb / 2, z0 + B / 2), new Vector3(B, Curb, B));
            BuildLandmark(kinds[k], x0, z0);
        }
        var meshRoot = b.Build("InteriorMeshes");
        meshRoot.transform.SetParent(root.transform, false);
        return root;
    }

    void AddBoxCollider(Vector3 c, Vector3 size)
    {
        var go = new GameObject("col");
        go.transform.SetParent(colRoot, false);
        go.transform.position = c;
        go.AddComponent<BoxCollider>().size = size;
        go.isStatic = true;
    }

    void Tier(Material mat, Vector3 c, float w, float d, int floors, float y, float floorH, bool rooftop)
    {
        float h = floors * floorH;
        var center3 = new Vector3(c.x, y + h * 0.5f, c.z);
        b.AddBox(mat, center3, new Vector3(w, h, d), 0f, 14f);
        b.AddGround(Materials.roof, c.x - w / 2, c.z - d / 2, c.x + w / 2, c.z + d / 2, y + h + 0.03f, 8f);
        float pt = 0.4f, ph = 0.9f;
        b.AddBox(Materials.stone, new Vector3(c.x, y + h + ph / 2, c.z - d / 2 + pt / 2), new Vector3(w, ph, pt), 0f, 4f);
        b.AddBox(Materials.stone, new Vector3(c.x, y + h + ph / 2, c.z + d / 2 - pt / 2), new Vector3(w, ph, pt), 0f, 4f);
        b.AddBox(Materials.stone, new Vector3(c.x - w / 2 + pt / 2, y + h + ph / 2, c.z), new Vector3(pt, ph, d - 2 * pt), 0f, 4f);
        b.AddBox(Materials.stone, new Vector3(c.x + w / 2 - pt / 2, y + h + ph / 2, c.z), new Vector3(pt, ph, d - 2 * pt), 0f, 4f);
        if (rooftop)
        {
            int units = rng.Next(1, 4);
            for (int k = 0; k < units; k++)
            {
                float ux = c.x + ((float)rng.NextDouble() - 0.5f) * (w - 6f);
                float uz = c.z + ((float)rng.NextDouble() - 0.5f) * (d - 6f);
                float us = 2f + (float)rng.NextDouble() * 3f;
                b.AddBox(Materials.metal, new Vector3(ux, y + h + us * 0.35f, uz), new Vector3(us, us * 0.7f, us * 0.8f), (float)rng.NextDouble() * 90f, 2f);
            }
        }
        AddBoxCollider(center3, new Vector3(w, h, d));
    }

    void Antenna(Vector3 c, float topY)
    {
        float h = 25f;
        b.AddBox(Materials.metal, new Vector3(c.x, topY + h / 2, c.z), new Vector3(0.5f, h, 0.5f), 0f, 2f);
        b.AddBox(Materials.redBeacon, new Vector3(c.x, topY + h + 0.4f, c.z), new Vector3(0.8f, 0.8f, 0.8f), 0f, 1f);
    }
}
