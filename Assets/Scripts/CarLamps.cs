using UnityEngine;

// Фары и габариты: включаются ночью. Нарушители без света (frontEnabled=false) едут тёмными.
public class CarLamps : MonoBehaviour
{
    public Renderer[] front, rear;
    public Light[] beams;                 // прожекторы фар (только у машины игрока)
    public bool frontEnabled = true;
    float next;

    void Awake() { Apply(false); }

    void Update()
    {
        if (Time.time < next) return;
        next = Time.time + 1f;
        Apply(DayNight.IsNight);
    }

    void Apply(bool night)
    {
        bool on = night && frontEnabled;
        foreach (var r in front) Glow(r, on ? new Color(1f, .95f, .7f) * 3f : Color.black);
        foreach (var r in rear) Glow(r, on ? new Color(1f, .1f, .1f) * 1.5f : Color.black);
        if (beams != null) foreach (var b in beams) if (b) b.enabled = on;
    }

    static void Glow(Renderer r, Color c)
    {
        if (!r) return;
        r.material.EnableKeyword("_EMISSION");
        r.material.SetColor("_EmissionColor", c);
    }
}
