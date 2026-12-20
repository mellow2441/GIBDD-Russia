using UnityEngine;
using UnityEngine.EventSystems;

// Статические значения газа/руля. Кнопки на экране задают их.
public static class TouchInput { public static float Throttle, Steer; }

// Повесьте на UI-кнопку. axis: 0 = газ/тормоз, 1 = руль. value: +1 или -1
public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
    public int axis; public float value = 1f;
    public void OnPointerDown(PointerEventData e) { Set(value); }
    public void OnPointerUp(PointerEventData e) { Set(0); }
    void Set(float v) { if (axis == 0) TouchInput.Throttle = v; else TouchInput.Steer = v; }
}
