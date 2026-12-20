using UnityEngine;

// Светодиодная световая панель (типа Форвард / Магеллан / Рубин): один ряд модулей.
// Ставится на лобовое или заднее стекло. facing = куда смотрит.
public class LightPanel : FlasherDevice
{
    public LedUnit[] modules;
    public float lightIntensity = 3f;

    public override void Apply(BarMode mode, float t)
    {
        bool isFront = facing != BeaconFacing.Rear;
        if (!Visible(mode, t)) { SetAll(0f); return; }
        for (int i = 0; i < modules.Length; i++)
            modules[i].Set(LedPattern.Eval(mode, t, isFront, i, modules.Length), lightIntensity);
    }

    public override void Clear() { SetAll(0f, true); }

    void SetAll(float v, bool force = false)
    {
        foreach (var m in modules) m.Set(v, lightIntensity, force);
    }
}
