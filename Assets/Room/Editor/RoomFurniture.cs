// Put this file in Assets/Room/Editor/.
// Menu: Room > Place Furniture
//   Places the pixel loft bed (+ shelf), desk, chair and pink wardrobe where they are in the real room,
//   gives them solid colliders (you can't walk through them) and dims the curtain + sun lamp to match the gloomy light.
// The furniture models are built in room coordinates, so each one goes at (0,0,0) turned 180 degrees.
using UnityEditor;
using UnityEngine;

public static class RoomFurniture
{
    static readonly string[,] Items = {
        { "loftbed.fbx",  "loftbed_palette.png",  "LoftBed"  },
        { "desk.fbx",     "desk_palette.png",     "Desk"     },
        { "chair.fbx",    "chair_palette.png",    "Chair"    },
        { "wardrobe.fbx", "wardrobe_palette.png", "Wardrobe" },
    };

    [MenuItem("Room/Place Furniture")]
    public static void PlaceAll()
    {
        for (int n = 0; n < Items.GetLength(0); n++)
        {
            var go = RoomModels.PlaceModel(Items[n, 0], Items[n, 1], Items[n, 2], Vector3.zero, new Vector3(0f, 180f, 0f));
            if (go == null) continue;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.GetComponent<MeshCollider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        Dim("Assets/Room/Models/Curtain3D_Unlit.mat", 0.72f);
        Dim("Assets/Room/Models/SunLamp_Unlit.mat", 0.62f);
        AssetDatabase.SaveAssets();
        Debug.Log("Furniture placed.");
    }

    static void Dim(string path, float v)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) return;
        var c = new Color(v, v, v, 1f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        if (m.HasProperty("_Color")) m.SetColor("_Color", c);
        EditorUtility.SetDirty(m);
    }
}
