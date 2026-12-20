using UnityEngine;

// Рейтинг и звание. Сохраняется на телефоне (PlayerPrefs), интернет не нужен.
public static class GameState
{
    static int rating;
    static bool loaded;

    public static int Rating
    {
        get { Load(); return rating; }
    }

    static void Load()
    {
        if (loaded) return;
        rating = PlayerPrefs.GetInt("rating", 0);
        loaded = true;
    }

    public static void Add(int v)
    {
        Load();
        rating = Mathf.Max(0, rating + v);
        PlayerPrefs.SetInt("rating", rating);
        PlayerPrefs.Save();
    }

    public static void Reset() { rating = 0; loaded = true; PlayerPrefs.DeleteKey("rating"); }

    public static string Rank
    {
        get
        {
            int r = Rating;
            if (r < 300) return "Рядовой полиции";
            if (r < 1000) return "Младший сержант";
            if (r < 2500) return "Сержант";
            if (r < 5000) return "Старший сержант";
            if (r < 9000) return "Старшина";
            return "Прапорщик";
        }
    }
}
