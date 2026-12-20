using UnityEngine;
using UnityEngine.UI;

// Переключает комплекты мигалок на машине игрока (для проверки видов).
public class LightKitSwitcher : MonoBehaviour
{
    public GameObject[] kits;
    public string[] names;
    public Text label;
    int idx;

    void Start() { Apply(); }
    public void Next() { idx = (idx + 1) % kits.Length; Apply(); }

    void Apply()
    {
        for (int i = 0; i < kits.Length; i++) if (kits[i]) kits[i].SetActive(i == idx);
        if (label) label.text = "Мигалки: " + (names != null && idx < names.Length ? names[idx] : idx.ToString());
    }
}
