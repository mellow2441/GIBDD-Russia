#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Меню GIBDD > Создать балку Ермак: готовая балка 1102x302x55 мм с компонентом SGU.
// 12 модулей спереди и 12 сзади, 4 точечных света на всю балку (бережём мобильную графику).
// Материалы Standard (Built-in RP). Для URP замените шейдер на Lit.
public static class ErmakBarBuilder
{
    [MenuItem("GIBDD/Создать балку Ермак")]
    public static void Build()
    {
        var root = new GameObject("SGU_Ermak");
        Undo.RegisterCreatedObjectUndo(root, "Создать балку Ермак");
        var sgu = root.AddComponent<SGU>();

        var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "Body";
        body.transform.SetParent(root.transform, false);
        body.transform.localScale = new Vector3(1.102f, 0.055f, 0.302f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = Mat("ErmakBody", new Color(0.09f, 0.09f, 0.11f), false);

        sgu.front = Row(root.transform, 12, 0.152f, true);
        sgu.rear = Row(root.transform, 12, -0.152f, false);

        Selection.activeGameObject = root;
        EditorSceneManager.MarkSceneDirty(root.scene);
        Debug.Log("Балка создана. Поставьте её на крышу машины игрока и перетащите в поле SGU.");
    }

    static SGU.BarSegment[] Row(Transform parent, int n, float z, bool frontRow)
    {
        var arr = new SGU.BarSegment[n];
        float step = 1.04f / n, x0 = -0.52f + step / 2f;
        for (int i = 0; i < n; i++)
        {
            bool leftHalf = i < n / 2;
            // спереди слева красный, справа синий; сзади наоборот
            Color col = frontRow ? (leftHalf ? Color.red : new Color(0.1f, 0.3f, 1f))
                                 : (leftHalf ? new Color(0.1f, 0.3f, 1f) : Color.red);

            var c = GameObject.CreatePrimitive(PrimitiveType.Cube);
            c.name = (frontRow ? "F" : "R") + i;
            c.transform.SetParent(parent, false);
            c.transform.localPosition = new Vector3(x0 + i * step, 0f, z);
            c.transform.localScale = new Vector3(step * 0.85f, 0.035f, 0.012f);
            Object.DestroyImmediate(c.GetComponent<Collider>());
            var rend = c.GetComponent<Renderer>();
            rend.sharedMaterial = Mat(col == Color.red ? "ErmakRed" : "ErmakBlue", col * 0.35f, true);

            var seg = new SGU.BarSegment { renderers = new[] { rend }, color = col };

            // по одному свету на каждую четверть балки
            if (i == n / 4 || i == 3 * n / 4)
            {
                var lg = new GameObject("Light");
                lg.transform.SetParent(parent, false);
                lg.transform.localPosition = c.transform.localPosition + new Vector3(0, 0.06f, z > 0 ? 0.12f : -0.12f);
                var l = lg.AddComponent<Light>();
                l.type = LightType.Point; l.color = col; l.range = 12f; l.intensity = 0f; l.enabled = false;
                seg.light = l;
            }
            arr[i] = seg;
        }
        return arr;
    }

    static Material Mat(string name, Color c, bool emissive)
    {
        string path = "Assets/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m != null) return m;
        m = new Material(Shader.Find("Standard")) { color = c };
        if (emissive) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", Color.black); }
        AssetDatabase.CreateAsset(m, path);
        return m;
    }
}
#endif
