using System.Collections.Generic;
using UnityEngine;

// Припаркованная машина без водителя. Если стоит под знаком «Парковка запрещена» (inZone),
// ей можно выписать штраф или вызвать эвакуатор. Диалог открывается, когда подходите ближе 4 м.
public class ParkedCar : MonoBehaviour, IStoppable
{
    public static readonly List<ParkedCar> All = new List<ParkedCar>();
    public bool inZone;
    public bool Handled;
    Profile profile;

    void Awake()
    {
        profile = Profile.Generate();
        profile.violation = inZone ? Violation.Parking : Violation.None;
        profile.wanted = false;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    public Profile Profile { get { return profile; } }
    public bool IsStopped { get { return true; } }
    public bool IsCar { get { return true; } }
    public bool Unattended { get { return true; } }
    public float SpeedKmh { get { return 0f; } }
    public string Hint { get { return inZone ? "Машина стоит под знаком «Парковка запрещена»" : ""; } }

    public void PullOver(Transform officer) { }
    public void Release() { Handled = true; }
    public void Flee() { }
}
