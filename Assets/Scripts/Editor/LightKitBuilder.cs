#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public enum LightKit { Ermak, Mechanical, Cefey, Panels, Strobes, Combo }

// Меню GIBDD > Мигалки: ставит комплект мигалок на выбранную машину (или создаёт пустой объект).
// Размеры рассчитаны на машину из тестовой сцены: кузов 1.8×4.3 м, крыша на высоте 1.5 м.
public static class LightKitBuilder
{
    public static readonly string[] Names =
    {
        "Ермак (LED-балка)",
        "Механика (вертушки в балке)",
        "Цефей (одиночный LED-маяк)",
        "Панели (лобовое и заднее)",
        "Стробы (решётка и зад)",
        "Ермак + стробы + панель сзади"
    };

    static readonly Color RED = new Color(.9f, .1f, .1f), BLUE = new Color(.1f, .3f, 1f);
    static readonly Color DARK = new Color(.09f, .09f, .11f);

    [MenuItem("GIBDD/Мигалки/1. Ермак (LED-балка)")] static void M0() { Install(LightKit.Ermak); }
    [MenuItem("GIBDD/Мигалки/2. Механика (вертушки в балке)")] static void M1() { Install(LightKit.Mechanical); }
    [MenuItem("GIBDD/Мигалки/3. Цефей (одиночный LED-маяк)")] static void M2() { Install(LightKit.Cefey); }
    [MenuItem("GIBDD/Мигалки/4. Панели (лобовое и заднее)")] static void M3() { Install(LightKit.Panels); }
    [MenuItem("GIBDD/Мигалки/5. Стробы (решётка и зад)")] static void M4() { Install(LightKit.Strobes); }
    [MenuItem("GIBDD/Мигалки/6. Ермак + стробы + панель сзади")] static void M5() { Install(LightKit.Combo); }

    static void Install(LightKit k)
    {
        var parent = Selection.activeTransform;
        if (parent == null)
        {
            parent = new GameObject("PatrolCar_Lights").transform;
            Undo.RegisterCreatedObjectUndo(parent.gameObject, "Мигалки");
        }
        if (parent.GetComponentInParent<SGU>() == null) Undo.AddComponent<SGU>(parent.gameObject);
        var root = Build(k, parent);
        Undo.RegisterCreatedObjectUndo(root, "Мигалки");
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
    }

    public static GameObject Build(LightKit k, Transform parent)
    {
        EnsureFolders();
        var root = new GameObject("Kit_" + k);
        root.transform.SetParent(parent, false);
        Transform t = root.transform;
        switch (k)
        {
            case LightKit.Ermak: Ermak(t); break;
            case LightKit.Mechanical: Mechanical(t); break;
            case LightKit.Cefey: Cefey(t); break;
            case LightKit.Panels:
                Panel(t, "PanelFront", new Vector3(0, 1.55f, .7f), BeaconFacing.Front);
                Panel(t, "PanelRear", new Vector3(0, 1.55f, -1.05f), BeaconFacing.Rear);
                break;
            case LightKit.Strobes: Strobes(t, true, true); break;
            case LightKit.Combo:
                Ermak(t);
                Strobes(t, true, false);
                Panel(t, "PanelRear", new Vector3(0, 1.55f, -1.05f), BeaconFacing.Rear);
                break;
        }
        return root;
    }

    // ---------------- 1. LED-балка типа Ермак ----------------
    static void Ermak(Transform p)
    {
        var g = new GameObject("ErmakBar"); g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(0, 1.6f, 0);
        Cube("Body", g.transform, Vector3.zero, new Vector3(1.102f, .055f, .302f), "kit_body", DARK);
        var d = g.AddComponent<ErmakBarDevice>();
        d.front = Row(g.transform, 12, .152f, true);
        d.rear = Row(g.transform, 12, -.152f, false);
    }

    static LedUnit[] Row(Transform p, int n, float z, bool frontRow)
    {
        var arr = new LedUnit[n];
        float step = 1.04f / n, x0 = -.52f + step / 2f;
        for (int i = 0; i < n; i++)
        {
            bool l = i < n / 2;
            Color col = frontRow ? (l ? RED : BLUE) : (l ? BLUE : RED);
            var c = Cube("M" + i, p, new Vector3(x0 + i * step, 0, z), new Vector3(step * .85f, .035f, .012f), Key(col), col * .35f);
            var u = new LedUnit { renderers = new[] { c.GetComponent<Renderer>() }, color = col };
            if (i == n / 4 || i == 3 * n / 4)
                u.light = PointLight(p, c.transform.localPosition + new Vector3(0, .06f, z > 0 ? .12f : -.12f), col, 12f);
            arr[i] = u;
        }
        return arr;
    }

    // ---------------- 2. Балка с механическими вертушками ----------------
    static void Mechanical(Transform p)
    {
        var g = new GameObject("MechBar"); g.transform.SetParent(p, false);
        g.transform.localPosition = new Vector3(0, 1.6f, 0);
        Cube("Body", g.transform, Vector3.zero, new Vector3(1.1f, .055f, .3f), "kit_body", DARK);
        Rotor(g.transform, -.27f, RED);
        Rotor(g.transform, .27f, BLUE);
    }

    static void Rotor(Transform bar, float x, Color col)
    {
        var h = new GameObject(x < 0 ? "RotorL" : "RotorR"); h.transform.SetParent(bar, false);
        h.transform.localPosition = new Vector3(x, .03f, 0);
        var dome = Cyl("Dome", h.transform, new Vector3(0, .04f, 0), new Vector3(.2f, .045f, .2f), Key(col), col * .35f);
        var spin = new GameObject("Spin"); spin.transform.SetParent(h.transform, false);
        spin.transform.localPosition = new Vector3(0, .05f, 0);
        var rb = h.AddComponent<RotatingBeacon>();
        rb.rotor = spin.transform;
        rb.beams = new[] { Spot(spin.transform, Quaternion.identity, col), Spot(spin.transform, Quaternion.Euler(0, 180, 0), col) };
        rb.dome = new LedUnit { renderers = new[] { dome.GetComponent<Renderer>() }, color = col };
    }

    static Light Spot(Transform p, Quaternion rot, Color col)
    {
        var go = new GameObject("Beam"); go.transform.SetParent(p, false);
        go.transform.localRotation = rot;
        var l = go.AddComponent<Light>();
        l.type = LightType.Spot; l.spotAngle = 45f; l.range = 18f; l.intensity = 3.5f;
        l.color = col; l.shadows = LightShadows.None; l.enabled = false;
        return l;
    }

    // ---------------- 3. Одиночный LED-маяк типа Цефей ----------------
    static void Cefey(Transform p)
    {
        var h = new GameObject("CefeyBeacon"); h.transform.SetParent(p, false);
        h.transform.localPosition = new Vector3(0, 1.56f, -.1f);
        Cube("Base", h.transform, Vector3.zero, new Vector3(.34f, .04f, .34f), "kit_body", DARK);
        var dome = Cyl("Dome", h.transform, new Vector3(0, .07f, 0), new Vector3(.3f, .06f, .3f), Key(BLUE), BLUE * .35f);
        var sb = h.AddComponent<StrobeBeacon>();
        sb.facing = BeaconFacing.All;
        sb.led = new LedUnit
        {
            renderers = new[] { dome.GetComponent<Renderer>() },
            color = BLUE,
            light = PointLight(h.transform, new Vector3(0, .25f, 0), BLUE, 14f)
        };
    }

    // ---------------- 4. Световая панель (лобовое / заднее стекло) ----------------
    static void Panel(Transform p, string name, Vector3 pos, BeaconFacing facing)
    {
        bool front = facing != BeaconFacing.Rear;
        var g = new GameObject(name); g.transform.SetParent(p, false);
        g.transform.localPosition = pos;
        Cube("Body", g.transform, Vector3.zero, new Vector3(.9f, .06f, .06f), "kit_body", DARK);
        var lp = g.AddComponent<LightPanel>();
        lp.facing = facing;
        lp.modules = new LedUnit[8];
        for (int i = 0; i < 8; i++)
        {
            bool l = i < 4;
            Color col = front ? (l ? RED : BLUE) : (l ? BLUE : RED);
            float z = front ? .035f : -.035f;
            var c = Cube("M" + i, g.transform, new Vector3(-.36f + i * .103f, 0, z), new Vector3(.09f, .045f, .015f), Key(col), col * .35f);
            var u = new LedUnit { renderers = new[] { c.GetComponent<Renderer>() }, color = col };
            if (i == 2 || i == 5) u.light = PointLight(g.transform, c.transform.localPosition + new Vector3(0, .05f, front ? .1f : -.1f), col, 10f);
            lp.modules[i] = u;
        }
    }

    // ---------------- 5. Стробы в решётке и сзади ----------------
    static void Strobes(Transform p, bool front, bool rear)
    {
        if (front)
        {
            Strobe(p, "StrobeFL", new Vector3(-.45f, .78f, 2.17f), RED, BeaconFacing.Front, false);
            Strobe(p, "StrobeFR", new Vector3(.45f, .78f, 2.17f), BLUE, BeaconFacing.Front, true);
        }
        if (rear)
        {
            Strobe(p, "StrobeRL", new Vector3(-.45f, .95f, -2.17f), BLUE, BeaconFacing.Rear, false);
            Strobe(p, "StrobeRR", new Vector3(.45f, .95f, -2.17f), RED, BeaconFacing.Rear, true);
        }
    }

    static void Strobe(Transform p, string name, Vector3 pos, Color col, BeaconFacing facing, bool right)
    {
        var c = Cube(name, p, pos, new Vector3(.14f, .06f, .03f), Key(col), col * .35f);
        var sb = c.AddComponent<StrobeBeacon>();
        sb.facing = facing; sb.rightSide = right;
        float dir = facing == BeaconFacing.Rear ? -1f : 1f;
        sb.led = new LedUnit
        {
            renderers = new[] { c.GetComponent<Renderer>() },
            color = col,
            light = PointLight(p, pos + new Vector3(0, .05f, .2f * dir), col, 8f)
        };
    }

    // ---------------- помощники ----------------
    static Light PointLight(Transform parent, Vector3 localPos, Color col, float range)
    {
        var go = new GameObject("Light"); go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var l = go.AddComponent<Light>();
        l.type = LightType.Point; l.color = col; l.range = range; l.intensity = 0f;
        l.shadows = LightShadows.None; l.enabled = false;
        return l;
    }

    static string Key(Color c) { return "kit_" + ColorUtility.ToHtmlStringRGB(c); }

    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD")) AssetDatabase.CreateFolder("Assets", "GIBDD");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Mats")) AssetDatabase.CreateFolder("Assets/GIBDD", "Mats");
    }

    static Material Mat(string name, Color c)
    {
        string path = "Assets/GIBDD/Mats/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { color = c };
            AssetDatabase.CreateAsset(m, path);
        }
        return m;
    }

    static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, string mat, Color col)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mat(mat, col);
        return g;
    }

    static GameObject Cyl(string name, Transform parent, Vector3 pos, Vector3 scale, string mat, Color col)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = Mat(mat, col);
        return g;
    }
}
#endif
