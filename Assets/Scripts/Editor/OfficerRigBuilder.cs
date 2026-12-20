#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Собирает человечка-инспектора из примитивов: ноги, торс с жилетом, голова с фуражкой,
// руки с плечом и локтем, жезл с подсветкой. Корень должен иметь CharacterController.
public static class OfficerRigBuilder
{
    static readonly Color navy = new Color(.13f, .17f, .30f), skin = new Color(.9f, .74f, .6f);
    static readonly Color lime = new Color(.75f, .95f, .1f), black = new Color(.04f, .04f, .05f), silver = new Color(.85f, .85f, .88f);

    public static OfficerRig Build(Transform root)
    {
        var rig = root.gameObject.AddComponent<OfficerRig>();

        rig.legL = Leg(root, -.1f);
        rig.legR = Leg(root, .1f);

        rig.torso = Prim(PrimitiveType.Cube, "Torso", root, new Vector3(0, 1.24f, 0), new Vector3(.46f, .58f, .26f), navy).transform;
        Prim(PrimitiveType.Cube, "Vest", root, new Vector3(0, 1.28f, 0), new Vector3(.48f, .44f, .28f), lime);
        Prim(PrimitiveType.Cube, "Stripe1", root, new Vector3(0, 1.18f, 0), new Vector3(.49f, .05f, .29f), silver);
        Prim(PrimitiveType.Cube, "Stripe2", root, new Vector3(0, 1.36f, 0), new Vector3(.49f, .05f, .29f), silver);
        Prim(PrimitiveType.Cube, "Belt", root, new Vector3(0, .96f, 0), new Vector3(.47f, .06f, .27f), black);

        var head = new GameObject("Head").transform;
        head.SetParent(root, false); head.localPosition = new Vector3(0, 1.62f, 0);
        rig.head = head;
        Prim(PrimitiveType.Sphere, "Skull", head, new Vector3(0, .1f, 0), new Vector3(.22f, .24f, .22f), skin);
        Prim(PrimitiveType.Cylinder, "CapBand", head, new Vector3(0, .2f, 0), new Vector3(.25f, .03f, .25f), navy);
        Prim(PrimitiveType.Cylinder, "CapTop", head, new Vector3(0, .245f, 0), new Vector3(.3f, .02f, .3f), new Color(.45f, .5f, .6f));
        Prim(PrimitiveType.Cube, "Visor", head, new Vector3(0, .185f, .13f), new Vector3(.2f, .015f, .1f), black);

        Transform elbowR, handR, elbowL, handL;
        rig.shoulderR = Arm(root, .27f, out elbowR, out handR);
        rig.elbowR = elbowR;
        rig.shoulderL = Arm(root, -.27f, out elbowL, out handL);
        rig.elbowL = elbowL;

        rig.baton = MakeBaton(handR);
        return rig;
    }

    static Transform Leg(Transform root, float x)
    {
        var pivot = new GameObject(x < 0 ? "LegL" : "LegR").transform;
        pivot.SetParent(root, false); pivot.localPosition = new Vector3(x, .92f, 0);
        Prim(PrimitiveType.Cylinder, "Leg", pivot, new Vector3(0, -.46f, 0), new Vector3(.17f, .46f, .17f), navy);
        Prim(PrimitiveType.Cube, "Boot", pivot, new Vector3(0, -.9f, .06f), new Vector3(.16f, .08f, .3f), black);
        return pivot;
    }

    // плечо -> локоть -> кисть: длины .34 и .30 (как в OfficerRig)
    static Transform Arm(Transform root, float x, out Transform elbow, out Transform hand)
    {
        var sh = new GameObject(x > 0 ? "ShoulderR" : "ShoulderL").transform;
        sh.SetParent(root, false); sh.localPosition = new Vector3(x, 1.5f, 0);
        Prim(PrimitiveType.Cylinder, "UpperArm", sh, new Vector3(0, -.17f, 0), new Vector3(.1f, .17f, .1f), navy);

        elbow = new GameObject("Elbow").transform;
        elbow.SetParent(sh, false); elbow.localPosition = new Vector3(0, -.34f, 0);
        Prim(PrimitiveType.Cylinder, "Forearm", elbow, new Vector3(0, -.15f, 0), new Vector3(.09f, .15f, .09f), navy);

        hand = new GameObject("Hand").transform;
        hand.SetParent(elbow, false); hand.localPosition = new Vector3(0, -.30f, 0);
        Prim(PrimitiveType.Sphere, "Fist", hand, Vector3.zero, new Vector3(.09f, .09f, .09f), skin);
        return sh;
    }

    // Жезл: рукоять, чёрно-белый корпус, красная светящаяся линза и полоса
    static Baton MakeBaton(Transform hand)
    {
        var root = new GameObject("Baton");
        root.transform.SetParent(hand, false);
        root.transform.localPosition = new Vector3(0, -.02f, 0);
        root.transform.localRotation = Quaternion.Euler(180, 0, 0);       // продолжает линию предплечья

        Prim(PrimitiveType.Cylinder, "Grip", root.transform, new Vector3(0, .07f, 0), new Vector3(.04f, .07f, .04f), black);

        var body = Prim(PrimitiveType.Cylinder, "Body", root.transform, new Vector3(0, .34f, 0), new Vector3(.034f, .20f, .034f), Color.white);
        body.GetComponent<Renderer>().sharedMaterial = StripeMat();

        var red = new Color(.9f, .05f, .05f);
        var tip = Prim(PrimitiveType.Cylinder, "Tip", root.transform, new Vector3(0, .57f, 0), new Vector3(.036f, .03f, .036f), red * .35f);
        var strip = Prim(PrimitiveType.Cylinder, "Strip", root.transform, new Vector3(.018f, .34f, 0), new Vector3(.008f, .2f, .008f), red * .35f);

        var lg = new GameObject("GlowLight"); lg.transform.SetParent(root.transform, false);
        lg.transform.localPosition = new Vector3(0, .4f, .06f);
        var l = lg.AddComponent<Light>();
        l.type = LightType.Point; l.color = new Color(1f, .1f, .1f); l.range = 4f; l.intensity = 1.6f;
        l.shadows = LightShadows.None; l.enabled = false;

        var b = root.AddComponent<Baton>();
        b.glow = new[] { tip.GetComponent<Renderer>(), strip.GetComponent<Renderer>() };
        b.glowLight = l;
        return b;
    }

    static Material StripeMat()
    {
        const string mp = "Assets/GIBDD/Mats/baton_stripes.mat", tp = "Assets/GIBDD/Tex/baton.png";
        var m = AssetDatabase.LoadAssetAtPath<Material>(mp);
        if (m != null) return m;
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Tex")) AssetDatabase.CreateFolder("Assets/GIBDD", "Tex");
        var t = new Texture2D(4, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 4; x++) t.SetPixel(x, y, (y / 4) % 2 == 0 ? Color.white : black);
        System.IO.File.WriteAllBytes(tp, t.EncodeToPNG());
        AssetDatabase.ImportAsset(tp);
        m = new Material(Shader.Find("Standard")) { color = Color.white };
        m.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
        m.mainTextureScale = new Vector2(1, 1.25f);                       // около десяти полос на жезле
        m.SetFloat("_Glossiness", .3f);
        AssetDatabase.CreateAsset(m, mp);
        return m;
    }

    static GameObject Prim(PrimitiveType t, string name, Transform parent, Vector3 pos, Vector3 scale, Color col)
    {
        var g = GameObject.CreatePrimitive(t);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        Object.DestroyImmediate(g.GetComponent<Collider>());
        g.GetComponent<Renderer>().sharedMaterial = TestSceneBuilder.Mat("of_" + ColorUtility.ToHtmlStringRGB(col), col);
        return g;
    }
}
#endif
