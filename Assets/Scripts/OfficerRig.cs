using System;
using System.Collections.Generic;
using UnityEngine;

// Анимация инспектора на примитивах: ходьба, дыхание, жесты жезлом.
// Руки считаются двухзвенной обратной кинематикой (плечо, локоть, кисть),
// поэтому движения плавные и жезл всегда продолжает линию предплечья.
// Позы заданы точками кисти в координатах инспектора (x вправо, y вверх, z вперёд).
public class OfficerRig : MonoBehaviour
{
    public static OfficerRig Instance;

    public Transform legL, legR, shoulderL, elbowL, shoulderR, elbowR, head, torso;
    public Baton baton;

    public bool Equipped { get; private set; }
    public bool Locked { get { return queue.Count > 0 || Time.time < lockUntil; } }

    const float L1 = .34f, L2 = .30f;                                   // плечо и предплечье
    static readonly Vector3 SHR = new Vector3(.27f, 1.5f, 0f), SHL = new Vector3(-.27f, 1.5f, 0f);

    // ---- позы правой руки (кисть, направление локтя) ----
    static readonly Vector3 HAND_HANG = new Vector3(.30f, .88f, .03f), POLE_HANG = new Vector3(.3f, -.2f, -1f);
    static readonly Vector3 HAND_READY = new Vector3(.24f, 1.18f, .34f), POLE_READY = new Vector3(.5f, -.7f, -.3f);
    static readonly Vector3 HAND_BELT = new Vector3(.30f, .96f, .05f), POLE_BELT = new Vector3(.7f, -.5f, -.3f);
    static readonly Vector3 HAND_SALUTE = new Vector3(.12f, 1.78f, .16f), POLE_SALUTE = new Vector3(.9f, -.3f, -.1f);
    static readonly Vector3 POLE_POINT = new Vector3(.3f, -1f, 0f);

    class Step { public Vector3 hand, pole; public float time, hold; public Action onEnter; }
    readonly List<Step> queue = new List<Step>();
    bool started, turning, hasLook;
    float stepT, lockUntil, phase, headYaw;
    Vector3 handCur, poleCur, handFrom, poleFrom, turnTarget, lookPos;
    CharacterController cc;

    void Awake()
    {
        Instance = this;
        cc = GetComponent<CharacterController>();
        handCur = HAND_HANG; poleCur = POLE_HANG;
        if (baton) baton.gameObject.SetActive(false);
    }

    // ---------------- жесты ----------------
    void Add(Vector3 hand, Vector3 pole, float time, float hold, Action onEnter)
    { queue.Add(new Step { hand = hand, pole = pole, time = time, hold = hold, onEnter = onEnter }); }

    public void Equip()
    {
        if (Equipped || Locked) return;
        Add(HAND_BELT, POLE_BELT, .35f, .1f, null);
        Add(HAND_READY, POLE_READY, .45f, .1f, () => { baton.gameObject.SetActive(true); Equipped = true; baton.Click(); });
    }

    public void Holster()
    {
        if (!Equipped || Locked) return;
        Add(HAND_BELT, POLE_BELT, .4f, .15f, null);
        Add(HAND_BELT, POLE_BELT, .01f, 0f, () => { baton.TurnOff(); baton.gameObject.SetActive(false); Equipped = false; });
    }

    // Показать жезлом на машину, затем на обочину; onPointed вызывается при указании на обочину.
    public void PointAt(Vector3 target, Vector3 curbWorldDir, Action onPointed)
    {
        if (!Equipped || Locked) return;
        Vector3 fl = target - transform.position; fl.y = 0;
        float side = 1f;
        if (fl.sqrMagnitude > .01f)
        {
            Vector3 loc = Quaternion.Inverse(Quaternion.LookRotation(fl)) * curbWorldDir;
            side = loc.x >= 0f ? 1f : -1f;                         // в какую сторону от инспектора обочина
        }
        Add(HAND_READY + new Vector3(0, .1f, .05f), POLE_READY, .25f, 0f, () => { turning = true; turnTarget = target; hasLook = true; lookPos = target; });
        Add(SHR + new Vector3(0, .04f, 1f).normalized * .62f, POLE_POINT, .4f, .9f, null);          // жезл на машину
        Add(SHR + new Vector3(side * .85f, .05f, .45f).normalized * .62f, new Vector3(0, -1f, -.3f), .55f, .9f, onPointed); // на обочину
        Add(HAND_READY, POLE_READY, .5f, 0f, () => { turning = false; hasLook = false; });
    }

    // «Проезжайте»: плавные взмахи предплечьем
    public void WaveThrough()
    {
        if (!Equipped || Locked) return;
        Vector3 a = new Vector3(.62f, 1.40f, .30f), b = new Vector3(.34f, 1.38f, .55f), pole = new Vector3(.5f, -1f, -.2f);
        Add(a, pole, .4f, 0f, null);
        for (int i = 0; i < 3; i++) { Add(b, pole, .3f, 0f, null); Add(a, pole, .3f, 0f, null); }
        Add(HAND_READY, POLE_READY, .5f, 0f, null);
    }

    // Приветствие: рука к козырьку фуражки
    public void Salute()
    {
        if (Locked) return;
        Add(HAND_SALUTE, POLE_SALUTE, .5f, 1.0f, null);
        Add(Equipped ? HAND_READY : HAND_HANG, Equipped ? POLE_READY : POLE_HANG, .45f, 0f, null);
    }

    // ---------------- кадр ----------------
    void Update()
    {
        float dt = Time.deltaTime;

        if (turning)
        {
            Vector3 d = turnTarget - transform.position; d.y = 0;
            if (d.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(d), 240f * dt);
        }

        // ходьба: ноги, раскачка рук
        Vector3 v = cc ? cc.velocity : Vector3.zero; v.y = 0;
        float speed = v.magnitude;
        phase += speed * 2.6f * dt;
        float amp = Mathf.Clamp01(speed / 3f);
        float sw = Mathf.Sin(phase);
        if (legL) legL.localRotation = Quaternion.Euler(sw * 38f * amp, 0, 0);
        if (legR) legR.localRotation = Quaternion.Euler(-sw * 38f * amp, 0, 0);
        if (torso) torso.localScale = new Vector3(.46f, .58f * (1f + Mathf.Sin(Time.time * 1.3f) * .012f), .26f);   // дыхание

        // голова поворачивается к цели
        float yaw = 0f;
        if (hasLook)
        {
            Vector3 l = transform.InverseTransformPoint(lookPos);
            yaw = Mathf.Clamp(Mathf.Atan2(l.x, l.z) * Mathf.Rad2Deg, -65f, 65f);
        }
        headYaw = Mathf.Lerp(headYaw, yaw, 8f * dt);
        if (head) head.localRotation = Quaternion.Euler(0, headYaw, 0);

        // левая рука свободна
        Vector3 lh = SHL + new Vector3(-.03f, -.62f, -sw * .22f * amp + .02f);
        Solve(shoulderL, elbowL, transform.TransformPoint(lh), transform.TransformDirection(new Vector3(-.3f, -.2f, -1f)));

        // правая рука: очередь жестов или поза покоя
        Vector3 restHand, restPole;
        if (Equipped) { restHand = HAND_READY + new Vector3(0, Mathf.Sin(Time.time * 1.3f) * .005f, 0); restPole = POLE_READY; }
        else { restHand = HAND_HANG + new Vector3(0, 0, sw * .22f * amp); restPole = POLE_HANG; }

        if (queue.Count > 0)
        {
            var s = queue[0];
            if (!started)
            {
                started = true; stepT = 0f; handFrom = handCur; poleFrom = poleCur;
                if (s.onEnter != null) s.onEnter();
            }
            stepT += dt;
            float k = s.time > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(stepT / s.time)) : 1f;
            handCur = Vector3.Lerp(handFrom, s.hand, k);
            poleCur = Vector3.Lerp(poleFrom, s.pole, k);
            if (stepT >= s.time + s.hold)
            {
                queue.RemoveAt(0); started = false;
                if (queue.Count == 0) lockUntil = Time.time + .25f;
            }
        }
        else
        {
            handCur = Vector3.Lerp(handCur, restHand, 6f * dt);
            poleCur = Vector3.Lerp(poleCur, restPole, 6f * dt);
        }
        Solve(shoulderR, elbowR, transform.TransformPoint(handCur), transform.TransformDirection(poleCur));
    }

    // Двухзвенная обратная кинематика: плечо и локоть тянутся к точке target (мировые координаты)
    static void Solve(Transform sh, Transform el, Vector3 target, Vector3 poleDir)
    {
        if (!sh || !el) return;
        Vector3 s = sh.position, to = target - s;
        float d = Mathf.Clamp(to.magnitude, Mathf.Abs(L1 - L2) * 1.001f, (L1 + L2) * .999f);
        Vector3 dir = to.normalized;
        target = s + dir * d;

        float cosA = Mathf.Clamp((L1 * L1 + d * d - L2 * L2) / (2f * L1 * d), -1f, 1f);
        float sinA = Mathf.Sqrt(1f - cosA * cosA);
        Vector3 perp = poleDir - Vector3.Dot(poleDir, dir) * dir;
        if (perp.sqrMagnitude < 1e-4f) perp = Vector3.Cross(dir, Vector3.up);
        perp.Normalize();

        Vector3 elbowPos = s + dir * (L1 * cosA) + perp * (L1 * sinA);
        sh.rotation = Quaternion.FromToRotation(Vector3.down, elbowPos - s);
        el.rotation = Quaternion.FromToRotation(Vector3.down, target - elbowPos);
    }
}
