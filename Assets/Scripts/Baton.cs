using UnityEngine;

// Жезл регулировщика: чёрно-белые полосы, красная светодиодная подсветка (включается и выключается).
public class Baton : MonoBehaviour
{
    public Renderer[] glow;      // линзы, которые светятся
    public Light glowLight;      // красный свет вокруг жезла
    public bool On { get; private set; }

    AudioSource src;
    AudioClip clk;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.playOnAwake = false; src.spatialBlend = .5f;
        clk = SirenSynth.Click();
        Apply();
    }

    public void Toggle() { On = !On; Apply(); src.PlayOneShot(clk, .8f); }
    public void TurnOff() { On = false; Apply(); }
    public void Click() { if (src) src.PlayOneShot(clk, .5f); }

    void Apply()
    {
        foreach (var r in glow)
        {
            if (!r) continue;
            r.material.EnableKeyword("_EMISSION");
            r.material.SetColor("_EmissionColor", On ? new Color(1f, .05f, .05f) * 4f : Color.black);
        }
        if (glowLight) glowLight.enabled = On;
    }
}
