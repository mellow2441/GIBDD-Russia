using UnityEngine;

public enum BeaconFacing { All, Front, Rear }

// Основа для видов мигалок. SGU находит все приборы среди своих дочерних объектов
// и управляет ими в выбранном режиме света.
public abstract class FlasherDevice : MonoBehaviour
{
    public BeaconFacing facing = BeaconFacing.All;

    public abstract void Apply(BarMode mode, float t);   // каждый кадр, пока свет включён
    public abstract void Clear();                         // всё погасить

    // Виден ли прибор в режимах «только вперёд / только назад / поочерёдно»
    protected bool Visible(BarMode mode, float t)
    {
        switch (mode)
        {
            case BarMode.Front180: return facing != BeaconFacing.Rear;
            case BarMode.Rear180: return facing != BeaconFacing.Front;
            case BarMode.FrontRear:
            {
                bool frontTurn = ((int)(t / 0.5f) % 2) == 0;
                return facing == BeaconFacing.All || (facing == BeaconFacing.Front) == frontTurn;
            }
        }
        return true;
    }

    // n вспышек подряд за период 1/hz, потом пауза: одиночная, двойная, тройная, четверная
    protected static bool Burst(float t, float hz, int n)
    {
        float p = (t * hz) % 1f;
        float slot = 1f / (2 * n + 2);
        int s = (int)(p / slot);
        return s < 2 * n && s % 2 == 0;
    }
}
