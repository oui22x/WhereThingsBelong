// Put this file in Assets/Room/Editor/.
// Menu: Room > Build Walkable Room
//   Builds your bedroom as real 3D surfaces (floor, ceiling, 4 walls) from Assets/Room/Room3D/room_atlas.png,
//   adds walls you can't walk through, and a player 125 cm tall (eyes at 1.14 m) you walk with W A S D + mouse.
//
// Room coordinates (metres): floor y = 0, ceiling y = 3. Room centre is x = 0, z = 0.
//   Left wall (window) x = -1.875, right wall x = +1.875, front wall (drawing) z = +2.9, back wall (door) z = -2.9.
using UnityEditor;
using UnityEngine;

public class RoomAtlasImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/Room/Room3D/")) return;
        var ti = (TextureImporter)assetImporter;
        ti.textureType = TextureImporterType.Default;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.npotScale = TextureImporterNPOTScale.None;
        ti.wrapMode = TextureWrapMode.Clamp;
        ti.maxTextureSize = 2048;
    }
}

public static class RoomBuilder3D
{
    const float W = 3.75f, L = 5.8f, H = 3.0f;
    const float EYE = 1.14f;          // eye height of a 125 cm person
    const float BODY = 1.25f;
    const string Dir = "Assets/Room/Room3D/";

    // atlas rectangles in pixels from the bottom-left corner (written by the texture generator)
    const int AW = 274, AH = 250;
    static readonly Rect FLOOR = new Rect(2, 2, 75, 116);
    static readonly Rect CEIL  = new Rect(79, 2, 75, 116);
    static readonly Rect WEST  = new Rect(156, 2, 116, 60);
    static readonly Rect EAST  = new Rect(156, 64, 116, 60);
    static readonly Rect SOUTH = new Rect(156, 126, 75, 60);
    static readonly Rect NORTH = new Rect(156, 188, 75, 60);

    // plan coordinates (0..W, 0..L, 0..H) -> Unity position (room centred on x/z, floor at y = 0)
    static Vector3 P(float px, float py, float pz) { return new Vector3(px - W / 2f, pz, py - L / 2f); }
    static Vector2 UV(Rect r, float a, float b) { return new Vector2((r.x + a * r.width) / AW, (r.y + b * r.height) / AH); }

    // a quad whose texture u runs c0->c1 and v runs c0->c3 ; double-sided material, so winding doesn't matter
    static GameObject Quad(string name, Transform parent, Material mat, Rect r, Vector3 c0, Vector3 c1, Vector3 c2, Vector3 c3)
    {
        var mesh = new Mesh { name = name };
        mesh.vertices = new[] { c0, c1, c2, c3 };
        mesh.uv = new[] { UV(r, 0, 0), UV(r, 1, 0), UV(r, 1, 1), UV(r, 0, 1) };
        mesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string mp = Dir + "Meshes/" + name + ".asset";
        AssetDatabase.DeleteAsset(mp);
        AssetDatabase.CreateAsset(mesh, mp);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static void Box(Transform parent, string name, Vector3 centre, Vector3 size)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = centre;
        go.AddComponent<BoxCollider>().size = size;
    }

    [MenuItem("Room/Build Walkable Room")]
    public static void Build()
    {
        if (!AssetDatabase.IsValidFolder(Dir + "Meshes")) AssetDatabase.CreateFolder("Assets/Room/Room3D", "Meshes");
        AssetDatabase.ImportAsset(Dir + "room_atlas.png", ImportAssetOptions.ForceUpdate);
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "room_atlas.png");
        if (tex == null) { EditorUtility.DisplayDialog("Room", "Missing " + Dir + "room_atlas.png", "OK"); return; }

        var mat = AssetDatabase.LoadAssetAtPath<Material>(Dir + "RoomWalls_Unlit.mat");
        if (mat == null)
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Texture");
            mat = new Material(sh);
            AssetDatabase.CreateAsset(mat, Dir + "RoomWalls_Unlit.mat");
        }
        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
        if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
        EditorUtility.SetDirty(mat);

        var old = GameObject.Find("Room3D"); if (old != null) Object.DestroyImmediate(old);
        var root = new GameObject("Room3D").transform;

        // surfaces: texture u/v follow the same plan axes the textures were painted on
        Quad("Floor",   root, mat, FLOOR, P(0, 0, 0), P(W, 0, 0), P(W, L, 0), P(0, L, 0));
        Quad("Ceiling", root, mat, CEIL,  P(0, 0, H), P(W, 0, H), P(W, L, H), P(0, L, H));
        Quad("Wall_Left_Window", root, mat, WEST,  P(0, 0, 0), P(0, L, 0), P(0, L, H), P(0, 0, H));
        Quad("Wall_Right",       root, mat, EAST,  P(W, 0, 0), P(W, L, 0), P(W, L, H), P(W, 0, H));
        Quad("Wall_Back_Door",   root, mat, SOUTH, P(0, 0, 0), P(W, 0, 0), P(W, 0, H), P(0, 0, H));
        Quad("Wall_Front_Drawing", root, mat, NORTH, P(0, L, 0), P(W, L, 0), P(W, L, H), P(0, L, H));

        // invisible walls so you can't walk through
        var cols = new GameObject("Colliders").transform; cols.SetParent(root, false);
        float t = 0.5f;
        Box(cols, "Floor",   new Vector3(0, -t / 2, 0), new Vector3(W + 2, t, L + 2));
        Box(cols, "Ceiling", new Vector3(0, H + t / 2, 0), new Vector3(W + 2, t, L + 2));
        Box(cols, "Left",    new Vector3(-W / 2 - t / 2, H / 2, 0), new Vector3(t, H, L + 2));
        Box(cols, "Right",   new Vector3( W / 2 + t / 2, H / 2, 0), new Vector3(t, H, L + 2));
        Box(cols, "Back",    new Vector3(0, H / 2, -L / 2 - t / 2), new Vector3(W + 2, H, t));
        Box(cols, "Front",   new Vector3(0, H / 2,  L / 2 + t / 2), new Vector3(W + 2, H, t));

        // player: 125 cm tall, starts just inside the door, looking into the room
        var oldP = GameObject.Find("Player"); if (oldP != null) Object.DestroyImmediate(oldP);
        var player = new GameObject("Player");
        player.transform.position = new Vector3(1.275f, 0.05f, -2.3f);
        var cc = player.AddComponent<CharacterController>();
        cc.height = BODY; cc.radius = 0.22f; cc.center = new Vector3(0, BODY / 2f, 0); cc.stepOffset = 0.2f;
        var cam = Camera.main;
        if (cam == null) { var cgo = new GameObject("Main Camera"); cgo.tag = "MainCamera"; cam = cgo.AddComponent<Camera>(); }
        foreach (var la in cam.GetComponents<MonoBehaviour>()) if (la != null && la.GetType().Name == "LookAround") Object.DestroyImmediate(la);
        cam.transform.SetParent(player.transform, false);
        cam.transform.localPosition = new Vector3(0, EYE, 0);
        cam.transform.localRotation = Quaternion.identity;
        cam.nearClipPlane = 0.05f;
        cam.fieldOfView = 70f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.95f, 0.92f, 0.86f);
        var walk = player.AddComponent<PlayerWalk>();
        walk.cam = cam.transform;

        // move the curtain / lamp if they are in the scene (new floor-based coordinates)
        var cur = GameObject.Find("Curtain3D"); if (cur != null) cur.transform.position = new Vector3(-1.815f, 1.675f, 1.15f);
        var lamp = GameObject.Find("SunLamp"); if (lamp != null) lamp.transform.position = new Vector3(0f, H - 0.001f, 0f);

        AssetDatabase.SaveAssets();
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.gameObject.scene);
        Selection.activeGameObject = player;
        Debug.Log("Walkable room built. Press Play, click the Game view, walk with W A S D, look with the mouse, Esc to free the mouse.");
    }
}
