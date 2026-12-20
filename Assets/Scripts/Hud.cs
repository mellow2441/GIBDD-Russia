using UnityEngine;
using UnityEngine.UI;

// Скорость, время суток, звание, рейтинг и табличка комендантского часа.
public class Hud : MonoBehaviour
{
    public PlayerCar car;
    public Text speed, clock, rating, curfew;

    void Update()
    {
        if (speed) speed.text = (car && car.enabled) ? Mathf.RoundToInt(car.SpeedKmh) + " км/ч" : "";
        if (clock) clock.text = "Время " + DayNight.TimeString;
        if (rating) rating.text = GameState.Rank + "\nРейтинг: " + GameState.Rating;
        if (curfew) curfew.text = CurfewManager.Active ? "КОМЕНДАНТСКИЙ ЧАС" : "";
    }
}
