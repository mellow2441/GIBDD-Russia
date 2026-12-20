#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class CityData
{
    public RoadNode[,] nodes;
    public List<RoadNode> all = new List<RoadNode>();
    public List<Transform[]> walkRoutes = new List<Transform[]>();
    public Vector3 playerPos, officerPos;
    public Quaternion playerRot = Quaternion.identity;
    public List<Vector3> noParking = new List<Vector3>(), noParkingDir = new List<Vector3>();
    public List<RoadNode> stubEnds = new List<RoadNode>(), stubFrom = new List<RoadNode>();
}

// Вымышленный город «Заречье»: сетка улиц 7×6 перекрёстков, река с мостами,
// центр с высотками, панельные спальные кварталы, промзона, парки.
public static class CityBuilder
{
    const int COLS = 7, ROWS = 6;
    const float PITCH = 60f, ROAD = 12f;
    const int RIVER_ROW = 1;                    // ряд кварталов, занятый рекой

    static readonly Color asphalt = new Color(.16f, .16f, .18f);
    static readonly Color walk = new Color(.58f, .58f, .58f);
    static readonly Color grass = new Color(.25f, .45f, .22f);
    static readonly Color[] wall = {
        new Color(.82f,.76f,.62f), new Color(.70f,.73f,.78f), new Color(.60f,.32f,.25f),
        new Color(.85f,.85f,.82f), new Color(.45f,.55f,.65f) };
    static readonly Color[] glass = {
        new Color(.30f,.40f,.50f), new Color(.20f,.28f,.40f), new Color(.20f,.22f,.28f),
        new Color(.25f,.35f,.50f), new Color(.10f,.20f,.35f) };

    static readonly Dictionary<string, Material> facMats = new Dictionary<string, Material>();
    static readonly List<Renderer> heads = new List<Renderer>();
    static Transform lampsRoot;

    public static CityData Build(Transform world)
    {
        Random.InitState(42);
        facMats.Clear(); heads.Clear();
        EnsureFolders();

        var cd = new CityData();
        var statics = New("CityStatic", world);
        var net = New("RoadNet", world);
        var walkPts = New("WalkPoints", world);
        lampsRoot = New("Lamps", world);

        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground"; ground.transform.SetParent(statics, false);
        ground.transform.localScale = new Vector3(100, 1, 100);
        ground.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("grass", grass);

        // ---- узлы и дороги ----
        cd.nodes = new RoadNode[COLS, ROWS];
        for (int i = 0; i < COLS; i++)
            for (int j = 0; j < ROWS; j++)
            {
                var g = new GameObject("Node_" + i + "_" + j);
                g.transform.SetParent(net, false);
                g.transform.position = new Vector3((i - (COLS - 1) / 2f) * PITCH, .2f, (j - (ROWS - 1) / 2f) * PITCH);
                var n = g.AddComponent<RoadNode>();
                cd.nodes[i, j] = n; cd.all.Add(n);
            }
        for (int i = 0; i < COLS; i++)
            for (int j = 0; j < ROWS; j++)
            {
                if (i + 1 < COLS) Road(statics, cd.nodes[i, j], cd.nodes[i + 1, j], false);
                if (j + 1 < ROWS) Road(statics, cd.nodes[i, j], cd.nodes[i, j + 1], j == RIVER_ROW);
            }

        // ---- река ----
        float rz = (RIVER_ROW - (ROWS - 2) / 2f) * PITCH;
        TestSceneBuilder.Cube("River", statics, new Vector3(0, .03f, rz), new Vector3((COLS - 1) * PITCH + 300f, .1f, 48f),
            "water", new Color(.15f, .35f, .6f), false);

        // ---- три выезда из города (к постам ДПС) ----
        Stub(cd, net, statics, cd.nodes[0, 2], Vector3.left);
        Stub(cd, net, statics, cd.nodes[COLS - 1, 3], Vector3.right);
        Stub(cd, net, statics, cd.nodes[3, ROWS - 1], Vector3.forward);

        // ---- переходы и светофоры на каждом перекрёстке ----
        var world2 = world;
        foreach (var n in cd.all)
        {
            Vector3 np = n.transform.position;
            if (n.links.Count < 2) continue;                 // конец выезда без перекрёстка
            foreach (var m in n.links)
            {
                Vector3 outDir = m.transform.position - np; outDir.y = 0; outDir.Normalize();

                // зебра на выезде
                Vector3 zc = np + outDir * 8f;
                var z = TestSceneBuilder.Cube("Zebra", statics, new Vector3(zc.x, .206f, zc.z), new Vector3(12, .01f, 3), "zebra_base", Color.white, false);
                z.GetComponent<Renderer>().sharedMaterial = ZebraMat();
                if (Mathf.Abs(outDir.x) > .5f) z.transform.rotation = Quaternion.Euler(0, 90, 0);

                // светофор на въезде (движение от m к n)
                Vector3 a = -outDir;
                Vector3 right = Vector3.Cross(Vector3.up, a);
                Vector3 stop = np - a * 12f + right * 3f; stop.y = .2f;
                Vector3 pole = np - a * 12.5f + right * 7.5f; pole.y = .3f;
                var tl = TestSceneBuilder.MakeLight(world2, "TL", pole, stop, a);
                tl.offset = Mathf.Abs(a.z) > Mathf.Abs(a.x) ? 0f : tl.green + tl.yellow;   // север-юг и запад-восток по очереди
            }
        }

        // ---- кварталы ----
        for (int bi = 0; bi < COLS - 1; bi++)
            for (int bj = 0; bj < ROWS - 1; bj++)
            {
                if (bj == RIVER_ROW) continue;
                float cx = (bi - (COLS - 2) / 2f) * PITCH, cz = (bj - (ROWS - 2) / 2f) * PITCH;
                Sidewalks(statics, cx, cz);
                Corners(walkPts, cd, cx, cz);

                float dc = new Vector2(cx, cz).magnitude;
                if (dc < 70f) Center(statics, cx, cz);
                else if (bj == 0 && bi >= 3) Industrial(statics, cx, cz);
                else if (Random.value < .15f) Park(statics, cx, cz);
                else Residential(statics, cx, cz);
            }

        // фонари загораются ночью
        var nl = lampsRoot.gameObject.AddComponent<NightLamps>();
        nl.heads = heads.ToArray();

        // пакетная отрисовка для статики
        foreach (var tr in statics.GetComponentsInChildren<Transform>())
            GameObjectUtility.SetStaticEditorFlags(tr.gameObject, StaticEditorFlags.BatchingStatic);

        // ---- точка старта игрока: участок между узлами (3,3) и (3,4), движение на север ----
        Vector3 pa = cd.nodes[3, 3].transform.position, pb = cd.nodes[3, 4].transform.position;
        Vector3 dir = (pb - pa).normalized, rt = Vector3.Cross(Vector3.up, dir);
        Vector3 mid = (pa + pb) / 2f + rt * 3f;
        cd.playerPos = new Vector3(mid.x, .2f, mid.z);
        cd.playerRot = Quaternion.LookRotation(dir);
        cd.officerPos = new Vector3(mid.x + rt.x * 5f - dir.x * 6f, .3f, mid.z + rt.z * 5f - dir.z * 6f);
        CityExtras.PlaceSigns(world, cd);
        return cd;
    }

    // ------------------------ трафик и люди ------------------------
    public static void SpawnTraffic(Transform parent, CityData cd, int count)
    {
        Color[] cols = {
            new Color(.8f,.8f,.82f), new Color(.1f,.1f,.12f), new Color(.7f,.1f,.1f), new Color(.15f,.3f,.65f),
            new Color(.5f,.5f,.55f), new Color(.85f,.75f,.2f), new Color(.2f,.45f,.25f) };
        var placed = new List<Vector3>();
        int tries = 0;
        while (placed.Count < count && tries++ < 3000)
        {
            var a = cd.all[Random.Range(0, cd.all.Count)];
            var b = a.links[Random.Range(0, a.links.Count)];
            float f = Random.Range(.25f, .75f);
            Vector3 dir = b.transform.position - a.transform.position; dir.y = 0; dir.Normalize();
            Vector3 pos = Vector3.Lerp(a.transform.position, b.transform.position, f) + Vector3.Cross(Vector3.up, dir) * 3f;
            pos.y = .2f;
            bool ok = Vector3.Distance(pos, cd.playerPos) > 18f;
            foreach (var q in placed) if (Vector3.Distance(q, pos) < 9f) { ok = false; break; }
            if (!ok) continue;
            placed.Add(pos);

            var car = TestSceneBuilder.MakeCar("NPC_Car", parent, pos, Quaternion.LookRotation(dir), cols[Random.Range(0, cols.Length)], false);
            var rb = car.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
            var tc = car.AddComponent<TrafficCar>();
            tc.fromNode = a; tc.toNode = b;
        }
    }

    public static void SpawnPeds(Transform parent, CityData cd, int count)
    {
        for (int k = 0; k < count && cd.walkRoutes.Count > 0; k++)
        {
            var route = cd.walkRoutes[Random.Range(0, cd.walkRoutes.Count)];
            if (Random.value > .5f) { var r = (Transform[])route.Clone(); System.Array.Reverse(r); route = r; }
            TestSceneBuilder.SpawnPed(parent, route, Random.Range(0, 4), Random.value);
        }
    }

    // ------------------------ дороги и тротуары ------------------------
    static void Road(Transform parent, RoadNode a, RoadNode b, bool bridge)
    {
        a.links.Add(b); b.links.Add(a);
        Vector3 pa = a.transform.position, pb = b.transform.position, mid = (pa + pb) / 2f;
        bool horiz = Mathf.Abs(pb.x - pa.x) > Mathf.Abs(pb.z - pa.z);
        float len = Vector3.Distance(pa, pb);
        Vector3 size = horiz ? new Vector3(len, .2f, ROAD) : new Vector3(ROAD, .2f, len);
        TestSceneBuilder.Cube("Road", parent, new Vector3(mid.x, .1f, mid.z), size, "asphalt", asphalt);
        Vector3 ls = horiz ? new Vector3(len - ROAD, .01f, .2f) : new Vector3(.2f, .01f, len - ROAD);
        TestSceneBuilder.Cube("Line", parent, new Vector3(mid.x, .205f, mid.z), ls, "line", new Color(.9f, .85f, .3f), false);

        if (bridge)
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 p = horiz ? new Vector3(mid.x, .7f, mid.z + s * 6.1f) : new Vector3(mid.x + s * 6.1f, .7f, mid.z);
                Vector3 sc = horiz ? new Vector3(PITCH - ROAD, 1f, .3f) : new Vector3(.3f, 1f, PITCH - ROAD);
                TestSceneBuilder.Cube("Parapet", parent, p, sc, "parapet", new Color(.6f, .6f, .6f));
            }
    }

    static void Stub(CityData cd, Transform net, Transform statics, RoadNode from, Vector3 dir)
    {
        var g = new GameObject("Node_out");
        g.transform.SetParent(net, false);
        g.transform.position = from.transform.position + dir * 150f;
        var n = g.AddComponent<RoadNode>();
        cd.all.Add(n); cd.stubEnds.Add(n); cd.stubFrom.Add(from);
        Road(statics, from, n, false);
    }

    static void Sidewalks(Transform p, float cx, float cz)
    {
        TestSceneBuilder.Cube("SW", p, new Vector3(cx, .15f, cz + 22.5f), new Vector3(48, .3f, 3), "walk", walk);
        TestSceneBuilder.Cube("SW", p, new Vector3(cx, .15f, cz - 22.5f), new Vector3(48, .3f, 3), "walk", walk);
        TestSceneBuilder.Cube("SW", p, new Vector3(cx + 22.5f, .15f, cz), new Vector3(3, .3f, 42), "walk", walk);
        TestSceneBuilder.Cube("SW", p, new Vector3(cx - 22.5f, .15f, cz), new Vector3(3, .3f, 42), "walk", walk);
    }

    // маршрут пешеходов по периметру квартала + фонари в углах
    static void Corners(Transform walkPts, CityData cd, float cx, float cz)
    {
        Vector3[] c = {
            new Vector3(cx + 22.5f, .3f, cz + 22.5f), new Vector3(cx - 22.5f, .3f, cz + 22.5f),
            new Vector3(cx - 22.5f, .3f, cz - 22.5f), new Vector3(cx + 22.5f, .3f, cz - 22.5f) };
        var route = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var g = new GameObject("WP"); g.transform.SetParent(walkPts, false);
            g.transform.position = c[i]; route[i] = g.transform;
            Lamp(c[i]);
        }
        cd.walkRoutes.Add(route);
    }

    static void Lamp(Vector3 pos)
    {
        var pole = TestSceneBuilder.Cube("LampPole", lampsRoot, new Vector3(pos.x, 2.8f, pos.z), new Vector3(.15f, 5f, .15f), "pole", new Color(.2f, .2f, .22f), false);
        var head = TestSceneBuilder.Cube("LampHead", lampsRoot, new Vector3(pos.x, 5.4f, pos.z), new Vector3(.6f, .2f, .3f), "lamphead", new Color(.8f, .8f, .7f), false);
        heads.Add(head.GetComponent<Renderer>());
    }

    // ------------------------ типы кварталов ------------------------
    static void Center(Transform p, float cx, float cz)
    {
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Building(p, cx + sx * 11f, cz + sz * 11f, 17, 17, Random.Range(8, 19), Random.value < .6f ? 4 : 1);
    }

    static void Residential(Transform p, float cx, float cz)
    {
        int pal = Random.Range(0, 4);
        int fl = new[] { 5, 9, 9, 12 }[Random.Range(0, 4)];
        Building(p, cx, cz + 14f, 30, 11, fl, pal);
        Building(p, cx, cz - 14f, 30, 11, new[] { 5, 9, 12 }[Random.Range(0, 3)], Random.Range(0, 4));
        if (Random.value < .6f) Building(p, cx + 15f, cz, 6, 6, 1, 3);       // ларёк или магазин
        for (int i = 0; i < 5; i++) Tree(p, cx + Random.Range(-16f, 16f), cz + Random.Range(-4f, 4f));
    }

    static void Industrial(Transform p, float cx, float cz)
    {
        Building(p, cx, cz + 12f, 36, 14, 2, 3);
        Building(p, cx, cz - 12f, 36, 14, 2, 1);
        Color[] cc = { new Color(.7f,.2f,.15f), new Color(.15f,.35f,.6f), new Color(.8f,.65f,.1f) };
        for (int i = 0; i < 4; i++)
            TestSceneBuilder.Cube("Container", p, new Vector3(cx + Random.Range(-15f, 15f), 1.3f, cz + Random.Range(-2f, 2f)),
                new Vector3(6f, 2.6f, 2.4f), "cont" + (i % 3), cc[i % 3]);
    }

    static void Park(Transform p, float cx, float cz)
    {
        Color path = new Color(.7f, .62f, .45f);
        TestSceneBuilder.Cube("Path", p, new Vector3(cx, .03f, cz), new Vector3(4f, .05f, 42f), "path", path, false);
        TestSceneBuilder.Cube("Path", p, new Vector3(cx, .03f, cz), new Vector3(42f, .05f, 4f), "path", path, false);
        for (int i = 0; i < 14; i++)
        {
            float x = Random.Range(-19f, 19f), z = Random.Range(-19f, 19f);
            if (Mathf.Abs(x) < 3.5f || Mathf.Abs(z) < 3.5f) continue;
            Tree(p, cx + x, cz + z);
        }
    }

    // ------------------------ здания и деревья ------------------------
    static void Building(Transform p, float x, float z, float w, float d, int floors, int pal)
    {
        float h = floors * 3f;
        var g = TestSceneBuilder.Cube("Building", p, new Vector3(x, h / 2f, z), new Vector3(w, h, d), "bld_base", Color.white);
        g.GetComponent<Renderer>().sharedMaterial = Facade(pal, floors, Mathf.Max(1, Mathf.RoundToInt(Mathf.Max(w, d) / 3f)));
    }

    static void Tree(Transform p, float x, float z)
    {
        var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        trunk.name = "Trunk"; trunk.transform.SetParent(p, false);
        trunk.transform.position = new Vector3(x, 1.2f, z); trunk.transform.localScale = new Vector3(.3f, 1.2f, .3f);
        Object.DestroyImmediate(trunk.GetComponent<Collider>());
        trunk.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("trunk", new Color(.35f, .22f, .12f));
        var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        crown.name = "Crown"; crown.transform.SetParent(p, false);
        crown.transform.position = new Vector3(x, 3.6f, z); crown.transform.localScale = Vector3.one * Random.Range(2.5f, 3.6f);
        Object.DestroyImmediate(crown.GetComponent<Collider>());
        crown.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("crown" + Random.Range(0, 3), new Color(.15f + Random.Range(0f, .1f), .4f + Random.Range(0f, .15f), .15f));
    }

    // ------------------------ материалы и текстуры ------------------------
    static Transform New(string name, Transform parent)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); return g.transform;
    }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD")) AssetDatabase.CreateFolder("Assets", "GIBDD");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Mats")) AssetDatabase.CreateFolder("Assets/GIBDD", "Mats");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Tex")) AssetDatabase.CreateFolder("Assets/GIBDD", "Tex");
    }

    static Material Facade(int pal, int floors, int bays)
    {
        string key = "fac" + pal + "_" + floors + "_" + bays;
        Material m;
        if (facMats.TryGetValue(key, out m)) return m;
        string path = "Assets/GIBDD/Mats/" + key + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { color = Color.white };
            m.mainTexture = WinTex(pal);
            m.mainTextureScale = new Vector2(bays, floors);
            m.SetFloat("_Glossiness", .1f);
            AssetDatabase.CreateAsset(m, path);
        }
        facMats[key] = m;
        return m;
    }

    // плитка фасада: стена с окном
    static Texture2D WinTex(int pal)
    {
        string path = "Assets/GIBDD/Tex/win" + pal + ".png";
        var ex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if (ex != null) return ex;
        var t = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                bool win = x >= 7 && x < 25 && y >= 9 && y < 25;
                bool frame = win && (x == 7 || x == 24 || y == 9 || y == 24);
                t.SetPixel(x, y, frame ? wall[pal] * .6f : (win ? glass[pal] : wall[pal]));
            }
        System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
        AssetDatabase.ImportAsset(path);
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    static Material ZebraMat()
    {
        string path = "Assets/GIBDD/Mats/zebra.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        string tp = "Assets/GIBDD/Tex/zebra.png";
        var t = new Texture2D(16, 4, TextureFormat.RGBA32, false);
        for (int y = 0; y < 4; y++)
            for (int x = 0; x < 16; x++) t.SetPixel(x, y, x < 8 ? Color.white : asphalt);
        System.IO.File.WriteAllBytes(tp, t.EncodeToPNG());
        AssetDatabase.ImportAsset(tp);
        m = new Material(Shader.Find("Standard")) { color = Color.white };
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        m.mainTextureScale = new Vector2(6, 1);
        m.SetFloat("_Glossiness", 0f);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
