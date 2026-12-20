using UnityEngine;

// Пост ДПС: стойте на синей отметке с жезлом, и за службу начисляется рейтинг.
public class DpsPost : MonoBehaviour
{
    public Transform stand;
    public float radius = 2.5f;

    InteractionUI ui;
    bool inside;
    float timer;

    void Start() { ui = FindObjectOfType<InteractionUI>(); }

    void Update()
    {
        var rig = OfficerRig.Instance;
        if (rig == null || !rig.isActiveAndEnabled) { inside = false; timer = 0f; return; }

        bool now = Vector3.Distance(rig.transform.position, stand.position) < radius;
        if (now && !inside && ui) ui.Say("Пост", "Вы на посту ДПС. Достаньте жезл (кнопка «Жезл»).");
        inside = now;

        if (!inside || !rig.Equipped) { timer = 0f; return; }
        timer += Time.deltaTime;
        if (timer >= 60f)
        {
            timer = 0f;
            GameState.Add(50);
            if (ui) ui.Say("Пост", "Служба на посту: +50 к рейтингу.");
        }
    }
}
