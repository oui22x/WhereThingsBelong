// Put this file in Assets/Room/Editor/.
// Uses the Blender-rendered HDRI (Assets/Room/HDRI/bedroom_hdri.hdr) of the finished bedroom.
//   Room > Use HDRI (sky + lighting)  -> makes it the scene's skybox AND its environment light/reflections.
//   Room > Toggle HDRI-Only View      -> hides/shows the 3D room + furniture, so you see just the 360 HDRI.
using UnityEditor;
using UnityEngine;

public class RoomHDRIImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Room/HDRI/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.textureShape = TextureImporterShape.Texture2D;
        ti.sRGBTexture = false;                          // HDR data is linear
        ti.filterMode = FilterMode.Point;                // keep the pixel-art look
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.wrapModeU = TextureWrapMode.Repeat; ti.wrapModeV = TextureWrapMode.Clamp;
        ti.maxTextureSize = 4096;
    }
}

public static class RoomHDRI
{
    const string Tex = "Assets/Room/HDRI/bedroom_hdri.hdr";
    const string Mat = "Assets/Room/HDRI/BedroomHDRI_Skybox.mat";

    [MenuItem("Room/Use HDRI (sky + lighting)")]
    public static void Use()
    {
        AssetDatabase.ImportAsset(Tex, ImportAssetOptions.ForceUpdate);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex);
        if (tex == null) { EditorUtility.DisplayDialog("Room", "Missing " + Tex, "OK"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null) { mat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(mat, Mat); }
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Mapping", 1f);        // latitude-longitude (equirectangular)
        mat.SetFloat("_ImageType", 0f);      // full 360
        mat.SetFloat("_Exposure", 1f);
        mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));
        EditorUtility.SetDirty(mat);
        RenderSettings.skybox = mat;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        DynamicGI.UpdateEnvironment();
        var cam = Camera.main;
        if (cam != null) cam.clearFlags = CameraClearFlags.Skybox;
        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log("HDRI is now the skybox and environment lighting. If it faces the wrong way, change Rotation on " + Mat);
    }

    [MenuItem("Room/Toggle HDRI-Only View")]
    public static void Toggle()
    {
        string[] names = { "Room3D", "LoftBed", "Desk", "Chair", "Wardrobe", "Curtain3D", "SunLamp" };
        var all = Resources.FindObjectsOfTypeAll<GameObject>();
        bool? target = null;
        foreach (var go in all)
        {
            if (go.hideFlags != HideFlags.None || go.transform.parent != null || !go.scene.IsValid()) continue;
            if (System.Array.IndexOf(names, go.name) < 0) continue;
            if (target == null) target = !go.activeSelf;
            go.SetActive(target.Value);
        }
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        Debug.Log(target == false ? "HDRI-only view: 3D room hidden." : "3D room shown again.");
    }
}
