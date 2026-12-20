using UnityEngine;

// Механический маяк с вращающимся рефлектором («вертушка»): два прожектора на роторе
// вращаются, купол вспыхивает дважды за оборот.
public class RotatingBeacon : FlasherDevice
{
    public Transform rotor;       // вращающаяся часть
    public Light[] beams;         // Spot Light на роторе (два, в противоположные стороны)
    public LedUnit dome = new LedUnit();
    float angle;

    public override void Apply(BarMode mode, float t)
    {
        if (!Visible(mode, t)) { Off(); return; }

        float rps = 2f;                                   // оборотов в секунду
        if (mode == BarMode.Wave3Hz || mode == BarMode.HotKey) rps = 3f;
        else if (mode == BarMode.Presence) rps = 0.4f;

        angle += rps * 360f * Time.deltaTime;
        if (rotor) rotor.localRotation = Quaternion.Euler(0f, angle, 0f);

        float pulse = Mathf.Pow(Mathf.Max(0f, Mathf.Cos(angle * Mathf.Deg2Rad * 2f)), 4f);
        dome.Set(mode == BarMode.Presence ? 0.25f : 0.25f + 0.75f * pulse, 0f);
        foreach (var b in beams) if (b) b.enabled = mode != BarMode.Presence;
    }

    public override void Clear() { Off(); dome.Set(0f, 0f, true); }

    void Off()
    {
        dome.Set(0f, 0f);
        foreach (var b in beams) if (b) b.enabled = false;
    }
}
