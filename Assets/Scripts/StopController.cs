using UnityEngine;

// «Остановить», подсказки наблюдения и автоматическое открытие диалога.
public class StopController : MonoBehaviour
{
    public Transform playerCar, officer;
    public SGU sgu;
    public InteractionUI ui;
    public float range = 45f;
    public float talkDistance = 7f;

    IStoppable current, lastHint;
    PlayerCar pc;
    float nextScan;

    void Start() { if (playerCar) pc = playerCar.GetComponent<PlayerCar>(); }

    public IStoppable FindTarget()
    {
        Vector3 o = playerCar.position + Vector3.up * 0.8f;
        var hits = Physics.SphereCastAll(o, 1.2f, playerCar.forward, range, ~0, QueryTriggerInteraction.Ignore);
        IStoppable best = null; float bd = float.MaxValue;
        foreach (var h in hits)
        {
            var s = h.collider.GetComponentInParent<IStoppable>();
            if (s == null) continue;
            if (h.distance < bd) { bd = h.distance; best = s; }
        }
        return best;
    }

    public void OnStopPressed()
    {
        if (!sgu.LightsOn) { ui.Say("Система", "Включите проблесковые маячки."); return; }
        var s = FindTarget();
        if (s == null) { ui.Say("Система", "Цель не найдена."); return; }
        if (s.IsStopped) return;
        current = s;
        s.PullOver(playerCar);
        ui.Say("Громкоговоритель", s.IsCar
            ? "Водитель, прижмитесь вправо и остановитесь!"
            : "Гражданин, остановитесь!");
    }

    void Update()
    {
        if (!ui) return;
        bool onFoot = officer && officer.gameObject.activeInHierarchy;

        // наблюдение: что инспектор замечает у машины впереди
        if (!onFoot && pc && pc.enabled && Time.time > nextScan)
        {
            nextScan = Time.time + .5f;
            var t = FindTarget();
            if (t != null && t != lastHint)
            {
                var mb = t as MonoBehaviour;
                if (mb && Vector3.Distance(playerCar.position, mb.transform.position) < 22f)
                {
                    string h = t.Hint;
                    if (!string.IsNullOrEmpty(h)) { ui.Say("Наблюдение", h); lastHint = t; }
                }
            }
        }

        if (ui.IsOpen) return;
        Transform who = onFoot ? officer : playerCar;

        if (current != null)
        {
            var mb = (MonoBehaviour)current;
            if (!mb) { current = null; return; }
            if (current.IsStopped && Vector3.Distance(who.position, mb.transform.position) < talkDistance)
                ui.Open(current);
        }
        else if (onFoot)
        {
            // припаркованная машина рядом
            foreach (var p in ParkedCar.All)
                if (!p.Handled && Vector3.Distance(officer.position, p.transform.position) < 4f)
                { current = p; ui.Open(p); break; }
        }
    }

    public void SetCurrent(IStoppable s) { current = s; }
    public void Clear() { current = null; }
}
