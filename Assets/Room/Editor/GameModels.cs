// Pixel / voxel models for every object in the game, built from little coloured boxes.
// Colours carry baked shading (top light, sides darker), the same look as the room.
using System;
using System.Collections.Generic;
using UnityEngine;

public class VB
{
    readonly List<Vector3> v = new List<Vector3>();
    readonly List<Color> c = new List<Color>();
    readonly List<int> t = new List<int>();
    static readonly Vector3[] N = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
    static readonly float[] S = { 1f, 0.58f, 0.80f, 0.80f, 0.90f, 0.86f };
    public static float Gloom = 0.94f;
    readonly System.Random rng;

    public VB(int seed = 1) { rng = new System.Random(seed); }
    public float Rand() { return (float)rng.NextDouble(); }

    public void Box(float x0, float y0, float z0, float x1, float y1, float z1, Color col, bool jitter = true)
    {
        if (x1 < x0) { var q = x0; x0 = x1; x1 = q; }
        if (y1 < y0) { var q = y0; y0 = y1; y1 = q; }
        if (z1 < z0) { var q = z0; z0 = z1; z1 = q; }
        float j = jitter ? 1f + (Rand() - 0.5f) * 0.07f : 1f;
        var a = new Vector3(x0, y0, z0); var b = new Vector3(x1, y1, z1);
        for (int f = 0; f < 6; f++) Face(a, b, f, col, S[f] * Gloom * j);
    }

    public void Box(Vector3 a, Vector3 b, Color col, bool jitter = true) { Box(a.x, a.y, a.z, b.x, b.y, b.z, col, jitter); }

    void Face(Vector3 a, Vector3 b, int f, Color col, float shade)
    {
        Vector3 p0, p1, p2, p3;
        switch (f)
        {
            case 0: p0 = new Vector3(a.x, b.y, a.z); p1 = new Vector3(a.x, b.y, b.z); p2 = new Vector3(b.x, b.y, b.z); p3 = new Vector3(b.x, b.y, a.z); break;
            case 1: p0 = new Vector3(a.x, a.y, a.z); p1 = new Vector3(b.x, a.y, a.z); p2 = new Vector3(b.x, a.y, b.z); p3 = new Vector3(a.x, a.y, b.z); break;
            case 2: p0 = new Vector3(b.x, a.y, a.z); p1 = new Vector3(b.x, b.y, a.z); p2 = new Vector3(b.x, b.y, b.z); p3 = new Vector3(b.x, a.y, b.z); break;
            case 3: p0 = new Vector3(a.x, a.y, a.z); p1 = new Vector3(a.x, a.y, b.z); p2 = new Vector3(a.x, b.y, b.z); p3 = new Vector3(a.x, b.y, a.z); break;
            case 4: p0 = new Vector3(a.x, a.y, b.z); p1 = new Vector3(b.x, a.y, b.z); p2 = new Vector3(b.x, b.y, b.z); p3 = new Vector3(a.x, b.y, b.z); break;
            default: p0 = new Vector3(a.x, a.y, a.z); p1 = new Vector3(a.x, b.y, a.z); p2 = new Vector3(b.x, b.y, a.z); p3 = new Vector3(b.x, a.y, a.z); break;
        }
        if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), N[f]) < 0) { var q = p1; p1 = p3; p3 = q; }
        var k = new Color(Mathf.Clamp01(col.r * shade), Mathf.Clamp01(col.g * shade), Mathf.Clamp01(col.b * shade), 1f);
        if (QualitySettings.activeColorSpace == ColorSpace.Linear) k = k.linear;
        int i = v.Count;
        v.Add(p0); v.Add(p1); v.Add(p2); v.Add(p3);
        c.Add(k); c.Add(k); c.Add(k); c.Add(k);
        t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
    }

    // voxel blob (ellipsoid) with a colour per voxel
    public void Blob(Vector3 ctr, Vector3 r, float vox, Func<Vector3, Color> col)
    {
        int nx = Mathf.CeilToInt(r.x / vox), ny = Mathf.CeilToInt(r.y / vox), nz = Mathf.CeilToInt(r.z / vox);
        for (int ix = -nx; ix < nx; ix++)
            for (int iy = -ny; iy < ny; iy++)
                for (int iz = -nz; iz < nz; iz++)
                {
                    var p = ctr + new Vector3((ix + 0.5f) * vox, (iy + 0.5f) * vox, (iz + 0.5f) * vox);
                    var d = p - ctr;
                    if ((d.x * d.x) / (r.x * r.x) + (d.y * d.y) / (r.y * r.y) + (d.z * d.z) / (r.z * r.z) > 1f) continue;
                    var h = new Vector3(vox, vox, vox) * 0.5f;
                    Box(p - h, p + h, col(p));
                }
    }

    // flat pixel picture lying in the XZ plane (row 0 = +Z side), centred, bottom at y = 0
    public void Flat(int w, int h, float px, float thick, Func<int, int, Color?> pix, float bump = 0f)
    {
        for (int r = 0; r < h; r++)
            for (int i = 0; i < w; i++)
            {
                var col = pix(i, r); if (col == null) continue;
                float x0 = (i - w / 2f) * px, z1 = (h / 2f - r) * px;
                Box(x0, 0, z1 - px, x0 + px, thick + Rand() * bump, z1, col.Value);
            }
    }

    public Mesh ToMesh(string name)
    {
        var m = new Mesh { name = name };
        if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v); m.SetColors(c); m.SetTriangles(t, 0);
        m.RecalculateNormals(); m.RecalculateBounds();
        return m;
    }
}

public static class GameModels
{
    public static Color H(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out var c); return c; }
    static Color Mul(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, 1f); }

    // ------------------------------------------------------------ desk
    public static Mesh Pencil(Color body, int seed)
    {
        var b = new VB(seed); float h = 0.0045f;
        b.Box(-h, 0.012f, -h, h, 0.15f, h, body);
        b.Box(-0.003f, 0.004f, -0.003f, 0.003f, 0.012f, 0.003f, H("E8C9A0"));
        b.Box(-0.0015f, 0f, -0.0015f, 0.0015f, 0.004f, 0.0015f, H("3A3A3A"));
        b.Box(-h - 0.0005f, 0.15f, -h - 0.0005f, h + 0.0005f, 0.158f, h + 0.0005f, H("C9CDD2"));
        b.Box(-h, 0.158f, -h, h, 0.17f, h, H("F08DA0"));
        return b.ToMesh("Pencil");
    }

    public static Mesh PencilCup()
    {
        var b = new VB(3); float vx = 0.009f; var g = H("9BCB5A"); var w = H("F4F1EA");
        for (int i = -4; i <= 4; i++)
            for (int k = -4; k <= 4; k++)
            {
                float d = Mathf.Sqrt(i * i + k * k) * vx;
                if (d > 0.038f) continue;
                float x0 = i * vx - vx / 2, z0 = k * vx - vx / 2;
                b.Box(x0, 0, z0, x0 + vx, 0.008f, z0 + vx, g);
                if (d >= 0.026f)
                {
                    b.Box(x0, 0.008f, z0, x0 + vx, 0.05f, z0 + vx, g);
                    b.Box(x0, 0.05f, z0, x0 + vx, 0.06f, z0 + vx, w);
                    b.Box(x0, 0.06f, z0, x0 + vx, 0.095f, z0 + vx, g);
                }
            }
        return b.ToMesh("PencilCup");
    }

    public static Mesh Notebook(Color cover, int seed)
    {
        var b = new VB(seed);
        b.Box(-0.075f, 0f, -0.105f, 0.075f, 0.0015f, 0.105f, Mul(cover, 0.9f));
        b.Box(-0.073f, 0.0015f, -0.103f, 0.073f, 0.0105f, 0.103f, H("F4F1EA"));
        b.Box(-0.075f, 0.0105f, -0.105f, 0.075f, 0.012f, 0.105f, cover);
        b.Box(-0.077f, 0f, -0.105f, -0.071f, 0.012f, 0.105f, Mul(cover, 0.75f));
        b.Box(-0.035f, 0.012f, 0.03f, 0.045f, 0.0126f, 0.07f, H("FFFFFF"));
        b.Box(-0.028f, 0.0126f, 0.048f, 0.036f, 0.0131f, 0.053f, H("9AA3AD"));
        return b.ToMesh("Notebook");
    }

    public static Mesh PhotoFrame()
    {
        var b = new VB(5); var fr = H("E7C547");
        b.Box(-0.065f, 0f, -0.006f, 0.065f, 0.015f, 0.006f, fr);
        b.Box(-0.065f, 0.155f, -0.006f, 0.065f, 0.17f, 0.006f, fr);
        b.Box(-0.065f, 0.015f, -0.006f, -0.05f, 0.155f, 0.006f, fr);
        b.Box(0.05f, 0.015f, -0.006f, 0.065f, 0.155f, 0.006f, fr);
        b.Box(-0.05f, 0.015f, 0.0f, 0.05f, 0.155f, 0.005f, H("D8D2C4"));
        // the photo: me at graduation, blue sky, grass
        for (int r = 0; r < 14; r++)
            for (int i = 0; i < 10; i++)
            {
                Color c = r < 3 ? H("86B65E") : H("8FC3E6");
                if (r >= 11 && i >= 6 && i <= 8 && r <= 11) c = H("F2F4F6");
                if (i >= 4 && i <= 5 && r >= 2 && r <= 7) c = H("2C2C36");
                if (i >= 4 && i <= 5 && r >= 8 && r <= 9) c = H("F1C9A5");
                if (i >= 3 && i <= 6 && r == 10) c = H("1E1E24");
                float x0 = -0.05f + i * 0.01f, y0 = 0.015f + r * 0.01f;
                b.Box(x0, y0, -0.0035f, x0 + 0.01f, y0 + 0.01f, 0f, c);
            }
        b.Box(-0.01f, 0.0f, 0.006f, 0.01f, 0.11f, 0.012f, H("C9A43A"));
        b.Box(-0.01f, 0.0f, 0.012f, 0.01f, 0.02f, 0.05f, H("C9A43A"));
        return b.ToMesh("PhotoFrame");
    }

    // ------------------------------------------------------------ under the bed
    public static Mesh Lego(Color col, int seed)
    {
        var b = new VB(seed);
        b.Box(-0.045f, 0f, -0.0225f, 0.045f, 0.05f, 0.0225f, col);
        for (int i = 0; i < 4; i++)
            for (int k = 0; k < 2; k++)
            {
                float x = -0.03375f + i * 0.0225f, z = -0.01125f + k * 0.0225f;
                b.Box(x - 0.008f, 0.05f, z - 0.008f, x + 0.008f, 0.06f, z + 0.008f, Mul(col, 1.04f));
            }
        return b.ToMesh("Lego");
    }

    public static Mesh LegoTub()
    {
        var b = new VB(7); var c = H("7EC8E3"); var d = H("5FA9C6");
        float X = 0.18f, Z = 0.12f, T = 0.012f, Y = 0.15f;
        b.Box(-X, 0, -Z, X, 0.01f, Z, d);
        b.Box(-X, 0, -Z, X, Y, -Z + T, c); b.Box(-X, 0, Z - T, X, Y, Z, c);
        b.Box(-X, 0, -Z, -X + T, Y, Z, c); b.Box(X - T, 0, -Z, X, Y, Z, c);
        b.Box(-X - 0.004f, Y - 0.015f, -Z - 0.004f, X + 0.004f, Y, Z + 0.004f, d);
        return b.ToMesh("LegoTub");
    }

    public static Mesh ToyChest()
    {
        var b = new VB(9); var w = H("C49466"); var dk = H("9A6F47");
        b.Box(-0.23f, 0f, -0.15f, 0.23f, 0.26f, 0.15f, w);
        b.Box(-0.235f, 0.26f, -0.155f, 0.235f, 0.30f, 0.155f, dk);
        b.Box(-0.03f, 0.2f, -0.158f, 0.03f, 0.225f, -0.15f, H("3B2A1E"));
        // a painted heart on the front
        int[,] heart = { { 0, 1, 0, 1, 0 }, { 1, 1, 1, 1, 1 }, { 0, 1, 1, 1, 0 }, { 0, 0, 1, 0, 0 } };
        for (int r = 0; r < 4; r++) for (int i = 0; i < 5; i++)
                if (heart[r, i] == 1) { float x = -0.05f + i * 0.02f, y = 0.15f - r * 0.02f; b.Box(x, y, -0.153f, x + 0.02f, y + 0.02f, -0.15f, H("E58FB0")); }
        return b.ToMesh("ToyChest");
    }

    public static Mesh Doll(Color dress, Color hair, int seed)
    {
        var b = new VB(seed); var skin = H("F1C9A5");
        b.Box(-0.022f, 0f, -0.012f, -0.008f, 0.012f, 0.014f, H("6B3B3B"));
        b.Box(0.008f, 0f, -0.012f, 0.022f, 0.012f, 0.014f, H("6B3B3B"));
        b.Box(-0.02f, 0.012f, -0.008f, -0.01f, 0.055f, 0.008f, skin);
        b.Box(0.01f, 0.012f, -0.008f, 0.02f, 0.055f, 0.008f, skin);
        b.Box(-0.05f, 0.05f, -0.03f, 0.05f, 0.08f, 0.03f, dress);
        b.Box(-0.04f, 0.08f, -0.025f, 0.04f, 0.11f, 0.025f, dress);
        b.Box(-0.03f, 0.11f, -0.02f, 0.03f, 0.15f, 0.02f, Mul(dress, 0.92f));
        b.Box(-0.045f, 0.095f, -0.01f, -0.03f, 0.145f, 0.01f, skin);
        b.Box(0.03f, 0.095f, -0.01f, 0.045f, 0.145f, 0.01f, skin);
        b.Box(-0.028f, 0.15f, -0.026f, 0.028f, 0.205f, 0.026f, skin);
        b.Box(-0.031f, 0.19f, -0.029f, 0.031f, 0.215f, 0.029f, hair);
        b.Box(-0.031f, 0.13f, 0.01f, 0.031f, 0.2f, 0.031f, hair);
        b.Box(-0.031f, 0.15f, -0.02f, -0.026f, 0.2f, 0.02f, hair);
        b.Box(0.026f, 0.15f, -0.02f, 0.031f, 0.2f, 0.02f, hair);
        b.Box(-0.018f, 0.172f, -0.028f, -0.008f, 0.182f, -0.026f, H("2B2B2B"));
        b.Box(0.008f, 0.172f, -0.028f, 0.018f, 0.182f, -0.026f, H("2B2B2B"));
        b.Box(-0.008f, 0.158f, -0.028f, 0.008f, 0.163f, -0.026f, H("D9707A"));
        return b.ToMesh("Doll");
    }

    public static Mesh PuzzleTray()
    {
        var b = new VB(11); var w = H("C49A6C"); var dk = H("A57E52");
        b.Box(-0.15f, 0f, -0.15f, 0.15f, 0.008f, 0.15f, dk);
        b.Box(-0.15f, 0f, -0.15f, 0.15f, 0.022f, -0.135f, w); b.Box(-0.15f, 0f, 0.135f, 0.15f, 0.022f, 0.15f, w);
        b.Box(-0.15f, 0f, -0.135f, -0.135f, 0.022f, 0.135f, w); b.Box(0.135f, 0f, -0.135f, 0.15f, 0.022f, 0.135f, w);
        return b.ToMesh("PuzzleTray");
    }

    static Color PuzzlePixel(int col, int row)
    {
        Color c = H("8EC9E8");
        float dx = col - 20f, dy = row - 5f;
        if (dx * dx + dy * dy < 12.5f) c = H("F6D14B");
        float cx = (col - 7f) / 3.5f, cy = (row - 4.5f) / 1.2f;
        if (cx * cx + cy * cy < 1f) c = H("F2F4F6");
        if (row >= 18) c = ((col * 7 + row * 3) % 5 == 0) ? H("6AA052") : H("7BB661");
        float lx = col - 18.5f, ly = row - 12f;
        if (lx * lx + ly * ly < 17f) c = H("4E8F3A");
        if (col >= 18 && col <= 19 && row >= 15 && row <= 21) c = H("7A5230");
        if (row >= 7 && row <= 11 && Mathf.Abs(col - 7.5f) <= (row - 6)) c = H("8B3A2F");
        if (col >= 4 && col <= 11 && row >= 12 && row <= 21) c = H("D9534F");
        if (col >= 7 && col <= 8 && row >= 18 && row <= 21) c = H("5B3A29");
        if (col >= 5 && col <= 6 && row >= 14 && row <= 15) c = H("F7E7A1");
        if (col >= 9 && col <= 10 && row >= 14 && row <= 15) c = H("F7E7A1");
        return c;
    }

    public static Mesh PuzzlePiece(int q)
    {
        var b = new VB(20 + q); int qx = q % 2, qz = q / 2;
        b.Box(-0.065f, 0f, -0.065f, 0.065f, 0.008f, 0.065f, H("D8B486"));
        for (int j = 0; j < 13; j++)
            for (int i = 0; i < 13; i++)
            {
                float x = -0.065f + i * 0.01f, z = 0.065f - (j + 1) * 0.01f;
                b.Box(x, 0.008f, z, x + 0.01f, 0.012f, z + 0.01f, PuzzlePixel(qx * 13 + i, qz * 13 + j), false);
            }
        return b.ToMesh("PuzzlePiece" + q);
    }

    // ------------------------------------------------------------ clothes (flat, top of the garment = +Z)
    public static Mesh Garment(string type, int seed)
    {
        var b = new VB(seed); float px = 0.025f, th = 0.012f;
        switch (type)
        {
            case "tshirt":
            {
                Color p = H("F2A7BE"), wht = H("FBF3F5"), red = H("D9506A");
                b.Flat(16, 16, px, th, (i, r) =>
                {
                    bool inside = (r == 0 && (i == 4 || i == 5 || i == 10 || i == 11)) || (r == 1 && ((i >= 3 && i <= 6) || (i >= 9 && i <= 12)))
                                  || (r >= 2 && r <= 5) || (r >= 6 && i >= 3 && i <= 12);
                    if (!inside) return null;
                    if (r <= 1 && (i == 6 || i == 9)) return wht;
                    if (r >= 8 && r <= 10 && i >= 6 && i <= 9 && !(r == 10 && (i == 6 || i == 9)) && !(r == 8 && (i == 7 || i == 8) && false)) return red;
                    return p;
                }, 0.004f);
                break;
            }
            case "dress":
            {
                Color red = H("C8424B"), dot = H("F6E9E9"), sash = H("8E2A33");
                b.Flat(18, 22, px, th, (i, r) =>
                {
                    int L, R;
                    if (r <= 1) { if (i == 6 || i == 11) return red; return null; }
                    if (r <= 8) { L = 5; R = 12; }
                    else { int g = (r - 9) / 2; L = 5 - g; R = 12 + g; }
                    if (i < L || i > R) return null;
                    if (r == 8) return sash;
                    return ((i + r * 2) % 5 == 0 && r > 9) ? dot : red;
                }, 0.004f);
                break;
            }
            case "sweater":
            {
                Color blu = H("8DB8DA"), wht = H("EEF3F7"), cuff = H("6E98BC");
                b.Flat(18, 17, px, th, (i, r) =>
                {
                    bool body = i >= 4 && i <= 13 && !(r == 0 && i >= 7 && i <= 10);
                    bool sleeve = r >= 1 && r <= 14 && (i <= 3 || i >= 14);
                    if (!body && !sleeve) return null;
                    if (sleeve && r >= 13) return cuff;
                    if (body && r >= 15) return cuff;
                    return (r % 4 == 2) ? wht : blu;
                }, 0.006f);
                break;
            }
            case "skirt":
            {
                Color pur = H("A57CC7"), dk = H("7E5AA0");
                b.Flat(16, 11, px, th, (i, r) =>
                {
                    int g = Mathf.Max(0, (r - 2) / 3); int L = 3 - g, R = 12 + g;
                    if (i < L || i > R) return null;
                    if (r <= 1) return dk;
                    return (i % 3 == 0) ? dk : pur;
                }, 0.004f);
                break;
            }
            case "pants":
            {
                Color den = H("4F6D9A"), dk = H("3B5478"), lt = H("6C88B3");
                b.Flat(14, 20, px, th, (i, r) =>
                {
                    if (r >= 6 && i >= 6 && i <= 7) return null;
                    if (r <= 1) return dk;
                    if (i == 3 || i == 10) return lt;
                    return den;
                }, 0.004f);
                break;
            }
            default: // socks
            {
                Color wht = H("EEEAE3"), pink = H("E58FB0");
                b.Flat(12, 12, px, th, (i, r) =>
                {
                    bool s1 = (i <= 3 && r <= 8) || (i <= 5 && r >= 9);
                    bool s2 = (i >= 6 && i <= 9 && r <= 8) || (i >= 6 && r >= 9);
                    if (!s1 && !s2) return null;
                    if (r <= 1) return pink;
                    if (r >= 9 && (i == 4 || i == 5 || i == 10 || i == 11)) return pink;
                    return wht;
                }, 0.004f);
                break;
            }
        }
        return b.ToMesh("Garment_" + type);
    }

    // ------------------------------------------------------------ bookshelf (open side faces -X, back on the wall at x = 0)
    public static Mesh Bookshelf()
    {
        var b = new VB(31); var w = H("ECE9E2"); var bk = H("D9D4CA");
        b.Box(-0.35f, 0f, -0.425f, 0f, 1.05f, -0.405f, w);
        b.Box(-0.35f, 0f, 0.405f, 0f, 1.05f, 0.425f, w);
        b.Box(-0.35f, 0f, -0.405f, 0f, 0.05f, 0.405f, w);
        b.Box(-0.35f, 0.36f, -0.405f, 0f, 0.38f, 0.405f, w);
        b.Box(-0.35f, 0.70f, -0.405f, 0f, 0.72f, 0.405f, w);
        b.Box(-0.35f, 1.03f, -0.425f, 0f, 1.05f, 0.425f, w);
        b.Box(-0.012f, 0.05f, -0.405f, 0f, 1.03f, 0.405f, bk);
        return b.ToMesh("Bookshelf");
    }

    // upright book: spine faces -X, thickness along Z
    public static Mesh Book(Color col, float thick, float height, float depth, Color band, int seed, bool bear)
    {
        var b = new VB(seed); float hx = depth / 2, hz = thick / 2;
        b.Box(-hx, 0, -hz, hx, height, -hz + 0.0025f, col);
        b.Box(-hx, 0, hz - 0.0025f, hx, height, hz, col);
        b.Box(-hx, 0, -hz + 0.0025f, -hx + 0.004f, height, hz - 0.0025f, Mul(col, 0.95f));
        b.Box(-hx + 0.004f, 0.004f, -hz + 0.0025f, hx - 0.002f, height - 0.004f, hz - 0.0025f, H("F2ECDD"));
        b.Box(-hx - 0.0015f, height * 0.70f, -hz + 0.002f, -hx, height * 0.84f, hz - 0.002f, band);
        if (bear)
        {
            b.Box(-hx - 0.0015f, height * 0.18f, -hz + 0.003f, -hx, height * 0.30f, hz - 0.003f, H("8B5A36"));
            b.Box(-hx - 0.0015f, height * 0.90f, -hz + 0.002f, -hx, height * 0.95f, hz - 0.002f, H("C8424B"));
        }
        else b.Box(-hx - 0.0015f, height * 0.12f, -hz + 0.002f, -hx, height * 0.16f, hz - 0.002f, band);
        return b.ToMesh("Book");
    }

    // airmail envelope standing up: thin along X, front faces -X
    public static Mesh Envelope(int seed)
    {
        var b = new VB(seed); var paper = H("F5F1E8");
        b.Box(-0.003f, 0f, -0.08f, 0.003f, 0.11f, 0.08f, paper);
        Color red = H("D9534F"), blu = H("4F74B8");
        float s = 0.012f; int n = 0;
        for (float z = -0.08f; z < 0.08f - 0.001f; z += s, n++)
        {
            var c = n % 2 == 0 ? red : blu; float z1 = Mathf.Min(z + s, 0.08f);
            b.Box(-0.0036f, 0f, z, -0.003f, 0.006f, z1, c, false);
            b.Box(-0.0036f, 0.104f, z, -0.003f, 0.11f, z1, c, false);
        }
        for (float y = 0.006f; y < 0.104f - 0.001f; y += s, n++)
        {
            var c = n % 2 == 0 ? red : blu; float y1 = Mathf.Min(y + s, 0.104f);
            b.Box(-0.0036f, y, -0.08f, -0.003f, y1, -0.074f, c, false);
            b.Box(-0.0036f, y, 0.074f, -0.003f, y1, 0.08f, c, false);
        }
        b.Box(-0.0037f, 0.072f, 0.04f, -0.003f, 0.098f, 0.066f, H("D9534F"));
        b.Box(-0.0040f, 0.077f, 0.045f, -0.0037f, 0.093f, 0.061f, H("F2D16B"));
        for (int k = 0; k < 3; k++) b.Box(-0.0036f, 0.028f + k * 0.013f, -0.035f, -0.003f, 0.032f + k * 0.013f, 0.03f, H("8D96A0"), false);
        return b.ToMesh("Envelope");
    }

    public static Mesh LetterBox()
    {
        var b = new VB(41); var w = H("A47148"); var dk = H("7E5534");
        float X = 0.08f, Z = 0.11f, Y = 0.08f, T = 0.01f;
        b.Box(-X, 0, -Z, X, T, Z, dk);
        b.Box(-X, 0, -Z, X, Y, -Z + T, w); b.Box(-X, 0, Z - T, X, Y, Z, w);
        b.Box(-X, 0, -Z, -X + T, Y, Z, w); b.Box(X - T, 0, -Z, X, Y, Z, w);
        return b.ToMesh("LetterBox");
    }

    // ------------------------------------------------------------ bed
    public static Mesh BlanketLump(Color a, Color c2, float rx, float rz, float h, int seed)
    {
        var b = new VB(seed); float vx = 0.025f;
        for (float x = -rx; x < rx; x += vx)
            for (float z = -rz; z < rz; z += vx)
            {
                float nx = (x + vx / 2) / rx, nz = (z + vx / 2) / rz, r2 = nx * nx + nz * nz;
                if (r2 > 1f) continue;
                float n = 0.5f + 0.5f * Mathf.Sin(x * 23f + seed) * Mathf.Cos(z * 19f - seed * 0.7f);
                float hh = h * (1f - r2 * 0.75f) * (0.7f + 0.3f * n) + 0.02f;
                var col = ((int)((x + rx) / 0.05f + (z + rz) / 0.15f)) % 2 == 0 ? a : c2;
                b.Box(x, 0, z, x + vx, hh, z + vx, col);
            }
        return b.ToMesh("BlanketLump");
    }

    public static Mesh BlanketSpread(Color a, Color c2, float wx, float wz, int seed)
    {
        var b = new VB(seed); float vx = 0.05f;
        for (float x = -wx / 2; x < wx / 2 - 0.001f; x += vx)
            for (float z = -wz / 2; z < wz / 2 - 0.001f; z += vx)
            {
                var col = ((int)((x + wx / 2) / vx)) % 2 == 0 ? a : c2;
                bool fold = z < -wz / 2 + 0.15f;
                if (fold) col = ((int)((x + wx / 2) / vx)) % 2 == 0 ? H("F3EFE8") : H("E8E2D8");
                b.Box(x, 0, z, x + vx, (fold ? 0.07f : 0.04f) + b.Rand() * 0.01f, z + vx, col);
            }
        return b.ToMesh("BlanketSpread");
    }

    public static Mesh BlanketFolded(Color a, Color dots, float wx, float wz, int seed)
    {
        var b = new VB(seed);
        for (int l = 0; l < 4; l++)
            b.Box(-wx / 2 + l * 0.004f, l * 0.02f, -wz / 2 + l * 0.004f, wx / 2 - l * 0.004f, (l + 1) * 0.02f, wz / 2 - l * 0.004f, Mul(a, l % 2 == 0 ? 1f : 0.94f));
        for (float x = -wx / 2 + 0.04f; x < wx / 2 - 0.03f; x += 0.07f)
            for (float z = -wz / 2 + 0.04f; z < wz / 2 - 0.03f; z += 0.07f)
                b.Box(x, 0.08f, z, x + 0.02f, 0.0815f, z + 0.02f, dots, false);
        return b.ToMesh("BlanketFolded");
    }

    public static Mesh Pillow()
    {
        var b = new VB(51); var w = H("F2F0EB");
        b.Box(-0.24f, 0f, -0.15f, 0.24f, 0.08f, 0.15f, w);
        b.Box(-0.22f, 0.08f, -0.13f, 0.22f, 0.11f, 0.13f, w);
        for (int i = 0; i < 6; i++) b.Box(-0.18f + i * 0.07f, 0.11f, -0.05f + (i % 2) * 0.06f, -0.165f + i * 0.07f, 0.1115f, -0.035f + (i % 2) * 0.06f, H("C9CFE0"), false);
        return b.ToMesh("Pillow");
    }

    public static Mesh Panda()
    {
        var b = new VB(61); Color bl = H("2A2A2A"), wh = H("F2F0EA");
        b.Blob(new Vector3(0, 0.065f, 0), new Vector3(0.07f, 0.065f, 0.06f), 0.015f, p => (p.y < 0.035f || Mathf.Abs(p.x) > 0.045f) ? bl : wh);
        b.Blob(new Vector3(0, 0.16f, 0), new Vector3(0.06f, 0.05f, 0.05f), 0.015f, p => wh);
        b.Blob(new Vector3(-0.045f, 0.205f, 0), new Vector3(0.02f, 0.02f, 0.015f), 0.01f, p => bl);
        b.Blob(new Vector3(0.045f, 0.205f, 0), new Vector3(0.02f, 0.02f, 0.015f), 0.01f, p => bl);
        b.Box(-0.035f, 0.15f, -0.052f, -0.012f, 0.175f, -0.045f, bl); b.Box(0.012f, 0.15f, -0.052f, 0.035f, 0.175f, -0.045f, bl);
        b.Box(-0.026f, 0.162f, -0.054f, -0.02f, 0.168f, -0.051f, wh); b.Box(0.02f, 0.162f, -0.054f, 0.026f, 0.168f, -0.051f, wh);
        b.Box(-0.008f, 0.135f, -0.055f, 0.008f, 0.145f, -0.048f, bl);
        return b.ToMesh("Panda");
    }

    public static Mesh Bunny()
    {
        var b = new VB(71); Color pk = H("F4B6C8"), in2 = H("E88AA8"), wh = H("FBF3F5");
        b.Blob(new Vector3(0, 0.06f, 0), new Vector3(0.06f, 0.06f, 0.055f), 0.015f, p => p.z < -0.035f && p.y < 0.07f ? wh : pk);
        b.Blob(new Vector3(0, 0.15f, 0), new Vector3(0.05f, 0.045f, 0.045f), 0.015f, p => pk);
        b.Box(-0.03f, 0.18f, -0.01f, -0.012f, 0.28f, 0.01f, pk); b.Box(0.012f, 0.18f, -0.01f, 0.03f, 0.28f, 0.01f, pk);
        b.Box(-0.026f, 0.195f, -0.012f, -0.016f, 0.27f, -0.009f, in2); b.Box(0.016f, 0.195f, -0.012f, 0.026f, 0.27f, -0.009f, in2);
        b.Box(-0.025f, 0.155f, -0.048f, -0.015f, 0.165f, -0.043f, H("2B2B2B")); b.Box(0.015f, 0.155f, -0.048f, 0.025f, 0.165f, -0.043f, H("2B2B2B"));
        b.Box(-0.006f, 0.14f, -0.05f, 0.006f, 0.147f, -0.044f, in2);
        return b.ToMesh("Bunny");
    }

    // ------------------------------------------------------------ the player: a 125 cm girl (front faces +Z)
    // parts: "body" (origin at the feet), "leg" and "arm" (origin at the hip / shoulder, hanging down)
    public static Mesh GirlBody()
    {
        var b = new VB(81); Color skin = H("F1C9A5"), hair = H("2B2523"), dress = H("F2A7BE"), dressD = H("D98BA4"), wht = H("FBF3F5");
        // dress: wide at the bottom, narrow at the waist
        for (int i = 0; i < 8; i++)
        {
            float y0 = 0.40f + i * 0.05f, w = 0.20f - i * 0.012f, d = 0.13f - i * 0.006f;
            b.Box(-w, y0, -d, w, y0 + 0.05f, d, i == 0 ? dressD : dress);
        }
        b.Box(-0.11f, 0.80f, -0.075f, 0.11f, 0.98f, 0.075f, dress);            // top
        b.Box(-0.115f, 0.78f, -0.08f, 0.115f, 0.80f, 0.08f, dressD);            // waist ribbon
        b.Box(-0.05f, 0.94f, 0.07f, 0.05f, 0.98f, 0.078f, wht);                 // collar
        b.Box(-0.035f, 0.98f, -0.035f, 0.035f, 1.01f, 0.035f, skin);            // neck
        b.Box(-0.10f, 1.01f, -0.10f, 0.10f, 1.21f, 0.10f, skin);                // head
        b.Box(-0.105f, 1.15f, -0.105f, 0.105f, 1.25f, 0.105f, hair);            // hair top
        b.Box(-0.105f, 1.03f, -0.105f, 0.105f, 1.15f, -0.06f, hair);            // hair back
        b.Box(-0.105f, 1.06f, -0.06f, -0.09f, 1.15f, 0.06f, hair);              // sides
        b.Box(0.09f, 1.06f, -0.06f, 0.105f, 1.15f, 0.06f, hair);
        b.Box(-0.10f, 1.17f, 0.10f, 0.10f, 1.20f, 0.106f, hair);                // fringe
        b.Box(0.06f, 1.18f, -0.13f, 0.12f, 1.24f, -0.07f, H("E5484D"));         // hair bow
        b.Box(0.07f, 1.02f, -0.15f, 0.11f, 1.20f, -0.10f, hair);                // side ponytail
        b.Box(-0.06f, 1.10f, 0.1f, -0.03f, 1.13f, 0.104f, H("2B2B2B"));         // eyes
        b.Box(0.03f, 1.10f, 0.1f, 0.06f, 1.13f, 0.104f, H("2B2B2B"));
        b.Box(-0.075f, 1.07f, 0.1f, -0.05f, 1.085f, 0.103f, H("F0A0A8"));       // cheeks
        b.Box(0.05f, 1.07f, 0.1f, 0.075f, 1.085f, 0.103f, H("F0A0A8"));
        b.Box(-0.02f, 1.05f, 0.1f, 0.02f, 1.06f, 0.104f, H("C0505A"));          // mouth
        return b.ToMesh("GirlBody");
    }

    public static Mesh GirlLeg()
    {
        var b = new VB(82);
        b.Box(-0.035f, -0.40f, -0.035f, 0.035f, 0f, 0.035f, H("F1C9A5"));
        b.Box(-0.038f, -0.40f, -0.038f, 0.038f, -0.33f, 0.038f, H("FBF3F5"));   // socks
        b.Box(-0.04f, -0.45f, -0.045f, 0.04f, -0.40f, 0.075f, H("C8424B"));     // red shoes
        return b.ToMesh("GirlLeg");
    }

    public static Mesh GirlArm()
    {
        var b = new VB(83);
        b.Box(-0.03f, -0.08f, -0.035f, 0.03f, 0f, 0.035f, H("F2A7BE"));         // puffy sleeve
        b.Box(-0.025f, -0.36f, -0.025f, 0.025f, -0.08f, 0.025f, H("F1C9A5"));
        return b.ToMesh("GirlArm");
    }
}
