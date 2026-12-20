using UnityEngine;

// Патрульная машина на посту: мигалки в мягком режиме «присутствие».
public class PostCarLights : MonoBehaviour
{
    void Start()
    {
        var s = GetComponent<SGU>();
        if (s) s.TogglePreset(1);
    }
}
