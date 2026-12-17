// Userland in 3D: the camera, the lights and glow, the map as meshes built from the tile grid, and every model
// (the hero, processes, files, packages, the owl, the clerk, the hydra, hungd) assembled from simple shapes.
// Gameplay stays on the flat grid: a game point (x, y) is the world point (x, height, y), so north is +Z.
// All shapes are original, made for this game. Lighting and the glow pass follow Cluster Crossing's look.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Game
{
    // the new rooms borrow a look: the library and the hall of processes are vault stone, the workshop is bazaar wood
    string Look => mapName is "library" or "proc" ? "vault" : mapName == "workshop" ? "bazaar" : mapName;
    public static Vector3 W3(Vector2 p, float h = 0) => new Vector3(p.x, h, p.y);
    static Vector2 TileCenter(Vector2Int t) => new Vector2(t.x + .5f, -t.y - .5f);

    int mapVerts; Light sun, rim; PostFX fx; Material worldMat; GameObject mapGo; Mesh mapMesh; bool IsLight => cfg.theme == "light";
    const float Pitch = 50f, Fov = 34f;

    // ---------- camera, lights, glow ----------
    void Setup3D()
    {
        cam.orthographic = false; cam.fieldOfView = Fov; cam.nearClipPlane = .3f; cam.farClipPlane = 140f;
        cam.allowHDR = true; cam.allowMSAA = true; cam.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
        QualitySettings.shadows = ShadowQuality.HardOnly; QualitySettings.shadowResolution = ShadowResolution.Medium;
        QualitySettings.shadowDistance = 42f; QualitySettings.shadowCascades = 1; QualitySettings.pixelLightCount = 2;
        sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Hard; sun.shadowStrength = .7f; sun.shadowBias = .04f; sun.shadowNormalBias = .3f;
        rim = new GameObject("Rim").AddComponent<Light>(); rim.type = LightType.Directional; rim.shadows = LightShadows.None;
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
        fx = cam.gameObject.AddComponent<PostFX>(); fx.material = Resources.Load<Material>("Mats/Post");
        worldMat = Resources.Load<Material>("Mats/World"); if (worldMat == null) worldMat = new Material(Shader.Find("Standard"));
        Mats.Init();
        mapGo = new GameObject("Map"); mapGo.AddComponent<MeshFilter>(); var mr = mapGo.AddComponent<MeshRenderer>(); mr.sharedMaterial = worldMat;
        mapMesh = new Mesh { indexFormat = IndexFormat.UInt32, name = "map" }; mapGo.GetComponent<MeshFilter>().sharedMesh = mapMesh;
        ApplyLook(); SetQuality(testing ? 0 : 2);
    }

    void ApplyLook()
    {
        bool light = IsLight;
        Color bg = light ? new Color(.80f, .87f, .92f) : new Color(.016f, .024f, .055f);
        cam.backgroundColor = bg; RenderSettings.fogColor = bg;
        float dim = LookDim; // the beginner levels' dark house
        if (dim < 1f) { bg = Color.Lerp(new Color(.02f, .025f, .05f), bg, dim); cam.backgroundColor = bg; RenderSettings.fogColor = bg; }
        sun.color = light ? new Color(1f, .95f, .86f) : new Color(.78f, .84f, 1f); sun.intensity = (light ? 1.0f : 1.15f) * dim;
        sun.transform.rotation = Quaternion.Euler(54f, -32f, 0f);
        rim.color = light ? new Color(.6f, .72f, 1f) : new Color(.55f, .35f, 1f); rim.intensity = (light ? .25f : .45f) * Mathf.Lerp(.5f, 1f, dim);
        rim.transform.rotation = Quaternion.Euler(28f, 150f, 0f);
        float amb = Mathf.Lerp(.3f, 1f, dim);
        RenderSettings.ambientSkyColor = (light ? new Color(.46f, .52f, .62f) : new Color(.22f, .26f, .4f)) * amb;
        RenderSettings.ambientEquatorColor = (light ? new Color(.42f, .41f, .4f) : new Color(.14f, .11f, .2f)) * amb;
        RenderSettings.ambientGroundColor = (light ? new Color(.24f, .23f, .22f) : new Color(.05f, .05f, .08f)) * amb;
        fx.threshold = light ? 1.9f : 1.25f; fx.intensity = light ? .16f : .34f; fx.vignette = light ? .18f : .38f; fx.saturation = light ? 1.1f : 1.12f; fx.exposure = light ? .95f : 1f; fx.contrast = light ? 1.08f : 1.05f;
        Mats.light = light;
    }

    // Slow devices step down by themselves: first shadows, then the glow pass. Test runs (software rendering) start low.
    int quality = 2; float qT, qFrames, qTime;
    public void SetQuality(int q)
    {
        quality = Mathf.Clamp(q, 0, 2);
        sun.shadows = quality >= 2 ? LightShadows.Hard : LightShadows.None;
        fx.enabled = quality >= 1; cam.allowMSAA = quality >= 1; rim.enabled = quality >= 1;
    }
    void TickQuality()
    {
        if (testing || quality == 0 || screen != "play") { qFrames = qTime = 0; return; }
        qFrames++; qTime += Time.unscaledDeltaTime;
        if (qTime > 4f) { if (qFrames / qTime < 24f) SetQuality(quality - 1); qFrames = qTime = 0; }
    }

    float CamDist() => OrthoSize() / Mathf.Tan(Fov * .5f * Mathf.Deg2Rad);

    // ---------- the map as meshes ----------
    sealed class MeshB
    {
        public readonly List<Vector3> v = new(); public readonly List<Vector3> n = new(); public readonly List<Color> c = new(); public readonly List<Vector4> e = new(); public readonly List<int> t = new();
        public void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col, Vector4 ex, Vector3? want = null)
        {
            var nn = Vector3.Cross(b - a, cc - a); if (nn.sqrMagnitude < 1e-12f) return; nn.Normalize();
            if (want.HasValue && Vector3.Dot(nn, want.Value) < 0) { (b, d) = (d, b); nn = -nn; }
            int i = v.Count; v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            for (int k = 0; k < 4; k++) { n.Add(nn); c.Add(col); e.Add(ex); }
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
        public void Top(float x0, float z0, float x1, float z1, float h, Color col, Vector4 ex) => Quad(new(x0, h, z0), new(x0, h, z1), new(x1, h, z1), new(x1, h, z0), col, ex);
        // A vertical face along one edge, from height h0 up to h1, facing `outward`.
        public void Side(Vector3 p0, Vector3 p1, float h0, float h1, Vector3 outward, Color col, Vector4 ex)
            => Quad(new(p0.x, h0, p0.z), new(p0.x, h1, p0.z), new(p1.x, h1, p1.z), new(p1.x, h0, p1.z), col, ex, outward);
        public void Box(Vector3 lo, Vector3 hi, Color top, Color side, Vector4 ex, Vector4? exSide = null)
        {
            var es = exSide ?? ex;
            Top(lo.x, lo.z, hi.x, hi.z, hi.y, top, ex);
            Side(new(lo.x, 0, lo.z), new(hi.x, 0, lo.z), lo.y, hi.y, Vector3.back, side, es);
            Side(new(lo.x, 0, hi.z), new(hi.x, 0, hi.z), lo.y, hi.y, Vector3.forward, side * .92f, es);
            Side(new(lo.x, 0, lo.z), new(lo.x, 0, hi.z), lo.y, hi.y, Vector3.left, side * .85f, es);
            Side(new(hi.x, 0, lo.z), new(hi.x, 0, hi.z), lo.y, hi.y, Vector3.right, side * .96f, es);
        }
        public void Ball(Vector3 ctr, float r, Color col, Vector4 ex, int seg = 8, float squash = 1f)
        {
            int rings = 5;
            for (int i = 0; i < rings; i++) for (int j = 0; j < seg; j++)
            {
                Vector3 P(int a, int b) { float th = Mathf.PI * a / rings, ph = Mathf.PI * 2 * b / seg; return ctr + new Vector3(Mathf.Sin(th) * Mathf.Cos(ph) * r, Mathf.Cos(th) * r * squash, Mathf.Sin(th) * Mathf.Sin(ph) * r); }
                var a0 = P(i, j); var a1 = P(i, j + 1); var b1 = P(i + 1, j + 1); var b0 = P(i + 1, j);
                var mid = (a0 + a1 + b1 + b0) * .25f - ctr;
                if ((a0 - a1).sqrMagnitude < 1e-8f) Quad(a0, b1, b0, b0, col, ex, mid); else Quad(a0, a1, b1, b0, col, ex, mid);
            }
        }
        public void ToMesh(Mesh m) { if (QualitySettings.activeColorSpace == ColorSpace.Linear) for (int i = 0; i < c.Count; i++) c[i] = c[i].linear; m.Clear(); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(1, e); m.SetTriangles(t, 0); m.RecalculateBounds(); }
    }

    static float Hash(int x, int y, int k) { unchecked { uint h = (uint)(x * 374761393 + y * 668265263 + k * 1442695041); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xffffff) / 16777216f; } }
    static Color C(Color32 c) => c;
    static Color Jit(Color c, int x, int y, float amt = .05f, int k = 7) { var f = 1 + (Hash(x, y, k) - .5f) * 2 * amt; return new Color(c.r * f, c.g * f, c.b * f, 1); }
    static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
    float Gm => IsLight ? .4f : 1f; // glows are softer in daylight
    Vector4 Ex(float glow = 0, float smooth = .25f, float water = 0) => new Vector4(glow, smooth, water, 0);

    const int Border = 14, Near = 6; // detail only near the map; further out, plain tops under the fog
    char CharAt(int x, int y)
    {
        if (x >= 0 && y >= 0 && x < W && y < H)
        {
            char c = Cell(x, y);
            return Gates.IndexOf(c) >= 0 ? c : c;
        }
        char edge = Look == "vault" ? 'X' : '#';
        if (mapName == "overworld" && (x == 22 || x == 23)) return '~';
        if (mapName == "bazaar" && x >= 30 && x <= 32 && y > 15) return '~';
        return edge;
    }

    float Height(char c, int x, int y)
    {
        switch (c)
        {
            case '#': return Look == "vault" ? 1.5f : Hash(x, y, 1) < .14f && x >= -Near && y >= -Near && x < W + Near && y < H + Near ? 1.3f : 1f;
            case 'X': return 1.5f;
            case '~': case '=': case '&': return -.24f;
            case '^': case 'L': return -1.4f;
        }
        return 0;
    }

    Color SideColor(char c, int x, int y)
    {
        var P = Art.P;
        switch (c)
        {
            case '#': return Look == "bazaar" ? Jit(Color.Lerp(C(P.rock), C(P.wood), .45f) * .8f, x, y) : Jit(C(P.rock), x, y, .06f);
            case 'X': return C(P.vWall);
            case '_': case 'l': return C(P.pitEdge);
            case '%': case '|': case '*': return Color.Lerp(C(P.path), C(P.stoneDark), .6f);
        }
        if (Gates.IndexOf(c) >= 0) return Look == "vault" ? C(P.pitEdge) : Color.Lerp(C(P.path), C(P.stoneDark), .6f);
        return Color.Lerp(C(P.trunk), C(P.rockEdge), .25f); // earth under grass and paths
    }

    Color RimColor() => Look switch { "vault" => Hex(IsLight ? "#5d8fd1" : "#3fb8ff"), "bazaar" => Hex(IsLight ? "#d08a2a" : "#ffb347"), _ => Hex(IsLight ? "#4fae9a" : "#2ee6c8") };

    public void BuildMap()
    {
        var m = new MeshB(); var P = Art.P;
        for (int y = -Border; y < H + Border; y++) for (int x = -Border; x < W + Border; x++)
        {
            bool inside = x >= 0 && y >= 0 && x < W && y < H;
            if (!inside && (x < -Border + 1 || y < -Border + 1)) { } // keep going: the outer ring is plain
            BuildCell(m, x, y, CharAt(x, y), inside);
        }
        m.ToMesh(mapMesh); mapVerts = m.v.Count;
    }

    void BuildCell(MeshB m, int x, int y, char c, bool inside)
    {
        var P = Art.P;
        int far = Mathf.Max(Mathf.Max(-x, x - W + 1), Mathf.Max(-y, y - H + 1)); // tiles outside the map
        if (far > Near) // far border: one plain top, no decoration
        {
            float fh = c == '~' ? Height(c, x, y) : c == 'X' ? 1.5f : 1f;
            var fc = c == 'X' ? C(P.vWallTop) : c == '~' ? C(P.water) : Look == "bazaar" ? Color.Lerp(C(P.rockTop), C(P.chest), .3f) : C(P.rockTop);
            m.Top(x, -y - 1, x + 1, -y, fh, Jit(fc, x, y, .07f), Ex(0, c == '~' ? .9f : .15f, c == '~' ? 1 : 0));
            if (c == '~') foreach (var (dx, ex0) in new[] { (-1, x), (1, x + 1) }) if (CharAt(x + dx, y) != '~') m.Side(new(ex0, 0, -y - 1), new(ex0, 0, -y), fh, 1f, dx < 0 ? Vector3.right : Vector3.left, C(P.rock), Ex(0, .12f));
            return;
        }
        float h = Height(c, x, y);
        float x0 = x, x1 = x + 1, z0 = -y - 1, z1 = -y, cx = x + .5f, cz = -y - .5f;
        bool gate = Gates.IndexOf(c) >= 0;
        char floorC = gate ? (Look == "vault" ? '_' : Look == "bazaar" ? '%' : ':') : c;
        // the top
        switch (floorC)
        {
            case '#':
                if (Look == "vault") goto case 'X';
                {
                    var top = Look == "bazaar" ? Color.Lerp(C(P.rockTop), C(P.chest), .3f) : C(P.rockTop);
                    m.Top(x0, z0, x1, z1, h, Jit(top, x, y, .07f), Ex(0, .15f));
                    float r = Hash(x, y, 3);
                    if (Look == "overworld" && r < .34f) TreeAt(m, cx + (Hash(x, y, 17) - .5f) * .3f, cz + (Hash(x, y, 18) - .5f) * .3f, h, x, y, .8f + Hash(x, y, 19) * .45f);
                    else if (Look == "bazaar" && r < .3f) { m.Box(new(x0 + .2f, h, z0 + .25f), new(x1 - .2f, h + .5f, z1 - .25f), Jit(Color.Lerp(C(P.rockTop), C(P.chest), .3f), x, y, .1f, 9), Color.Lerp(C(P.rock), C(P.wood), .45f) * .75f, Ex(0, .1f)); if (!IsLight && Hash(x, y, 4) < .5f) m.Box(new(cx - .08f, h + .2f, z0 + .24f), new(cx + .08f, h + .36f, z0 + .25f), C(P.flowerA), C(P.flowerA), Ex(2.6f, .5f)); }
                    else if (r < .5f) m.Box(new(cx - .2f, h, cz - .15f), new(cx + .15f, h + .12f, cz + .2f), Jit(C(P.rockTop), x, y, .1f, 9), C(P.rock), Ex(0, .1f));
                }
                break;
            case 'X':
                m.Top(x0, z0, x1, z1, h, C(P.vWallTop), Ex(0, .5f));
                break;
            case '~': case '=': case '&':
                m.Top(x0, z0, x1, z1, h, C(P.water), Ex(.14f * Gm, .9f, 1));
                break;
            case '^': case 'L':
                m.Top(x0, z0, x1, z1, h, C(P.pit), Ex(0, .1f));
                if (floorC == 'L') m.Box(new(x0 + .08f, h, z0 + .08f), new(x1 - .08f, h + .12f, z1 - .08f), C(P.lift), C(P.lift) * .7f, Ex(.3f * Gm, .5f));
                break;
            case 'l':
                m.Top(x0, z0, x1, z1, 0, C(P.lift) * .8f, Ex(.2f * Gm, .6f));
                m.Top(x0 + .1f, z0 + .1f, x1 - .1f, z1 - .1f, .004f, C(P.lift), Ex(.5f * Gm, .7f));
                break;
            case '_':
                {
                    bool lair = Look == "bazaar";
                    var line = lair ? Hex(IsLight ? "#7fae86" : "#1f6b45") : C(P.vLine);
                    m.Top(x0, z0, x1, z1, 0, line, Ex((lair ? .9f : .6f) * Gm, .4f));
                    var floor = lair ? Jit(Color.Lerp(C(P.vFloor), Hex("#1a2a22"), IsLight ? .2f : .6f), x, y, .05f) : Jit(C(P.vFloor), x, y, .04f);
                    m.Top(x0 + .045f, z0 + .045f, x1 - .045f, z1 - .045f, .003f, floor, Ex(0, .55f));
                }
                break;
            case '%': case '|': case '*':
                {
                    var cob = Color.Lerp(C(P.path), C(P.chest), .22f);
                    var mortar = Color.Lerp(cob, C(P.trunk), .3f) * .85f;
                    m.Top(x0, z0, x1, z1, 0, mortar, Ex(0, .2f));
                    for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++)
                    {
                        float ox = x0 + i * .5f, oz = z0 + j * .5f, jx = (Hash(x * 2 + i, y * 2 + j, 4) - .5f) * .05f;
                        m.Top(ox + .04f + jx, oz + .04f, ox + .46f + jx, oz + .46f, .006f, Jit(cob, x * 2 + i, y * 2 + j, .09f), Ex(0, .3f));
                    }
                }
                break;
            case ':':
                m.Top(x0, z0, x1, z1, 0, Jit(C(P.path), x, y, .04f), Ex(0, .15f));
                if (Hash(x, y, 5) < .6f) { float ox = cx + (Hash(x, y, 6) - .5f) * .4f, oz = cz + (Hash(x, y, 8) - .5f) * .4f; m.Top(ox - .14f, oz - .1f, ox + .14f, oz + .1f, .008f, C(P.pathMark), Ex(0, .2f)); }
                break;
            case 'H':
                m.Top(x0, z0, x1, z1, 0, Jit(C(P.grass), x, y, .05f), Ex(0, .15f));
                m.Top(x0 + .2f, z0 + .2f, x1 - .2f, z1 - .2f, .005f, Color.Lerp(C(P.grass), C(P.hidden), .25f), Ex(.2f * Gm, .3f));
                m.Box(new(cx - .07f, 0, cz - .07f), new(cx + .07f, .07f, cz + .07f), C(P.hidden), C(P.hidden), Ex(3f * Gm, .5f));
                break;
            default: // grass and everything that stands on grass
                {
                    var g = Jit(C(P.grass), x, y, .06f);
                    if ((x + y & 1) == 0) g *= 1.03f;
                    m.Top(x0, z0, x1, z1, 0, g, Ex(0, .12f));
                    if (c == '.' && Hash(x, y, 2) < .25f)
                        for (int k = 0; k < 2; k++) { float ox = x0 + .15f + Hash(x, y, 20 + k) * .7f, oz = z0 + .15f + Hash(x, y, 30 + k) * .7f; m.Box(new(ox - .025f, 0, oz - .025f), new(ox + .025f, .1f + Hash(x, y, 40 + k) * .08f, oz + .025f), C(P.grassMark2), C(P.grassMark), Ex(0, .1f)); }
                    if (c == ',')
                        for (int k = 0; k < 4; k++)
                        {
                            float ox = x0 + .15f + Hash(x, y, 50 + k) * .7f, oz = z0 + .15f + Hash(x, y, 60 + k) * .7f; var fc = C(k % 2 == 0 ? P.flowerA : P.flowerB);
                            m.Box(new(ox - .015f, 0, oz - .015f), new(ox + .015f, .12f, oz + .015f), C(P.grassMark2), C(P.grassMark2), Ex());
                            m.Box(new(ox - .055f, .12f, oz - .055f), new(ox + .055f, .19f, oz + .055f), fc, fc * .8f, Ex(.9f * Gm, .3f));
                        }
                }
                break;
        }
        // the sides, down to each lower neighbour
        void Edge(int dx, int dy, Vector3 p0, Vector3 p1, Vector3 outward)
        {
            char nc = CharAt(x + dx, y + dy); float nh = Height(nc, x + dx, y + dy);
            if (nh < h - .001f) m.Side(p0, p1, nh, h, outward, SideColor(floorC == '#' && Look == "vault" ? 'X' : floorC, x, y) * (outward == Vector3.back ? 1f : .86f), Ex(0, .12f));
            // a neon rim along the top of a cliff or wall where it meets the ground (Cluster Crossing's board edges)
            if ((floorC == '#' || floorC == 'X') && nh > -.05f && nh < h - .5f)
            {
                var inward = -outward * .06f; var a0 = p0 + inward; var b0 = p1 + inward;
                var rc = RimColor();
                m.Box(new(Mathf.Min(a0.x, p0.x, b0.x), h, Mathf.Min(a0.z, p0.z, b0.z)), new(Mathf.Max(a0.x, p1.x, b0.x), h + .03f, Mathf.Max(a0.z, p1.z, b0.z)), rc, rc, Ex(1.6f * Gm, .6f));
            }
            // a glowing line where land meets water, and a warning line along a pit
            if (h == 0 && (nc == '~' || nc == '=' || nc == '&'))
            {
                var inward = -outward * .05f; var a = p0 + inward; var b = p1 + inward;
                m.Box(new(Mathf.Min(a.x, p0.x, b.x), 0, Mathf.Min(a.z, p0.z, b.z)), new(Mathf.Max(a.x, p1.x, b.x), .025f, Mathf.Max(a.z, p1.z, b.z)), C(P.waterLine), C(P.waterLine), Ex(1.3f * Gm, .5f));
            }
            if (h == 0 && (nc == '^' || nc == 'L') && floorC == '_')
            {
                var inward = -outward * .07f; var a = p0 + inward; var b = p1 + inward;
                m.Box(new(Mathf.Min(a.x, p0.x, b.x), 0, Mathf.Min(a.z, p0.z, b.z)), new(Mathf.Max(a.x, p1.x, b.x), .02f, Mathf.Max(a.z, p1.z, b.z)), C(P.metal), C(P.metal), Ex(1.2f * Gm, .5f));
            }
            // server lights on the vault's walls, facing the camera
            if (floorC == 'X' || floorC == '#' && Look == "vault")
                if (outward == Vector3.back && nh < h - .5f && inside | Hash(x, y, 70) < .5f)
                {
                    float zf = p0.z - .02f;
                    m.Box(new(x0 + .1f, .25f, zf), new(x1 - .1f, 1.3f, zf + .02f), C(P.vWall) * .7f, C(P.vWall) * .7f, Ex(0, .6f));
                    for (int k = 0; k < 4; k++)
                    {
                        float yy = .4f + k * .24f; var led = Hash(x, y + k, 71) < .7f ? C(P.gateOn) : Hex("#3fb8ff"); bool on = Hash(x, y + k, 72) < .8f;
                        m.Box(new(x0 + .16f, yy, zf - .03f), new(x0 + .26f, yy + .06f, zf), on ? led : C(P.vLine), on ? led : C(P.vLine), Ex(on ? 2.4f * Gm : 0, .6f));
                        m.Box(new(x0 + .34f, yy + .015f, zf - .015f), new(x1 - .16f, yy + .045f, zf), C(P.vLine), C(P.vLine), Ex(0, .4f));
                    }
                }
        }
        Edge(0, -1, new(x0, 0, z1), new(x1, 0, z1), Vector3.forward);
        Edge(0, 1, new(x0, 0, z0), new(x1, 0, z0), Vector3.back);
        Edge(-1, 0, new(x0, 0, z0), new(x0, 0, z1), Vector3.left);
        Edge(1, 0, new(x1, 0, z0), new(x1, 0, z1), Vector3.right);
        // things that stand on the tile
        switch (c)
        {
            case 'T':
                {
                    TreeAt(m, cx, cz, 0, x, y, .85f + Hash(x, y, 11) * .25f);
                }
                break;
            case 'h': // an unrevealed hidden path: a thick hedge
                m.Box(new(x0 + .03f, 0, z0 + .03f), new(x1 - .03f, .62f + Hash(x, y, 14) * .1f, z1 - .03f), Jit(C(P.canopy), x, y, .05f) * .92f, C(P.canopy) * .8f, Ex(0, .12f));
                break;
            case '=': // the broken bridge: posts where it used to be
                for (int k = 0; k < 2; k++) { float pz = k == 0 ? z0 + .12f : z1 - .12f; m.Box(new(cx - .06f, -.3f, pz - .06f), new(cx + .06f, .18f + Hash(x, y, 15 + k) * .12f, pz + .06f), C(P.woodDark), C(P.woodDark), Ex()); }
                break;
            case 'b': // a bridge or the ferry's crossing: planks over the water
                m.Top(x0, z0, x1, z1, -.24f, C(P.water), Ex(.14f * Gm, .9f, 1));
                for (int k = 0; k < 4; k++) { float px = x0 + .02f + k * .25f; m.Box(new(px, -.05f, z0 + .02f), new(px + .21f, .06f, z1 - .02f), k % 2 == 0 ? C(P.wood) : Jit(C(P.wood), x + k, y, .1f), C(P.woodDark), Ex(0, .3f)); }
                m.Box(new(x0, .06f, z0 + .02f), new(x1, .3f, z0 + .08f), C(P.wood), C(P.woodDark), Ex(0, .3f));
                m.Box(new(x0, .06f, z1 - .08f), new(x1, .3f, z1 - .02f), C(P.wood), C(P.woodDark), Ex(0, .3f));
                break;
            case '|': // a market stall with a striped awning
                {
                    var stripes = new[] { C(P.enemy), C(P.hidden), C(P.metal), C(P.gateOn) }; var st = stripes[(x * 7 + y * 3) % 4]; var white = C(P.owlBelly);
                    m.Box(new(x0 + .08f, 0, z0 + .1f), new(x1 - .08f, .52f, z1 - .1f), C(P.wood), C(P.woodDark), Ex(0, .3f));
                    for (int k = 0; k < 3; k++) { var gc = stripes[(x + y + k) % 4]; float gx = x0 + .2f + k * .26f; m.Box(new(gx, .52f, cz - .1f), new(gx + .16f, .66f, cz + .08f), gc, gc * .8f, Ex(.2f * Gm, .4f)); }
                    foreach (var (px, pz) in new[] { (x0 + .08f, z0 + .1f), (x1 - .14f, z0 + .1f), (x0 + .08f, z1 - .16f), (x1 - .14f, z1 - .16f) }) m.Box(new(px, .52f, pz), new(px + .06f, 1.08f, pz + .06f), C(P.woodDark), C(P.woodDark), Ex());
                    for (int k = 0; k < 4; k++) { float sx = x0 - .02f + k * .26f; var sc = k % 2 == 0 ? st : white; m.Box(new(sx, 1.08f, z0 + .02f), new(sx + .26f, 1.16f, z1 + .02f), sc, sc * .85f, Ex(.15f * Gm, .3f)); }
                    if (Hash(x, y, 16) < .4f) m.Ball(new(cx, .95f, z0 + .2f), .07f, C(P.flowerA), Ex(3f * Gm, .5f), 6);
                }
                break;
            case '*': // fog from fogmaker
                {
                    var fogc = IsLight ? Hex("#f4f2fb") : Hex("#9c97c4");
                    for (int k = 0; k < 3; k++) m.Ball(new(x0 + .25f + Hash(x, y, 80 + k) * .5f, .3f + k * .22f, z0 + .25f + Hash(x, y, 90 + k) * .5f), .32f + Hash(x, y, 85 + k) * .14f, fogc, Ex(.35f * Gm, .1f), 8, .8f);
                }
                break;
        }
        if (gate) GateDeco(m, c, x0, x1, z0, z1, cx, cz);
    }

    void TreeAt(MeshB m, float cx, float cz, float h0, int x, int y, float s)
    {
        var P = Art.P; float th = (.4f + Hash(x, y, 12) * .2f) * s;
        m.Box(new(cx - .09f * s, h0, cz - .09f * s), new(cx + .09f * s, h0 + th, cz + .09f * s), C(P.trunk), C(P.trunk) * .8f, Ex());
        var can = Jit(C(P.canopy), x, y, .1f);
        m.Box(new(cx - .42f * s, h0 + th, cz - .42f * s), new(cx + .42f * s, h0 + th + .5f * s, cz + .42f * s), can * 1.08f, can * .9f, Ex(0, .15f));
        m.Box(new(cx - .28f * s, h0 + th + .5f * s, cz - .28f * s), new(cx + .28f * s, h0 + th + .82f * s, cz + .28f * s), Jit(C(P.canopyHi), x, y, .08f, 3), can, Ex(0, .15f));
        if (Hash(x, y, 13) < .5f) m.Box(new(cx - .13f * s, h0 + th + .82f * s, cz - .13f * s), new(cx + .13f * s, h0 + th + .98f * s, cz + .13f * s), C(P.canopyHi) * 1.1f, C(P.canopyHi), Ex(0, .15f));
        if (!IsLight && Hash(x, y, 14) < .35f) m.Box(new(cx + .3f * s, h0 + th + .25f * s, cz - .43f * s), new(cx + .36f * s, h0 + th + .31f * s, cz - .44f * s), C(P.flowerA), C(P.flowerA), Ex(2.5f, .5f));
    }

    void GateDeco(MeshB m, char c, float x0, float x1, float z0, float z1, float cx, float cz)
    {
        var P = Art.P; bool open = GateOpen(c), vert = c == 'C' || c == 'G', fail = c == 'D' && Flag("lamp-failed-seen");
        var post = Color.Lerp(C(P.gateOff), C(P.stoneDark), .4f); var glow = open ? C(P.gateOn) : fail ? C(P.gateFail) : Hex(IsLight ? "#d9a400" : "#ffb347");
        Vector3 a = vert ? new(cx, 0, z0 + .1f) : new(x0 + .1f, 0, cz), b = vert ? new(cx, 0, z1 - .1f) : new(x1 - .1f, 0, cz);
        foreach (var p in new[] { a, b })
        {
            m.Box(p + new Vector3(-.08f, 0, -.08f), p + new Vector3(.08f, 1.15f, .08f), post * 1.15f, post, Ex(0, .5f));
            m.Box(p + new Vector3(-.1f, 1.15f, -.1f), p + new Vector3(.1f, 1.25f, .1f), glow, glow, Ex(2.6f * Mathf.Max(Gm, .7f), .6f));
        }
        if (!open)
            for (int k = 0; k < 3; k++)
            {
                float yy = .3f + k * .3f; var lo = (vert ? new Vector3(cx - .03f, yy, z0) : new Vector3(x0, yy, cz - .03f)); var hi = (vert ? new Vector3(cx + .03f, yy + .08f, z1) : new Vector3(x1, yy + .08f, cz + .03f));
                m.Box(lo, hi, glow, glow, Ex(2.2f * Mathf.Max(Gm, .7f), .6f));
            }
        else m.Top(vert ? cx - .3f : x0, vert ? z0 : cz - .3f, vert ? cx + .3f : x1, vert ? z1 : cz + .3f, .008f, glow * .6f, Ex(.5f * Gm, .5f));
    }

    // ---------- models ----------
    static class Mats
    {
        static Material baseLit, baseGlow; public static bool light;
        static readonly Dictionary<string, Material> cache = new();
        static readonly Dictionary<PrimitiveType, Mesh> meshes = new();
        public static void Init()
        {
            baseLit = Resources.Load<Material>("Mats/Lit"); baseGlow = Resources.Load<Material>("Mats/LitEmissive");
            if (baseLit == null) baseLit = new Material(Shader.Find("Standard")); if (baseGlow == null) baseGlow = baseLit;
        }
        public static Material Lit(Color c, float smooth = .45f, float metal = .05f)
        {
            string k = "L" + c + smooth + metal; if (cache.TryGetValue(k, out var m)) return m;
            m = new Material(baseLit); m.SetColor("_Color", c); m.SetFloat("_Glossiness", smooth); m.SetFloat("_Metallic", metal); cache[k] = m; return m;
        }
        public static Material Glow(Color c, float intensity = 2.5f)
        {
            float i = light ? intensity * .55f : intensity;
            string k = "G" + c + i; if (cache.TryGetValue(k, out var m)) return m;
            m = new Material(baseGlow); m.SetColor("_Color", c * .7f); m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", c * i); m.SetFloat("_Glossiness", .7f); cache[k] = m; return m;
        }
        public static Mesh Prim(PrimitiveType t)
        {
            if (meshes.TryGetValue(t, out var m)) return m;
            // Unity's built-in meshes, without the colliders CreatePrimitive would add (the build has no physics)
            m = Resources.GetBuiltinResource<Mesh>(t switch { PrimitiveType.Sphere => "Sphere.fbx", PrimitiveType.Cylinder => "Cylinder.fbx", PrimitiveType.Capsule => "Capsule.fbx", PrimitiveType.Quad => "Quad.fbx", _ => "Cube.fbx" });
            meshes[t] = m; return m;
        }
    }

    static Transform Part(Transform parent, PrimitiveType t, Vector3 pos, Vector3 scale, Material mat, Vector3 euler = default, bool shadow = true)
    {
        var go = new GameObject(t.ToString()); var tr = go.transform; tr.SetParent(parent, false);
        tr.localPosition = pos; tr.localScale = scale; tr.localRotation = Quaternion.Euler(euler);
        go.AddComponent<MeshFilter>().sharedMesh = Mats.Prim(t); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat;
        r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return tr;
    }
    static Transform Spin(Transform v, float h) { var d = new GameObject("spin").transform; d.SetParent(v, false); d.localPosition = new Vector3(0, h, 0); return d; }
    static Transform NewVis(Transform root) { var v = new GameObject("vis").transform; v.SetParent(root, false); return v; }
    static Material L(Color c, float s = .45f, float m = .05f) => Mats.Lit(c, s, m);
    static Material Gl(Color c, float i = 2.5f) => Mats.Glow(c, i);
    const PrimitiveType Cube = PrimitiveType.Cube, Ball = PrimitiveType.Sphere, Cyl = PrimitiveType.Cylinder, Cap = PrimitiveType.Capsule;
    static readonly Color White = new(.95f, .97f, 1f), Ink = new(.05f, .07f, .12f);

    // The hero: a small, round process with an antenna. Faces +Z (north) before turning.
    Transform heroVis; float heroYaw; string heroKey;
    void BuildHero()
    {
        if (heroVis) Destroy(heroVis.gameObject); heroVis = NewVis(heroT); var P = Art.P; var v = heroVis;
        Color col = C(P.hero), dark = C(P.heroDark);
        Part(v, Cyl, new(0, .006f, 0), new(.78f, .004f, .78f), Gl(col, 1.1f), default, false);
        Part(v, Cap, new(0, .37f, 0), new(.52f, .31f, .48f), L(col, .7f));
        Part(v, Cyl, new(0, .26f, 0), new(.54f, .035f, .5f), L(dark, .5f));
        foreach (int s in new[] { -1, 1 })
        {
            Part(v, Ball, new(s * .11f, .48f, .18f), Vector3.one * .16f, L(White, .8f));
            Part(v, Ball, new(s * .11f, .49f, .245f), Vector3.one * .075f, L(Ink, .9f));
            Part(v, Cap, new(s * .29f, .3f, 0), new(.1f, .12f, .1f), L(dark, .5f), new(0, 0, s * 25));
        }
        Part(v, Cyl, new(0, .76f, 0), new(.03f, .09f, .03f), L(dark));
        Part(v, Ball, new(0, .88f, 0), Vector3.one * .11f, Gl(col, 3.2f));
        heroKey = cfg.theme;
    }

    void BuildMob(Mob m)
    {
        if (m.vis) Destroy(m.vis.gameObject); m.vis = NewVis(m.go.transform); var v = m.vis; var P = Art.P;
        m.vk = m.kind + m.armored + cfg.theme;
        switch (m.kind)
        {
            case "fork":
                {
                    var o = Hex("#ff9b42"); var od = Hex("#b5581a");
                    Part(v, Cyl, new(0, .006f, 0), new(.6f, .004f, .6f), Gl(o, .9f), default, false);
                    Part(v, Cube, new(0, .3f, 0), Vector3.one * .36f, L(o, .55f), new(0, 45, 0));
                    foreach (int s in new[] { -1, 1 })
                    {
                        Part(v, Cyl, new(s * .1f, .6f, 0), new(.05f, .13f, .05f), L(od));
                        Part(v, Ball, new(s * .1f, .75f, 0), Vector3.one * .08f, Gl(o, 3f));
                        Part(v, Ball, new(s * .08f, .36f, .2f), Vector3.one * .1f, Gl(White, 2.2f));
                    }
                }
                break;
            case "orphan":
                {
                    var cover = Hex("#3f7d4e"); var vine = Hex("#6bbf59");
                    Part(v, Cyl, new(0, .006f, 0), new(.6f, .004f, .6f), Gl(vine, .7f), default, false);
                    Part(v, Cube, new(0, .48f, 0), new(.5f, .62f, .16f), L(cover, .4f));
                    Part(v, Cube, new(.025f, .48f, 0), new(.45f, .56f, .18f), L(C(P.owlBelly), .2f));
                    Part(v, Cube, new(0, .58f, .095f), new(.24f, .05f, .01f), Gl(Hex("#9cff9c"), 2.6f));
                    Part(v, Cube, new(0, .46f, .095f), new(.18f, .05f, .01f), Gl(Hex("#9cff9c"), 2.6f));
                    Part(v, Cube, new(-.2f, .8f, .02f), new(.1f, .1f, .1f), L(vine), new(20, 30, 10));
                    Part(v, Cube, new(.22f, .25f, -.02f), new(.12f, .08f, .1f), L(vine), new(0, 20, 30));
                    Part(v, Cube, new(.18f, .78f, 0), new(.08f, .14f, .08f), L(vine), new(0, 0, -25));
                }
                break;
            default: // a runaway, or the armoured impostor
                {
                    var col = C(P.enemy); var dk = C(P.enemyDark);
                    Part(v, Cyl, new(0, .006f, 0), new(.7f, .004f, .7f), Gl(col, .9f), default, false);
                    Part(v, Cap, new(0, .35f, 0), new(.5f, .29f, .46f), L(col, .6f));
                    foreach (int s in new[] { -1, 1 })
                    {
                        Part(v, Ball, new(s * .1f, .45f, .19f), new(.13f, .09f, .1f), Gl(Hex("#ffd34d"), 3f));
                        Part(v, Cube, new(s * .1f, .53f, .2f), new(.15f, .03f, .03f), L(dk), new(0, 0, -s * 20));
                    }
                    if (m.armored)
                    {
                        var metal = Hex("#8a93a8");
                        Part(v, Cube, new(0, .62f, 0), new(.54f, .16f, .5f), L(metal, .75f, .6f));
                        Part(v, Cube, new(0, .62f, .26f), new(.4f, .04f, .02f), Gl(C(P.gateFail), 3f));
                        Part(v, Cube, new(0, .76f, 0), new(.08f, .16f, .3f), L(metal, .75f, .6f));
                    }
                    else for (int k = -1; k <= 1; k++) Part(v, Cube, new(k * .13f, .66f + (k == 0 ? .04f : 0), 0), Vector3.one * .11f, L(dk, .5f), new(45, 0, 45));
                }
                break;
        }
    }

    void BuildThing(Thing t)
    {
        if (t.vis) Destroy(t.vis.gameObject); t.vis = NewVis(t.go.transform); var v = t.vis; var P = Art.P;
        if (BuildQThing(t, v)) return;
        switch (t.kind)
        {
            case "stone": case "log":
                if (t.name == "crate")
                {
                    Part(v, Cube, new(0, .3f, 0), Vector3.one * .6f, L(C(P.wood), .3f), new(0, 12, 0));
                    Part(v, Cube, new(0, .3f, 0), new(.62f, .1f, .62f), L(C(P.woodDark)), new(0, 12, 0));
                    Part(v, Cube, new(0, .61f, 0), new(.36f, .01f, .2f), Gl(t.lit ? C(P.metal) : C(P.glyph), t.lit ? 3.5f : 1.2f), new(0, 12, 0));
                }
                else
                {
                    var sc = C(P.stone);
                    Part(v, Cube, new(0, .4f, 0), new(.62f, .8f, .3f), L(sc, .25f));
                    Part(v, Cube, new(0, .82f, 0), new(.5f, .08f, .24f), L(sc * 1.1f, .25f));
                    Part(v, Cube, new(0, .04f, 0), new(.72f, .08f, .4f), L(C(P.stoneDark), .2f));
                    var gl = t.lit ? Gl(C(P.metal), 4f) : Gl(C(P.glyph), 1.1f);
                    for (int k = 0; k < 3; k++) Part(v, Cube, new(0, .62f - k * .14f, -.152f), new(k == 1 ? .26f : .36f, .045f, .01f), gl, default, false);
                }
                break;
            case "sign":
                Part(v, Cyl, new(0, .3f, 0), new(.07f, .3f, .07f), L(C(P.woodDark)));
                Part(v, Cube, new(0, .66f, 0), new(.74f, .4f, .08f), L(C(P.wood), .3f));
                for (int k = 0; k < 2; k++) Part(v, Cube, new(0, .72f - k * .12f, -.045f), new(.5f - k * .12f, .04f, .01f), L(C(P.woodDark)), default, false);
                break;
            case "chest":
                {
                    bool open = Has(t.name);
                    Part(v, Cube, new(0, .22f, 0), new(.66f, .44f, .5f), L(C(P.chest), .4f));
                    foreach (int s in new[] { -1, 1 }) Part(v, Cube, new(s * .2f, .22f, 0), new(.08f, .46f, .52f), L(C(P.chestDark)));
                    if (open) Part(v, Cube, new(0, .58f, .26f), new(.68f, .1f, .52f), L(C(P.chestDark)), new(-65, 0, 0));
                    else
                    {
                        Part(v, Cube, new(0, .5f, 0), new(.7f, .14f, .54f), L(C(P.chest) * 1.08f, .4f));
                        Part(v, Cube, new(0, .38f, -.26f), new(.12f, .14f, .03f), Gl(C(P.metal), 2.6f));
                        Part(v, Cyl, new(0, .006f, 0), new(.95f, .004f, .95f), Gl(C(P.metal), .7f), default, false);
                    }
                }
                break;
            case "npc":
                if (t.name == "manifest")
                {
                    var cover = Hex("#8a3b2e");
                    foreach (int s in new[] { -1, 1 }) Part(v, Cyl, new(s * .13f, .09f, 0), new(.06f, .09f, .06f), L(Ink));
                    Part(v, Cube, new(0, .58f, 0), new(.64f, .8f, .22f), L(cover, .4f));
                    Part(v, Cube, new(.03f, .58f, 0), new(.58f, .74f, .24f), L(C(P.owlBelly), .2f));
                    foreach (int s in new[] { -1, 1 }) Part(v, Cyl, new(s * .12f, .76f, -.125f), new(.17f, .01f, .17f), Gl(C(P.glyph), 1.4f), new(90, 0, 0));
                    Part(v, Cube, new(0, .76f, -.13f), new(.08f, .025f, .01f), L(Ink));
                    for (int k = 0; k < 3; k++) Part(v, Cube, new(0, .56f - k * .1f, -.125f), new(.36f, .025f, .01f), L(Ink), default, false);
                }
                else
                {
                    Part(v, Cyl, new(0, .2f, 0), new(.09f, .2f, .09f), L(C(P.woodDark)));
                    Part(v, Ball, new(0, .64f, 0), new(.5f, .58f, .46f), L(C(P.owl), .3f));
                    Part(v, Ball, new(0, .6f, -.12f), new(.34f, .42f, .24f), L(C(P.owlBelly), .2f));
                    foreach (int s in new[] { -1, 1 })
                    {
                        Part(v, Ball, new(s * .1f, .76f, -.19f), Vector3.one * .16f, Gl(Hex("#ffd34d"), 2.2f));
                        Part(v, Ball, new(s * .1f, .76f, -.26f), Vector3.one * .065f, L(Ink));
                        Part(v, Cube, new(s * .15f, .94f, 0), new(.08f, .16f, .08f), L(C(P.owlDark)), new(0, 0, -s * 22));
                    }
                    Part(v, Cube, new(0, .68f, -.25f), new(.05f, .07f, .05f), L(Hex("#e8a33a")), new(45, 0, 0));
                }
                break;
            case "hydra":
                Part(v, Cyl, new(0, .08f, 0), new(1.5f, .08f, 1.5f), L(C(P.stone), .3f));
                if (!Flag("hydra-gone"))
                {
                    var body = Hex("#2f5d3a"); var vine = Hex("#3f7d4e");
                    Part(v, Ball, new(0, .45f, 0), new(1.25f, .8f, 1.05f), L(body, .35f));
                    Part(v, Cyl, new(-.38f, .92f, .1f), new(.17f, .36f, .17f), L(vine), new(0, 0, 28));
                    Part(v, Cyl, new(0, 1.02f, .15f), new(.17f, .38f, .17f), L(vine));
                    Part(v, Cyl, new(.38f, .92f, .1f), new(.17f, .36f, .17f), L(vine), new(0, 0, -28));
                    foreach (int s in new[] { -1, 1 }) Part(v, Ball, new(s * .2f, .62f, -.46f), Vector3.one * .12f, Gl(Hex("#9cff9c"), 2.8f));
                }
                break;
            case "item":
                Part(v, Cyl, new(0, .006f, 0), new(.9f, .004f, .9f), Gl(C(P.hero), 1.4f), default, false);
                { var d = Spin(v, .62f); var k = new GameObject("k").transform; k.SetParent(d, false); k.localScale = new Vector3(.42f, .6f, .42f); Part(k, Cube, Vector3.zero, Vector3.one * .78f, Gl(C(P.hero), 3.2f)).localRotation = Quaternion.FromToRotation(new Vector3(1, 1, 1).normalized, Vector3.up); }
                break;
            case "mem":
                Part(v, Cyl, new(0, .006f, 0), new(.7f, .004f, .7f), Gl(Hex("#ff7ad9"), 1f), default, false);
                { var d = Spin(v, .6f); Part(d, Cube, Vector3.zero, new(.52f, .07f, .3f), L(Hex("#1f7a4a"), .6f), new(-35, 0, 0)); Part(d, Cube, Vector3.zero, new(.36f, .09f, .1f), Gl(Hex("#ff7ad9"), 2.8f), new(-35, 0, 0)); }
                break;
            case "scroll":
                Part(v, Cyl, new(0, .006f, 0), new(.6f, .004f, .6f), Gl(C(P.metal), 1f), default, false);
                { var d = Spin(v, .55f); Part(d, Cyl, Vector3.zero, new(.18f, .3f, .18f), L(C(P.owlBelly), .2f), new(0, 0, 90)); foreach (int s in new[] { -1, 1 }) Part(d, Cyl, new(s * .32f, 0, 0), new(.22f, .03f, .22f), Gl(C(P.metal), 1.8f), new(0, 0, 90)); }
                break;
            case "hatch":
                Part(v, Cube, new(0, .04f, 0), new(.92f, .08f, .92f), L(C(P.stoneDark), .4f, .3f));
                Part(v, Cube, new(0, .09f, 0), new(.7f, .04f, .7f), Flag("vaultKnown") ? Gl(C(P.hidden), 2.6f) : L(C(P.stone), .5f, .4f));
                foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) Part(v, Ball, new(sx * .38f, .09f, sz * .38f), Vector3.one * .07f, L(C(P.metal), .7f, .6f));
                break;
            case "exit":
                Part(v, Cyl, new(0, .03f, 0), new(.9f, .03f, .9f), Gl(C(P.gateOn), 2f));
                Part(v, Cyl, new(0, .05f, 0), new(.6f, .02f, .6f), L(C(P.vFloor)));
                break;
            case "plate":
                Part(v, Cyl, new(0, .03f, 0), new(.84f, .03f, .84f), L(C(P.plate), .6f, .3f));
                Part(v, Cyl, new(0, .05f, 0), new(.56f, .025f, .56f), Flag("unit:lift.socket") ? Gl(C(P.hidden), 3f) : L(C(P.stoneDark)));
                break;
            case "lamp":
                Part(v, Cyl, new(0, .5f, 0), new(.08f, .5f, .08f), L(Hex("#4a5068"), .6f, .5f));
                Part(v, Cube, new(0, .04f, 0), new(.34f, .08f, .34f), L(Hex("#4a5068"), .6f, .5f));
                Part(v, Ball, new(0, 1.06f, 0), Vector3.one * .3f, Flag("unit:power") ? Gl(Hex("#ffd34d"), 4f) : L(Hex("#5a6280"), .7f));
                break;
        }
    }

    // hungd: a big gear with one eye. mood 0 angry (red), 1 stunned (gold), 2 calm (green)
    Transform bossVis, bossGear; MeshRenderer bossEye; int bossMood = -1;
    void BuildBoss()
    {
        if (bossVis) Destroy(bossVis.gameObject); bossVis = NewVis(bossGo.transform); var P = Art.P; bossMood = -1;
        bossVis.localPosition = new Vector3(0, 1.45f, 0); bossVis.localRotation = Quaternion.Euler(35, 0, 0);
        bossGear = new GameObject("gear").transform; bossGear.SetParent(bossVis, false);
        Part(bossGear, Cyl, Vector3.zero, new(2.1f, .14f, 2.1f), L(C(P.boss), .6f, .45f), new(90, 0, 0));
        for (int k = 0; k < 10; k++) { float a = k * 36f; var dir = Quaternion.Euler(0, 0, a) * Vector3.up; Part(bossGear, Cube, dir * 1.07f, new(.36f, .34f, .26f), L(C(P.bossDark), .5f, .4f), new(0, 0, a)); }
        Part(bossVis, Cyl, new(0, 0, -.06f), new(1.0f, .16f, 1.0f), L(C(P.bossHi), .6f, .3f), new(90, 0, 0));
        bossEye = Part(bossVis, Ball, new(0, 0, -.2f), new(.62f, .62f, .4f), Gl(C(P.gateFail), 3f)).GetComponent<MeshRenderer>();
        Part(bossVis, Cube, new(0, 0, -.4f), new(.09f, .38f, .02f), L(Ink));
        Part(bossGo.transform, Cyl, new(0, .006f, -.2f), new(2.4f, .004f, 2.4f), Gl(C(P.boss), .6f), default, false);
    }
    void SetBossMood(int mood)
    {
        if (mood == bossMood || !bossEye) return; bossMood = mood; var P = Art.P;
        bossEye.sharedMaterial = Gl(mood == 0 ? C(P.gateFail) : mood == 1 ? Hex("#ffd34d") : C(P.gateOn), 3.2f);
    }

    // The goal marker: a gold diamond over the target and a ring on the ground.
    Transform markerVis, markerRing;
    void BuildMarker()
    {
        if (markerVis) Destroy(markerVis.gameObject); markerVis = NewVis(marker.transform);
        var gold = Hex(IsLight ? "#e0a800" : "#ffd34d");
        var d = new GameObject("d").transform; d.SetParent(markerVis, false); d.localScale = new Vector3(.46f, .7f, .46f);
        Part(d, Cube, Vector3.zero, Vector3.one * .7f, Gl(gold, 3.4f)).localRotation = Quaternion.FromToRotation(new Vector3(1, 1, 1).normalized, Vector3.up);
        markerRing = new GameObject("ring").transform; markerRing.SetParent(marker.transform, false);
        Part(markerRing, Cyl, Vector3.zero, new(.95f, .004f, .95f), Gl(gold, 1.6f), default, false);
    }

    Transform ShotVis(Shot s)
    {
        var v = NewVis(s.go.transform);
        if (s.mine) Part(v, Ball, Vector3.zero, new(.2f, .2f, .46f), Gl(s.kill9 ? Hex("#ff3df2") : C(Art.P.hero), 4.5f), default, false);
        else Part(v, Cube, Vector3.zero, new(.44f, .1f, .12f), Gl(Hex("#ff8a3d"), 3.6f), default, false);
        return v;
    }

    // ---------- motes and bursts ----------
    // Glowing motes drift over the map at night (fireflies at home, data bits in the vault, lantern sparks in the Bazaar).
    readonly List<(Transform t, Vector3 at, float ph)> motes = new();
    void BuildMotes()
    {
        foreach (var mo in motes) if (mo.t) Destroy(mo.t.gameObject); motes.Clear();
        if (IsLight) return;
        var col = Look switch { "vault" => Hex("#3fb8ff"), "bazaar" => Hex("#ffc266"), _ => Hex("#d8ff6b") };
        var rnd = new System.Random(mapName.Length * 977 + W);
        for (int i = 0, tries = 0; i < 70 && tries < 4000; tries++)
        {
            int x = rnd.Next(W), y = rnd.Next(H); if (SolidCell(x, y)) continue;
            var go = new GameObject("mote"); var at = W3(TileCenter(new Vector2Int(x, y)), .5f + (float)rnd.NextDouble() * .9f);
            Part(go.transform, Look == "vault" ? Cube : Ball, Vector3.zero, Vector3.one * (Look == "vault" ? .05f : .06f), Gl(col, 4f), default, false);
            go.transform.position = at; motes.Add((go.transform, at, (float)rnd.NextDouble() * 6.28f)); i++;
        }
    }
    readonly List<(Transform t, Vector3 v, float life)> bits = new();
    void Burst(Vector2 at, Color col, int n = 12)
    {
        if (Motion <= 0) return;
        for (int i = 0; i < n; i++)
        {
            var go = new GameObject("bit"); Part(go.transform, Cube, Vector3.zero, Vector3.one * .09f, Gl(col, 4f), new(i * 30, i * 50, 0), false);
            go.transform.position = W3(at + new Vector2(0, .25f), .45f);
            var a = i * Mathf.PI * 2 / n + Random.value * .4f; bits.Add((go.transform, new Vector3(Mathf.Cos(a) * 2.6f, 2.2f + Random.value * 1.8f, Mathf.Sin(a) * 2.6f), .7f));
        }
    }
    void TickBits(float dt)
    {
        for (int i = bits.Count - 1; i >= 0; i--)
        {
            var b = bits[i]; b.life -= dt; b.v.y -= 9f * dt;
            if (b.life <= 0 || !b.t) { if (b.t) Destroy(b.t.gameObject); bits.RemoveAt(i); continue; }
            b.t.position += b.v * dt; b.t.localScale = Vector3.one * Mathf.Clamp01(b.life / .7f); b.t.Rotate(300 * dt, 200 * dt, 0); bits[i] = b;
        }
        float tm = Time.time;
        if (Motion > 0) foreach (var mo in motes) if (mo.t) mo.t.position = mo.at + new Vector3(Mathf.Sin(tm * .7f + mo.ph) * .45f, Mathf.Sin(tm * 1.3f + mo.ph * 2) * .25f, Mathf.Cos(tm * .5f + mo.ph) * .45f);
    }

    // ---------- every frame: models follow the game ----------
    void AnimateWorld(float dt)
    {
        Shader.SetGlobalFloat("_UlMotion", Motion); TickQuality();
        TickBits(dt);
        float t = Time.time;
        foreach (var th in things)
        {
            if (th.hidden || !th.vis) continue;
            if (th.kind is "item" or "mem" or "scroll")
            {
                var spin = th.vis.Find("spin");
                if (Motion > 0 && spin) { spin.localPosition = new Vector3(0, spin.localPosition.y * 0 + (th.kind == "item" ? .62f : th.kind == "mem" ? .6f : .55f) + Mathf.Sin(t * 2.4f + th.t.x) * .07f, 0); spin.localRotation = Quaternion.Euler(0, t * 90f, 0); }
            }
            else if (th.kind == "npc" && th.name == "cron" && Motion > 0) th.vis.localScale = new Vector3(1, 1 + Mathf.Sin(t * 2f) * .025f, 1);
            else if (th.kind == "npc" && Motion > 0) th.vis.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 1.3f) * 8f, 0);
        }
    }

    void PlaceHeroVis()
    {
        if (heroKey != cfg.theme || !heroVis) BuildHero();
        heroT.position = W3(hero + new Vector2(0, .22f));
        float want = facing switch { 0 => 0f, 1 => 180f, 2 => -90f, _ => 90f };
        heroYaw = Motion > 0 ? Mathf.LerpAngle(heroYaw, want, 1f - Mathf.Exp(-Time.deltaTime * 18f)) : want;
        heroT.rotation = Quaternion.Euler(0, heroYaw, 0);
        bool moving = walkT > 0 && Motion > 0;
        heroVis.localPosition = new Vector3(0, moving ? Mathf.Abs(Mathf.Sin(walkT * 12f)) * .07f : 0, 0);
        heroVis.localScale = moving ? new Vector3(1, 1 - Mathf.Abs(Mathf.Sin(walkT * 12f)) * .05f, 1) : Vector3.one;
        heroVis.gameObject.SetActive(!(iframes > 0 && Mathf.Repeat(Time.time * 10, 1) < .5f));
    }

    void PlaceMobVis(Mob m)
    {
        if (m.vis == null || m.vk != m.kind + m.armored + cfg.theme) BuildMob(m);
        m.go.transform.position = W3(m.pos + new Vector2(0, .25f), m.kind == "orphan" && Motion > 0 ? .1f + Mathf.Sin(m.t * 3f) * .06f : 0);
        if (m.dir.sqrMagnitude > .01f) { float want = Mathf.Atan2(m.dir.x, m.dir.y) * Mathf.Rad2Deg; m.yaw = Motion > 0 ? Mathf.LerpAngle(m.yaw, want, 1f - Mathf.Exp(-Time.deltaTime * 10f)) : want; }
        m.go.transform.rotation = Quaternion.Euler(0, m.yaw, 0);
        float sc = m.kind == "fork" ? (m.gen == 0 ? 1.4f : m.gen == 1 ? 1.1f : .85f) : 1f;
        float pop = m.hurt > 0 ? 1.18f : 1f; float bob = Motion > 0 && m.kind != "orphan" ? 1 + Mathf.Sin(m.t * 14f) * .04f : 1;
        m.go.transform.localScale = new Vector3(sc * pop, sc * pop * bob, sc * pop);
    }
}
