#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Меню GIBDD > Собрать тестовую сцену: город-кольцо, трафик, пешеходы, светофоры,
// машина ДПС с СГУ «Ермак», инспектор, весь интерфейс. Модели пока из простых форм:
// позже заменяете на свои 3D-модели. Материалы Standard (Built-in RP).
public static class TestSceneBuilder
{
    static Font font;
    static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
    static readonly Color asphalt = new Color(0.16f, 0.16f, 0.18f);
    static readonly Color btnCol = new Color(0.12f, 0.2f, 0.35f, 0.9f);

    [MenuItem("GIBDD/Собрать тестовую сцену (кольцо)")]
    public static void Build() { Run(false); }

    [MenuItem("GIBDD/Собрать город Заречье (вымышленный)")]
    public static void BuildCity() { Run(true); }

    static void Run(bool city)
    {
        if (!EditorUtility.DisplayDialog(city ? "Город Заречье" : "Тестовая сцена",
            "Создать сцену в текущем окне? Лучше открыть новую пустую сцену.", "Создать", "Отмена")) return;

        EnsureFolders();
        mats.Clear();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Random.InitState(7);

        var world = new GameObject("World").transform;
        Vector3 playerPos = new Vector3(63, .2f, -20), officerPos = new Vector3(68, .3f, -18);
        Quaternion playerRot = Quaternion.identity;
        if (city)
        {
            var cd = CityBuilder.Build(world);
            playerPos = cd.playerPos; playerRot = cd.playerRot; officerPos = cd.officerPos;
            CityBuilder.SpawnTraffic(world, cd, 34);
            CityBuilder.SpawnPeds(world, cd, 36);
            CityExtras.SpawnParked(world, cd, 8);
            CityExtras.SpawnRacers(world, cd, 4);
            CityExtras.BuildPosts(world, cd);
        }
        else
        {
            BuildWorld(world);

        // ---- маршруты ----
        var ccw = Points(world, "WP_CCW", new[] {
            new Vector3(63, .2f, 63), new Vector3(-63, .2f, 63), new Vector3(-63, .2f, -63), new Vector3(63, .2f, -63) });
        var cw = Points(world, "WP_CW", new[] {
            new Vector3(57, .2f, 57), new Vector3(57, .2f, -57), new Vector3(-57, .2f, -57), new Vector3(-57, .2f, 57) });
        var walkA = Points(world, "WP_WALK_A", new[] {
            new Vector3(68, .3f, 68), new Vector3(-68, .3f, 68), new Vector3(-68, .3f, -68), new Vector3(68, .3f, -68) });
        var walkB = Points(world, "WP_WALK_B", new[] {
            new Vector3(68, .3f, -68), new Vector3(-68, .3f, -68), new Vector3(-68, .3f, 68), new Vector3(68, .3f, 68) });

        // ---- светофоры у пешеходных переходов ----
        MakeLight(world, "Light_E_ccw", new Vector3(66.5f, .3f, -5), new Vector3(63, .2f, -4), Vector3.forward);
        MakeLight(world, "Light_E_cw", new Vector3(53f, .3f, 5), new Vector3(57, .2f, 4), Vector3.back);
        MakeLight(world, "Light_W_ccw", new Vector3(-66.5f, .3f, 5), new Vector3(-63, .2f, 4), Vector3.back);
        MakeLight(world, "Light_W_cw", new Vector3(-53f, .3f, -5), new Vector3(-57, .2f, -4), Vector3.forward);

        // ---- трафик ----
        Color[] cols = {
            new Color(.8f,.8f,.82f), new Color(.1f,.1f,.12f), new Color(.7f,.1f,.1f), new Color(.15f,.3f,.65f),
            new Color(.5f,.5f,.55f), new Color(.85f,.75f,.2f), new Color(.2f,.45f,.25f) };
        for (int i = 0; i < 7; i++) SpawnNpc(world, ccw, i % 4, i < 4 ? .2f : .65f, cols[i % cols.Length]);
        for (int i = 0; i < 5; i++) SpawnNpc(world, cw, i % 4, i < 4 ? .45f : .85f, cols[(i + 3) % cols.Length]);

        // ---- пешеходы ----
        for (int i = 0; i < 8; i++)
            SpawnPed(world, i % 2 == 0 ? walkA : walkB, i % 4, .15f + .2f * (i / 4));

        }

        // ---- машина игрока ----
        var car = MakeCar("PlayerCar", null, playerPos, playerRot, Color.white, true);
        var rb = car.AddComponent<Rigidbody>();
        rb.mass = 1400f; rb.useGravity = false;
        rb.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;
        var pc = car.AddComponent<PlayerCar>();

        // все комплекты мигалок ставим на машину, переключаются кнопкой «Сменить мигалки»
        var kitRoots = new GameObject[6];
        for (int k = 0; k < 6; k++) kitRoots[k] = LightKitBuilder.Build((LightKit)k, car.transform);
        var sgu = car.AddComponent<SGU>();

        // ---- инспектор ----
        var off = new GameObject("Officer");
        off.transform.position = officerPos;
        var cc = off.AddComponent<CharacterController>();
        cc.height = 1.8f; cc.radius = .3f; cc.center = new Vector3(0, .9f, 0);
        var ow = off.AddComponent<OfficerWalk>();
        var rig = OfficerRigBuilder.Build(off.transform);       // тело с руками, фуражкой и жезлом
        var bt = off.AddComponent<BatonController>();
        bt.rig = rig;

        // ---- камера и свет ----
        var cam = Camera.main;
        if (cam == null)
        {
            var cg = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            cg.tag = "MainCamera"; cam = cg.GetComponent<Camera>();
        }
        var cf = cam.GetComponent<CameraFollow>();
        if (cf == null) cf = cam.gameObject.AddComponent<CameraFollow>();

        Light sun = null;
        foreach (var l in Object.FindObjectsOfType<Light>()) if (l.type == LightType.Directional) sun = l;
        if (sun == null)
        {
            var sg = new GameObject("Sun"); sun = sg.AddComponent<Light>(); sun.type = LightType.Directional;
        }

        // ---- интерфейс ----
        var cvg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = cvg.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var sc = cvg.GetComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = 0.5f;
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        Transform ct = canvas.transform;

        // контроллер игры
        var gc = new GameObject("GameController");
        var stop = gc.AddComponent<StopController>();
        var ve = gc.AddComponent<VehicleEntry>();
        var hud = gc.AddComponent<Hud>();
        var dn = gc.AddComponent<DayNight>();
        dn.sun = sun;
        if (city) dn.startHour = 17f;
        CurfewManager cm = city ? gc.AddComponent<CurfewManager>() : null;

        // управление машиной и пешком
        var carCtl = Stretch(ct, "CarControls");
        Hold(carCtl, "ВЛЕВО", new Vector2(0, 0), new Vector2(160, 150), new Vector2(190, 150), 1, -1f);
        Hold(carCtl, "ВПРАВО", new Vector2(0, 0), new Vector2(370, 150), new Vector2(190, 150), 1, 1f);
        Hold(carCtl, "ГАЗ", new Vector2(1, 0), new Vector2(-160, 330), new Vector2(210, 150), 0, 1f);
        Hold(carCtl, "ТОРМОЗ", new Vector2(1, 0), new Vector2(-160, 150), new Vector2(210, 150), 0, -1f);
        var radarTxt = Txt(carCtl, "РАДАР: —", new Vector2(.5f, 1), new Vector2(0, -150), new Vector2(700, 60), 32, TextAnchor.MiddleCenter);
        var radar = radarTxt.gameObject.AddComponent<Radar>();
        radar.stop = stop; radar.label = radarTxt;

        var walkCtl = Stretch(ct, "WalkControls");
        Hold(walkCtl, "ВЛЕВО", new Vector2(0, 0), new Vector2(160, 150), new Vector2(190, 150), 1, -1f);
        Hold(walkCtl, "ВПРАВО", new Vector2(0, 0), new Vector2(370, 150), new Vector2(190, 150), 1, 1f);
        Hold(walkCtl, "ВПЕРЁД", new Vector2(1, 0), new Vector2(-160, 330), new Vector2(210, 150), 0, 1f);
        Hold(walkCtl, "НАЗАД", new Vector2(1, 0), new Vector2(-160, 150), new Vector2(210, 150), 0, -1f);

        // жезл: достать, свет, остановить машину, «проезжайте»
        var bEq = Btn(walkCtl, "Жезл", new Vector2(.5f, 0), new Vector2(-420, 110), new Vector2(250, 110), 30);
        On(bEq, new UnityAction(bt.ToggleEquip));
        var bLt = Btn(walkCtl, "Свет жезла", new Vector2(.5f, 0), new Vector2(-140, 110), new Vector2(250, 110), 28);
        On(bLt, new UnityAction(bt.ToggleLight));
        var bSt = Btn(walkCtl, "Остановить", new Vector2(.5f, 0), new Vector2(140, 110), new Vector2(250, 110), 28);
        On(bSt, new UnityAction(bt.StopVehicle));
        var bWv = Btn(walkCtl, "Проезжайте", new Vector2(.5f, 0), new Vector2(420, 110), new Vector2(250, 110), 28);
        On(bWv, new UnityAction(bt.WaveThrough));

        var enterBtn = Btn(ct, "Сесть в машину", new Vector2(.5f, 0), new Vector2(0, 260), new Vector2(380, 100), 34);
        On(enterBtn, new UnityAction(ve.Enter));
        var exitBtn = Btn(ct, "Выйти из авто", new Vector2(0, 1), new Vector2(190, -70), new Vector2(320, 90), 30);
        On(exitBtn, new UnityAction(ve.Exit));

        var sw = gc.AddComponent<LightKitSwitcher>();
        sw.kits = kitRoots; sw.names = LightKitBuilder.Names;
        var swBtn = Btn(carCtl, "Сменить мигалки", new Vector2(0, 1), new Vector2(190, -170), new Vector2(320, 80), 26);
        On(swBtn, new UnityAction(sw.Next));
        sw.label = Txt(carCtl, "", new Vector2(0, 1), new Vector2(30, -225), new Vector2(560, 60), 22, TextAnchor.UpperLeft);
        var skipBtn = Btn(ct, "+1 час (проверка ночи)", new Vector2(0, 1), new Vector2(190, -310), new Vector2(320, 70), 22);
        On(skipBtn, new UnityAction(dn.SkipHour));

        // HUD
        hud.car = pc;
        hud.speed = Txt(ct, "", new Vector2(.5f, 1), new Vector2(0, -70), new Vector2(500, 80), 46, TextAnchor.MiddleCenter);
        hud.clock = Txt(ct, "", new Vector2(1, 1), new Vector2(-30, -50), new Vector2(380, 50), 28, TextAnchor.MiddleRight);
        hud.rating = Txt(ct, "", new Vector2(1, 1), new Vector2(-30, -125), new Vector2(380, 90), 26, TextAnchor.MiddleRight);
        hud.clock.rectTransform.pivot = new Vector2(1, 1); hud.rating.rectTransform.pivot = new Vector2(1, 1);
        hud.curfew = Txt(ct, "", new Vector2(1, 1), new Vector2(-30, -215), new Vector2(520, 50), 28, TextAnchor.MiddleRight);
        hud.curfew.rectTransform.pivot = new Vector2(1, 1);
        hud.curfew.color = new Color(1f, .3f, .3f);

        // панель диалога
        var uiGo = new GameObject("InteractionUI", typeof(RectTransform));
        uiGo.transform.SetParent(ct, false);
        var ui = uiGo.AddComponent<InteractionUI>();
        ui.stop = stop;
        ui.toast = Txt(ct, "", new Vector2(.5f, 1), new Vector2(0, -230), new Vector2(1000, 60), 30, TextAnchor.MiddleCenter);
        ui.toast.color = new Color(1f, .9f, .3f);

        var panel = new GameObject("DialogPanel", typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(ct, false);
        var pr = (RectTransform)panel.transform;
        pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0, .5f);
        pr.anchoredPosition = new Vector2(20, 0); pr.sizeDelta = new Vector2(540, 800);
        panel.GetComponent<Image>().color = new Color(0, 0, 0, .78f);
        ui.panel = panel;
        ui.log = Txt(panel.transform, "", new Vector2(.5f, 1), new Vector2(0, -190), new Vector2(500, 340), 22, TextAnchor.UpperLeft);
        ui.log.supportRichText = true;

        string[] names = { "Открыть окно", "Документы", "Тонометр", "Алкотестер", "Выйти из авто", "Штраф", "Задержать", "Отпустить" };
        UnityAction[] acts = {
            ui.AskOpenWindow, ui.AskDocuments, ui.MeasureTint, ui.BreathTest, ui.AskExit, ui.IssueFine, ui.Detain, ui.Release };
        for (int i = 0; i < 8; i++)
        {
            var b = Btn(panel.transform, names[i], new Vector2(.5f, 1),
                new Vector2((i % 2 == 0 ? -135 : 135), -430 - (i / 2) * 95), new Vector2(255, 80), 24);
            On(b, new UnityAction(acts[i]));
        }
        panel.SetActive(false);

        // управление игры
        stop.playerCar = car.transform; stop.officer = off.transform; stop.sgu = sgu; stop.ui = ui;
        if (cm) { cm.ui = ui; cm.player = car.transform; }
        bt.ui = ui; bt.stop = stop;

        // пульт СГУ (нужны SGU и StopController, они уже созданы)
        SguPanelBuilder.Build();
        var sguPanel = Selection.activeGameObject;

        ve.car = pc; ve.officer = ow; ve.cam = cf;
        ve.sguPanel = sguPanel; ve.carControls = carCtl.gameObject; ve.walkControls = walkCtl.gameObject;
        ve.enterButton = enterBtn; ve.exitButton = exitBtn;

        Selection.activeGameObject = gc;
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Debug.Log("Тестовая сцена готова. Сохраните сцену (Ctrl+S) и нажмите Play. " +
                  "В Player Settings включите Active Input Handling: Both.");
    }

    // ------------------------ мир ------------------------
    static void BuildWorld(Transform world)
    {
        var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Ground"; ground.transform.SetParent(world, false);
        ground.transform.localScale = new Vector3(60, 1, 60);
        ground.GetComponent<Renderer>().sharedMaterial = Mat("grass", new Color(.25f, .45f, .22f));

        Color walk = new Color(.55f, .55f, .55f);
        foreach (float s in new[] { -60f, 60f })
        {
            Cube("Road", world, new Vector3(s, .1f, 0), new Vector3(12, .2f, 132), "asphalt", asphalt);
            Cube("Road", world, new Vector3(0, .1f, s), new Vector3(132, .2f, 12), "asphalt", asphalt);
            Cube("Line", world, new Vector3(s, .205f, 0), new Vector3(.2f, .01f, 132), "line", new Color(.9f, .85f, .3f), false);
            Cube("Line", world, new Vector3(0, .205f, s), new Vector3(132, .01f, .2f), "line", new Color(.9f, .85f, .3f), false);
        }
        foreach (float s in new[] { -68f, 68f })
        {
            Cube("Sidewalk", world, new Vector3(s, .15f, 0), new Vector3(4, .3f, 140), "walk", walk);
            Cube("Sidewalk", world, new Vector3(0, .15f, s), new Vector3(140, .3f, 4), "walk", walk);
        }
        foreach (float s in new[] { -52f, 52f })
        {
            Cube("SidewalkIn", world, new Vector3(s, .15f, 0), new Vector3(4, .3f, 108), "walk", walk);
            Cube("SidewalkIn", world, new Vector3(0, .15f, s), new Vector3(100, .3f, 4), "walk", walk);
        }
        // пешеходные переходы на востоке и западе
        foreach (float s in new[] { -60f, 60f })
            for (int i = 0; i < 10; i++)
                Cube("Zebra", world, new Vector3(s - 5f + i * 1.1f, .206f, 0), new Vector3(.5f, .01f, 3.6f), "zebra", Color.white, false);

        // здания
        Color[] bc = { new Color(.55f,.5f,.45f), new Color(.45f,.5f,.55f), new Color(.6f,.55f,.5f), new Color(.4f,.42f,.45f) };
        int k = 0;
        foreach (float x in new[] { -30f, 0f, 30f })
            foreach (float z in new[] { -30f, 0f, 30f })
                Cube("Building", world, new Vector3(x, 0, z) + Vector3.up * 0, new Vector3(14, Random.Range(8f, 28f), 14), "bld" + (k++ % 4), bc[k % 4]).transform.position
                    += Vector3.up * 0f;
        foreach (float p in new[] { -60f, 0f, 60f })
        {
            Cube("Building", world, new Vector3(95, 0, p), new Vector3(16, Random.Range(10f, 30f), 16), "bld1", bc[1]);
            Cube("Building", world, new Vector3(-95, 0, p), new Vector3(16, Random.Range(10f, 30f), 16), "bld2", bc[2]);
            Cube("Building", world, new Vector3(p, 0, 95), new Vector3(16, Random.Range(10f, 30f), 16), "bld0", bc[0]);
            Cube("Building", world, new Vector3(p, 0, -95), new Vector3(16, Random.Range(10f, 30f), 16), "bld3", bc[3]);
        }
        // здания: сдвигаем вверх на половину высоты
        foreach (Transform t in world)
            if (t.name == "Building") t.position = new Vector3(t.position.x, t.localScale.y / 2f, t.position.z);
    }

    public static Transform[] Points(Transform parent, string name, Vector3[] pts)
    {
        var root = new GameObject(name).transform; root.SetParent(parent, false);
        var res = new Transform[pts.Length];
        for (int i = 0; i < pts.Length; i++)
        {
            var g = new GameObject(name + "_" + i); g.transform.SetParent(root, false);
            g.transform.position = pts[i]; res[i] = g.transform;
        }
        return res;
    }

    public static TrafficLight MakeLight(Transform parent, string name, Vector3 polePos, Vector3 stopPos, Vector3 dir)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = polePos;
        Cube("Pole", g.transform, new Vector3(0, 2f, 0), new Vector3(.2f, 4f, .2f), "pole", new Color(.2f, .2f, .22f));
        var lamp = Cube("Lamp", g.transform, new Vector3(0, 4.3f, 0), new Vector3(.6f, .6f, .3f), "lamp", Color.gray, false);
        var tl = g.AddComponent<TrafficLight>();
        tl.lamp = lamp.GetComponent<Renderer>();
        tl.approachDir = dir;
        var sp = new GameObject("StopPoint"); sp.transform.SetParent(g.transform, false);
        sp.transform.position = stopPos;
        tl.stopPoint = sp.transform;
        return tl;
    }

    // ------------------------ машины и люди ------------------------
    public static GameObject MakeCar(string name, Transform parent, Vector3 pos, Quaternion rot, Color body, bool police)
    {
        var root = new GameObject(name);
        if (parent) root.transform.SetParent(parent, false);
        root.transform.SetPositionAndRotation(pos, rot);
        string bm = "car_" + ColorUtility.ToHtmlStringRGB(body);
        Cube("Body", root.transform, new Vector3(0, .65f, 0), new Vector3(1.8f, .7f, 4.3f), bm, body, false);
        Cube("Cabin", root.transform, new Vector3(0, 1.25f, -.2f), new Vector3(1.6f, .55f, 2.2f), "glass", new Color(.1f, .15f, .22f), false);
        if (police) Cube("Stripe", root.transform, new Vector3(0, .65f, 0), new Vector3(1.82f, .22f, 4.32f), "blue", new Color(.1f, .3f, .8f), false);
        foreach (float x in new[] { -.95f, .95f })
            foreach (float z in new[] { -1.4f, 1.4f })
            {
                var w = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                w.name = "Wheel"; w.transform.SetParent(root.transform, false);
                w.transform.localPosition = new Vector3(x, .35f, z);
                w.transform.localRotation = Quaternion.Euler(0, 0, 90);
                w.transform.localScale = new Vector3(.7f, .12f, .7f);
                Object.DestroyImmediate(w.GetComponent<Collider>());
                w.GetComponent<Renderer>().sharedMaterial = Mat("tire", new Color(.05f, .05f, .05f));
            }
        var bc = root.AddComponent<BoxCollider>();
        bc.center = new Vector3(0, .85f, 0); bc.size = new Vector3(1.8f, 1.3f, 4.3f);

        // фары и габариты: горят ночью
        var lamps = root.AddComponent<CarLamps>();
        var fl = new List<Renderer>(); var rl = new List<Renderer>();
        foreach (float lx in new[] { -.65f, .65f })
        {
            fl.Add(Cube("Headlamp", root.transform, new Vector3(lx, .75f, 2.16f), new Vector3(.35f, .16f, .05f), "headlamp", new Color(.9f, .9f, .8f), false).GetComponent<Renderer>());
            rl.Add(Cube("Taillamp", root.transform, new Vector3(lx, .8f, -2.16f), new Vector3(.35f, .14f, .05f), "taillamp", new Color(.6f, .05f, .05f), false).GetComponent<Renderer>());
        }
        lamps.front = fl.ToArray(); lamps.rear = rl.ToArray();
        if (police)
        {
            var beams = new List<Light>();
            foreach (float lx in new[] { -.6f, .6f })
            {
                var go = new GameObject("Beam"); go.transform.SetParent(root.transform, false);
                go.transform.localPosition = new Vector3(lx, .9f, 2.1f);
                var l = go.AddComponent<Light>();
                l.type = LightType.Spot; l.spotAngle = 60f; l.range = 28f; l.intensity = 2.2f;
                l.shadows = LightShadows.None; l.enabled = false;
                beams.Add(l);
            }
            lamps.beams = beams.ToArray();
        }
        return root;
    }

    static void SpawnNpc(Transform parent, Transform[] pts, int seg, float f, Color col)
    {
        int next = (seg + 1) % pts.Length;
        Vector3 a = pts[seg].position, b = pts[next].position;
        Vector3 pos = Vector3.Lerp(a, b, f);
        var car = MakeCar("NPC_Car", parent, pos, Quaternion.LookRotation((b - a).normalized), col, false);
        var rb = car.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var tc = car.AddComponent<TrafficCar>();
        tc.waypoints = pts; tc.startIndex = next;
    }

    public static void SpawnPed(Transform parent, Transform[] route, int seg, float f)
    {
        int next = (seg + 1) % route.Length;
        Vector3 a = route[seg].position, b = route[next].position;
        var root = new GameObject("NPC_Pedestrian"); root.transform.SetParent(parent, false);
        root.transform.position = Vector3.Lerp(a, b, f);
        root.transform.rotation = Quaternion.LookRotation((b - a).normalized);
        var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        body.name = "Body"; body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, .9f, 0); body.transform.localScale = new Vector3(.55f, .85f, .55f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        Color c = Color.HSVToRGB(Random.value, .5f, .7f);
        body.GetComponent<Renderer>().sharedMaterial = Mat("ped_" + ColorUtility.ToHtmlStringRGB(c), c);
        var cap = root.AddComponent<CapsuleCollider>();
        cap.center = new Vector3(0, .9f, 0); cap.height = 1.8f; cap.radius = .3f;
        var rb = root.AddComponent<Rigidbody>(); rb.isKinematic = true; rb.useGravity = false;
        var p = root.AddComponent<Pedestrian>();
        p.route = route; p.startIndex = next;
    }

    // ------------------------ материалы и формы ------------------------
    static void EnsureFolders()
    {
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD")) AssetDatabase.CreateFolder("Assets", "GIBDD");
        if (!AssetDatabase.IsValidFolder("Assets/GIBDD/Mats")) AssetDatabase.CreateFolder("Assets/GIBDD", "Mats");
    }

    public static Material Mat(string name, Color c)
    {
        Material m;
        if (mats.TryGetValue(name, out m)) return m;
        string path = "Assets/GIBDD/Mats/" + name + ".mat";
        m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard")) { color = c };
            AssetDatabase.CreateAsset(m, path);
        }
        mats[name] = m;
        return m;
    }

    public static GameObject Cube(string name, Transform parent, Vector3 pos, Vector3 scale, string mat, Color col, bool collider = true)
    {
        var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.name = name; g.transform.SetParent(parent, false);
        g.transform.localPosition = pos; g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = Mat(mat, col);
        if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>());
        return g;
    }

    // ------------------------ интерфейс ------------------------
    static Transform Stretch(Transform parent, string name)
    {
        var g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(parent, false);
        var r = (RectTransform)g.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero;
        return g.transform;
    }

    static Text Txt(Transform parent, string s, Vector2 anchor, Vector2 pos, Vector2 size, int fs, TextAnchor al)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = fs; t.alignment = al; t.color = Color.white;
        t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }

    static GameObject Btn(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int fs)
    {
        var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        go.GetComponent<Image>().color = btnCol;
        Txt(go.transform, label, new Vector2(.5f, .5f), Vector2.zero, size, fs, TextAnchor.MiddleCenter);
        return go;
    }

    static void Hold(Transform parent, string label, Vector2 anchor, Vector2 pos, Vector2 size, int axis, float value)
    {
        var go = Btn(parent, label, anchor, pos, size, 30);
        Object.DestroyImmediate(go.GetComponent<Button>());
        var h = go.AddComponent<HoldButton>(); h.axis = axis; h.value = value;
    }

    static void On(GameObject go, UnityAction a) { UnityEventTools.AddPersistentListener(go.GetComponent<Button>().onClick, a); }
}
#endif
