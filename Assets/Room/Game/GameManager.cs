// Runs the whole game: title, intro, the 5 tidy-up areas, memories and the ending.
// Built by the menu  Room > Build Game.  The words are in Memories.cs.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    public PlayerWalk walk;
    public Camera cam;
    public Collider ladderPlatform;
    public Vector3 ladderTopPos, ladderBottomPos;
    public float reach = 2.6f;

    enum State { Title, Intro, Playing, Memory, Ending }
    State state = State.Title;
    int area;                       // first area that isn't finished yet (5 = all done)
    readonly bool[] areaDone = new bool[5];
    int doneCount;
    float stateTime, bannerUntil, hintUntil;
    int memoryIndex;
    bool busy, onLadder;

    readonly List<Grabbable> items = new List<Grabbable>();
    readonly List<PlaceSpot> spots = new List<PlaceSpot>();
    Grabbable held, hoverItem;
    PlaceSpot hoverSpot;
    bool hoverLadder;
    string hoverMsg;

    MaterialPropertyBlock mpb;
    readonly List<Renderer> roomRenderers = new List<Renderer>();
    readonly List<Color> roomBase = new List<Color>();
    Color tint, tintTarget;
    static readonly Color TintStart = new Color(0.80f, 0.81f, 0.88f, 1f);
    static readonly Color TintEnd = new Color(1.06f, 1.00f, 0.92f, 1f);

    Texture2D whiteTex, arrowTex;
    GUIStyle sArrow, sTitle, sBig, sText, sSmall, sCenter, sPrompt, sHud, sHudBold;

    static readonly string[] BlockerNames = { "Room3D", "LoftBed", "Desk", "Chair", "Wardrobe", "Curtain3D", "SunLamp", "Player" };

    void Awake()
    {
        Instance = this;
        mpb = new MaterialPropertyBlock();
        whiteTex = new Texture2D(1, 1);
        whiteTex.SetPixel(0, 0, Color.white);
        whiteTex.Apply();
        // a little down-pointing arrow
        arrowTex = new Texture2D(32, 32) { filterMode = FilterMode.Point };
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                // y = 0 is the bottom row: tip of the arrow
                bool head = y < 18 && Mathf.Abs(x - 15.5f) <= y * 0.9f;
                bool stem = y >= 17 && Mathf.Abs(x - 15.5f) <= 5f;
                bool edge = (head && !(y < 17 && Mathf.Abs(x - 15.5f) <= y * 0.9f - 2f)) || (stem && Mathf.Abs(x - 15.5f) > 3f) || (stem && y > 29);
                arrowTex.SetPixel(x, y, head || stem ? (edge ? new Color(0.35f, 0.2f, 0f, 1f) : Color.white) : Color.clear);
            }
        arrowTex.Apply();
    }

    void Start()
    {
        if (cam == null) cam = Camera.main;
        if (walk == null) walk = FindFirstObjectByType<PlayerWalk>();
        items.AddRange(FindObjectsByType<Grabbable>(FindObjectsSortMode.None));
        spots.AddRange(FindObjectsByType<PlaceSpot>(FindObjectsSortMode.None));
        spots.Sort((a, b) => a.order.CompareTo(b.order));

        // furniture, walls and the player don't block clicking on objects
        foreach (var n in BlockerNames)
        {
            var go = GameObject.Find(n);
            if (go != null) foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;
        }

        foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None))
        {
            if (r.GetComponentInParent<Grabbable>() != null || r.GetComponentInParent<PlaceSpot>() != null) continue;
            var m = r.sharedMaterial;
            if (m == null || !m.HasProperty("_BaseColor")) continue;
            roomRenderers.Add(r);
            roomBase.Add(m.GetColor("_BaseColor"));
        }
        tint = tintTarget = TintStart;
        ApplyTint();

        if (ladderPlatform != null) ladderPlatform.enabled = false;
        if (walk != null) walk.frozen = true;
        if (RenderSettings.skybox != null && cam != null) cam.clearFlags = CameraClearFlags.Skybox;
        SetState(State.Title);
    }

    bool Third { get { return walk != null && walk.thirdPerson && walk.holdPoint != null; } }
    Transform HoldParent { get { return Third ? walk.holdPoint : cam.transform; } }
    Vector3 HoldPos(Grabbable g)
    {
        return Third ? new Vector3(0f, 0f, 0.05f + g.size * 0.5f) : new Vector3(0.13f, -0.15f, 0.30f + g.size * 0.85f);
    }

    // memories: the pixel room disappears and the real scanned room (the HDRI sky) shows around you
    static readonly string[] RevealHide = { "Room3D", "LoftBed", "Desk", "Chair", "Wardrobe", "Curtain3D", "SunLamp", "Messy Things", "Furniture Bits" };
    readonly List<Renderer> revealRenderers = new List<Renderer>();
    readonly List<bool> revealWasOn = new List<bool>();
    bool revealed;

    void Reveal(bool on)
    {
        if (on == revealed || RenderSettings.skybox == null) return;
        revealed = on;
        if (on)
        {
            revealRenderers.Clear(); revealWasOn.Clear();
            foreach (var n in RevealHide)
            {
                var go = GameObject.Find(n); if (go == null) continue;
                foreach (var r in go.GetComponentsInChildren<Renderer>()) { revealRenderers.Add(r); revealWasOn.Add(r.enabled); r.enabled = false; }
            }
        }
        else
            for (int i = 0; i < revealRenderers.Count; i++) if (revealRenderers[i] != null) revealRenderers[i].enabled = revealWasOn[i];
    }

    void SetState(State s)
    {
        state = s;
        stateTime = 0f;
        Reveal(s == State.Memory);
        if (walk != null) walk.frozen = (s != State.Playing && s != State.Ending);
    }

    // ------------------------------------------------------------------ input
#if ENABLE_INPUT_SYSTEM
    static bool LClick() { var m = Mouse.current; return m != null && m.leftButton.wasPressedThisFrame; }
    static bool RClick() { var m = Mouse.current; return m != null && m.rightButton.wasPressedThisFrame; }
    static bool KeyDown(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }
    static bool Continue() { return LClick() || KeyDown(Key.Space) || KeyDown(Key.Enter); }
    static bool HintKey() { return KeyDown(Key.H); }
    static bool DropKey() { return RClick() || KeyDown(Key.Q); }
    static bool DownKey() { return KeyDown(Key.Space) || KeyDown(Key.S); }
    static bool RestartKey() { return KeyDown(Key.R); }
#else
    static bool LClick() { return Input.GetMouseButtonDown(0); }
    static bool Continue() { return LClick() || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return); }
    static bool HintKey() { return Input.GetKeyDown(KeyCode.H); }
    static bool DropKey() { return Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.Q); }
    static bool DownKey() { return Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.S); }
    static bool RestartKey() { return Input.GetKeyDown(KeyCode.R); }
#endif

    // ------------------------------------------------------------------ loop
    void Update()
    {
        stateTime += Time.deltaTime;
        tint = Color.Lerp(tint, tintTarget, Time.deltaTime * 0.7f);
        ApplyTint();

        switch (state)
        {
            case State.Title:
                if (Continue()) SetState(State.Intro);
                break;
            case State.Intro:
                if (Continue()) { if (TextDone(IntroText())) StartArea(); else stateTime = 999f; }
                break;
            case State.Playing:
                if (held != null && held.transform.parent != HoldParent)
                {
                    held.transform.SetParent(HoldParent, false);
                    held.transform.localPosition = HoldPos(held);
                    held.transform.localRotation = Quaternion.Euler(held.holdEuler);
                }
                Interact();
                break;
            case State.Memory:
                if (stateTime > 0.6f && Continue())
                {
                    if (!TextDone(MemoryText())) stateTime = 999f;
                    else if (area >= 5) { SetState(State.Ending); tintTarget = TintEnd * 1.04f; }
                    else StartArea();
                }
                break;
            case State.Ending:
                if (RestartKey())
                {
                    var sc = SceneManager.GetActiveScene();
                    if (sc.buildIndex >= 0) SceneManager.LoadScene(sc.buildIndex); else SceneManager.LoadScene(sc.name);
                }
                break;
        }
        UpdateVisuals();
    }

    void StartArea()
    {
        SetState(State.Playing);
        if (doneCount == 0) bannerUntil = Time.time + 6f;
    }

    void Interact()
    {
        hoverItem = null; hoverSpot = null; hoverLadder = false; hoverMsg = null;
        if (onLadder && DownKey()) { ClimbDown(); return; }
        if (cam == null) return;

        var ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        float rr = reach + (walk != null ? walk.currentCamDistance : 0f);
        var hits = Physics.RaycastAll(ray, rr, 1, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        if (held != null)
        {
            foreach (var h in hits)
            {
                var s = h.collider.GetComponentInParent<PlaceSpot>();
                if (s == null || s.kind != held.kind) continue;
                var free = FreeSpot(s);
                if (free != null) { hoverSpot = free; break; }
            }
            if (LClick() && hoverSpot != null && !busy) StartCoroutine(Place(held, hoverSpot));
            else if (DropKey() && !busy) Drop();
        }
        else
        {
            foreach (var h in hits)
            {
                var g = h.collider.GetComponentInParent<Grabbable>();
                if (g != null && !g.placed)
                {
                    hoverItem = g;
                    break;
                }
                if (h.collider.GetComponentInParent<LadderSpot>() != null && !onLadder) { hoverLadder = true; break; }
            }
            if (LClick() && !busy)
            {
                if (hoverItem != null) PickUp(hoverItem);
                else if (hoverLadder) ClimbUp();
            }
        }
        if (HintKey()) hintUntil = Time.time + 4f;
    }

    PlaceSpot FreeSpot(PlaceSpot s)
    {
        if (s.filledBy == null) return s;
        foreach (var sp in spots)
            if (sp.filledBy == null && sp.kind == s.kind && sp.group == s.group) return sp;
        return null;
    }

    PlaceSpot AnyFreeSpot(Grabbable g)
    {
        foreach (var sp in spots) if (sp.filledBy == null && sp.kind == g.kind) return sp;
        return null;
    }

    // ------------------------------------------------------------------ actions
    void PickUp(Grabbable g)
    {
        held = g;
        var c = g.GetComponent<Collider>(); if (c != null) c.enabled = false;
        g.transform.SetParent(HoldParent, true);
        StartCoroutine(MoveLocal(g.transform, HoldPos(g), Quaternion.Euler(g.holdEuler), 0.18f));
    }

    IEnumerator MoveLocal(Transform t, Vector3 p, Quaternion r, float dur)
    {
        Vector3 p0 = t.localPosition; Quaternion r0 = t.localRotation; Transform par = t.parent;
        for (float k = 0; k < 1f; k += Time.deltaTime / dur)
        {
            if (t.parent != par) yield break;
            float e = Mathf.SmoothStep(0, 1, k);
            t.localPosition = Vector3.Lerp(p0, p, e);
            t.localRotation = Quaternion.Slerp(r0, r, e);
            yield return null;
        }
        if (t.parent == par) { t.localPosition = p; t.localRotation = r; }
    }

    IEnumerator Place(Grabbable g, PlaceSpot s)
    {
        busy = true;
        held = null;
        s.filledBy = g;
        g.placed = true;
        g.transform.SetParent(s.transform.parent, true);
        Vector3 p0 = g.transform.position; Quaternion r0 = g.transform.rotation;
        Vector3 p1 = s.transform.position; Quaternion r1 = s.transform.rotation;
        if (g.placedMesh != null) g.GetComponent<MeshFilter>().sharedMesh = g.placedMesh;
        for (float k = 0; k < 1f; k += Time.deltaTime / 0.35f)
        {
            float e = Mathf.SmoothStep(0, 1, k);
            g.transform.position = Vector3.Lerp(p0, p1, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * 0.06f;
            g.transform.rotation = Quaternion.Slerp(r0, r1, e);
            yield return null;
        }
        g.transform.SetPositionAndRotation(p1, r1);
        if (s.vanish)
        {
            Vector3 s0 = g.transform.localScale;
            for (float k = 0; k < 1f; k += Time.deltaTime / 0.4f)
            {
                g.transform.position = p1 + s.vanishOffset * k;
                g.transform.localScale = s0 * (1f - 0.9f * k);
                yield return null;
            }
            g.gameObject.SetActive(false);
        }
        busy = false;
        CheckArea(g.area);
    }

    void Drop()
    {
        var g = held; held = null;
        g.transform.SetParent(transform.parent, true);
        Vector3 fwd = walk.transform.forward;
        Vector3 from = walk.transform.position + Vector3.up * 1.0f + fwd * 0.45f;
        float y = 0f;
        if (Physics.Raycast(from, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) { y = hit.point.y; from = hit.point; }
        float yaw = cam.transform.eulerAngles.y + Random.Range(-40f, 40f);
        g.transform.SetPositionAndRotation(new Vector3(from.x, y + g.restOffset, from.z), Quaternion.Euler(g.restEuler.x, yaw, g.restEuler.z));
        var c = g.GetComponent<Collider>(); if (c != null) c.enabled = true;
    }

    void CheckArea(int a)
    {
        if (a < 0 || a > 4 || areaDone[a]) return;
        foreach (var g in items) if (g.area == a && !g.placed) return;
        areaDone[a] = true;
        StartCoroutine(AreaDone(a));
    }

    IEnumerator AreaDone(int a)
    {
        busy = true;
        yield return new WaitForSeconds(0.9f);
        memoryIndex = a;
        doneCount++;
        area = 0; while (area < 5 && areaDone[area]) area++;
        tintTarget = Color.Lerp(TintStart, TintEnd, doneCount / 5f);
        if (onLadder) ClimbDown();
        busy = false;
        SetState(State.Memory);
    }

    void ClimbUp()
    {
        onLadder = true;
        walk.lockMove = true;
        if (ladderPlatform != null) ladderPlatform.enabled = true;
        Teleport(ladderTopPos);
    }

    void ClimbDown()
    {
        onLadder = false;
        walk.lockMove = false;
        Teleport(ladderBottomPos);
        if (ladderPlatform != null) ladderPlatform.enabled = false;
    }

    void Teleport(Vector3 p)
    {
        var cc = walk.GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;
        walk.transform.position = p;
        if (cc != null) cc.enabled = true;
    }

    // ------------------------------------------------------------------ visuals
    void ApplyTint()
    {
        for (int i = 0; i < roomRenderers.Count; i++)
        {
            var r = roomRenderers[i]; if (r == null) continue;
            var b = roomBase[i];
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", new Color(b.r * tint.r, b.g * tint.g, b.b * tint.b, b.a));
            r.SetPropertyBlock(mpb);
        }
        Shader.SetGlobalColor("_RoomTintAdd", new Color(tint.r - 1f, tint.g - 1f, tint.b - 1f, 0f));
    }

    void UpdateVisuals()
    {
        float t = Time.time;
        bool hint = t < hintUntil;
        foreach (var g in items)
        {
            if (g == null || !g.gameObject.activeSelf) continue;
            var r = g.GetComponent<Renderer>(); if (r == null) continue;
            float v = 1f;
            if (!g.placed && g != held && state == State.Playing)
            {
                v = 1f + 0.10f * (0.5f + 0.5f * Mathf.Sin(t * 3f + g.transform.GetSiblingIndex()));
                if (hint) v = 1.3f + 0.35f * (0.5f + 0.5f * Mathf.Sin(t * 9f));
                if (g == hoverItem) v = 1.4f;
            }
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_Tint", new Color(v, v, v, 1f));
            r.SetPropertyBlock(mpb);
        }
        foreach (var s in spots)
        {
            if (s == null || s.ghost == null) continue;
            bool show = state == State.Playing && s.filledBy == null && held != null && held.kind == s.kind;
            s.ghost.enabled = show;
            if (!show) continue;
            float a = s == hoverSpot ? 0.95f : 0.6f;
            s.ghost.GetPropertyBlock(mpb);
            mpb.SetColor("_Color", new Color(1f, 0.95f, 0.75f, a));
            s.ghost.SetPropertyBlock(mpb);
        }
    }

    // ------------------------------------------------------------------ text
    string IntroText() { return string.Join("\n\n", Memories.Intro); }
    string MemoryText() { return string.Join("\n\n", Memories.MemoryLines[Mathf.Clamp(memoryIndex, 0, 4)]); }
    bool TextDone(string s) { return stateTime * 38f >= s.Length; }
    string Typed(string s) { int n = Mathf.Clamp((int)(stateTime * 38f), 0, s.Length); return s.Substring(0, n); }

    int Done(int a) { int n = 0; foreach (var g in items) if (g.area == a && g.placed) n++; return n; }
    int Total(int a) { int n = 0; foreach (var g in items) if (g.area == a) n++; return n; }

    void Styles()
    {
        if (sText != null) return;
        sTitle = new GUIStyle(GUI.skin.label) { fontSize = 92, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        sBig = new GUIStyle(GUI.skin.label) { fontSize = 56, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true };
        sText = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.UpperLeft, wordWrap = true };
        sCenter = new GUIStyle(GUI.skin.label) { fontSize = 30, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sSmall = new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sPrompt = new GUIStyle(GUI.skin.label) { fontSize = 26, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        sHud = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperLeft, wordWrap = true };
        sHudBold = new GUIStyle(sHud) { fontSize = 30, fontStyle = FontStyle.Bold };
        sArrow = new GUIStyle(GUI.skin.label) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
    }

    void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, whiteTex); GUI.color = old; }
    void Text(Rect r, string s, GUIStyle st, Color c)
    {
        var old = GUI.color;
        GUI.color = new Color(0, 0, 0, c.a * 0.6f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), s, st);
        GUI.color = c;
        GUI.Label(r, s, st);
        GUI.color = old;
    }

    void OnGUI()
    {
        Styles();
        float sc = Screen.height / 1080f;
        GUI.matrix = Matrix4x4.Scale(new Vector3(sc, sc, 1f));
        float W = Screen.width / sc, H = 1080f;
        var cream = new Color(1f, 0.96f, 0.88f, 1f);
        float blink = 0.55f + 0.45f * Mathf.Sin(Time.time * 3f);

        switch (state)
        {
            case State.Title:
            {
                Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.05f, 0.05f, 0.72f));
                Text(new Rect(0, H * 0.30f, W, 130), Memories.Title, sTitle, cream);
                Text(new Rect(0, H * 0.30f + 120, W, 50), Memories.Subtitle, sCenter, new Color(1f, 0.85f, 0.75f, 0.9f));
                Text(new Rect(0, H * 0.62f, W, 50), "Click to start", sPrompt, new Color(1, 1, 1, blink));
                Text(new Rect(0, H - 110, W, 40), "WASD walk   ·   mouse look   ·   click pick up / put back   ·   right click drop   ·   V switch view   ·   H hint   ·   Esc free the mouse", sSmall, new Color(1, 1, 1, 0.7f));
                break;
            }
            case State.Intro:
            {
                Fill(new Rect(0, 0, W, H), new Color(0.06f, 0.05f, 0.05f, 0.86f));
                var s = IntroText();
                Text(new Rect(W / 2 - 560, H * 0.28f, 1120, 500), Typed(s), sText, cream);
                if (TextDone(s)) Text(new Rect(0, H * 0.80f, W, 40), "Click to continue", sPrompt, new Color(1, 1, 1, blink));
                break;
            }
            case State.Playing:
                DrawHud(W, H, cream);
                break;
            case State.Memory:
            {
                float a = Mathf.Clamp01(stateTime / 0.8f);
                Fill(new Rect(0, 0, W, H), new Color(0.12f, 0.08f, 0.05f, 0.55f * a));
                Text(new Rect(0, H * 0.16f, W, 40), "MEMORY " + doneCount + " OF 5", sSmall, new Color(1f, 0.8f, 0.6f, a));
                Text(new Rect(0, H * 0.16f + 40, W, 90), Memories.MemoryTitles[Mathf.Clamp(memoryIndex, 0, 4)], sBig, new Color(cream.r, cream.g, cream.b, a));
                var s = MemoryText();
                if (stateTime > 0.6f) Text(new Rect(W / 2 - 560, H * 0.36f, 1120, 520), Typed(s), sText, cream);
                if (TextDone(s) && stateTime > 1f) Text(new Rect(0, H * 0.86f, W, 40), "Click to continue", sPrompt, new Color(1, 1, 1, blink));
                break;
            }
            case State.Ending:
            {
                float a = stateTime < 7f ? Mathf.Clamp01(stateTime / 1.2f) : Mathf.Clamp01(1f - (stateTime - 7f) / 1.5f);
                if (a > 0.01f)
                {
                    Fill(new Rect(0, 0, W, H), new Color(0.10f, 0.07f, 0.05f, 0.8f * a));
                    Text(new Rect(0, H * 0.34f, W, 90), Memories.EndTitle, sBig, new Color(cream.r, cream.g, cream.b, a));
                    Text(new Rect(W / 2 - 520, H * 0.34f + 110, 1040, 100), Memories.EndLine, sCenter, new Color(1f, 0.88f, 0.78f, a));
                    Text(new Rect(0, H * 0.70f, W, 40), Memories.Credits, sPrompt, new Color(1, 1, 1, a * 0.8f));
                }
                Text(new Rect(0, H - 70, W, 40), Memories.EndTitle + "   ·   walk around, or press R to play again", sSmall, new Color(1, 1, 1, 0.75f * (1f - a)));
                break;
            }
        }
    }

    void DrawHud(float W, float H, Color cream)
    {
        // task panel: every area with its count
        Fill(new Rect(28, 28, 470, 70 + 5 * 34), new Color(0.05f, 0.04f, 0.04f, 0.45f));
        Text(new Rect(48, 38, 440, 40), "Tidy up the room", sHudBold, cream);
        for (int i = 0; i < 5; i++)
        {
            bool d = areaDone[i];
            string line = Memories.AreaNames[i] + "   " + Done(i) + " / " + Total(i) + (d ? "   done!" : "");
            Text(new Rect(52, 82 + i * 34, 440, 32), line, sHud, d ? new Color(0.75f, 0.95f, 0.7f, 0.95f) : new Color(1, 1, 1, 0.9f));
        }

        // crosshair
        bool hot = hoverItem != null || hoverSpot != null || hoverLadder;
        float cs = hot ? 14f : 6f;
        Fill(new Rect(W / 2 - cs / 2, H / 2 - cs / 2, cs, cs), hot ? new Color(1f, 0.85f, 0.4f, 0.95f) : new Color(1, 1, 1, 0.75f));

        // prompt
        string p = null;
        if (onLadder) p = "On the ladder   ·   Space or S to climb down";
        if (held != null)
            p = hoverSpot != null ? "Click   ·   " + hoverSpot.label
                                  : "Holding " + held.displayName + "   ·   follow the yellow arrow   ·   right click to drop";
        else if (hoverItem != null) p = "Click   ·   pick up " + hoverItem.displayName + "  (goes: " + Memories.AreaNames[hoverItem.area].ToLower() + ")";
        else if (hoverLadder) p = "Click   ·   climb the ladder";
        else if (hoverMsg != null) p = hoverMsg;
        if (p != null)
        {
            var size = sPrompt.CalcSize(new GUIContent(p));
            Fill(new Rect(W / 2 - size.x / 2 - 24, H - 170, size.x + 48, 54), new Color(0.05f, 0.04f, 0.04f, 0.5f));
            Text(new Rect(0, H - 170, W, 54), p, sPrompt, cream);
        }
        Text(new Rect(28, H - 50, 900, 30), "H  arrows to everything left   ·   right click  drop   ·   V  switch view   ·   Esc  free the mouse", new GUIStyle(sHud) { fontSize = 18 }, new Color(1, 1, 1, 0.55f));

        // start banner
        if (Time.time < bannerUntil)
        {
            float k = Mathf.Clamp01((bannerUntil - Time.time) / 1f) * Mathf.Clamp01((6f - (bannerUntil - Time.time)) / 0.6f);
            Text(new Rect(0, H * 0.22f, W, 90), "Put everything back where it belongs", sBig, new Color(cream.r, cream.g, cream.b, k));
            Text(new Rect(W / 2 - 560, H * 0.22f + 100, 1120, 90), "Look at anything sparkling on the floor and click to pick it up.\nThen follow the yellow arrow to where it goes, and click again.", sCenter, new Color(1, 1, 1, k * 0.9f));
        }

        // yellow arrows: where the held thing goes (or, with H, everything left on the floor)
        if (held != null)
        {
            foreach (var sp in spots)
                if (sp.filledBy == null && sp.kind == held.kind) Marker(sp.transform.position + Vector3.up * 0.15f, W, H, sc());
        }
        else if (Time.time < hintUntil)
        {
            foreach (var g in items)
                if (!g.placed && g.gameObject.activeSelf) Marker(g.transform.position + Vector3.up * 0.12f, W, H, sc());
        }
    }

    float sc() { return Screen.height / 1080f; }

    void Marker(Vector3 world, float W, float H, float scale)
    {
        var sp = cam.WorldToScreenPoint(world);
        float bob = Mathf.Sin(Time.time * 5f) * 6f;
        var col = new Color(1f, 0.82f, 0.25f, 1f);
        if (sp.z > 0)
        {
            float x = sp.x / scale, y = H - sp.y / scale;
            if (x > 20 && x < W - 20 && y > 20 && y < H - 20)
            {
                Arrow(new Rect(x - 18, y - 52 + bob, 36, 36), 0f, col);
                return;
            }
        }
        // off screen: arrow at the edge pointing the way
        Vector3 local = cam.transform.InverseTransformPoint(world);
        Vector2 d = new Vector2(local.x, local.y);
        if (local.z < 0) d = -d;
        if (d.sqrMagnitude < 1e-4f) d = Vector2.down;
        d.Normalize();
        float ex = W / 2 + d.x * (W / 2 - 60), ey = H / 2 - d.y * (H / 2 - 60);
        float ang = Mathf.Atan2(d.x, -d.y) * Mathf.Rad2Deg;   // 0 = pointing down
        Arrow(new Rect(ex - 22, ey - 22, 44, 44), -ang, col);
    }

    void Arrow(Rect r, float angle, Color col)
    {
        var m = GUI.matrix; var old = GUI.color;
        GUIUtility.RotateAroundPivot(angle, r.center);
        GUI.color = col; GUI.DrawTexture(r, arrowTex);
        GUI.matrix = m; GUI.color = old;
    }

    // ------------------------------------------------------------------ debug helpers (menu Room > Debug)
    public void DebugClick()
    {
        if (state == State.Title) SetState(State.Intro);
        else if (state == State.Intro) StartArea();
        else if (state == State.Memory) { if (area >= 5) SetState(State.Ending); else StartArea(); }
    }

    public void DebugFinishArea()
    {
        if (state != State.Playing) return;
        if (held != null) { held = null; }
        foreach (var g in items)
        {
            if (area > 4 || g.area != area || g.placed) continue;
            var s = AnyFreeSpot(g); if (s == null) continue;
            s.filledBy = g; g.placed = true;
            g.transform.SetParent(s.transform.parent, true);
            g.transform.SetPositionAndRotation(s.transform.position, s.transform.rotation);
            var c = g.GetComponent<Collider>(); if (c != null) c.enabled = false;
            if (g.placedMesh != null) g.GetComponent<MeshFilter>().sharedMesh = g.placedMesh;
            if (s.vanish) g.gameObject.SetActive(false);
        }
        CheckArea(area);
    }

    public void DebugClimb() { if (onLadder) ClimbDown(); else ClimbUp(); }

    // ------------------------------------------------------------------ automatic play-through test (Room > Debug > Auto Test)
    public void DebugAutoTest() { StartCoroutine(AutoTest()); }

    string testDir;
    void Shot(string n) { ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(testDir, n + ".png")); }

    void View(Vector3 from, Vector3 at)
    {
        walk.cameraOverride = true;
        cam.transform.position = from;
        cam.transform.rotation = Quaternion.LookRotation(at - from);
    }

    static Vector3 P(float px, float py, float y) { return new Vector3(px - 1.875f, y, py - 2.9f); }

    IEnumerator Views(string tag)
    {
        var v = new[] {
            ("desk", P(1.9f, 4.3f, 1.3f), P(0.9f, 5.6f, 0.75f)),
            ("underbed", P(2.3f, 1.0f, 0.9f), P(0.8f, 0.8f, 0.15f)),
            ("closet", P(1.3f, 4.0f, 1.4f), P(3.5f, 5.0f, 1.1f)),
            ("shelf", P(2.3f, 3.0f, 1.1f), P(3.6f, 3.7f, 0.6f)),
            ("bed", P(2.2f, 2.6f, 2.4f), P(0.7f, 1.0f, 1.3f)),
            ("overview", P(3.2f, 0.4f, 2.2f), P(1.5f, 3.5f, 0.3f)),
            ("girl", walk.transform.position + walk.transform.forward * 1.3f + Vector3.up * 1.0f, walk.transform.position + Vector3.up * 0.7f) };
        foreach (var x in v) { View(x.Item2, x.Item3); yield return new WaitForSecondsRealtime(0.4f); Shot(tag + "_" + x.Item1); yield return new WaitForSecondsRealtime(0.4f); }
        walk.cameraOverride = false;
    }

    IEnumerator AutoTest()
    {
        testDir = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../Logs/GameTest"));
        System.IO.Directory.CreateDirectory(testDir);
        var log = new System.Text.StringBuilder();
        log.AppendLine("items " + items.Count + "  spots " + spots.Count);
        foreach (var g in items) if (AnyFreeSpot(g) == null) log.AppendLine("NO SPOT for " + g.name + " kind " + g.kind);
        for (int a = 0; a < 5; a++) log.AppendLine("area " + a + ": " + Total(a) + " items");
        Shot("00_title"); yield return new WaitForSecondsRealtime(0.6f);
        DebugClick(); stateTime = 999f; yield return new WaitForSecondsRealtime(0.6f); Shot("01_intro"); yield return new WaitForSecondsRealtime(0.4f);
        DebugClick(); yield return new WaitForSecondsRealtime(1.5f); Shot("02_playing");
        yield return Views("messy");
        for (int a = 0; a < 5; a++)
        {
            yield return new WaitForSecondsRealtime(0.5f);
            Shot("1" + a + "_area"); yield return new WaitForSecondsRealtime(0.3f);
            DebugFinishArea();
            yield return new WaitForSecondsRealtime(2.2f);
            log.AppendLine("after area " + a + ": state " + state + "  area index " + area + "  done " + Done(a) + "/" + Total(a));
            stateTime = 999f; yield return new WaitForSecondsRealtime(0.3f);
            Shot("2" + a + "_memory"); yield return new WaitForSecondsRealtime(0.3f);
            DebugClick();
        }
        yield return new WaitForSecondsRealtime(2f); Shot("30_ending");
        yield return Views("tidy");
        stateTime = 10f; yield return new WaitForSecondsRealtime(0.5f); Shot("31_after_ending");
        foreach (var g in items) if (!g.placed) log.AppendLine("NOT PLACED: " + g.name + " at " + g.transform.position);
        log.AppendLine("final state " + state);
        System.IO.File.WriteAllText(System.IO.Path.Combine(testDir, "log.txt"), log.ToString());
        Debug.Log("Auto test finished: " + testDir);
    }
}
