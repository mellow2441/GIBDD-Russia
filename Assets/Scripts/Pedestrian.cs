using UnityEngine;

// Пешеход идёт по маршруту (точкам на тротуаре). Без NavMesh, работает сразу.
public class Pedestrian : MonoBehaviour, IStoppable
{
    public Transform[] route;
    public int startIndex;
    public float walkSpeed = 1.4f;

    int idx;
    bool stopped, fleeing, inited;
    Vector3 fleeDir;
    Profile profile;

    public Profile Profile { get { Init(); return profile; } }
    public bool IsStopped { get { return stopped; } }
    public bool IsCar { get { return false; } }
    public bool Unattended { get { return false; } }
    public float SpeedKmh { get { return stopped ? 0f : (fleeing ? 5.5f : walkSpeed) * 3.6f; } }

    public string Hint
    {
        get
        {
            if (Profile.violation == Violation.Drunk) return "Гражданин шатается, возможно нетрезв";
            if (CurfewManager.Active) return "Гражданин на улице в комендантский час";
            return "";
        }
    }

    void Init()
    {
        if (inited) return;
        inited = true;
        profile = Profile.Generate();
        if (profile.violation != Violation.Drunk) profile.violation = Violation.None;
    }

    void Start()
    {
        Init();
        if (route != null && route.Length > 0) idx = startIndex % route.Length;
    }

    void Update()
    {
        if (stopped) return;
        float dt = Time.deltaTime;

        if (fleeing) { transform.position += fleeDir * 5.5f * dt; return; }
        if (route == null || route.Length == 0) return;

        Vector3 d = route[idx].position - transform.position; d.y = 0;
        if (d.magnitude < 0.6f) { idx = (idx + 1) % route.Length; return; }
        d.Normalize();
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), 6f * dt);
        transform.position += d * walkSpeed * dt;
    }

    public void SetBreach(bool b) { Profile.curfewBreach = b; }

    public void PullOver(Transform officer)
    {
        stopped = true;
        Vector3 d = officer.position - transform.position; d.y = 0;
        if (d != Vector3.zero) transform.rotation = Quaternion.LookRotation(d);
    }

    public void Release() { stopped = false; }

    public void Flee()
    {
        stopped = false; fleeing = true;
        var cam = Camera.main;
        Vector3 from = cam ? cam.transform.position : transform.position - transform.forward;
        fleeDir = transform.position - from; fleeDir.y = 0; fleeDir.Normalize();
        transform.rotation = Quaternion.LookRotation(fleeDir);
        Destroy(gameObject, 8f);
    }
}
