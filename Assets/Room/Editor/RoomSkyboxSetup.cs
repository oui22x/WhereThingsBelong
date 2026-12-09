// Put this file in Assets/Room/Editor/.
// 1) Any PNG named "room_cubemap.png" inside Assets/Room/ is imported automatically as a
//    pixel-sharp cubemap (horizontal cross layout, no blur, no compression, no resizing).
// 2) Menu:  Room > Build Room  -> makes the skybox material, applies it to the scene,
//    and adds the look-around script to the Main Camera.
using UnityEditor;
using UnityEngine;

public class RoomCubemapImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Room/") || !assetPath.EndsWith("room_cubemap.png")) return;
        var ti = (TextureImporter)assetImporter;
        var s = new TextureImporterSettings();
        ti.ReadTextureSettings(s);
        s.textureShape = TextureImporterShape.TextureCube;
        s.cubemapConvolution = TextureImporterCubemapConvolution.None;
        s.generateCubemap = TextureImporterGenerateCubemap.AutoCubemap;
        ti.SetTextureSettings(s);
        ti.npotScale = TextureImporterNPOTScale.None;   // keep the 4:3 cross exactly as drawn
        ti.filterMode = FilterMode.Point;                // crisp pixels
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.sRGBTexture = true;
        ti.maxTextureSize = 4096;
        ti.wrapMode = TextureWrapMode.Clamp;
    }
}

public static class RoomSkyboxSetup
{
    const string TexPath = "Assets/Room/room_cubemap.png";
    const string MatPath = "Assets/Room/RoomSkybox.mat";

    [MenuItem("Room/Build Room")]
    public static void Build()
    {
        AssetDatabase.ImportAsset(TexPath, ImportAssetOptions.ForceUpdate);
        var cube = AssetDatabase.LoadAssetAtPath<Cubemap>(TexPath);
        if (cube == null)
        {
            EditorUtility.DisplayDialog("Room", "Couldn't find " + TexPath + " as a cubemap.\nCheck the file name and that it is 4:3 (e.g. 1024x768).", "OK");
            return;
        }
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Skybox/Cubemap"));
            AssetDatabase.CreateAsset(mat, MatPath);
        }
        mat.SetTexture("_Tex", cube);
        mat.SetColor("_Tint", new Color(0.5f, 0.5f, 0.5f, 1f));   // 0.5 = no tint
        mat.SetFloat("_Exposure", 1f);
        mat.SetFloat("_Rotation", 0f);
        EditorUtility.SetDirty(mat);
        RenderSettings.skybox = mat;
        DynamicGI.UpdateEnvironment();

        var cam = Camera.main;
        if (cam == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
        }
        cam.transform.position = Vector3.zero;
        cam.transform.rotation = Quaternion.identity;
        cam.clearFlags = CameraClearFlags.Skybox;
        cam.fieldOfView = 70f;
        if (cam.GetComponent<LookAround>() == null) cam.gameObject.AddComponent<LookAround>();

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(cam.gameObject.scene);
        Debug.Log("Room built. Press Play and drag with the mouse to look around.");
    }
}
