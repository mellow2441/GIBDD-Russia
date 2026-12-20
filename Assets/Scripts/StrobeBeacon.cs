using UnityEngine;

// Светодиодный строб / одиночный маяк (типа Цефей, Блик, Спектр).
// Одиночная, двойная и четверная вспышки. В паре правый работает в противофазе.
public class StrobeBeacon : FlasherDevice
{
    public LedUnit led = new LedUnit();
    public bool rightSide;
    public float lightIntensity = 3f;

    public override void Apply(BarMode mode, float t)
    {
        if (!Visible(mode, t)) { led.Set(0f, lightIntensity); return; }

        float hz = 2f; int n = 2;                    // двойная вспышка по умолчанию
        switch (mode)
        {
            case BarMode.Wave2Hz: n = 1; hz = 2f; break;     // одиночная
            case BarMode.Wave3Hz: n = 1; hz = 3f; break;
            case BarMode.HotKey: n = 4; hz = 1.5f; break;    // четверная
            case BarMode.Presence:
                led.Set(0.15f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI)), lightIntensity);
                return;
        }
        float tt = t + (rightSide ? 0.5f / hz : 0f);
        led.Set(Burst(tt, hz, n) ? 1f : 0f, lightIntensity);
    }

    public override void Clear() { led.Set(0f, lightIntensity, true); }
}
