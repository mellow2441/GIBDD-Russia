using UnityEngine;

// Громкий выхлоп стритрейсера: тон растёт со скоростью.
public class EngineSound : MonoBehaviour
{
    AudioSource src;
    TrafficCar car;

    void Awake()
    {
        src = gameObject.AddComponent<AudioSource>();
        src.clip = SirenSynth.Engine();
        src.loop = true; src.spatialBlend = 1f;
        src.minDistance = 6f; src.maxDistance = 130f; src.volume = .6f;
        src.Play();
        car = GetComponent<TrafficCar>();
    }

    void Update()
    {
        float kmh = car ? car.SpeedKmh : 0f;
        src.pitch = Mathf.Lerp(.7f, 2.4f, Mathf.Clamp01(kmh / 130f));
    }
}
