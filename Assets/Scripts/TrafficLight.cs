using System.Collections.Generic;
using UnityEngine;

// Светофор: зелёный -> жёлтый -> красный. Машины притормаживают перед стоп-линией.
// Нарушители (Violation.RedLight) красный игнорируют: их и нужно ловить.
public class TrafficLight : MonoBehaviour
{
    public static readonly List<TrafficLight> All = new List<TrafficLight>();

    public Renderer lamp;
    public Transform stopPoint;
    public Vector3 approachDir = Vector3.forward;   // куда едет поток, который он регулирует
    public float green = 12f, yellow = 3f, offset = 0f;

    public enum State { Green, Yellow, Red }
    State shown = (State)(-1);

    public State Current
    {
        get
        {
            float cycle = 2f * (green + yellow);        // красный = зелёный + жёлтый
            float t = (Time.time + offset) % cycle;
            if (t < green) return State.Green;
            if (t < green + yellow) return State.Yellow;
            return State.Red;
        }
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        var s = Current;
        if (s == shown) return;
        shown = s;
        Color c = s == State.Green ? Color.green : (s == State.Yellow ? Color.yellow : Color.red);
        if (lamp)
        {
            lamp.material.color = c * 0.6f;
            lamp.material.EnableKeyword("_EMISSION");
            lamp.material.SetColor("_EmissionColor", c * 2f);
        }
    }

    // Коэффициент скорости 0..1 для машины перед светофорами
    public static float Factor(Transform car, Profile p)
    {
        float f = 1f;
        foreach (var l in All)
        {
            var s = l.Current;
            if (s == State.Green) continue;
            if (p != null && p.violation == Violation.RedLight) continue;   // нарушитель не тормозит
            if (Vector3.Dot(car.forward, l.approachDir.normalized) < 0.8f) continue;

            Vector3 to = l.stopPoint.position - car.position; to.y = 0f;
            float ahead = Vector3.Dot(to, car.forward);
            float lateral = Mathf.Abs(Vector3.Dot(to, car.right));
            if (lateral > 7f || ahead < 0.5f || ahead > 30f) continue;
            if (s == State.Yellow && ahead < 4f) continue;                 // успеваем проехать

            f = Mathf.Min(f, Mathf.Clamp01((ahead - 2f) / 8f));
        }
        return f;
    }
}
