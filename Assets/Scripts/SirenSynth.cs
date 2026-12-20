using System;
using UnityEngine;

// Генерирует звуки кодом, чтобы работало без внешних файлов.
// Для реализма замените на реальные записи в инспекторе SGU.
public static class SirenSynth
{
    const int SR = 22050;

    static AudioClip Make(string name, float len, Func<float, float> freq, Func<float, float> env = null)
    {
        int n = (int)(len * SR);
        var d = new float[n];
        float ph = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR;
            ph += 2f * Mathf.PI * freq(t) / SR;
            float s = Mathf.Sin(ph) + 0.45f * Mathf.Sin(2f * ph) + 0.25f * Mathf.Sin(3f * ph) + 0.12f * Mathf.Sin(5f * ph);
            d[i] = s * 0.3f * (env != null ? env(t) : 1f);
        }
        var c = AudioClip.Create(name, n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    public static AudioClip Wail()
    { return Make("wail", 6f, t => 600f + 600f * Mathf.Pow(Mathf.Sin(Mathf.PI * t / 6f), 2f)); }

    public static AudioClip Yelp()
    { return Make("yelp", 1.2f, t => 650f + 650f * Mathf.Pow(Mathf.Sin(Mathf.PI * t / 0.3f), 2f)); }

    public static AudioClip HiLo()
    { return Make("hilo", 1f, t => (Mathf.FloorToInt(t / 0.5f) % 2 == 0) ? 960f : 770f); }

    // Кряк: короткий двойной всплеск
    public static AudioClip Kryak()
    {
        float len = 0.55f;
        return Make("kryak", len, t => 420f + 900f * ((t * 3.6f) % 1f),
            t => Mathf.Clamp01(t / 0.01f) * Mathf.Clamp01((len - t) / 0.08f));
    }

    // AIR-HORN: два тона одновременно (целые частоты, цикл без щелчка)
    public static AudioClip AirHorn()
    {
        int n = SR; var d = new float[n];
        float[] fs = { 370f, 466f };
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SR, s = 0f;
            foreach (float f in fs)
                s += Mathf.Sin(2f * Mathf.PI * f * t) + 0.5f * Mathf.Sin(4f * Mathf.PI * f * t) + 0.3f * Mathf.Sin(6f * Mathf.PI * f * t);
            d[i] = s * 0.2f;
        }
        var c = AudioClip.Create("airhorn", n, 1, SR, false);
        c.SetData(d, 0);
        return c;
    }

    // Щелчок кнопки жезла
    public static AudioClip Click() { return Make("click", 0.05f, t => 1600f, t => Mathf.Exp(-t * 90f)); }

    // Двигатель стритрейсера (тон меняется через pitch)
    public static AudioClip Engine() { return Make("engine", 1f, t => 90f); }

    // MANUAL: ровный тон, высота меняется через AudioSource.pitch
    public static AudioClip ManualTone() { return Make("manual", 1f, t => 600f); }
}
