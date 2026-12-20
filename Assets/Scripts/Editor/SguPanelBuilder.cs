#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Меню GIBDD > Создать пульт СГУ (микрофон): синий микрофон «Ермак» на Canvas.
public static class SguPanelBuilder
{
    static Font font;
    static Sprite round, knob;
    static readonly Color white = new Color(0.95f, 0.95f, 0.97f);
    static readonly Color redBtn = new Color(0.85f, 0.1f, 0.1f);

    [MenuItem("GIBDD/Создать пульт СГУ (микрофон)")]
    public static void Build()
    {
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        var canvas = Object.FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            var cg = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = cg.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = cg.GetComponent<CanvasScaler>();
            sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution = new Vector2(1920, 1080);
            sc.matchWidthOrHeight = 0.5f;
        }
        if (Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        var root = new GameObject("SguPanel", typeof(RectTransform), typeof(SguPanel));
        root.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)root.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1, 0.5f);
        rt.anchoredPosition = new Vector2(-30, 0);
        rt.sizeDelta = new Vector2(360, 720);

        var p = root.GetComponent<SguPanel>();
        p.sgu = Object.FindObjectOfType<SGU>();
        p.stop = Object.FindObjectOfType<StopController>();
        Transform t = root.transform;

        // корпус микрофона
        Img(t, "Outline", round, Image.Type.Sliced, new Color(0.02f, 0.05f, 0.2f), Vector2.zero, new Vector2(272, 572));
        Img(t, "Body", round, Image.Type.Sliced, new Color(0.07f, 0.17f, 0.72f), Vector2.zero, new Vector2(260, 560));
        Img(t, "Shine", round, Image.Type.Sliced, new Color(0.3f, 0.45f, 1f, 0.3f), new Vector2(-85, 10), new Vector2(34, 480));
        Img(t, "MicHole", knob, Image.Type.Simple, new Color(0.02f, 0.02f, 0.05f), new Vector2(0, 248), new Vector2(26, 26));

        // боковая кнопка РЕЧЬ (громкоговоритель)
        var ptt = Img(t, "Talk", round, Image.Type.Sliced, new Color(0.08f, 0.08f, 0.12f), new Vector2(-150, 40), new Vector2(56, 150));
        Lbl(t, "РЕЧЬ", new Vector2(-150, 40), new Vector2(56, 40), 15, Color.white);
        Press(ptt, new UnityAction(p.TalkDown), new UnityAction(p.TalkUp));

        // четыре кнопки: MANUAL, СВЕТ / AIR-HORN, ГОРЯЧАЯ КЛАВИША
        var bManual = Round(t, "MANUAL", new Vector2(-62, 150), white);
        Press(bManual, new UnityAction(p.ManualDown), new UnityAction(p.ManualUp));
        var bLight = Round(t, "СВЕТ", new Vector2(62, 150), redBtn);
        Press(bLight, new UnityAction(p.LightDown), new UnityAction(p.LightUp));
        var bHorn = Round(t, "AIR-HORN", new Vector2(-62, 20), white);
        Press(bHorn, new UnityAction(p.AirHornDown), new UnityAction(p.AirHornUp));
        var bHot = Round(t, "ГОРЯЧАЯ\nКЛАВИША", new Vector2(62, 20), white);
        Press(bHot, new UnityAction(p.HotKey), null);

        // светодиоды: верхний ряд WAIL / HI-LO / YELP, нижний свет / горячая / речь
        Color off = new Color(0.05f, 0.12f, 0.4f);
        p.ledWail = Led(t, new Vector2(-50, -55), off);
        p.ledHilo = Led(t, new Vector2(0, -55), off);
        p.ledYelp = Led(t, new Vector2(50, -55), off);
        p.ledLight = Led(t, new Vector2(-50, -88), off);
        p.ledHot = Led(t, new Vector2(0, -88), off);
        p.ledTalk = Led(t, new Vector2(50, -88), off);

        // кряколка (отдельное устройство, поэтому внизу корпуса)
        var kr = Img(t, "Kryak", round, Image.Type.Sliced, redBtn, new Vector2(0, -190), new Vector2(210, 80));
        Lbl(t, "КРЯК", new Vector2(0, -190), new Vector2(210, 60), 32, Color.white);
        Press(kr, new UnityAction(p.KryakDown), new UnityAction(p.KryakUp));

        p.status = Lbl(t, "СГУ Ермак", new Vector2(0, -325), new Vector2(340, 70), 20, Color.white);

        Undo.RegisterCreatedObjectUndo(root, "Создать пульт СГУ");
        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Пульт СГУ создан. Привяжите его к VehicleEntry.sguPanel.");
    }

    // круглая кнопка с подписью над ней
    static Image Round(Transform parent, string label, Vector2 pos, Color col)
    {
        var b = Img(parent, label, knob, Image.Type.Simple, col, pos, new Vector2(78, 78));
        Lbl(parent, label, new Vector2(pos.x, pos.y + 58), new Vector2(120, 44), 15, Color.white);
        return b;
    }

    static Image Led(Transform parent, Vector2 pos, Color col)
    {
        return Img(parent, "LED", knob, Image.Type.Simple, col, pos, new Vector2(22, 22));
    }

    static void Press(Image img, UnityAction down, UnityAction up)
    {
        img.raycastTarget = true;
        var et = img.gameObject.AddComponent<EventTrigger>();
        AddTrigger(et, EventTriggerType.PointerDown, down);
        if (up != null)
        {
            AddTrigger(et, EventTriggerType.PointerUp, up);
            AddTrigger(et, EventTriggerType.PointerExit, up);
        }
    }

    static void AddTrigger(EventTrigger et, EventTriggerType type, UnityAction a)
    {
        var e = new EventTrigger.Entry { eventID = type };
        UnityEventTools.AddVoidPersistentListener(e.callback, a);
        et.triggers.Add(e);
    }

    static Image Img(Transform parent, string name, Sprite sp, Image.Type type, Color col, Vector2 pos, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchoredPosition = pos; r.sizeDelta = size;
        var im = go.GetComponent<Image>();
        im.sprite = sp; im.type = type; im.color = col; im.raycastTarget = false;
        return im;
    }

    static Text Lbl(Transform parent, string s, Vector2 pos, Vector2 size, int fs, Color col)
    {
        var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        var r = (RectTransform)go.transform;
        r.anchoredPosition = pos; r.sizeDelta = size;
        var t = go.GetComponent<Text>();
        t.font = font; t.text = s; t.fontSize = fs; t.alignment = TextAnchor.MiddleCenter; t.color = col;
        t.raycastTarget = false; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
        return t;
    }
}
#endif
