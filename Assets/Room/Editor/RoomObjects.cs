// Put this file in Assets/Room/Editor/.
// - Any PNG in Assets/Room/Objects/ is imported as a crisp pixel sprite at 20 pixels per unit,
//   i.e. 1 pixel = 5 cm, the same pixel size as the room.
// - Menu: Room > Place Curtain  -> hangs the curtain over the window on the left wall.
//
// Room coordinates in Unity (camera / player at 0,0,0, eye height 1.5 m):
//   +Z = front (top wall, opposite the door), +X = right, +Y = up.
//   Left wall (window) is at x = -2.75, right wall x = +2.75, front wall z = +4.25, back wall (door) z = -4.25,
//   floor y = -1.5, ceiling y = +1.5.
using UnityEditor;
using UnityEngine;

public class RoomObjectImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Room/Objects/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Single;
        ti.spritePixelsPerUnit = 20f;                    // 20 px per metre = 5 cm per pixel
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Center;
        s.spriteMeshType = SpriteMeshType.FullRect;
        ti.SetTextureSettings(s);
    }
}

public static class RoomObjects
{
    public static GameObject Place(string file, string name, Vector3 pos, Vector3 euler)
    {
        string path = "Assets/Room/Objects/" + file;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) { EditorUtility.DisplayDialog("Room", "Couldn't load " + path, "OK"); return null; }
        var go = GameObject.Find(name) ?? new GameObject(name);
        var sr = go.GetComponent<SpriteRenderer>() ?? go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        go.transform.localScale = Vector3.one;
        Selection.activeGameObject = go;
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        return go;
    }

    [MenuItem("Room/Place Curtain")]
    public static void PlaceCurtain()
    {
        // 2.2 m wide x 1.85 m tall, centred on the window, 2 cm in front of the left wall.
        Place("curtain.png", "Curtain", new Vector3(-2.73f, 0.175f, 2.85f), new Vector3(0f, -90f, 0f));
    }
}
