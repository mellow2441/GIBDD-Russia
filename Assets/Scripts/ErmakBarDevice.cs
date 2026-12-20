using UnityEngine;

// Светодиодная балка типа «Ермак»: ряды модулей спереди и сзади, 7 режимов света.
public class ErmakBarDevice : FlasherDevice
{
    public LedUnit[] front, rear;
    public float lightIntensity = 3f;

    public override void Apply(BarMode mode, float t)
    {
        for (int i = 0; i < front.Length; i++) front[i].Set(LedPattern.Eval(mode, t, true, i, front.Length), lightIntensity);
        for (int i = 0; i < rear.Length; i++) rear[i].Set(LedPattern.Eval(mode, t, false, i, rear.Length), lightIntensity);
    }

    public override void Clear()
    {
        foreach (var u in front) u.Set(0f, lightIntensity, true);
        foreach (var u in rear) u.Set(0f, lightIntensity, true);
    }
}
