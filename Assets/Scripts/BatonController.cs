using UnityEngine;

// Управление жезлом: достать/убрать, свет жезла, остановить машину, «проезжайте».
// Ночью водители замечают жезл только с включённой подсветкой.
public class BatonController : MonoBehaviour
{
    public OfficerRig rig;
    public InteractionUI ui;
    public StopController stop;
    public float range = 75f, minRange = 10f;

    public void ToggleEquip()
    {
        if (rig.Locked) return;
        if (rig.Equipped) rig.Holster(); else rig.Equip();
    }

    public void ToggleLight()
    {
        if (!rig.Equipped) { Msg("Сначала достаньте жезл."); return; }
        rig.baton.Toggle();
        Msg(rig.baton.On ? "Подсветка жезла включена." : "Подсветка жезла выключена.");
    }

    public void WaveThrough()
    {
        if (!NeedBaton()) return;
        rig.WaveThrough();
    }

    public void StopVehicle()
    {
        if (!NeedBaton() || rig.Locked) return;
        var car = FindApproaching();
        if (car == null) { Msg("Нет приближающихся машин."); return; }

        bool seen = !DayNight.IsNight || rig.baton.On;           // ночью без света жезл не виден
        Vector3 curb = Vector3.Cross(Vector3.up, car.transform.forward);   // обочина справа от водителя
        rig.PointAt(car.transform.position, curb, () =>
        {
            if (!car) return;
            if (!seen) { Msg("Водитель не заметил жезл без подсветки."); return; }
            car.PullOver(transform);
            if (stop) stop.SetCurrent(car);
            Msg("Требование остановиться подано.");
        });
    }

    bool NeedBaton()
    {
        if (rig.Equipped) return true;
        Msg("Сначала достаньте жезл.");
        return false;
    }

    // Ближайшая машина впереди, которая едет на инспектора
    TrafficCar FindApproaching()
    {
        Vector3 fwd = transform.forward;
        TrafficCar best = null; float bd = float.MaxValue;
        foreach (var c in TrafficCar.All)
        {
            if (!c || c.IsStopped) continue;
            Vector3 to = c.transform.position - transform.position; to.y = 0;
            float d = to.magnitude;
            if (d < minRange || d > range) continue;
            if (Vector3.Dot(to.normalized, fwd) < .6f) continue;                 // впереди
            if (Vector3.Dot(c.transform.forward, -fwd) < .3f) continue;          // приближается
            if (d < bd) { bd = d; best = c; }
        }
        return best;
    }

    void Msg(string s) { if (ui) ui.Say("Жезл", s); }
}
