// Menu: Room > Use Scan HDRI (real room, pixelated)
// Uses the pixel-art version of the real 3D scan of the bedroom (Assets/Room/HDRI/scan_pixel_hdri.hdr)
// as the sky and the environment light. In the game it shows around you whenever a memory comes back.
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class RoomScanHDRI
{
    const string Tex = "Assets/Room/HDRI/scan_pixel_hdri.hdr";
    const string Mat = "Assets/Room/HDRI/ScanHDRI_Skybox.mat";

    [MenuItem("Room/Use Scan HDRI (real room, pixelated)")]
    public static void Use()
    {
        AssetDatabase.ImportAsset(Tex, ImportAssetOptions.ForceUpdate);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Tex);
        if (tex == null) { EditorUtility.DisplayDialog("Room", "Missing " + Tex, "OK"); return; }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(Mat);
        if (mat == null) { mat = new Material(Shader.Find("Skybox/Panoramic")); AssetDatabase.CreateAsset(mat, Mat); }
        mat.SetTexture("_MainTex", tex);
        mat.SetFloat("_Mapping", 1f);      // latitude-longitude (360 panorama)
        mat.SetFloat("_ImageType", 0f);
        mat.SetFloat("_Exposure", 1f);
        mat.SetFloat("_Rotation", 0f);     // turn this if the scan doesn't line up with the room
        mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));
        EditorUtility.SetDirty(mat);
        RenderSettings.skybox = mat;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
        RenderSettings.defaultReflectionMode = UnityEngine.Rendering.DefaultReflectionMode.Skybox;
        DynamicGI.UpdateEnvironment();
        if (Camera.main != null) Camera.main.clearFlags = CameraClearFlags.Skybox;
        AssetDatabase.SaveAssets();
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Scan HDRI is now the sky + lighting. It shows around you during memories (or use Room > Toggle HDRI-Only View).");
    }
}
