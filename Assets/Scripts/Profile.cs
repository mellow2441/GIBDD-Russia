using UnityEngine;

public enum Violation
{
    None, Speeding, NoSeatbelt, NoInsurance, NoLicense, RedLight, Drunk,
    Phone, Tint, SolidLine, NoHeadlights, Parking, Curfew, Racing
}

// Данные «водителя» или «пешехода», генерируются случайно
public class Profile
{
    public string name;
    public bool hasLicense = true, hasInsurance = true, wanted;
    public bool curfewBreach;                     // нет пропуска на время комендантского часа
    public Violation violation = Violation.None;

    // Что реально можно вменить: своё нарушение, иначе нарушение комендантского часа
    public Violation Effective
    {
        get
        {
            if (violation != Violation.None) return violation;
            return (curfewBreach && CurfewManager.Active) ? Violation.Curfew : Violation.None;
        }
    }

    static readonly string[] first = { "Иван", "Алексей", "Сергей", "Дмитрий", "Андрей", "Мария", "Ольга", "Анна" };
    static readonly string[] last = { "Петров", "Смирнов", "Кузнецов", "Попов", "Волков", "Соколов", "Морозов" };

    static readonly Violation[] pool =
    {
        Violation.None, Violation.Speeding, Violation.NoSeatbelt, Violation.RedLight, Violation.NoInsurance,
        Violation.NoLicense, Violation.Drunk, Violation.Phone, Violation.Tint, Violation.SolidLine, Violation.NoHeadlights
    };
    static readonly float[] weight = { .30f, .12f, .10f, .07f, .06f, .05f, .04f, .07f, .07f, .05f, .07f };

    public static Profile Generate()
    {
        var p = new Profile();
        p.name = last[Random.Range(0, last.Length)] + " " + first[Random.Range(0, first.Length)];
        float r = Random.value, acc = 0f;
        for (int i = 0; i < pool.Length; i++)
        {
            acc += weight[i];
            if (r <= acc) { p.violation = pool[i]; break; }
        }
        if (p.violation == Violation.NoInsurance) p.hasInsurance = false;
        if (p.violation == Violation.NoLicense) p.hasLicense = false;
        p.wanted = Random.value < 0.04f;
        return p;
    }

    public static string Text(Violation v)
    {
        switch (v)
        {
            case Violation.Speeding: return "Превышение скорости";
            case Violation.NoSeatbelt: return "Не пристёгнут ремень";
            case Violation.NoInsurance: return "Нет полиса ОСАГО";
            case Violation.NoLicense: return "Нет водительского удостоверения";
            case Violation.RedLight: return "Проезд на красный";
            case Violation.Drunk: return "Признаки опьянения";
            case Violation.Phone: return "Разговор по телефону за рулём";
            case Violation.Tint: return "Тонировка стёкол";
            case Violation.SolidLine: return "Выезд на встречную через сплошную";
            case Violation.NoHeadlights: return "Не включён ближний свет";
            case Violation.Parking: return "Парковка под знаком запрета";
            case Violation.Curfew: return "Нарушение комендантского часа";
            case Violation.Racing: return "Опасное вождение (гонки)";
            default: return "Нарушений нет";
        }
    }

    // Суммы условные. Сверьте с актуальным КоАП РФ, если нужна точность.
    public static int Fine(Violation v)
    {
        switch (v)
        {
            case Violation.Speeding: return 500;
            case Violation.NoSeatbelt: return 1000;
            case Violation.NoInsurance: return 800;
            case Violation.NoLicense: return 5000;
            case Violation.RedLight: return 1000;
            case Violation.Phone: return 1500;
            case Violation.Tint: return 500;
            case Violation.SolidLine: return 5000;
            case Violation.NoHeadlights: return 500;
            case Violation.Parking: return 1000;
            case Violation.Curfew: return 3000;
            case Violation.Racing: return 5000;
            default: return 0;       // Drunk: только задержание
        }
    }
}

public interface IStoppable
{
    Profile Profile { get; }
    bool IsStopped { get; }
    bool IsCar { get; }
    bool Unattended { get; }       // автомобиль без водителя (припаркован)
    float SpeedKmh { get; }
    string Hint { get; }           // что инспектор замечает снаружи
    void PullOver(Transform officer);
    void Release();
    void Flee();
}
