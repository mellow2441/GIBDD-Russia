using UnityEngine;

// Один светодиодный модуль: линза с Emission + необязательный источник света.
[System.Serializable]
public class LedUnit
{
    public Renderer[] renderers;
    public Light light;
    public Color color = Color.red;
    [HideInInspector] public float cur = -1f;

    public void Set(float v, float lightIntensity = 3f, bool force = false)
    {
        if (!force && Mathf.Approximately(cur, v)) return;
        cur = v;
        if (renderers != null)
            foreach (var r in renderers)
            {
                if (!r) continue;
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", color * (v * 3f));
            }
        if (light)
        {
            light.enabled = v > 0.05f;
            light.intensity = v * lightIntensity;
            light.color = color;
        }
    }
}
