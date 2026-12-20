using System.Collections.Generic;
using UnityEngine;

// Ночью машин и людей становится меньше. С 23:00 до 05:00 комендантский час:
// на улице почти пусто, у части людей и водителей нет пропуска. С 22:00 до 05:00 выезжают стритрейсеры.
public class CurfewManager : MonoBehaviour
{
    public static bool Active;
    public float curfewStart = 23f, curfewEnd = 5f;
    public InteractionUI ui;
    public Transform player;

    readonly List<TrafficCar> cars = new List<TrafficCar>(), racers = new List<TrafficCar>();
    readonly List<Pedestrian> peds = new List<Pedestrian>();
    bool prev;
    float next;

    void Start()
    {
        foreach (var c in FindObjectsOfType<TrafficCar>(true)) (c.racer ? racers : cars).Add(c);
        peds.AddRange(FindObjectsOfType<Pedestrian>(true));
        Active = false; prev = false;
    }

    void OnDestroy() { Active = false; }

    void Update()
    {
        float h = DayNight.Hour;
        bool a = h >= curfewStart || h < curfewEnd;
        if (a != prev)
        {
            prev = a; Active = a;
            if (ui) ui.Say("Диспетчер", a
                ? "Комендантский час с 23:00 до 05:00. Гражданам без пропуска находиться на улице запрещено."
                : "Комендантский час окончен.");
            RefreshBreach();
        }

        if (Time.time < next) return;
        next = Time.time + (Active ? .7f : 1.5f);
        Balance(h);
    }

    void RefreshBreach()
    {
        foreach (var c in cars) if (c && c.gameObject.activeSelf) c.SetBreach(Active && Random.value < .2f);
        foreach (var p in peds) if (p && p.gameObject.activeSelf) p.SetBreach(Active && Random.value < .35f);
    }

    static float CarFraction(float h)
    {
        if (h >= 23f || h < 5f) return .12f;
        if (h < 6f) return .3f;
        if (h < 20f) return 1f;
        if (h < 22f) return .6f;
        return .35f;
    }

    static float PedFraction(float h)
    {
        if (h >= 23f || h < 5f) return .08f;
        if (h < 6f) return .25f;
        if (h < 20f) return 1f;
        if (h < 22f) return .5f;
        return .25f;
    }

    void Balance(float h)
    {
        Vector3 pp = player ? player.position : Vector3.zero;

        // машины
        int total = 0, act = 0;
        foreach (var c in cars) { if (!c) continue; total++; if (c.gameObject.activeSelf) act++; }
        int target = Mathf.RoundToInt(total * CarFraction(h));
        for (int m = 0; m < 2 && act > target; m++)
        {
            var c = PickCar(true, pp);
            if (c == null) break;
            c.gameObject.SetActive(false); act--;
        }
        for (int m = 0; m < 2 && act < target; m++)
        {
            var c = PickCar(false, pp);
            if (c == null) break;
            c.gameObject.SetActive(true); c.Respawn(pp);
            c.SetBreach(Active && Random.value < .2f); act++;
        }

        // пешеходы
        total = 0; act = 0;
        foreach (var p in peds) { if (!p) continue; total++; if (p.gameObject.activeSelf) act++; }
        target = Mathf.RoundToInt(total * PedFraction(h));
        for (int m = 0; m < 2 && act > target; m++)
        {
            var p = PickPed(true, pp);
            if (p == null) break;
            p.gameObject.SetActive(false); act--;
        }
        for (int m = 0; m < 2 && act < target; m++)
        {
            var p = PickPed(false, pp);
            if (p == null) break;
            p.gameObject.SetActive(true); p.SetBreach(Active && Random.value < .35f); act++;
        }

        // стритрейсеры ночью
        bool night = h >= 22f || h < 5f;
        foreach (var r in racers)
        {
            if (!r) continue;
            if (night && !r.gameObject.activeSelf) { r.gameObject.SetActive(true); r.Respawn(pp); r.SetBreach(Active); }
            else if (!night && r.gameObject.activeSelf && !r.IsStopped) r.gameObject.SetActive(false);
        }
    }

    TrafficCar PickCar(bool active, Vector3 pp)
    {
        int n = cars.Count; if (n == 0) return null;
        int s = Random.Range(0, n);
        for (int k = 0; k < n; k++)
        {
            var c = cars[(s + k) % n];
            if (!c || c.gameObject.activeSelf != active) continue;
            if (active && (c.IsStopped || Vector3.Distance(c.transform.position, pp) < 30f)) continue;
            return c;
        }
        return null;
    }

    Pedestrian PickPed(bool active, Vector3 pp)
    {
        int n = peds.Count; if (n == 0) return null;
        int s = Random.Range(0, n);
        for (int k = 0; k < n; k++)
        {
            var p = peds[(s + k) % n];
            if (!p || p.gameObject.activeSelf != active) continue;
            if (active && (p.IsStopped || Vector3.Distance(p.transform.position, pp) < 25f)) continue;
            return p;
        }
        return null;
    }
}
