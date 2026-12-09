using UnityEngine;

// The place an object belongs. Shows a glowing outline until something is put there.
public class PlaceSpot : MonoBehaviour
{
    public int area;
    public string kind;
    public string group;              // spots in the same group are filled in order (pencil cup, book row...)
    public string label;              // "put it in the pencil cup"
    public int order;
    public Renderer ghost;
    public bool vanish;               // object goes inside (clothes into the closet)
    public Vector3 vanishOffset;
    [System.NonSerialized] public Grabbable filledBy;
}
