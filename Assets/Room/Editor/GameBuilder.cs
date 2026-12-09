// Menu: Room > Build Game
// Builds the whole game into the open scene: the messy objects, where each one belongs,
// the bookshelf / toy storage / pencil cup, the ladder, and the GameManager.
// Run it again any time to rebuild (it replaces the old "Game" object).
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameBuilder
{
    const float W = 3.75f, L = 5.8f;
    const string Dir = "Assets/Room/Game/";
    static Material voxMat, ghostMat;
    static Transform root, itemsRoot, propsRoot;
    static int meshNo, spotNo;

    class Messy { public Grabbable g; public float r; public bool fixedPos; }
    static List<Messy> messy;

    // plan coordinates (0..3.75 across, 0..5.8 from the door wall) -> Unity
    static Vector3 U(float px, float py, float y) { return new Vector3(px - W / 2f, y, py - L / 2f); }

    static float SurfaceY(float px, float py, float fromY, float fallback, float minY)
    {
        if (Physics.Raycast(U(px, py, fromY), Vector3.down, out var hit, fromY + 0.5f, ~0, QueryTriggerInteraction.Ignore) && hit.point.y > minY)
            return hit.point.y;
        return fallback;
    }

    static Mesh Save(Mesh m)
    {
        m.name = (meshNo++).ToString("000") + "_" + m.name;
        AssetDatabase.CreateAsset(m, Dir + "Meshes/" + m.name + ".asset");
        return m;
    }

    static Material Mat(string file, string shader)
    {
        var sh = Shader.Find(shader);
        if (sh == null) { Debug.LogError("Shader not found: " + shader); sh = Shader.Find("Universal Render Pipeline/Unlit"); }
        var m = AssetDatabase.LoadAssetAtPath<Material>(Dir + file);
        if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, Dir + file); }
        else m.shader = sh;
        return m;
    }

    static GameObject Prop(string name, Mesh mesh, Transform parent, Vector3 pos, Quaternion rot)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(pos, rot);
        go.AddComponent<MeshFilter>().sharedMesh = Save(mesh);
        go.AddComponent<MeshRenderer>().sharedMaterial = voxMat;
        return go;
    }

    static float RestOffset(Mesh m, Vector3 euler)
    {
        var q = Quaternion.Euler(euler); var b = m.bounds; float minY = float.MaxValue;
        for (int i = 0; i < 8; i++)
        {
            var c = new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            minY = Mathf.Min(minY, (q * c).y);
        }
        return -minY;
    }

    static float Footprint(Mesh m, Vector3 euler)
    {
        var q = Quaternion.Euler(euler); var b = m.bounds; float ex = 0, ez = 0;
        for (int i = 0; i < 8; i++)
        {
            var c = q * new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z);
            ex = Mathf.Max(ex, Mathf.Abs(c.x)); ez = Mathf.Max(ez, Mathf.Abs(c.z));
        }
        return Mathf.Max(ex, ez);
    }

    static Grabbable Item(string name, Mesh mesh, int area, string kind, string display, Vector3 holdEuler, Vector3 restEuler, Mesh placed = null)
    {
        var go = new GameObject(name);
        go.transform.SetParent(itemsRoot, false);
        mesh = Save(mesh);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = voxMat;
        var b = mesh.bounds;
        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.center = b.center; bc.size = Vector3.Max(b.size * 1.3f, Vector3.one * 0.07f);
        var g = go.AddComponent<Grabbable>();
        g.area = area; g.kind = kind; g.displayName = display;
        g.size = Mathf.Max(b.size.x, b.size.y, b.size.z);
        g.holdEuler = holdEuler; g.restEuler = restEuler; g.restOffset = RestOffset(mesh, restEuler);
        if (placed != null) g.placedMesh = Save(placed);
        messy.Add(new Messy { g = g, r = Footprint(mesh, restEuler) });
        return g;
    }

    static PlaceSpot Spot(Grabbable g, Transform parent, Vector3 localPos, Quaternion localRot, string group, string label, bool vanish = false, Vector3 vanishOffset = default)
    {
        var go = new GameObject("Spot_" + g.name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos; go.transform.localRotation = localRot;
        var mesh = g.placedMesh != null ? g.placedMesh : g.GetComponent<MeshFilter>().sharedMesh;
        var gh = new GameObject("Ghost");
        gh.transform.SetParent(go.transform, false);
        gh.transform.localScale = Vector3.one * 1.03f;
        gh.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = gh.AddComponent<MeshRenderer>(); r.sharedMaterial = ghostMat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var b = mesh.bounds;
        var bc = go.AddComponent<BoxCollider>();
        bc.isTrigger = true; bc.center = b.center; bc.size = Vector3.Max(b.size * 1.4f, Vector3.one * 0.12f);
        var s = go.AddComponent<PlaceSpot>();
        s.area = g.area; s.kind = g.kind; s.group = group; s.label = label; s.order = spotNo++;
        s.ghost = r; s.vanish = vanish; s.vanishOffset = vanishOffset;
        return s;
    }

    static void BuildGirl()
    {
        var walk = Object.FindFirstObjectByType<PlayerWalk>();
        if (walk == null) return;
        var oldGirl = walk.transform.Find("Girl"); if (oldGirl != null) Object.DestroyImmediate(oldGirl.gameObject);
        var oldHold = walk.transform.Find("Hold Point"); if (oldHold != null) Object.DestroyImmediate(oldHold.gameObject);
        var girl = new GameObject("Girl").transform; girl.SetParent(walk.transform, false);
        Transform Part(string n, Mesh m, Vector3 p)
        {
            var go = new GameObject(n); go.transform.SetParent(girl, false); go.transform.localPosition = p;
            go.AddComponent<MeshFilter>().sharedMesh = Save(m);
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = voxMat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.layer = 2;
            return go.transform;
        }
        Part("Body", GameModels.GirlBody(), Vector3.zero);
        walk.legL = Part("Leg L", GameModels.GirlLeg(), new Vector3(-0.07f, 0.45f, 0f));
        walk.legR = Part("Leg R", GameModels.GirlLeg(), new Vector3(0.07f, 0.45f, 0f));
        walk.armL = Part("Arm L", GameModels.GirlArm(), new Vector3(-0.145f, 0.95f, 0f));
        walk.armR = Part("Arm R", GameModels.GirlArm(), new Vector3(0.145f, 0.95f, 0f));
        girl.gameObject.layer = 2;
        walk.model = girl;
        var hold = new GameObject("Hold Point").transform; hold.SetParent(walk.transform, false);
        hold.localPosition = new Vector3(0f, 0.82f, 0.22f);
        hold.gameObject.layer = 2;
        walk.holdPoint = hold;
        walk.thirdPerson = true;
        // start a little way into the room, looking towards the window and the desk
        walk.transform.SetPositionAndRotation(U(2.55f, 1.35f, 0.05f), Quaternion.Euler(0f, -10f, 0f));
        // camera starts behind her (same spot the game uses), so the Game view looks right before Play
        var cam = walk.cam != null ? walk.cam : (Camera.main != null ? Camera.main.transform : null);
        if (cam != null) { cam.localPosition = new Vector3(0.15f, 1.955f, -1.094f); cam.localRotation = Quaternion.Euler(18f, 0f, 0f); }
        EditorUtility.SetDirty(walk);
    }

    static void SetLayer(string name, int layer)
    {
        var go = GameObject.Find(name);
        if (go != null) foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
    }

    [MenuItem("Room/Build Game")]
    public static void Build()
    {
        if (EditorApplication.isPlaying) { EditorUtility.DisplayDialog("Room", "Stop Play mode first.", "OK"); return; }
        if (!AssetDatabase.IsValidFolder("Assets/Room/Game")) AssetDatabase.CreateFolder("Assets/Room", "Game");
        AssetDatabase.DeleteAsset(Dir + "Meshes");
        AssetDatabase.CreateFolder("Assets/Room/Game", "Meshes");
        voxMat = Mat("VoxelMat.mat", "Room/VoxelUnlit");
        ghostMat = Mat("GhostMat.mat", "Room/GhostUnlit");
        meshNo = 0; spotNo = 0; messy = new List<Messy>();

        var old = GameObject.Find("Game"); if (old != null) Object.DestroyImmediate(old);

        // furniture needs colliders so things can sit on it
        foreach (var n in new[] { "LoftBed", "Desk", "Chair", "Wardrobe" })
        {
            var go = GameObject.Find(n); if (go == null) { Debug.LogWarning("Not in scene: " + n); continue; }
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                if (mf.GetComponent<Collider>() == null) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }
        Physics.SyncTransforms();

        // measure real surfaces of the furniture
        float mattress = SurfaceY(0.725f, 1.15f, 2.9f, 1.3f, 0.6f);
        float desk = SurfaceY(1.0f, 5.55f, 0.85f, 0.72f, 0.4f);
        float chair = SurfaceY(0.85f, 4.82f, 0.62f, -1f, 0.25f);
        float under = SurfaceY(0.9f, 0.8f, Mathf.Max(0.4f, mattress - 0.4f), 0f, -0.1f);
        if (under > 0.3f) under = 0f;
        Debug.Log($"Build Game: mattress {mattress:F2}  desk {desk:F2}  chair {chair:F2}  under-bed floor {under:F2}");

        root = new GameObject("Game").transform;
        itemsRoot = new GameObject("Messy Things").transform; itemsRoot.SetParent(root, false);
        propsRoot = new GameObject("Furniture Bits").transform; propsRoot.SetParent(root, false);
        var flatHold = new Vector3(-60f, 0f, 0f);
        var upHold = new Vector3(15f, -25f, 0f);

        // ---------------------------------------------------------------- 1. desk
        float cupY = SurfaceY(1.22f, 5.6f, 0.85f, desk, 0.4f);
        var cup = Prop("Pencil Cup", GameModels.PencilCup(), propsRoot, U(1.22f, 5.6f, cupY), Quaternion.identity);
        string[] pc = { "F2C94C", "D9534F", "4F74B8", "6AA84F", "E58FB0" };
        Vector3[] po = { new Vector3(-0.012f, 0.008f, -0.01f), new Vector3(0.012f, 0.008f, -0.01f), new Vector3(0f, 0.008f, 0.014f), new Vector3(-0.014f, 0.008f, 0.01f), new Vector3(0.014f, 0.008f, 0.012f) };
        for (int i = 0; i < 5; i++)
        {
            var g = Item("Pencil " + (i + 1), GameModels.Pencil(GameModels.H(pc[i]), 100 + i), 0, "pencil", "a pencil", upHold, new Vector3(0, 0, 90));
            Spot(g, cup.transform, po[i], Quaternion.Euler((i % 2 == 0 ? 7 : -7), 0, (i < 2 ? -8 : 8)), "cup", "put it in the pencil cup");
        }
        float nbY = SurfaceY(0.78f, 5.55f, 0.85f, desk, 0.4f);
        var nbRoot = new GameObject("Notebook Stack").transform; nbRoot.SetParent(propsRoot, false);
        nbRoot.SetPositionAndRotation(U(0.78f, 5.55f, nbY), Quaternion.Euler(0, 8, 0));
        string[] nc = { "F2A7BE", "8DB8DA" };
        for (int i = 0; i < 2; i++)
        {
            var g = Item("Notebook " + (i + 1), GameModels.Notebook(GameModels.H(nc[i]), 110 + i), 0, "notebook", "a notebook", flatHold, Vector3.zero);
            Spot(g, nbRoot, new Vector3(0, i * 0.0125f, 0), Quaternion.Euler(0, i * 6, 0), "notebooks", "stack it on the desk");
        }
        float pfY = SurfaceY(0.5f, 5.68f, 0.85f, desk, 0.4f);
        var frameRoot = new GameObject("Frame Spot").transform; frameRoot.SetParent(propsRoot, false);
        frameRoot.position = U(0.5f, 5.68f, pfY);
        var pf = Item("Photo Frame", GameModels.PhotoFrame(), 0, "frame", "the photo frame", new Vector3(5, 0, 0), new Vector3(90, 0, 0));
        Spot(pf, frameRoot, Vector3.zero, Quaternion.Euler(8, -25, 0), "frame", "stand it on the desk");

        // ---------------------------------------------------------------- 2. under the bed
        var chest = Prop("Toy Chest", GameModels.ToyChest(), propsRoot, U(0.55f, 0.5f, under), Quaternion.Euler(0, -90, 0));
        var dolls = new[] { ("E58FB0", "6B4226"), ("7FB3D5", "E8C872") };
        for (int i = 0; i < 2; i++)
        {
            var g = Item("Doll " + (i + 1), GameModels.Doll(GameModels.H(dolls[i].Item1), GameModels.H(dolls[i].Item2), 120 + i), 1, "doll", "a doll", new Vector3(5, 0, 0), new Vector3(-90, 0, 0));
            Spot(g, chest.transform, new Vector3(i == 0 ? -0.1f : 0.1f, 0.30f, 0f), Quaternion.Euler(0, i == 0 ? 10 : -10, 0), "dolls", "sit it on the toy chest");
        }
        var tub = Prop("Lego Tub", GameModels.LegoTub(), propsRoot, U(1.0f, 0.45f, under), Quaternion.Euler(0, 0, 0));
        string[] lc = { "D9534F", "F2C94C", "4F74B8", "6AA84F", "F2F2F2", "F08A24" };
        for (int i = 0; i < 6; i++)
        {
            var g = Item("Lego " + (i + 1), GameModels.Lego(GameModels.H(lc[i]), 130 + i), 1, "lego", "a Lego brick", upHold, i % 2 == 0 ? Vector3.zero : new Vector3(0, 0, 90));
            float x = -0.1f + (i % 3) * 0.1f, z = i < 3 ? -0.05f : 0.05f;
            Spot(g, tub.transform, new Vector3(x, 0.01f + (i >= 3 ? 0.0f : 0f), z), Quaternion.Euler(0, (i * 13) % 20 - 10, 0), "legos", "put it in the Lego tub");
        }
        var tray = Prop("Puzzle Board", GameModels.PuzzleTray(), propsRoot, U(0.95f, 1.1f, under), Quaternion.Euler(0, -90, 0));
        for (int q = 0; q < 4; q++)
        {
            var g = Item("Puzzle Piece " + (q + 1), GameModels.PuzzlePiece(q), 1, "puzzle" + q, "a puzzle piece", flatHold, Vector3.zero);
            float x = q % 2 == 0 ? -0.0675f : 0.0675f, z = q < 2 ? 0.0675f : -0.0675f;
            Spot(g, tray.transform, new Vector3(x, 0.008f, z), Quaternion.identity, "puzzle" + q, "fit the piece into the puzzle");
        }

        // ---------------------------------------------------------------- 3. the pink closet (right wall, door faces -X)
        var closet = new GameObject("Closet Hangers").transform; closet.SetParent(propsRoot, false);
        closet.position = U(3.18f, 4.95f, 0f);
        string[] clothes = { "tshirt", "dress", "sweater", "skirt", "pants", "socks" };
        string[] cname = { "the pink T-shirt", "the red dress", "the striped sweater", "the purple skirt", "the jeans", "the socks" };
        var hang = Quaternion.LookRotation(Vector3.up, Vector3.left);
        for (int i = 0; i < 6; i++)
        {
            var g = Item("Clothes - " + clothes[i], GameModels.Garment(clothes[i], 140 + i), 2, clothes[i], cname[i], flatHold, Vector3.zero);
            float z = -0.5f + (i % 3) * 0.5f, y = i < 3 ? 1.42f : 0.82f;
            Spot(g, closet, new Vector3(0f, y, z), hang, clothes[i], "hang it in the closet", true, new Vector3(0.4f, 0f, 0f));
        }

        // ---------------------------------------------------------------- 4. the bookshelf next to the closet
        var shelf = Prop("Bookshelf", GameModels.Bookshelf(), propsRoot, U(3.75f, 3.675f, 0f), Quaternion.identity);
        shelf.layer = 2;
        var sc = shelf.AddComponent<BoxCollider>(); sc.center = new Vector3(-0.175f, 0.525f, 0f); sc.size = new Vector3(0.35f, 1.05f, 0.85f);
        string[] bc = { "F2D16B", "F4A261", "8AB17D", "6FA8DC", "E76F51", "B497D6" };
        for (int i = 0; i < 6; i++)
        {
            var g = Item("Berenstain Bears book " + (i + 1), GameModels.Book(GameModels.H(bc[i]), 0.02f, 0.21f, 0.17f, GameModels.H("FBF6E9"), 150 + i, true), 3, "bearbook", "a Berenstain Bears book", new Vector3(10, -60, 0), new Vector3(90, 0, 0));
            Spot(g, shelf.transform, new Vector3(-0.17f, 0.38f, -0.36f + i * 0.024f), Quaternion.identity, "bearbooks", "put it with the Berenstain Bears books");
        }
        string[] ac = { "2F4858", "8D2B2B", "3E5641" };
        for (int i = 0; i < 3; i++)
        {
            var g = Item("Art book " + (i + 1), GameModels.Book(GameModels.H(ac[i]), 0.035f, 0.28f, 0.22f, GameModels.H("D4B24C"), 160 + i, false), 3, "artbook", "an art book", new Vector3(10, -60, 0), new Vector3(90, 0, 0));
            Spot(g, shelf.transform, new Vector3(-0.16f, 0.05f, -0.37f + i * 0.04f), Quaternion.identity, "artbooks", "put it on the bottom shelf");
        }
        var lbox = Prop("Letter Box", GameModels.LetterBox(), shelf.transform, Vector3.zero, Quaternion.identity);
        lbox.transform.localPosition = new Vector3(-0.17f, 0.72f, 0.2f);
        for (int i = 0; i < 4; i++)
        {
            var g = Item("Letter " + (i + 1), GameModels.Envelope(170 + i), 3, "letter", "a letter from a friend", new Vector3(0, -70, 0), new Vector3(0, 0, 90));
            Spot(g, lbox.transform, new Vector3(-0.045f + i * 0.03f, 0.01f, 0f), Quaternion.identity, "letters", "put it in the letter box");
        }

        // ---------------------------------------------------------------- 5. the bed (top bunk)
        var bedRoot = new GameObject("Bed Spots").transform; bedRoot.SetParent(propsRoot, false);
        var pink = GameModels.H("E8A0B4"); var pinkW = GameModels.H("FBEFF2");
        var yel = GameModels.H("F3E3A1"); var yelD = GameModels.H("E2B84A");
        float bedY(float px, float py) { return SurfaceY(px, py, 2.9f, mattress, 0.6f); }
        var b1 = Item("Pink Blanket", GameModels.BlanketLump(pink, pinkW, 0.3f, 0.24f, 0.26f, 180), 4, "blanket", "the pink blanket", new Vector3(-30, 0, 0), Vector3.zero, GameModels.BlanketSpread(pink, pinkW, 1.2f, 1.1f, 181));
        var s1 = Spot(b1, bedRoot, Vector3.zero, Quaternion.identity, "blanket", "spread it on the bed"); s1.transform.position = U(0.725f, 1.15f, bedY(0.725f, 1.15f));
        var b2 = Item("Yellow Blanket", GameModels.BlanketLump(yel, yelD, 0.22f, 0.2f, 0.2f, 182), 4, "blanket2", "the yellow blanket", new Vector3(-30, 0, 0), Vector3.zero, GameModels.BlanketFolded(yel, yelD, 0.5f, 0.3f, 183));
        var s2 = Spot(b2, bedRoot, Vector3.zero, Quaternion.identity, "blanket2", "fold it at the end of the bed"); s2.transform.position = U(0.725f, 1.84f, bedY(0.725f, 1.84f));
        var pil = Item("Pillow", GameModels.Pillow(), 4, "pillow", "the pillow", new Vector3(-40, 0, 0), new Vector3(0, 0, 0));
        var s3 = Spot(pil, bedRoot, Vector3.zero, Quaternion.identity, "pillow", "put it at the head of the bed"); s3.transform.position = U(0.725f, 0.3f, bedY(0.725f, 0.3f));
        var pan = Item("Panda", GameModels.Panda(), 4, "panda", "the panda", new Vector3(5, 0, 0), new Vector3(-90, 0, 0));
        var s4 = Spot(pan, bedRoot, Vector3.zero, Quaternion.Euler(0, -90, 0), "panda", "sit it by the pillow"); s4.transform.position = U(0.3f, 0.52f, bedY(0.3f, 0.52f));
        var bun = Item("Bunny", GameModels.Bunny(), 4, "bunny", "the bunny", new Vector3(5, 0, 0), new Vector3(-90, 0, 0));
        var s5 = Spot(bun, bedRoot, Vector3.zero, Quaternion.Euler(0, -90, 0), "bunny", "sit it by the pillow"); s5.transform.position = U(1.12f, 0.52f, bedY(1.12f, 0.52f));

        // ladder: click to climb up to the top bunk
        var ladder = new GameObject("Ladder (click to climb)"); ladder.transform.SetParent(propsRoot, false);
        ladder.transform.position = U(1.45f, 1.575f, mattress * 0.5f);
        var lc2 = ladder.AddComponent<BoxCollider>(); lc2.isTrigger = true; lc2.size = new Vector3(0.16f, mattress, 0.6f);
        ladder.AddComponent<LadderSpot>();
        var plat = new GameObject("Ladder Step (player stands here)"); plat.transform.SetParent(propsRoot, false);
        plat.layer = 2;
        plat.transform.position = U(1.75f, 1.575f, mattress - 0.53f);
        var pcol = plat.AddComponent<BoxCollider>(); pcol.size = new Vector3(0.5f, 0.06f, 0.6f);

        // ---------------------------------------------------------------- messy room: scatter everything on the floor
        if (chair > 0.25f)
        {
            var m = messy.Find(x => x.g.kind == "sweater");
            if (m != null) { m.fixedPos = true; m.g.transform.SetPositionAndRotation(U(0.85f, 4.82f, chair + m.g.restOffset), Quaternion.Euler(0, 35, 0)); }
        }
        Scatter();

        // ---------------------------------------------------------------- layers, manager, save
        foreach (var n in new[] { "Room3D", "LoftBed", "Desk", "Chair", "Wardrobe", "Curtain3D", "SunLamp", "Player" }) SetLayer(n, 2);
        BuildGirl();
        var gmGo = new GameObject("GameManager"); gmGo.transform.SetParent(root, false);
        var gm = gmGo.AddComponent<GameManager>();
        gm.walk = Object.FindFirstObjectByType<PlayerWalk>();
        gm.cam = Camera.main;
        gm.ladderPlatform = pcol;
        gm.ladderTopPos = U(1.75f, 1.575f, mattress - 0.5f + 0.02f);
        gm.ladderBottomPos = U(1.95f, 1.575f, 0.05f);
        if (gm.walk == null) Debug.LogWarning("No Player found. Run Room > Build Walkable Room first.");

        var scene = EditorSceneManager.GetActiveScene();
        var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        if (!list.Exists(s => s.path == scene.path)) { list.Insert(0, new EditorBuildSettingsScene(scene.path, true)); EditorBuildSettings.scenes = list.ToArray(); }

        PlayerSettings.runInBackground = true;   // keep playing when the window isn't focused
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("Game built: " + messy.Count + " things to put back. Press Play.");
    }

    static void Scatter()
    {
        // open floor (plan coordinates): x0, x1, y0, y1
        var rects = new[] { new Vector4(1.6f, 3.1f, 0.95f, 4.0f), new Vector4(0.45f, 1.5f, 2.2f, 4.4f), new Vector4(1.5f, 2.95f, 4.2f, 5.55f) };
        float total = 0; foreach (var r in rects) total += (r.y - r.x) * (r.w - r.z);
        var rng = new System.Random(12);
        var done = new List<(Vector2 p, float r)>();
        messy.Sort((a, b) => b.r.CompareTo(a.r));
        foreach (var m in messy)
        {
            if (m.fixedPos) continue;
            Vector2 best = Vector2.zero; float bestGap = -9f;
            for (int k = 0; k < 600; k++)
            {
                float pick = (float)rng.NextDouble() * total; Vector4 rc = rects[0];
                foreach (var r in rects) { float a = (r.y - r.x) * (r.w - r.z); if (pick <= a) { rc = r; break; } pick -= a; }
                float rr = Mathf.Min(m.r, 0.4f);
                var p = new Vector2(Mathf.Lerp(rc.x + rr, rc.y - rr, (float)rng.NextDouble()), Mathf.Lerp(rc.z + rr, rc.w - rr, (float)rng.NextDouble()));
                float gap = 9f;
                foreach (var d in done) gap = Mathf.Min(gap, Vector2.Distance(p, d.p) - d.r - m.r);
                if (gap > bestGap) { bestGap = gap; best = p; }
                if (gap > 0.05f) break;
            }
            done.Add((best, m.r));
            float yaw = (float)rng.NextDouble() * 360f;
            float y = SurfaceY(best.x, best.y, 0.3f, 0f, -0.1f);
            m.g.transform.SetPositionAndRotation(U(best.x, best.y, y + m.g.restOffset), Quaternion.Euler(m.g.restEuler.x, yaw, m.g.restEuler.z));
        }
    }

    // ---------------------------------------------------------------- testing helpers (work in Play mode)
    [MenuItem("Room/Debug/Continue (same as clicking)")]
    static void DbgClick() { if (GameManager.Instance != null) GameManager.Instance.DebugClick(); }

    [MenuItem("Room/Debug/Finish Current Area")]
    static void DbgFinish() { if (GameManager.Instance != null) GameManager.Instance.DebugFinishArea(); }

    [MenuItem("Room/Debug/Auto Test (plays everything, saves screenshots)")]
    static void DbgAuto() { if (GameManager.Instance != null) GameManager.Instance.DebugAutoTest(); }

    [MenuItem("Room/Debug/Climb Ladder Up or Down")]
    static void DbgClimb() { if (GameManager.Instance != null) GameManager.Instance.DebugClimb(); }

    [MenuItem("Room/Build Mac App")]
    static void BuildMac()
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.SaveScene(scene);
        var opts = new BuildPlayerOptions
        {
            scenes = new[] { scene.path },
            locationPathName = "Builds/Where Things Belong.app",
            target = BuildTarget.StandaloneOSX,
            options = BuildOptions.None
        };
        var report = BuildPipeline.BuildPlayer(opts);
        Debug.Log("Mac build: " + report.summary.result + "  ->  " + System.IO.Path.GetFullPath("Builds"));
    }
}
