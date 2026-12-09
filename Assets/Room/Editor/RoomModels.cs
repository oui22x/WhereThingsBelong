// Put this file in Assets/Room/Editor/.
// - PNG textures in Assets/Room/Models/ import pixel-sharp (Point filter, no blur, no compression).
// - Menu: Room > Place Curtain (3D)  -> puts curtain.fbx over the window on the left wall
//   with an unlit pixel material, so it matches the room's colours exactly.
using UnityEditor;
using UnityEngine;

public class RoomModelTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Room/Models/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.wrapMode = TextureWrapMode.Clamp;
    }

    void OnPreprocessModel()
    {
        if (!assetPath.StartsWith("Assets/Room/Models/")) return;
        var mi = (ModelImporter)assetImporter;
        mi.globalScale = 1f;
        mi.useFileScale = true;
        mi.importCameras = false;
        mi.importLights = false;
    }
}

public static class RoomModels
{
    static Material MakeUnlit(string texPath, string matPath)
    {
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
        var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, matPath);
        }
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);   // show both sides (URP)
        EditorUtility.SetDirty(mat);
        return mat;
    }

    public static GameObject PlaceModel(string fbx, string tex, string name, Vector3 pos, Vector3 euler)
    {
        string mp = "Assets/Room/Models/" + fbx;
        AssetDatabase.ImportAsset(mp, ImportAssetOptions.ForceUpdate);
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(mp);
        if (prefab == null) { EditorUtility.DisplayDialog("Room", "Couldn't load " + mp, "OK"); return null; }
        var old = GameObject.Find(name);
        if (old != null) Object.DestroyImmediate(old);
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        go.name = name;
        go.transform.position = pos;
        go.transform.eulerAngles = euler;
        var mat = MakeUnlit("Assets/Room/Models/" + tex, "Assets/Room/Models/" + name + "_Unlit.mat");
        foreach (var r in go.GetComponentsInChildren<Renderer>()) r.sharedMaterial = mat;
        Selection.activeGameObject = go;
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(go.scene);
        return go;
    }

    [MenuItem("Room/Place Curtain (3D)")]
    public static void PlaceCurtain3D()
    {
        // centred on the window, about 6 cm in front of the left wall, facing into the room.
        // If the pattern looks mirrored, set Rotation Y to -90 instead of 90.
        PlaceModel("curtain.fbx", "curtain_texture.png", "Curtain3D", new Vector3(-1.815f, 1.675f, 1.15f), new Vector3(0f, 90f, 0f));
    }

    [MenuItem("Room/Place Sun Lamp (3D)")]
    public static void PlaceSunLamp()
    {
        // centre of the ceiling: the player stands under it. 1.1 m across, hangs about 7 cm down.
        PlaceModel("sunlamp.fbx", "sunlamp_palette.png", "SunLamp", new Vector3(0f, 2.999f, 0f), Vector3.zero);
    }
}
