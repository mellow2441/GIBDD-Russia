using System.Collections.Generic;
using UnityEngine;

// Машина-NPC. Едет по кругу (waypoints) или по графу дорог (RoadNode).
// Поведение нарушителей: скорость, красный, телефон (виляет), выезд на встречную через сплошную,
// без фар, тонировка, стритрейсер (ночью, очень быстро, без оглядки на светофоры).
public class TrafficCar : MonoBehaviour, IStoppable
{
    public Transform[] waypoints;
    public float speed = 0f;
    public int startIndex = -1;
    public RoadNode fromNode, toNode;
    public float laneOffset = 3f;
    public bool racer;

    public static readonly List<TrafficCar> All = new List<TrafficCar>();
    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    enum S { Drive, Pull, Stopped, Flee }
    S state = S.Drive;
    int wp;
    Vector3 pullTarget, lastPos;
    Profile profile;
    float kmh, curLane, overtakeUntil, nextOvertake, wobPhase;
    bool inited;
    CarLamps lamps;

    public Profile Profile { get { Init(); return profile; } }
    public bool IsStopped { get { return state == S.Stopped; } }
    public bool IsCar { get { return true; } }
    public bool Unattended { get { return false; } }
    public float SpeedKmh { get { return kmh; } }
    bool Graph { get { return toNode != null; } }

    public string Hint
    {
        get
        {
            switch (Profile.violation)
            {
                case Violation.Phone: return "Водитель разговаривает по телефону";
                case Violation.Tint: return "Стёкла сильно затонированы";
                case Violation.SolidLine: return curLane < 0f ? "Выезд на встречную через сплошную!" : "";
                case Violation.NoHeadlights: return DayNight.IsNight ? "Едет без света фар" : "";
                case Violation.Racing: return kmh > 90f ? "Опасное вождение, гоночный стиль" : "";
                case Violation.Drunk: return "Машину водит из стороны в сторону";
            }
            return "";
        }
    }

    void Init()
    {
        if (inited) return;
        inited = true;
        profile = Profile.Generate();
        wobPhase = Random.value * 6.28f;
        curLane = laneOffset;

        if (racer) { profile.violation = Violation.Racing; speed = Random.Range(28f, 36f); }
        else if (speed <= 0f) speed = Random.Range(8f, 12f);                          // 29-43 км/ч
        if (profile.violation == Violation.Speeding) speed = Random.Range(19f, 24f);  // 68-86 км/ч

        lamps = GetComponent<CarLamps>();
        if (lamps && profile.violation == Violation.NoHeadlights) lamps.frontEnabled = false;

        if (profile.violation == Violation.Tint)
        {
            var cab = transform.Find("Cabin");
            if (cab) { var r = cab.GetComponent<Renderer>(); if (r) r.material.color = new Color(.01f, .01f, .015f); }
        }
    }

    void Start()
    {
        Init();
        if (!Graph && waypoints != null && waypoints.Length > 0)
            wp = startIndex >= 0 ? startIndex % waypoints.Length : Random.Range(0, waypoints.Length);
        lastPos = transform.position;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        bool route = Graph || (waypoints != null && waypoints.Length > 0);
        if (route)
        {
            switch (state)
            {
                case S.Drive:
                    float want = Time.time < overtakeUntil ? -laneOffset : laneOffset;
                    curLane = Mathf.MoveTowards(curLane, want, 4f * dt);
                    Follow(speed, !racer, true);
                    break;
                case S.Flee: Follow(speed * 1.8f, false, false); break;
                case S.Pull:
                    Move(pullTarget, 4f, true);
                    if ((transform.position - pullTarget).sqrMagnitude < 2f) state = S.Stopped;
                    break;
            }
        }
        if (dt > 0f) kmh = Mathf.Lerp(kmh, (transform.position - lastPos).magnitude / dt * 3.6f, 0.2f);
        lastPos = transform.position;
    }

    void Follow(float v, bool lights, bool brake)
    {
        if (lights) v *= TrafficLight.Factor(transform, Profile);

        if (Graph)
        {
            Vector3 target = LaneTarget(fromNode, toNode);
            Move(target, v, brake);
            Vector3 d = target - transform.position; d.y = 0;
            if (d.magnitude < 4f) Advance();
            return;
        }
        Move(waypoints[wp].position, v, brake);
        Vector3 dd = waypoints[wp].position - transform.position; dd.y = 0;
        if (dd.magnitude < 3f) wp = (wp + 1) % waypoints.Length;
    }

    Vector3 LaneTarget(RoadNode a, RoadNode b)
    {
        Vector3 dir = b.transform.position - a.transform.position; dir.y = 0; dir.Normalize();
        float lane = curLane;
        var v = Profile.violation;
        float amp = v == Violation.Drunk ? 1.3f : (v == Violation.Phone ? .5f : 0f);   // виляет по полосе
        if (amp > 0f && state == S.Drive) lane += Mathf.Sin(Time.time * 1.6f + wobPhase) * amp;
        return b.transform.position + Vector3.Cross(Vector3.up, dir) * lane;
    }

    void Advance()
    {
        var opts = new List<RoadNode>();
        foreach (var n in toNode.links) if (n != fromNode) opts.Add(n);
        RoadNode next = opts.Count > 0 ? opts[Random.Range(0, opts.Count)] : fromNode;
        fromNode = toNode; toNode = next;
    }

    void Move(Vector3 target, float v, bool brake)
    {
        Vector3 d = target - transform.position; d.y = 0;
        if (d.sqrMagnitude < 0.01f) return;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 90f * Time.deltaTime);

        if (brake)
        {
            Vector3 origin = transform.position + Vector3.up * 0.8f + transform.forward * 2.6f;
            RaycastHit h;
            if (Physics.Raycast(origin, transform.forward, out h, 9f))
            {
                v *= Mathf.Clamp01((h.distance - 2f) / 6f);
                // нарушитель решает обогнать, выехав на встречную через сплошную
                if (Profile.violation == Violation.SolidLine && state == S.Drive && Time.time > nextOvertake)
                { overtakeUntil = Time.time + 4f; nextOvertake = Time.time + 14f; }
            }
        }
        transform.position += transform.forward * v * Time.deltaTime;
    }

    // Новое место на дорожной сети (используется при возврате машины на улицу)
    public void Respawn(Vector3 avoid)
    {
        var nodes = RoadNode.All;
        if (nodes.Count == 0) return;
        for (int k = 0; k < 25; k++)
        {
            var a = nodes[Random.Range(0, nodes.Count)];
            if (a.links.Count == 0) continue;
            var b = a.links[Random.Range(0, a.links.Count)];
            Vector3 dir = b.transform.position - a.transform.position; dir.y = 0; dir.Normalize();
            Vector3 pos = Vector3.Lerp(a.transform.position, b.transform.position, Random.Range(.25f, .75f))
                          + Vector3.Cross(Vector3.up, dir) * laneOffset;
            pos.y = .2f;
            if (Vector3.Distance(pos, avoid) < 40f) continue;
            transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            fromNode = a; toNode = b; state = S.Drive; curLane = laneOffset; kmh = 0f; lastPos = pos;
            return;
        }
    }

    public void SetBreach(bool b) { Profile.curfewBreach = b; }

    public void PullOver(Transform officer)
    {
        if (state == S.Stopped || state == S.Pull) return;
        if (racer && Random.value < .5f) { Flee(); return; }       // половина стритрейсеров уходит от погони
        pullTarget = transform.position + transform.forward * 12f + transform.right * 3.2f;
        state = S.Pull;
    }

    public void Release() { state = S.Drive; curLane = laneOffset; }

    public void Flee() { state = S.Flee; Destroy(gameObject, 25f); }
}
