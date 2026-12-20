using UnityEngine;

// Режимы света балки «Ермак» (по описанию производителя «Элина»)
public enum BarMode
{
    Off,
    Front180,    // только вперёд 180°
    Rear180,     // только назад 180°
    Wave2Hz,     // бегущая волна 2 Гц
    Wave3Hz,     // бегущая волна 3 Гц
    HotKey,      // диагональное поочерёдное включение секторов 2 Гц
    FrontRear,   // поочерёдно 180° вперёд / 180° назад
    Presence     // эффект присутствия
}

public enum ToneType { Off, Wail, HiLo, Yelp }

// СГУ «Ермак»: светодиодная балка + сирены WAIL / HI-LO / YELP, AIR-HORN, MANUAL, речь, кряк.
// Заменяет прежний SGU.cs. Проблеска фар нет.
public class SGU : MonoBehaviour
{
    // Один светодиодный модуль балки. Сегменты расставляются слева направо.
    [System.Serializable]
    public class BarSegment
    {
        public Renderer[] renderers;     // линза с материалом Emission
        public Light light;              // по желанию (держите их немного, для мобильных)
        public Color color = Color.red;
        [HideInInspector] public float cur = -1f;
    }

    [Header("Балка (слева направо)")]
    public BarSegment[] front;
    public BarSegment[] rear;
    public float lightIntensity = 3f;

    [Header("Другие виды мигалок (находятся сами среди дочерних объектов)")]
    public FlasherDevice[] devices;

    [Header("Звук (пусто = синтезируется само)")]
    public AudioSource siren, hornSource, kryakSource;
    public AudioClip wailClip, hiloClip, yelpClip, airHornClip, manualClip, kryakClip, megaphoneClip;

    public BarMode LightMode { get; private set; }
    public ToneType Tone { get; private set; }
    public bool LightsOn { get { return LightMode != BarMode.Off; } }

    // "Горячая клавиша": включает только сирену WAIL, мигалки не трогает
    bool hotOn;
    public bool Hot { get { return hotOn && Tone == ToneType.Wail; } }

    public static readonly string[] BarNames =
    {
        "выкл", "только вперёд 180°", "только назад 180°", "бегущая волна 2 Гц",
        "бегущая волна 3 Гц", "горячая клавиша", "вперёд / назад", "эффект присутствия"
    };
    public static readonly string[] ToneNames = { "выкл", "WAIL", "HI-LO", "YELP" };

    BarMode last = BarMode.Front180;
    bool horn, manual, kryakHeld, dirty;
    float manualPitch = 1f;

    void Awake()
    {
        if (front == null) front = new BarSegment[0];
        if (devices == null || devices.Length == 0) devices = GetComponentsInChildren<FlasherDevice>(true);
        if (rear == null) rear = new BarSegment[0];
        if (!siren) siren = gameObject.AddComponent<AudioSource>();
        if (!hornSource) hornSource = gameObject.AddComponent<AudioSource>();
        if (!kryakSource) kryakSource = gameObject.AddComponent<AudioSource>();
        foreach (var s in new[] { siren, hornSource, kryakSource })
        { s.playOnAwake = false; s.spatialBlend = 0.4f; s.maxDistance = 120f; }
        siren.loop = true; hornSource.loop = true; kryakSource.loop = false;

        if (!wailClip) wailClip = SirenSynth.Wail();
        if (!hiloClip) hiloClip = SirenSynth.HiLo();
        if (!yelpClip) yelpClip = SirenSynth.Yelp();
        if (!airHornClip) airHornClip = SirenSynth.AirHorn();
        if (!manualClip) manualClip = SirenSynth.ManualTone();
        if (!kryakClip) kryakClip = SirenSynth.Kryak();
        ClearAll();
    }

    // ---------- свет ----------
    public void ToggleLights()
    {
        if (LightsOn) { last = LightMode; SetBar(BarMode.Off); }
        else SetBar(last);
    }

    public void NextLight() { int n = (int)LightMode + 1; if (n > 7) n = 1; SetBar((BarMode)n); }
    public void PrevLight() { int n = (int)LightMode - 1; if (n < 1) n = 7; SetBar((BarMode)n); }

    void SetBar(BarMode m)
    {
        LightMode = m;
        if (m == BarMode.Off) ClearAll(); else last = m;
    }

    // ---------- сирена ----------
    // Короткое нажатие MANUAL: WAIL -> HI-LO -> YELP -> выкл
    public void CycleTone() { hotOn = false; Tone = (ToneType)(((int)Tone + 1) % 4); ApplyTone(); }

    public void SetTone(ToneType t) { hotOn = false; Tone = (Tone == t) ? ToneType.Off : t; ApplyTone(); }

    void ApplyTone()
    {
        AudioClip c = null;
        if (Tone == ToneType.Wail) c = wailClip;
        else if (Tone == ToneType.HiLo) c = hiloClip;
        else if (Tone == ToneType.Yelp) c = yelpClip;
        if (c == null) { siren.Stop(); return; }
        siren.clip = c; siren.Play();
    }

    // Горячая клавиша: быстро включает сирену WAIL. Мигалки остаются как были
    // (если были выключены, не включаются). Повторное нажатие выключает сирену.
    public void HotKey()
    {
        if (Hot) { hotOn = false; Tone = ToneType.Off; ApplyTone(); }
        else { hotOn = true; Tone = ToneType.Wail; ApplyTone(); }
    }

    // Пресеты: 1 = патруль, 2 = сопровождение, 3 = погоня
    public int CurrentPreset
    {
        get
        {
            if (LightMode == BarMode.Presence && Tone == ToneType.Off) return 1;
            if (LightMode == BarMode.Wave2Hz && Tone == ToneType.Wail) return 2;
            if (LightMode == BarMode.HotKey && Tone == ToneType.Yelp) return 3;
            return 0;
        }
    }

    public void TogglePreset(int p)
    {
        hotOn = false;
        if (CurrentPreset == p) { AllOff(); return; }
        switch (p)
        {
            case 1: SetBar(BarMode.Presence); Tone = ToneType.Off; break;
            case 2: SetBar(BarMode.Wave2Hz); Tone = ToneType.Wail; break;
            case 3: SetBar(BarMode.HotKey); Tone = ToneType.Yelp; break;
        }
        ApplyTone();
    }

    public void AllOff() { hotOn = false; Tone = ToneType.Off; siren.Stop(); SetBar(BarMode.Off); }

    // ---------- удерживаемые кнопки ----------
    public void AirHornDown() { horn = true; }
    public void AirHornUp() { horn = false; }
    public void ManualDown() { manual = true; }
    public void ManualUp() { manual = false; }
    public void KryakDown() { kryakHeld = true; }
    public void KryakUp() { kryakHeld = false; }
    public void PlayMegaphone() { if (megaphoneClip) kryakSource.PlayOneShot(megaphoneClip); }

    // ---------- каждый кадр ----------
    void Update()
    {
        UpdateHorn();
        if (kryakHeld && !kryakSource.isPlaying) { kryakSource.clip = kryakClip; kryakSource.Play(); }
        siren.volume = (horn || manual || kryakSource.isPlaying) ? 0.2f : 1f;

        if (LightMode == BarMode.Off) return;
        float t = Time.time;
        for (int i = 0; i < front.Length; i++) Set(front[i], Eval(true, i, front.Length, t));
        for (int i = 0; i < rear.Length; i++) Set(rear[i], Eval(false, i, rear.Length, t));
        foreach (var d in devices) if (d) d.Apply(LightMode, t);
        dirty = true;
    }

    void UpdateHorn()
    {
        float dt = Time.deltaTime;
        if (horn) { PlayLoop(airHornClip); hornSource.pitch = 1f; }
        else if (manual)
        {
            PlayLoop(manualClip);
            manualPitch = Mathf.MoveTowards(manualPitch, 2.2f, 1.3f * dt);
            hornSource.pitch = manualPitch;
        }
        else if (hornSource.isPlaying)
        {
            if (hornSource.clip == manualClip && manualPitch > 1.02f)
            { manualPitch = Mathf.MoveTowards(manualPitch, 1f, 0.9f * dt); hornSource.pitch = manualPitch; }
            else { hornSource.Stop(); manualPitch = 1f; hornSource.pitch = 1f; }
        }
    }

    void PlayLoop(AudioClip c)
    {
        if (hornSource.clip != c || !hornSource.isPlaying) { hornSource.clip = c; hornSource.Play(); }
    }

    // Яркость модуля 0..1 для режима, времени и положения
    float Eval(bool isFront, int i, int n, float t)
    {
        bool left = i < n / 2;
        switch (LightMode)
        {
            case BarMode.Front180: return (isFront && Alt(t, 3f, left)) ? 1f : 0f;
            case BarMode.Rear180: return (!isFront && Alt(t, 3f, left)) ? 1f : 0f;
            case BarMode.Wave2Hz: return Wave(t, 2f, i, n);
            case BarMode.Wave3Hz: return Wave(t, 3f, i, n);
            case BarMode.HotKey:
            {
                bool a = Alt(t, 2f, true);
                bool diag = isFront ? left : !left;   // передний левый + задний правый, потом наоборот
                return diag == a ? 1f : 0f;
            }
            case BarMode.FrontRear:
            {
                bool frontTurn = ((int)(t / 0.5f) % 2) == 0;
                if (frontTurn != isFront) return 0f;
                return Alt(t, 6f, left) ? 1f : 0f;
            }
            case BarMode.Presence:
                return 0.15f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI));
        }
        return 0f;
    }

    // Левая и правая половины по очереди, каждая вспыхивает hz раз в секунду
    static bool Alt(float t, float hz, bool left)
    {
        bool a = ((int)(t * hz * 2f) % 2) == 0;
        return left == a;
    }

    static float Wave(float t, float hz, int i, int n)
    {
        int head = Mathf.FloorToInt(((t * hz) % 1f) * n);
        int d = ((i - head) % n + n) % n;
        return d < 2 ? 1f : 0f;
    }

    void Set(BarSegment s, float v, bool force = false)
    {
        if (!force && Mathf.Approximately(s.cur, v)) return;
        s.cur = v;
        if (s.renderers != null)
            foreach (var r in s.renderers)
            {
                if (!r) continue;
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", s.color * (v * 3f));
            }
        if (s.light) { s.light.enabled = v > 0.05f; s.light.intensity = v * lightIntensity; }
    }

    void ClearAll()
    {
        foreach (var s in front) Set(s, 0f, true);
        foreach (var s in rear) Set(s, 0f, true);
        if (devices != null) foreach (var d in devices) if (d) d.Clear();
        dirty = false;
    }
}
