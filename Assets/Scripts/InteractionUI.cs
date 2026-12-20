using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Панель диалога: окно, документы, тонометр, алкотестер, выйти, штраф, задержать, отпустить.
// Для машины без водителя (парковка): штраф или эвакуатор.
public class InteractionUI : MonoBehaviour
{
    public GameObject panel;
    public Text log, toast, moneyText;
    public StopController stop;

    IStoppable t;
    bool windowOpen, docsShown, tintDone, breathDone;
    float toastUntil;
    readonly List<string> lines = new List<string>();

    public bool IsOpen { get { return panel.activeSelf; } }

    void Update()
    {
        if (toast && toast.text != "" && Time.time > toastUntil) toast.text = "";
    }

    public void Say(string who, string msg)
    {
        if (!panel.activeSelf && toast)
        {
            toast.text = who + ": " + msg;
            toastUntil = Time.time + 3.5f;
            return;
        }
        lines.Add("<b>" + who + ":</b> " + msg);
        while (lines.Count > 9) lines.RemoveAt(0);
        if (log) log.text = string.Join("\n", lines.ToArray());
    }

    public void Open(IStoppable target)
    {
        t = target; windowOpen = docsShown = tintDone = breathDone = false;
        lines.Clear();
        panel.SetActive(true);
        if (OfficerRig.Instance != null && OfficerRig.Instance.isActiveAndEnabled && !t.Unattended) OfficerRig.Instance.Salute();
        Say("Вы", t.Unattended ? "Автомобиль без водителя. Осматриваю." : "Здравствуйте, инспектор ДПС.");
    }

    public void AskOpenWindow()
    {
        if (t == null) return;
        if (t.Unattended) { Say("Система", "В салоне никого нет."); return; }
        if (!t.IsCar) { Say("Вы", "Разговаривать будем здесь."); return; }
        windowOpen = true; Say("Водитель", "Да, слушаю вас…");
    }

    public void AskDocuments()
    {
        if (t == null) return;
        if (t.Unattended) { docsShown = true; Say("Система", "Владелец отсутствует. Данные автомобиля записаны."); return; }
        if (t.IsCar && !windowOpen) { Say("Система", "Попросите открыть окно."); return; }
        docsShown = true;
        var p = t.Profile;
        string s = "Вот документы. " + p.name + ".";
        s += p.hasLicense ? " Права при мне." : " Прав… дома забыл.";
        s += p.hasInsurance ? " Полис есть." : " Полис… не оформлял.";
        if (CurfewManager.Active) s += p.curfewBreach ? " Пропуска нет…" : " Пропуск вот.";
        Say("Водитель", s);
        if (p.wanted) Say("База", "Совпадение по базе: лицо в розыске!");
    }

    public void MeasureTint()
    {
        if (t == null) return;
        if (!t.IsCar) { Say("Система", "Тонометр нужен для автомобиля."); return; }
        tintDone = true;
        int pct = t.Profile.violation == Violation.Tint ? Random.Range(5, 36) : Random.Range(70, 86);
        Say("Тонометр", "Светопропускание " + pct + "% (норма от 70%)");
    }

    public void BreathTest()
    {
        if (t == null) return;
        if (t.Unattended) { Say("Система", "Проверять некого."); return; }
        if (t.IsCar && !windowOpen) { Say("Система", "Сначала попросите открыть окно."); return; }
        breathDone = true;
        bool drunk = t.Profile.violation == Violation.Drunk;
        float v = drunk ? Random.Range(.35f, 1.1f) : 0f;
        Say("Алкотестер", v.ToString("0.00") + " мг/л" + (drunk ? " (допустимо до 0.16)" : " (чисто)"));
    }

    public void AskExit()
    {
        if (t == null) return;
        if (t.Unattended) { Say("Система", "Выходить некому."); return; }
        if (!t.IsCar) { Say("Вы", "Покажите содержимое карманов."); return; }
        var v = t.Profile.violation;
        if ((v == Violation.Drunk || v == Violation.Racing) && Random.value < 0.3f)
        { Say("Водитель", "Да пошёл ты!"); t.Flee(); Close(); return; }
        Say("Водитель", "Хорошо, выхожу.");
    }

    public void IssueFine()
    {
        if (t == null) return;
        if (!t.Unattended && !docsShown) { Say("Система", "Сначала проверьте документы."); return; }
        var v = t.Profile.Effective;

        if (v == Violation.Tint && !tintDone) { Say("Система", "Сначала замерьте тонировку тонометром."); return; }
        if (v == Violation.Drunk) { Say("Система", breathDone ? "Для этого нарушения нужно задержание." : "Сначала проверьте алкотестером."); return; }

        if (v == Violation.None)
        {
            GameState.Add(-300);
            Say("Система", "Нарушения нет. Штраф необоснован (−300).");
        }
        else
        {
            int f = Profile.Fine(v);
            GameState.Add(f / 5);
            Say("Вы", "Протокол: " + Profile.Text(v) + ", " + f + " руб. (+" + f / 5 + " к рейтингу)");
        }
        Release();
    }

    public void Detain()
    {
        if (t == null) return;
        var p = t.Profile;
        var go = ((MonoBehaviour)t).gameObject;

        if (t.Unattended)
        {
            if (p.violation == Violation.Parking) { GameState.Add(250); Say("Система", "Эвакуатор вызван (+250)."); }
            else { GameState.Add(-400); Say("Система", "Эвакуация без оснований (−400)."); }
            Close(); Destroy(go); return;
        }

        bool ok = p.wanted || p.violation == Violation.Drunk || p.violation == Violation.Racing || !p.hasLicense;
        if (ok) { GameState.Add(400); Say("Система", "Задержание обосновано (+400)."); }
        else { GameState.Add(-500); Say("Система", "Задержание необоснованно (−500)."); }
        Close();
        Destroy(go);
    }

    public void Release()
    {
        if (t != null) t.Release();
        Close();
    }

    void Close()
    {
        panel.SetActive(false);
        if (stop) stop.Clear();
        t = null;
    }
}
