using System.Collections.Generic;
using UnityEngine;

/// <summary>Особые кварталы: детсад, школа, техникум, больница, завод, магазин, полиция, дом престарелых, дом, бизнес-центр.</summary>
public partial class CityGenerator
{
    readonly Dictionary<Color, Material> solidCache = new Dictionary<Color, Material>();
    readonly Dictionary<int, PoiKind> landmarkMap = new Dictionary<int, PoiKind>();
    CityBatcher.MeshData lmCyl, lmDisc;
    Font labelFont;

    static int Key(int i, int j) { return i * 1000 + j; }

    void InitLandmarks()
    {
        landmarkMap.Clear();
        PoiRegistry.All.Clear();
        int c = N / 2;
        landmarkMap[Key(c - 4, c - 3)] = PoiKind.Home;
        landmarkMap[Key(c - 4, c - 1)] = PoiKind.Kindergarten;
        landmarkMap[Key(c - 3, c + 1)] = PoiKind.School;
        landmarkMap[Key(c + 2, c + 1)] = PoiKind.College;
        landmarkMap[Key(c + 2, c - 3)] = PoiKind.Hospital;
        landmarkMap[Key(c, c + 2)] = PoiKind.Police;
        landmarkMap[Key(c - 2, c - 5)] = PoiKind.Shop;
        landmarkMap[Key(c + 5, c + 4)] = PoiKind.Factory;
        landmarkMap[Key(c - 1, c + 1)] = PoiKind.Office;
        landmarkMap[Key(c + 4, c - 5)] = PoiKind.Retirement;
        lmCyl = CityBatcher.Cylinder(16);
        lmDisc = CityBatcher.Disc(16);
        labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
    }

    Material Col(Color c, float smooth = 0.3f, float metal = 0f)
    {
        Material m;
        if (!solidCache.TryGetValue(c, out m)) { m = ProceduralTextures.Solid(c, smooth, metal); solidCache[c] = m; }
        return m;
    }

    // ---- маленькие помощники ----
    void SolidBox(Material m, Vector3 center, Vector3 size, bool collide = true, float yaw = 0f)
    {
        b.AddBox(m, center, size, yaw, 2f);
        if (collide) { AddBoxCollider(center, size); }
    }

    void Ground(Material m, float x0, float z0, float x1, float z1, float y, float tile = 6f) { b.AddGround(m, x0, z0, x1, z1, y, tile); }

    void Fence(float x0, float z0, float x1, float z1, float gate)
    {
        var m = Materials.pole;
        float h = 1.3f, t = 0.12f, y = Curb + h / 2;
        float cx = (x0 + x1) / 2;
        SolidBox(m, new Vector3((x0 + cx - gate / 2) / 2, y, z0), new Vector3(cx - gate / 2 - x0, h, t));
        SolidBox(m, new Vector3((x1 + cx + gate / 2) / 2, y, z0), new Vector3(x1 - cx - gate / 2, h, t));
        SolidBox(m, new Vector3(cx, y, z1), new Vector3(x1 - x0, h, t));
        SolidBox(m, new Vector3(x0, y, (z0 + z1) / 2), new Vector3(t, h, z1 - z0));
        SolidBox(m, new Vector3(x1, y, (z0 + z1) / 2), new Vector3(t, h, z1 - z0));
    }

    void Label(string text, Vector3 pos, float size, Color color)
    {
        var go = new GameObject("Label_" + text);
        go.transform.position = pos;
        var tm = go.AddComponent<TextMesh>();
        tm.text = text; tm.font = labelFont; tm.fontSize = 64; tm.characterSize = size / 16f;
        tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = labelFont.material;
        go.transform.SetParent(colRoot.parent, true);
    }

    /// <summary>Вывеска над входом: цветная плашка + текст + эмиссивная подсветка ночью.</summary>
    void Sign(string text, Color color, float cx, float y, float zFront, float width)
    {
        b.AddBox(Col(color, 0.4f), new Vector3(cx, y, zFront - 0.15f), new Vector3(width, 1.8f, 0.3f), 0f, 2f);
        Label(text, new Vector3(cx, y, zFront - 0.4f), 1.1f, Color.white);
    }

    void Door(float cx, float zFront, float w = 3.5f)
    {
        b.AddBox(Col(new Color(0.06f, 0.08f, 0.1f), 0.9f, 0.3f), new Vector3(cx, Curb + 1.6f, zFront - 0.06f), new Vector3(w, 3.2f, 0.14f), 0f, 2f);
        b.AddBox(Materials.stone, new Vector3(cx, Curb + 0.1f, zFront - 1.5f), new Vector3(w + 2f, 0.12f, 3f), 0f, 3f); // крыльцо
    }

    void Register(string name, PoiKind kind, float cx, float zEntrance, Color color)
    {
        PoiRegistry.All.Add(new Poi { name = name, kind = kind, entrance = new Vector3(cx, Curb, zEntrance), color = color });
    }

    void Parking(float x0, float z0, float x1, float z1, int cars)
    {
        Ground(Materials.asphalt, x0, z0, x1, z1, Curb + 0.02f, 10f);
        for (float x = x0 + 2.5f; x < x1 - 1f; x += 2.8f) b.AddGround(Materials.lineWhite, x, z0 + 0.5f, x + 0.12f, z0 + 5.5f, Curb + 0.04f, 4f);
        for (int k = 0; k < cars; k++)
            props.Car(new Vector3(x0 + 3.9f + k * 2.8f * 2f, Curb, z0 + 3f), 0f, rng);
    }

    void Chimney(Vector3 basePos, float r, float h)
    {
        var tm = Matrix4x4.TRS(basePos, Quaternion.identity, new Vector3(r, h, r));
        b.AddData(Col(new Color(0.55f, 0.28f, 0.2f), 0.1f), lmCyl, tm);
        b.AddData(Col(new Color(0.55f, 0.28f, 0.2f), 0.1f), lmDisc, tm);
        AddBoxCollider(basePos + Vector3.up * h / 2, new Vector3(r * 2, h, r * 2));
    }

    // ---- общий вход: строим один особый квартал ----
    void BuildLandmark(PoiKind kind, float x0, float z0)
    {
        float cx = x0 + B / 2, bz = z0 + B - 10f;       // здание в «северной» части квартала
        float yardZ0 = z0 + Walk, yardZ1 = z0 + B - Walk;
        Ground(Materials.grass, x0 + Walk, yardZ0, x0 + B - Walk, yardZ1, Curb + 0.01f, 8f);
        int styleBrick = 5, styleStone = 4, styleConc = 3, stylePlast = 7;
        float floorH = 3.6f;

        switch (kind)
        {
            case PoiKind.Home:
            {
                Tier(Materials.facades[stylePlast, 0], new Vector3(cx, 0, bz - 2f), 14f, 10.5f, 2, Curb, floorH, false);
                float zf = bz - 2f - 5.25f;
                Door(cx, zf, 2f);
                SolidBox(Col(new Color(0.35f, 0.08f, 0.06f)), new Vector3(cx, Curb + 7.8f, bz - 2f), new Vector3(15f, 0.5f, 11.5f));
                Fence(x0 + Walk + 8f, yardZ0 + 6f, x0 + B - Walk - 8f, yardZ1 - 4f, 3f);
                props.Tree(new Vector3(cx - 11f, Curb, bz - 6f), rng); props.Tree(new Vector3(cx + 11f, Curb, bz - 10f), rng);
                props.Bench(new Vector3(cx + 7f, Curb, zf - 6f), 180f);
                Sign("ДОМ", new Color(0.2f, 0.45f, 0.25f), cx, Curb + 5.5f, zf, 4.5f);
                Register("Дом", kind, cx, zf - 4f, new Color(0.3f, 0.8f, 0.4f));
                break;
            }
            case PoiKind.Kindergarten:
            {
                var mat = Materials.facades[stylePlast, 1];
                Tier(mat, new Vector3(cx, 0, bz), 35f, 17.5f, 2, Curb, floorH, false);
                float zf = bz - 8.75f;
                Door(cx, zf);
                var cols = new[] { new Color(0.95f, 0.3f, 0.3f), new Color(0.2f, 0.6f, 0.95f), new Color(0.98f, 0.8f, 0.15f), new Color(0.3f, 0.75f, 0.35f) };
                for (int k = 0; k < 4; k++) b.AddBox(Col(cols[k]), new Vector3(cx - 15f + k * 10f, Curb + 7.4f, zf - 0.1f), new Vector3(9f, 0.7f, 0.3f), 0f, 2f);
                Sign("ДЕТСКИЙ САД", new Color(0.95f, 0.55f, 0.1f), cx, Curb + 5.2f, zf, 11f);
                Fence(x0 + Walk + 2f, yardZ0 + 2f, x0 + B - Walk - 2f, yardZ1 - 2f, 4f);
                // площадка: песочница, горка, качели
                float py = zf - 12f;
                SolidBox(Col(new Color(0.8f, 0.7f, 0.45f), 0.05f), new Vector3(cx - 14f, Curb + 0.15f, py), new Vector3(6f, 0.3f, 6f));
                for (int s = 0; s < 4; s++) SolidBox(Col(cols[1]), new Vector3(cx + 4f + s * 0.9f, Curb + 0.4f + (3 - s) * 0.55f, py), new Vector3(0.9f, 0.8f + (3 - s) * 1.1f, 1.6f));
                SolidBox(Col(cols[0]), new Vector3(cx + 9f, Curb + 1.1f, py + 6f), new Vector3(0.15f, 2.2f, 0.15f), false);
                SolidBox(Col(cols[0]), new Vector3(cx + 13f, Curb + 1.1f, py + 6f), new Vector3(0.15f, 2.2f, 0.15f), false);
                SolidBox(Col(cols[0]), new Vector3(cx + 11f, Curb + 2.2f, py + 6f), new Vector3(4.2f, 0.15f, 0.15f), false);
                SolidBox(Col(cols[2]), new Vector3(cx + 10f, Curb + 0.7f, py + 6f), new Vector3(0.6f, 0.08f, 0.4f), false);
                SolidBox(Col(cols[3]), new Vector3(cx + 12f, Curb + 0.7f, py + 6f), new Vector3(0.6f, 0.08f, 0.4f), false);
                props.Tree(new Vector3(cx - 22f, Curb, py + 4f), rng); props.Tree(new Vector3(cx + 22f, Curb, py - 2f), rng);
                Register("Детский сад", kind, cx, zf - 4f, cols[2]);
                break;
            }
            case PoiKind.School:
            {
                var mat = Materials.facades[styleBrick, 0];
                Tier(mat, new Vector3(cx, 0, bz), 56f, 21f, 3, Curb, floorH, false);
                float zf = bz - 10.5f;
                Door(cx, zf, 5f);
                Sign("ШКОЛА", new Color(0.15f, 0.3f, 0.65f), cx, Curb + 5.6f, zf, 9f);
                Fence(x0 + Walk + 1f, yardZ0 + 1f, x0 + B - Walk - 1f, yardZ1 - 1f, 6f);
                // спортивное поле
                float fx0 = cx - 18f, fx1 = cx + 18f, fz0 = zf - 36f, fz1 = zf - 8f;
                Ground(Col(new Color(0.18f, 0.5f, 0.2f), 0.05f), fx0, fz0, fx1, fz1, Curb + 0.03f);
                var ln = Materials.lineWhite; float lw = 0.15f, ly = Curb + 0.05f;
                Ground(ln, fx0, fz0, fx1, fz0 + lw, ly); Ground(ln, fx0, fz1 - lw, fx1, fz1, ly);
                Ground(ln, fx0, fz0, fx0 + lw, fz1, ly); Ground(ln, fx1 - lw, fz0, fx1, fz1, ly);
                Ground(ln, (fx0 + fx1) / 2 - lw / 2, fz0, (fx0 + fx1) / 2 + lw / 2, fz1, ly);
                Register("Школа", kind, cx, zf - 4f, new Color(0.3f, 0.5f, 1f));
                break;
            }
            case PoiKind.College:
            {
                var mat = Materials.facades[styleConc, 1];
                Tier(mat, new Vector3(cx, 0, bz), 49f, 24.5f, 4, Curb, floorH, true);
                float zf = bz - 12.25f;
                Door(cx, zf, 5f);
                Sign("ТЕХНИКУМ", new Color(0.45f, 0.15f, 0.55f), cx, Curb + 6f, zf, 10f);
                Ground(Materials.stone, cx - 22f, yardZ0 + 2f, cx + 22f, zf - 6f, Curb + 0.02f, 4f);
                for (int k = -2; k <= 2; k++) props.Bench(new Vector3(cx + k * 8f, Curb + 0.02f, zf - 20f), 0f);
                props.Tree(new Vector3(cx - 28f, Curb, zf - 10f), rng); props.Tree(new Vector3(cx + 28f, Curb, zf - 10f), rng);
                Register("Техникум", kind, cx, zf - 4f, new Color(0.75f, 0.4f, 0.9f));
                break;
            }
            case PoiKind.Hospital:
            {
                var mat = Materials.facades[stylePlast, 0];
                Tier(mat, new Vector3(cx, 0, bz), 42f, 24.5f, 8, Curb, floorH, true);
                float zf = bz - 12.25f;
                Door(cx, zf, 6f);
                var red = Col(new Color(0.85f, 0.08f, 0.08f)); var white = Col(Color.white);
                b.AddBox(white, new Vector3(cx, Curb + 10f, zf - 0.1f), new Vector3(5f, 5f, 0.2f), 0f, 2f);
                b.AddBox(red, new Vector3(cx, Curb + 10f, zf - 0.25f), new Vector3(3.6f, 1.1f, 0.2f), 0f, 2f);
                b.AddBox(red, new Vector3(cx, Curb + 10f, zf - 0.25f), new Vector3(1.1f, 3.6f, 0.2f), 0f, 2f);
                Sign("БОЛЬНИЦА", new Color(0.1f, 0.5f, 0.75f), cx, Curb + 6f, zf, 10f);
                Parking(cx - 24f, yardZ0 + 1f, cx + 24f, zf - 8f, 4);
                Register("Больница", kind, cx, zf - 4f, new Color(0.9f, 0.2f, 0.2f));
                break;
            }
            case PoiKind.Police:
            {
                var mat = Materials.facades[styleConc, 0];
                Tier(mat, new Vector3(cx, 0, bz), 35f, 21f, 3, Curb, floorH, true);
                float zf = bz - 10.5f;
                Door(cx, zf, 4f);
                Sign("ПОЛИЦИЯ", new Color(0.08f, 0.2f, 0.6f), cx, Curb + 5.6f, zf, 9f);
                Parking(cx - 20f, yardZ0 + 1f, cx + 20f, zf - 8f, 3);
                Register("Полиция", kind, cx, zf - 4f, new Color(0.3f, 0.4f, 1f));
                break;
            }
            case PoiKind.Shop:
            {
                var mat = Materials.facades[0, 1];
                Tier(mat, new Vector3(cx, 0, bz), 56f, 28f, 3, Curb, floorH, true);
                float zf = bz - 14f;
                Door(cx, zf, 8f);
                Sign("ТОРГОВЫЙ ЦЕНТР", new Color(0.85f, 0.35f, 0.1f), cx, Curb + 6.5f, zf, 16f);
                Parking(cx - 30f, yardZ0 + 1f, cx + 30f, zf - 8f, 8);
                Register("Торговый центр", kind, cx, zf - 4f, new Color(1f, 0.6f, 0.2f));
                break;
            }
            case PoiKind.Factory:
            {
                var hall = Col(new Color(0.45f, 0.5f, 0.52f), 0.4f, 0.5f);
                float zf = bz - 15f;
                SolidBox(hall, new Vector3(cx, Curb + 5f, bz), new Vector3(63f, 10f, 30f));
                SolidBox(Col(new Color(0.3f, 0.33f, 0.35f), 0.4f, 0.4f), new Vector3(cx, Curb + 10.4f, bz), new Vector3(63.5f, 0.8f, 30.5f), false);
                Chimney(new Vector3(cx - 22f, Curb, bz + 8f), 1.6f, 32f);
                Chimney(new Vector3(cx - 14f, Curb, bz + 8f), 1.3f, 26f);
                for (int k = 0; k < 3; k++)
                {
                    var tm = Matrix4x4.TRS(new Vector3(cx + 14f + k * 8f, Curb, bz - 26f), Quaternion.identity, new Vector3(3.2f, 9f, 3.2f));
                    b.AddData(Col(new Color(0.75f, 0.75f, 0.72f), 0.5f, 0.4f), lmCyl, tm); b.AddData(Col(new Color(0.75f, 0.75f, 0.72f), 0.5f, 0.4f), lmDisc, tm);
                    AddBoxCollider(new Vector3(cx + 14f + k * 8f, Curb + 4.5f, bz - 26f), new Vector3(6.4f, 9f, 6.4f));
                }
                Door(cx - 18f, zf, 6f);
                Sign("ЗАВОД", new Color(0.8f, 0.55f, 0.05f), cx - 18f, Curb + 6.5f, zf, 7f);
                Ground(Materials.gravel, x0 + Walk, yardZ0, x0 + B - Walk, zf - 1f, Curb + 0.02f, 8f);
                Register("Завод", kind, cx - 18f, zf - 4f, new Color(1f, 0.8f, 0.2f));
                break;
            }
            case PoiKind.Retirement:
            {
                var mat = Materials.facades[styleStone, 1];
                Tier(mat, new Vector3(cx, 0, bz), 42f, 17.5f, 3, Curb, floorH, false);
                float zf = bz - 8.75f;
                Door(cx, zf, 4f);
                Sign("ДОМ ПРЕСТАРЕЛЫХ", new Color(0.55f, 0.35f, 0.2f), cx, Curb + 5.6f, zf, 15f);
                for (int k = -2; k <= 2; k++) { props.Bench(new Vector3(cx + k * 8f, Curb + 0.02f, zf - 16f), 0f); props.Tree(new Vector3(cx + k * 8f + 4f, Curb, zf - 24f), rng); }
                Ground(Materials.gravel, cx - 2f, yardZ0 + 2f, cx + 2f, zf - 1f, Curb + 0.03f, 4f);
                Register("Дом престарелых", kind, cx, zf - 4f, new Color(0.8f, 0.6f, 0.4f));
                break;
            }
            case PoiKind.Office:
            {
                var mat = Materials.facades[0, 0];
                Tier(mat, new Vector3(cx, 0, bz - 6f), 49f, 35f, 4, Curb, floorH, false);
                float y = Curb + 4 * floorH;
                Tier(mat, new Vector3(cx, 0, bz - 6f), 35f, 28f, 42, y, floorH, true);
                Antenna(new Vector3(cx, 0, bz - 6f), y + 42 * floorH);
                float zf = bz - 6f - 17.5f;
                Door(cx, zf, 7f);
                Sign("БИЗНЕС-ЦЕНТР", new Color(0.1f, 0.35f, 0.45f), cx, Curb + 6.2f, zf, 14f);
                Ground(Materials.stone, cx - 30f, yardZ0 + 1f, cx + 30f, zf - 1f, Curb + 0.02f, 4f);
                for (int k = -1; k <= 1; k += 2) { props.Tree(new Vector3(cx + k * 24f, Curb, zf - 14f), rng); props.Bench(new Vector3(cx + k * 12f, Curb + 0.02f, zf - 14f), 0f); }
                Register("Бизнес-центр", kind, cx, zf - 4f, new Color(0.3f, 0.8f, 0.9f));
                break;
            }
        }
    }
}
