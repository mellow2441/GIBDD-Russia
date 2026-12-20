using UnityEngine;

// Фонари загораются ночью (по времени из DayNight). Один общий материал на все лампы.
public class NightLamps : MonoBehaviour
{
    public Renderer[] heads;
    Material mat;
    bool on;
    float next;

    void Awake()
    {
        if (heads == null || heads.Length == 0) return;
        mat = new Material(heads[0].sharedMaterial);
        foreach (var h in heads) h.sharedMaterial = mat;
        mat.EnableKeyword("_EMISSION");
        Set(false);
    }

    void Update()
    {
        if (mat == null || Time.time < next) return;
        next = Time.time + 1f;
        bool night = DayNight.Hour < 6f || DayNight.Hour > 19f;
        if (night != on) Set(night);
    }

    void Set(bool v)
    {
        on = v;
        mat.SetColor("_EmissionColor", v ? new Color(1f, .85f, .5f) * 2.5f : Color.black);
    }
}
