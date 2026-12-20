using UnityEngine;
using UnityEngine.UI;

// Радар: показывает скорость цели перед машиной. Красный = превышение.
public class Radar : MonoBehaviour
{
    public StopController stop;
    public Text label;
    public float limit = 60f;

    void Update()
    {
        if (!stop || !label) return;
        var t = stop.FindTarget();
        if (t == null) { label.text = "РАДАР: —"; label.color = Color.white; return; }
        float v = t.SpeedKmh;
        label.text = "РАДАР: " + Mathf.RoundToInt(v) + " км/ч (лимит " + limit + ")";
        label.color = v > limit ? new Color(1f, 0.3f, 0.3f) : new Color(0.4f, 1f, 0.4f);
    }
}
