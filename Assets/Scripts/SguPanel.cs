using UnityEngine;
using UnityEngine.UI;

// Пульт-микрофон СГУ «Ермак». Создаётся автоматически: меню GIBDD > Создать пульт СГУ (микрофон)
//
// СВЕТ            короткое нажатие: следующий режим света; удержание 0.8 с: вкл/выкл
// MANUAL          короткое нажатие: сирена WAIL -> HI-LO -> YELP -> выкл; удержание: ручная сирена
// AIR-HORN        пока держите: air-horn
// ГОРЯЧАЯ КЛАВИША свет + сирена одной кнопкой, повторное нажатие выключает
// РЕЧЬ (сбоку)    громкоговоритель: «прижмитесь вправо» + остановка цели
// КРЯК            кряколка, пока держите
// Схема кнопок и жестов собрана по вашему фото микрофона. Жесты тап/удержание мои.
public class SguPanel : MonoBehaviour
{
    public SGU sgu;
    public StopController stop;
    public Image ledWail, ledHilo, ledYelp, ledLight, ledHot, ledTalk;
    public Text status;

    static readonly Color on = new Color(0.75f, 0.92f, 1f);
    static readonly Color off = new Color(0.05f, 0.12f, 0.4f);

    const float LightHold = 0.8f, ManualHold = 0.35f;
    bool lightPressed, manPressed, manHeld, talking;
    float lightT, manT;

    // ---- СВЕТ ----
    public void LightDown() { lightPressed = true; lightT = Time.unscaledTime; }
    public void LightUp()
    {
        if (!lightPressed) return;
        lightPressed = false;
        if (Time.unscaledTime - lightT >= LightHold) sgu.ToggleLights();
        else sgu.NextLight();
    }

    // ---- MANUAL ----
    public void ManualDown() { manPressed = true; manHeld = false; manT = Time.unscaledTime; }
    public void ManualUp()
    {
        if (!manPressed) return;
        manPressed = false;
        if (manHeld) { sgu.ManualUp(); manHeld = false; }
        else sgu.CycleTone();
    }

    // ---- остальные кнопки ----
    public void AirHornDown() { sgu.AirHornDown(); }
    public void AirHornUp() { sgu.AirHornUp(); }
    public void HotKey() { sgu.HotKey(); }
    public void KryakDown() { sgu.KryakDown(); }
    public void KryakUp() { sgu.KryakUp(); }

    public void TalkDown()
    {
        talking = true;
        sgu.PlayMegaphone();
        if (stop) stop.OnStopPressed();
    }
    public void TalkUp() { talking = false; }

    void Update()
    {
        if (!sgu) return;

        // удержание MANUAL: включаем ручную сирену
        if (manPressed && !manHeld && Time.unscaledTime - manT >= ManualHold)
        { manHeld = true; sgu.ManualDown(); }

        // горячие клавиши для проверки в редакторе
        if (Input.GetKeyDown(KeyCode.Q)) sgu.ToggleLights();
        if (Input.GetKeyDown(KeyCode.RightBracket)) sgu.NextLight();
        if (Input.GetKeyDown(KeyCode.LeftBracket)) sgu.PrevLight();
        if (Input.GetKeyDown(KeyCode.H)) HotKey();
        if (Input.GetKeyDown(KeyCode.E)) sgu.CycleTone();
        if (Input.GetKeyDown(KeyCode.Alpha1)) sgu.TogglePreset(1);
        if (Input.GetKeyDown(KeyCode.Alpha2)) sgu.TogglePreset(2);
        if (Input.GetKeyDown(KeyCode.Alpha3)) sgu.TogglePreset(3);
        if (Input.GetKeyDown(KeyCode.V)) AirHornDown();
        if (Input.GetKeyUp(KeyCode.V)) AirHornUp();
        if (Input.GetKeyDown(KeyCode.B)) sgu.ManualDown();
        if (Input.GetKeyUp(KeyCode.B)) sgu.ManualUp();
        if (Input.GetKeyDown(KeyCode.T)) TalkDown();
        if (Input.GetKeyUp(KeyCode.T)) TalkUp();
        if (Input.GetKeyDown(KeyCode.Space)) KryakDown();
        if (Input.GetKeyUp(KeyCode.Space)) KryakUp();

        // светодиоды микрофона: верхний ряд = тип сирены, нижний = свет / горячая / речь
        Led(ledWail, sgu.Tone == ToneType.Wail);
        Led(ledHilo, sgu.Tone == ToneType.HiLo);
        Led(ledYelp, sgu.Tone == ToneType.Yelp);
        Led(ledLight, sgu.LightsOn);
        Led(ledHot, sgu.Hot);
        Led(ledTalk, talking);

        if (status)
            status.text = "СВЕТ: " + SGU.BarNames[(int)sgu.LightMode] + "\nЗВУК: " + SGU.ToneNames[(int)sgu.Tone];
    }

    static void Led(Image i, bool state) { if (i) i.color = state ? on : off; }
}
