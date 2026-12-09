using UnityEngine;

// Something on the floor that you pick up and put back where it belongs.
public class Grabbable : MonoBehaviour
{
    public int area;                  // 0 desk, 1 under the bed, 2 closet, 3 bookshelf, 4 bed
    public string kind;               // must match the PlaceSpot kind
    public string displayName;
    public Mesh placedMesh;           // optional: looks different once put away (e.g. a folded blanket)
    public float size = 0.1f;         // biggest side, used to hold it at a good distance
    public Vector3 holdEuler = new Vector3(20f, -25f, 0f);
    public Vector3 restEuler;         // how it lies when dropped on the floor
    public float restOffset;          // height of its pivot above the floor when lying like that
    [System.NonSerialized] public bool placed;
}
