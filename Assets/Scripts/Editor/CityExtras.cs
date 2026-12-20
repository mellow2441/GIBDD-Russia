#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public enum SignType { Speed60, Crosswalk, MainRoad, NoParking, Dps }

// Знаки, припаркованные машины и ночные стритрейсеры для города «Заречье».
public static class CityExtras
{
    static readonly Dictionary<SignType, Material> mats = new Dictionary<SignType, Material>();
    static readonly Color red = new Color(.85f, .1f, .1f), blue = new Color(.1f, .3f, .75f);

    static readonly Dictionary<char, string[]> font = new Dictionary<char, string[]>
    {
        { '0', new[] { "01110", "10001", "10011", "10101", "11001", "10001", "01110" } },
        { '6', new[] { "00110", "01000", "10000", "11110", "10001", "10001", "01110" } },
        { 'Д', new[] { "00110", "01010", "01010", "01010", "11111", "10001", "10001" } },
        { 'П', new[] { "11111", "10001", "10001", "10001", "10001", "10001", "10001" } },
        { 'С', new[] { "01110", "10001", "10000", "10000", "10000", "10001", "01110" } },
    };

    // ------------------------ знаки ------------------------
    public static void PlaceSigns(Transform parent, CityData cd)
    {
        EnsureFolders();
        mats.Clear();
        var signs = new GameObject("Signs").transform; signs.SetParent(parent, false);

        // все направленные участки, перемешанные
        var dl = new List<RoadNode[]>();
        foreach (var a in cd.all) foreach (var b in a.links) dl.Add(new[] { a, b });
        for (int i = dl.Count - 1; i > 0; i--)
        { int j = Random.Range(0, i + 1); var t = dl[i]; dl[i] = dl[j]; dl[j] = t; }

        int zones = 0, speed = 0, cross = 0, main = 0;
        foreach (var l in dl)
        {
            Vector3 pa = l[0].transform.position, pb = l[1].transform.position;
            Vector3 d = pb - pa; d.y = 0; d.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, d);

            if (zones < 8 && !IsBridge(pa, pb))
            {
                // зона запрета: знак и два места на обочине
                Sign(signs, pa + d * 14f + r * 7.4f, d, SignType.NoParking);
                cd.noParking.Add(pa + d * 20f + r * 5.1f); cd.noParkingDir.Add(d);
                cd.noParking.Add(pa + d * 30f + r * 5.1f); cd.noParkingDir.Add(d);
                zones++;
            }
            else if (speed < 14) { Sign(signs, pa + d * 16f + r * 7.4f, d, SignType.Speed60); speed++; }
            else if (cross < 12) { Sign(signs, pb - d * 16f + r * 7.4f, d, SignType.Crosswalk); cross++; }
            else if (main < 6) { Sign(signs, pa + d * 12f + r * 7.4f, d, SignType.MainRoad); main++; }
            else break;
        }
    }

    static bool IsBridge(Vector3 pa, Vector3 pb)
    {
        float mz = (pa.z + pb.z) / 2f;
        return Mathf.Abs(pa.x - pb.x) < 1f && mz > -70f && mz < -50f;     // участок через реку
    }

    static void Sign(Transform parent, Vector3 pos, Vector3 dir, SignType type)
    {
        pos.y = .3f;
        TestSceneBuilder.Cube("SignPole", parent, pos + Vector3.up * 1.5f, new Vector3(.08f, 3f, .08f), "pole", new Color(.2f, .2f, .22f), false);
        var plate = TestSceneBuilder.Cube("Sign", parent, pos + Vector3.up * 2.9f, new Vector3(.75f, .75f, .04f), "sign_base", Color.white, false);
        plate.transform.rotation = Quaternion.LookRotation(dir);        // лицом к подъезжающим
        plate.GetComponent<Renderer>().sharedMaterial = SignMat(type);
    }

    // ------------------------ припаркованные машины ------------------------
    public static void SpawnParked(Transform parent, CityData cd, int legal)
    {
        Color[] cols = {
            new Color(.8f,.8f,.82f), new Color(.1f,.1f,.12f), new Color(.7f,.1f,.1f),
            new Color(.15f,.3f,.65f), new Color(.5f,.5f,.55f), new Color(.2f,.45f,.25f) };
        var placed = new List<Vector3>();

        // нарушители под знаками
        for (int i = 0; i < cd.noParking.Count && i < 10; i++)
        {
            Park(parent, cd.noParking[i], cd.noParkingDir[i], cols[i % cols.Length], true);
            placed.Add(cd.noParking[i]);
        }

        // законно припаркованные
        int n = 0, tries = 0;
        while (n < legal && tries++ < 500)
        {
            var a = cd.all[Random.Range(0, cd.all.Count)];
            var b = a.links[Random.Range(0, a.links.Count)];
            Vector3 pa = a.transform.position, pb = b.transform.position;
            if (IsBridge(pa, pb)) continue;
            Vector3 d = pb - pa; d.y = 0; d.Normalize();
            Vector3 pos = pa + d * Random.Range(22f, 38f) + Vector3.Cross(Vector3.up, d) * 5.1f;
            bool ok = Vector3.Distance(pos, cd.playerPos) > 20f;
            foreach (var q in placed) if (Vector3.Distance(q, pos) < 14f) { ok = false; break; }
            if (!ok) continue;
            placed.Add(pos);
            Park(parent, pos, d, cols[Random.Range(0, cols.Length)], false);
            n++;
        }
    }

    static void Park(Transform parent, Vector3 pos, Vector3 dir, Color col, bool illegal)
    {
        var car = TestSceneBuilder.MakeCar(illegal ? "Parked_Illegal" : "Parked_Car", parent,
            new Vector3(pos.x, .2f, pos.z), Quaternion.LookRotation(dir), col, false);
        var lamps = car.GetComponent<CarLamps>();
        if (lamps) Object.DestroyImmediate(lamps);            // у припаркованных фары не горят
        var pk = car.AddComponent<ParkedCar>();
        pk.inZone = illegal;
    }

    // ------------------------ стритрейсеры (выезжают ночью) ------------------------
    public static void SpawnRacers(Transform parent, CityData cd, int count)
    {
        Color[] neon = { new Color(1f, .1f, .8f), new Color(.2f, 1f, .3f), new Color(.1f, .8f, 1f), new Color(1f, .5f, .1f) };
        for (int i = 0; i < count; i++)
        {
            Color c = neon[i % neon.Length];
            var a = cd.all[Random.Range(0, cd.all.Count)];
            var b = a.links[0];
            var car = TestSceneBuilder.MakeCar("Racer", parent, a.transform.position, Quaternion.identity, c * .8f, false);

            var glow = TestSceneBuilder.Cube("Neon", car.transform, new Vector3(0, .14f, 0), new Vector3(1.9f, .04f, 4.1f), "neon_" + i, c, false);
            var m = glow.GetComponent<Renderer>().sharedMaterial;
            m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * 2.5f);
            EditorUtility.SetDirty(m);

            var rb = car.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var tc = car.AddComponent<TrafficCar>();
            tc.racer = true; tc.fromNode = a; tc.toNode = b;
            car.AddComponent<EngineSound>();
            car.SetActive(false);                              // включает CurfewManager с 22:00
        }
    }

    // ------------------------ посты ДПС на выездах из города ------------------------
    public static void BuildPosts(Transform parent, CityData cd)
    {
        var posts = new GameObject("DpsPosts").transform; posts.SetParent(parent, false);
        for (int i = 0; i < cd.stubEnds.Count; i++)
            BuildPost(posts, cd.stubFrom[i].transform.position, cd.stubEnds[i].transform.position, i);
    }

    // Пост в 85 м от перекрёстка по дороге наружу. Локальные оси поста: z = въезд в город,
    // x = обочина справа от въезжающих, офицер стоит на обочине лицом к приближающимся машинам.
    static void BuildPost(Transform parent, Vector3 a, Vector3 b, int idx)
    {
        Vector3 d = b - a; d.y = 0; d.Normalize();
        Vector3 inbound = -d;
        Vector3 p = a + d * 85f; p.y = 0f;

        var root = new GameObject("DpsPost_" + idx);
        root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(p, Quaternion.LookRotation(inbound));
        Transform t = root.transform;

        Color white = new Color(.92f, .92f, .94f), blueC = new Color(.1f, .3f, .75f), dark = new Color(.12f, .12f, .14f);
        Color asphaltC = new Color(.16f, .16f, .18f);

        // обочина-карман для остановленных машин
        TestSceneBuilder.Cube("Shoulder", t, new Vector3(8.5f, .1f, 0), new Vector3(5f, .2f, 50f), "asphalt", asphaltC);

        // будка
        TestSceneBuilder.Cube("Booth", t, new Vector3(13.5f, 1.4f, 0), new Vector3(2.6f, 2.8f, 3.2f), "post_white", white);
        TestSceneBuilder.Cube("Band", t, new Vector3(13.5f, 1.0f, 0), new Vector3(2.62f, .3f, 3.22f), "post_blue", blueC, false);
        TestSceneBuilder.Cube("Roof", t, new Vector3(13.5f, 2.9f, 0), new Vector3(3.4f, .2f, 4.1f), "post_roof", dark);
        TestSceneBuilder.Cube("Window", t, new Vector3(12.17f, 1.8f, 0), new Vector3(.05f, .9f, 1.8f), "post_glass", new Color(.1f, .15f, .25f), false);
        var board = TestSceneBuilder.Cube("DpsBoard", t, new Vector3(12.1f, 2.55f, 0), new Vector3(1.9f, .6f, .05f), "sign_base", Color.white, false);
        board.transform.localRotation = Quaternion.Euler(0, 90, 0);              // лицом к дороге
        board.GetComponent<Renderer>().sharedMaterial = SignMat(SignType.Dps);

        // синяя отметка, где стоять инспектору
        var mark = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        mark.name = "StandMarker"; mark.transform.SetParent(t, false);
        mark.transform.localPosition = new Vector3(8f, .21f, 0); mark.transform.localScale = new Vector3(1.6f, .01f, 1.6f);
        Object.DestroyImmediate(mark.GetComponent<Collider>());
        mark.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("post_marker", new Color(.2f, .5f, 1f));
        var stand = new GameObject("Stand").transform;
        stand.SetParent(t, false); stand.localPosition = new Vector3(8f, .2f, 0);

        // конусы вдоль кармана
        for (int k = -4; k <= 4; k++)
        {
            Vector3 cp = new Vector3(6.4f, .2f, k * 5f);
            TestSceneBuilder.Cube("ConeBase", t, cp + new Vector3(0, .02f, 0), new Vector3(.4f, .04f, .4f), "cone", new Color(1f, .45f, .05f), false);
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Cone"; body.transform.SetParent(t, false);
            body.transform.localPosition = cp + new Vector3(0, .32f, 0); body.transform.localScale = new Vector3(.22f, .28f, .22f);
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("cone", new Color(1f, .45f, .05f));
        }

        // прожектор-мачта, зажигается ночью
        TestSceneBuilder.Cube("MastPole", t, new Vector3(11.5f, 3f, -6f), new Vector3(.2f, 6f, .2f), "pole", new Color(.2f, .2f, .22f), false);
        var head = TestSceneBuilder.Cube("MastHead", t, new Vector3(11.1f, 6f, -6f), new Vector3(1.2f, .25f, .4f), "lamphead", new Color(.8f, .8f, .7f), false);
        root.AddComponent<NightLamps>().heads = new[] { head.GetComponent<Renderer>() };

        // знак «ДПС» перед постом, лицом к въезжающим
        Vector3 signPos = t.TransformPoint(new Vector3(7.5f, 0, -60f));
        Sign(parent, signPos, inbound, SignType.Dps);

        // патрульная машина за постом, мигалки в мягком режиме
        var car = TestSceneBuilder.MakeCar("PostCar", t, t.TransformPoint(new Vector3(8.9f, .2f, 12f)), t.rotation, Color.white, true);
        LightKitBuilder.Build(LightKit.Ermak, car.transform);
        car.AddComponent<SGU>();
        car.AddComponent<PostCarLights>();

        var dp = root.AddComponent<DpsPost>();
        dp.stand = stand;
    }

    // ------------------------ материалы и текстуры знаков ------------------------
    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD")) AssetDatabase.CreateFolder("Assets", "GIBDD");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Mats")) AssetDatabase.CreateFolder("Assets/GIBDD", "Mats");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Tex")) AssetDatabase.CreateFolder("Assets/GIBDD", "Tex");
    }

    static Material SignMat(SignType t)
    {
        Material m;
        if (mats.TryGetValue(t, out m)) return m;
        string path = "Assets/GIBDD/Mats/sign_" + t + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { color = Color.white };
            m.mainTexture = SignTex(t);
            m.SetFloat("_Glossiness", .1f);
            AssetDatabase.CreateAsset(m, path);
        }
        mats[t] = m;
        return m;
    }

    static Texture2D SignTex(SignType type)
    {
        string path = "Assets/GIBDD/Tex/sign_" + type + ".png";
        var ex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (ex != null) return ex;

        var px = new Color[64 * 64];
        Fill(px, new Color(.95f, .95f, .95f));
        switch (type)
        {
            case SignType.Speed60:                       // белый круг с красной каймой, «60»
                Disc(px, 32, 32, 30, red); Disc(px, 32, 32, 24, Color.white);
                Text(px, "60", 10, 18, Color.black);
                break;
            case SignType.Crosswalk:                     // синий квадрат, белый треугольник, пешеход
                Fill(px, blue);
                Tri(px, 32, 58, 6, 10, 58, 10, Color.white);
                Disc(px, 32, 40, 4, Color.black);
                Rect(px, 30, 24, 35, 36, Color.black);
                Rect(px, 27, 14, 31, 25, Color.black);
                Rect(px, 34, 14, 38, 25, Color.black);
                break;
            case SignType.MainRoad:                      // жёлтый ромб с белой каймой
                Fill(px, new Color(.5f, .5f, .5f));
                Diamond(px, 32, 32, 30, Color.white);
                Diamond(px, 32, 32, 23, new Color(1f, .8f, .1f));
                break;
            case SignType.NoParking:                     // синий круг, красная кайма и косая черта
                Disc(px, 32, 32, 30, red); Disc(px, 32, 32, 25, blue);
                Slash(px, 32, 32, 25, 3, red);
                break;
            case SignType.Dps:                           // синий щит «ДПС»
                Fill(px, blue);
                Rect(px, 2, 2, 61, 3, Color.white); Rect(px, 2, 60, 61, 61, Color.white);
                Rect(px, 2, 2, 3, 61, Color.white); Rect(px, 60, 2, 61, 61, Color.white);
                Text(px, "ДПС", 6, 21, Color.white, 3);
                break;
        }
        var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        tex.SetPixels(px); tex.Apply();
        System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    // ---- рисование ----
    static void Fill(Color[] px, Color c) { for (int i = 0; i < px.Length; i++) px[i] = c; }
    static void Put(Color[] px, int x, int y, Color c) { if (x >= 0 && y >= 0 && x < 64 && y < 64) px[y * 64 + x] = c; }

    static void Disc(Color[] px, int cx, int cy, int r, Color c)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r) Put(px, x, y, c);
    }

    static void Rect(Color[] px, int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Put(px, x, y, c);
    }

    static void Diamond(Color[] px, int cx, int cy, int r, Color c)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if (Mathf.Abs(x - cx) + Mathf.Abs(y - cy) <= r) Put(px, x, y, c);
    }

    static void Slash(Color[] px, int cx, int cy, int r, int w, Color c)
    {
        for (int y = cy - r; y <= cy + r; y++)
            for (int x = cx - r; x <= cx + r; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r && Mathf.Abs((x - cx) - (y - cy)) <= w) Put(px, x, y, c);
    }

    static float Sgn(int px, int py, int ax, int ay, int bx, int by) { return (px - bx) * (ay - by) - (ax - bx) * (py - by); }

    static void Tri(Color[] px, int ax, int ay, int bx, int by, int cx, int cy, Color col)
    {
        int x0 = Mathf.Min(ax, Mathf.Min(bx, cx)), x1 = Mathf.Max(ax, Mathf.Max(bx, cx));
        int y0 = Mathf.Min(ay, Mathf.Min(by, cy)), y1 = Mathf.Max(ay, Mathf.Max(by, cy));
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                float d1 = Sgn(x, y, ax, ay, bx, by), d2 = Sgn(x, y, bx, by, cx, cy), d3 = Sgn(x, y, cx, cy, ax, ay);
                bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                if (!(neg && pos)) Put(px, x, y, col);
            }
    }

    static void Text(Color[] px, string s, int x0, int y0, Color c, int sc = 4)
    {
        int x = x0;
        foreach (char ch in s)
        {
            var g = font[ch];
            for (int r = 0; r < 7; r++)
                for (int k = 0; k < 5; k++)
                    if (g[r][k] == '1')
                        Rect(px, x + k * sc, y0 + (6 - r) * sc, x + k * sc + sc - 1, y0 + (6 - r) * sc + sc - 1, c);
            x += 6 * sc;
        }
    }
}
#endif
