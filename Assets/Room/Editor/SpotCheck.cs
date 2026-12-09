// Menu: Room > Debug > Check Spots
// Writes Logs/spot_check.txt: every place an object belongs, how high it is, and whether it is buried inside furniture.
using System.Text;
using UnityEditor;
using UnityEngine;

public static class SpotCheck
{
    [MenuItem("Room/Debug/Check Spots")]
    static void Run()
    {
        Physics.SyncTransforms();
        var sb = new StringBuilder();
        foreach (var s in Object.FindObjectsByType<PlaceSpot>(FindObjectsSortMode.None))
        {
            var r = s.ghost;
            var b = r != null ? r.bounds : new Bounds(s.transform.position, Vector3.one * 0.05f);
            var hits = Physics.OverlapBox(b.center, b.extents * 0.5f, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            var names = new StringBuilder();
            foreach (var h in hits) names.Append(h.transform.root.name + "/" + h.name + " ");
            // is something directly above it (a roof over the spot)?
            bool covered = Physics.Raycast(b.center + Vector3.up * (b.extents.y + 0.01f), Vector3.up, out var up, 3f, ~0, QueryTriggerInteraction.Ignore);
            sb.AppendLine($"{s.name}\tarea {s.area}\tpos {b.center.x:F2},{b.center.y:F2},{b.center.z:F2}\tsize {b.size.x:F2}x{b.size.y:F2}x{b.size.z:F2}\tinside: {(hits.Length > 0 ? names.ToString() : "-")}\tabove: {(covered ? up.collider.transform.root.name + "/" + up.collider.name + " at " + (up.point.y - b.center.y).ToString("F2") + "m" : "open")}");
        }
        var path = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Logs/spot_check.txt"));
        System.IO.File.WriteAllText(path, sb.ToString());
        Debug.Log("Spot check written to " + path);
    }
}
