using UnityEngine;

// Смена дня и ночи: солнце, цвет неба и освещение.
public class DayNight : MonoBehaviour
{
    public Light sun;
    public float dayLengthMinutes = 12f;
    [Range(0, 24)] public float startHour = 12f;

    public static float Hour = 12f;
    public static bool IsNight { get { return Hour < 6f || Hour > 19f; } }

    // Кнопка для проверки ночи и комендантского часа
    public void SkipHour() { Hour = (Hour + 1f) % 24f; }

    public static string TimeString
    {
        get
        {
            int h = (int)Hour, m = (int)((Hour - h) * 60f);
            return h.ToString("00") + ":" + m.ToString("00");
        }
    }

    void Start()
    {
        Hour = startHour;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.N)) SkipHour();
        Hour = (Hour + Time.deltaTime * 24f / (dayLengthMinutes * 60f)) % 24f;
        float k = Mathf.Clamp01(Mathf.Sin((Hour - 6f) / 12f * Mathf.PI));   // 0 ночью, 1 в полдень
        if (sun)
        {
            sun.transform.rotation = Quaternion.Euler((Hour / 24f) * 360f - 90f, 170f, 0f);
            sun.intensity = Mathf.Lerp(0.12f, 1.1f, k);
            sun.color = Color.Lerp(new Color(0.45f, 0.55f, 1f), Color.white, Mathf.Clamp01(k * 2f));
        }
        RenderSettings.ambientLight = Color.Lerp(new Color(0.12f, 0.14f, 0.24f), new Color(0.55f, 0.57f, 0.6f), k);
    }
}
