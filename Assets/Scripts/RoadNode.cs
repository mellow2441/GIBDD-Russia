using System.Collections.Generic;
using UnityEngine;

// Перекрёсток дорожного графа. Машины едут от узла к узлу и на каждом выбирают поворот.
public class RoadNode : MonoBehaviour
{
    public static readonly List<RoadNode> All = new List<RoadNode>();
    public List<RoadNode> links = new List<RoadNode>();

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }
}
