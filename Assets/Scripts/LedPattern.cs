using UnityEngine;

// Общие узоры вспышек для рядов светодиодов (балка, панель).
public static class LedPattern
{
    // Яркость модуля i из n в режиме mode. isFront: ряд смотрит вперёд (иначе назад).
    public static float Eval(BarMode mode, float t, bool isFront, int i, int n)
    {
        bool left = i < n / 2;
        switch (mode)
        {
            case BarMode.Front180: return (isFront && Alt(t, 3f, left)) ? 1f : 0f;
            case BarMode.Rear180: return (!isFront && Alt(t, 3f, left)) ? 1f : 0f;
            case BarMode.Wave2Hz: return Wave(t, 2f, i, n);
            case BarMode.Wave3Hz: return Wave(t, 3f, i, n);
            case BarMode.HotKey:
            {
                bool a = Alt(t, 2f, true);
                bool diag = isFront ? left : !left;
                return diag == a ? 1f : 0f;
            }
            case BarMode.FrontRear:
            {
                bool frontTurn = ((int)(t / 0.5f) % 2) == 0;
                if (frontTurn != isFront) return 0f;
                return Alt(t, 6f, left) ? 1f : 0f;
            }
            case BarMode.Presence:
                return 0.15f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * Mathf.PI));
        }
        return 0f;
    }

    public static bool Alt(float t, float hz, bool left)
    {
        bool a = ((int)(t * hz * 2f) % 2) == 0;
        return left == a;
    }

    public static float Wave(float t, float hz, int i, int n)
    {
        int head = Mathf.FloorToInt(((t * hz) % 1f) * n);
        int d = ((i - head) % n + n) % n;
        return d < 2 ? 1f : 0f;
    }
}
