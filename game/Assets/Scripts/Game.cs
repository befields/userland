// Userland's core: the world, the hero, enemies, the boss, saving, and booth mode.
// The interface is in GameHud.cs and the command line in GameShell.cs (same class).
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public sealed class Thing
{
    public char marker; public string kind, name, id, vk, qid; public Vector2Int t; public GameObject go; public Transform vis;
    public bool solid = true, hidden, lit; public int index; public float litUntil;
}

public sealed class Mob
{
    public string kind, pid, id, label, ppid = "1", pgid; public Vector2 pos, dir; public int hp = 1, gen; public float speed, t, think, hurt, noTermUntil, forkT;
    public bool hidden, armored, parent; public GameObject go; public Transform vis; public string vk; public float yaw = 180;
}

public sealed class Shot { public Vector2 pos, vel; public bool mine, kill9; public float life; public GameObject go; }

[Serializable] public sealed class SaveData
{
    public int slot; public string map = "overworld"; public float x, y; public int mem = 4, maxMem = 4; public float seconds;
    public List<string> learned = new(), flags = new(), visited = new(), dead = new(); public string saved;
}

[Serializable] public sealed class Settings
{
    public string theme = "dark"; public bool motion = true, music = true, sfx = true; public string pad = "auto"; public string difficulty = "easy"; public bool motionSet; public int lastSlot = 1;
}

public sealed partial class Game : MonoBehaviour
{
    public static Game I;
    // ---------- state ----------
    public SaveData S = new();
    public Settings cfg = new();
    public string screen = "title"; // title, play, dialog, ring, menu, booth-attract, booth-end
    public bool booth, testing;
    char[,] grid; int W, H; string mapName;
    readonly List<Thing> things = new(); readonly List<Mob> mobs = new(); readonly List<Shot> shots = new();
    Camera cam; Transform heroT; Vector2 hero; int facing = 1; float walkT, iframes, fireCool;
    GameObject bossGo; Vector2 bossPos; float bossT, bossFire, bossRing, bossStun; int bossHits;
    public Synth synth; float animT; int animFrame; float labelsUntil; string zonePath = ""; Zone zone;
    Vector2 spawn; float playStart, idleT, saveT, publishT; public float boothT;
    readonly System.Random rng = new(42);
    List<Vector2Int> walkPath; public bool walking;

    public float Motion => cfg.motion ? 1f : 0f;
    public bool Has(string a) => S.learned.Contains(a);
    public bool Flag(string f) => S.flags.Contains(f);
    public void SetFlag(string f) { if (!S.flags.Contains(f)) S.flags.Add(f); }
    public void ClearFlag(string f) => S.flags.Remove(f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot() { var g = new GameObject("Game"); DontDestroyOnLoad(g); g.AddComponent<Game>(); }

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        LoadSettings();
        var q = Platform.Query; booth = q.Contains("booth"); testing = q.Contains("test") && Platform.Automated; // test hooks only under automation
        if (!cfg.motionSet && Platform.ReducedMotion) cfg.motion = false;
        Art.SetTheme(cfg.theme == "light");
        cam = new GameObject("Camera").AddComponent<Camera>(); cam.gameObject.AddComponent<AudioListener>(); /* without a listener Unity plays nothing */ cam.clearFlags = CameraClearFlags.SolidColor; cam.tag = "MainCamera";
        Setup3D();
        heroT = new GameObject("Hero").transform;
        synth = gameObject.AddComponent<Synth>(); synth.Build(); synth.musicOn = cfg.music; synth.sfxOn = cfg.sfx;
        BuildHud(); InitDemo();
        LoadMap("overworld"); hero = spawn; PlaceHero();
        if (booth) ShowBoothAttract(); else ShowTitle();
        Platform.Theme(cfg.theme == "light");
    }

    // ---------- settings and saves ----------
    void LoadSettings() { var j = Platform.Get("userland-settings"); if (!string.IsNullOrEmpty(j)) try { cfg = JsonUtility.FromJson<Settings>(j) ?? new Settings(); } catch { cfg = new Settings(); } }
    public void SaveSettings() { if (!Platform.Set("userland-settings", JsonUtility.ToJson(cfg))) SaveFailed(); }
    float saveWarnAt = -999f;
    void SaveFailed() { if (toastLabel == null || Time.unscaledTime - saveWarnAt < 30f) return; saveWarnAt = Time.unscaledTime; Toast("Couldn't save: this browser's storage is full or blocked. Progress since the last save may be lost."); }
    public static string SlotKey(int n) => "userland-slot-" + n;
    public SaveData ReadSlot(int n) { var j = Platform.Get(SlotKey(n)); if (string.IsNullOrEmpty(j)) return null; try { return JsonUtility.FromJson<SaveData>(j); } catch { return null; } }
    public void SaveGame()
    {
        if (booth || S.slot <= 0 || screen == "title") return;
        S.map = mapName; S.x = hero.x; S.y = hero.y; S.saved = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        if (!Platform.Set(SlotKey(S.slot), JsonUtility.ToJson(S))) { SaveFailed(); return; }
        cfg.lastSlot = S.slot; SaveSettings();
    }
    public bool skipWelcome; // tests that start many games skip the welcome; the controls test sees it
    public void NewGame(int slot)
    {
        S = new SaveData { slot = slot };
        ClearWorld(); LoadMap("overworld"); hero = spawn; PlaceHero(true); playStart = Time.time;
        StartPlay(); Toast("/home/you");
        if (!booth) { SaveGame(); if (!skipWelcome) Welcome(); }
        skipWelcome = false;
    }
    public void Continue(int slot)
    {
        var d = ReadSlot(slot); if (d == null) { NewGame(slot); return; }
        S = d; S.slot = slot; if (Flag("boss") && !Flag("inc1")) IncidentSetup1(); if (Flag("hydra-gone") && !Flag("inc2")) IncidentSetup2();
        ClearWorld(); LoadMap(S.map); hero = new Vector2(S.x, S.y); if (!Walkable(hero)) hero = spawn; PlaceHero(true); StartPlay();
        ShowPendingAreaDone();
    }
    void StartPlay() { ResetOverlays(); screen = "play"; HideScreens(); synth.Music(MusicHere()); RefreshHud(); }
    string MusicHere() => Look == "vault" ? (InBossRoom() && !Flag("boss") ? "boss" : "vault") : mapName == "bazaar" && InLair() && !Flag("hydra-gone") ? "boss" : "home";
    bool InLair() => !Quest && mapName == "bazaar" && TileOf(hero).y <= 15;

    // ---------- the map ----------
    static readonly Dictionary<(string, int, int), string> SignNames = new()
    {
        [("bazaar", 18, 42)] = "welcome.txt", [("bazaar", 19, 40)] = "gate.txt", [("bazaar", 28, 32)] = "ferry.txt", [("bazaar", 37, 28)] = "fountain.txt", [("bazaar", 34, 19)] = "north-gate.txt", [("bazaar", 39, 13)] = "lair.txt",
        [("overworld", 6, 3)] = "vault.txt", [("overworld", 30, 38)] = "message.txt", [("overworld", 33, 40)] = "team.txt", [("overworld", 39, 34)] = "garden-gate", [("vault", 16, 34)] = "units.txt", [("vault", 13, 30)] = "lift.socket", [("vault", 12, 15)] = "bridge.service", [("vault", 16, 10)] = "wall.txt",
    };

    void ClearWorld()
    {
        foreach (var t in things) if (t.go) Destroy(t.go);
        foreach (var m in mobs) if (m.go) Destroy(m.go);
        foreach (var s in shots) if (s.go) Destroy(s.go);
        things.Clear(); mobs.Clear(); shots.Clear(); if (bossGo) Destroy(bossGo); bossGo = null; walkPath = null; walking = false; stepWalk = false;
    }

    public void LoadMap(string name)
    {
        ClearWorld(); mapName = name;
        var lines = Resources.Load<TextAsset>("Maps/" + name).text.Replace("\r", "").Split('\n').Where(l => l.Length > 0).ToArray();
        H = lines.Length; W = lines[0].Length; grid = new char[W, H];
        int logIdx = 0, mobIdx = 0;
        char floor = name is "vault" or "library" or "proc" ? '_' : name is "bazaar" or "workshop" ? '%' : '.';
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            char c = lines[y][x]; grid[x, y] = c;
            if (Quest && Beginner && (name == "bazaar" && "PsYcNWo".IndexOf(c) >= 0 || name == "vault" && "PsSprwJfHIE".IndexOf(c) >= 0 || name == "overworld" && "lnbOV".IndexOf(c) >= 0 || name is "library" or "workshop" or "proc" && c == 'P'))
            {   // the quest places its own things: the old markers are floor
                grid[x, y] = name == "bazaar" && y <= 15 ? '_' : floor; if (c == 'P') spawn = new Vector2(x + .5f, -y - .9f); continue;
            }
            if (name == "bazaar" && "PsYcNWo".IndexOf(c) >= 0)
            {
                var p = new Vector2Int(x, y); grid[x, y] = y <= 15 ? '_' : floor;
                switch (c)
                {
                    case 'P': spawn = new Vector2(x + .5f, -y - .9f); break;
                    case 's': AddThing(c, "sign", SignNames.TryGetValue((name, x, y), out var bn) ? bn : "sign", p); break;
                    case 'Y': AddThing(c, "npc", "manifest", p); break;
                    case 'c': AddThing(c, "stone", "crate", p); break;
                    case 'N': AddThing(c, "chest", "dnf", p); break;
                    case 'W': AddThing(c, "hydra", "hydra", p); break;
                    case 'o': if (!Flag("hydra-gone")) { var m = AddMob("orphan", "orphan-" + (mobIdx++), new Vector2(x + .5f, -y - .9f)); if (m != null) m.label = Content.OrphanNames[(mobIdx - 1) % Content.OrphanNames.Length]; } break;
                }
                continue;
            }
            if (name == "overworld" && "PRcKrLnFmbOqlVsMde".IndexOf(c) >= 0 || name == "vault" && "PsSprwJfHIE".IndexOf(c) >= 0)
            {
                grid[x, y] = floor; var p = new Vector2Int(x, y);
                if (name == "overworld" && c != 's' && BHides(c, "")) continue;
                switch (c)
                {
                    case 'P': spawn = new Vector2(x + .5f, -y - .9f); break;
                    case 'R': AddThing(c, "stone", "README", p); break;
                    case 'n': AddThing(c, "stone", "notes.txt", p); break;
                    case 'b': AddThing(c, "stone", "bridge.sh", p); break;
                    case 'd': AddThing(c, "stone", "door.sh", p); break;
                    case 'e': AddThing(c, "stone", "deploy.sh", p); break;
                    case 's': { string bs = null; if (Beginner && name == "overworld" && !BSigns.TryGetValue((x, y), out bs)) break; AddThing(c, "sign", bs ?? (SignNames.TryGetValue((name, x, y), out var sn) ? sn : "sign"), p); break; }
                    case 'l': { var t = AddThing(c, "log", "log" + (logIdx + 1).ToString("00"), p); t.index = logIdx++; break; }
                    case 'c': if (!InsideLinux && !Has("cat")) AddThing(c, "item", "cat", p).solid = false; break;
                    case 'M': if (!Flag("got:mem-cache")) AddThing(c, "mem", "mem-cache", p).solid = false; break;
                    case 'f': if (!Flag("got:lamp.conf")) AddThing(c, "scroll", "lamp.conf", p).solid = false; break;
                    case 'K': AddThing(c, "chest", InsideLinux ? "keys.txt" : "kill", p); break;
                    case 'L': AddThing(c, "chest", "ls", p); break;
                    case 'm': AddThing(c, "chest", "chmod", p); break;
                    case 'q': AddThing(c, "chest", "grep", p); break;
                    case 'S': AddThing(c, "chest", "systemctl", p); break;
                    case 'J': AddThing(c, "chest", "journalctl", p); break;
                    case 'O': AddThing(c, "npc", "cron", p); break;
                    case 'V': AddThing(c, "hatch", "hatch", p); break;
                    case 'p': AddThing(c, "plate", "port 9090", p).solid = false; break;
                    case 'w': AddThing(c, "lamp", "power.service", p); break;
                    case 'E': AddThing(c, "exit", "exit", p).solid = false; break;
                    case 'r': AddMob("runaway", name + "-r" + (mobIdx++), new Vector2(x + .5f, -y - .9f)); break;
                    case 'F': if (!Flag("forkDone")) { var m = AddMob("fork", "fork-0", new Vector2(x + .5f, -y - .9f)); m.parent = true; m.pgid = m.pid; m.speed = .6f; m.forkT = 1.5f; } break;
                    case 'I': if (!Flag("impostor-dead")) { var m = AddMob("impostor", "impostor", new Vector2(x + .5f, -y - .9f)); m.pid = "31337"; m.armored = true; m.hidden = !Flag("ss-impostor"); } break;
                    case 'H': bossPos = new Vector2(x + .5f, -y - 1.2f); break;
                }
            }
        }
        if (name == "vault" && !Quest) MakeBoss();
        if (name == "vault" && Flag("inc1") && !Flag("inc1-stray-dead")) { var m = AddMob("stray", "stray", new Vector2(13.5f, -4.9f)); if (m != null) { m.pid = IncPid; m.hidden = !Flag("inc1-seen"); m.speed = .9f; } }
        if (Quest && Beginner) QPlace(name);
        BuildMap(); RefreshThings(); BuildMotes();
    }

    Thing AddThing(char marker, string kind, string name, Vector2Int p)
    {
        var t = new Thing { marker = marker, kind = kind, name = name, t = p, id = mapName + ":" + kind + ":" + name };
        t.go = new GameObject(kind + ":" + name); t.go.transform.position = W3(TileCenter(p)); if (kind is "stone" or "log" or "sign" or "npc") t.go.transform.rotation = Quaternion.Euler(0, (Hash(p.x, p.y, 99) - .5f) * 16f, 0);
        things.Add(t); return t;
    }

    Mob AddMob(string kind, string id, Vector2 pos)
    {
        if (S.dead.Contains(id)) return null;
        var m = new Mob { kind = kind, id = id, pos = pos, speed = kind == "fork" ? 2.0f : kind == "impostor" ? 1.2f : kind == "orphan" ? 1.3f : 1.7f };
        m.pid = NewPid(); m.dir = RandomDir();
        m.go = new GameObject("mob:" + id); mobs.Add(m); return m;
    }

    string NewPid() { string p; do p = rng.Next(300, 9800).ToString(); while (mobs.Any(m => m.pid == p)); return p; }
    Vector2 RandomDir() { var a = (float)rng.NextDouble() * Mathf.PI * 2; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }

    // Which character a cell is drawn and walked as, given progress.
    char Cell(int x, int y)
    {
        char c = grid[x, y];
        if (Quest) switch (c) { case '^': case 'L': return '_'; case '*': return '%'; }
        switch (c)
        {
            case '=': return Flag("bridge") ? 'b' : '=';
            case 'h': return Revealed(x, y) ? 'H' : 'h';
            case 'L': return Flag("unit:lift") ? 'l' : 'L';
            case '*': return Flag("fog-gone") ? '%' : '*';
            case '&': return Flag("pkg:ferry") ? 'b' : '&';
        }
        return c;
    }
    bool Revealed(int x, int y) => Quest ? QRevealed(x, y) : Flag("reveal:" + x + "," + y);
    public bool GateOpen(char g) => Quest ? QGateOpen(g) : g switch { 'A' => Flag("unit:hall"), 'C' => Flag("unit:bridge"), 'D' => Flag("unit:lamp"), 'G' => Flag("forkDone"), 'Q' => Flag("rpmq"), 'Z' => Flag("pkg:keyring"), 'U' => Quest ? Flag("q:gate") : Beginner ? Lvl >= 2 : Flag("area2-open"), _ => false };
    const string Gates = "ABCDGQZU456789";

    bool SolidCell(int x, int y)
    {
        if (x < 0 || y < 0 || x >= W || y >= H) return true;
        char c = Cell(x, y);
        if (Gates.IndexOf(c) >= 0) return !GateOpen(c);
        return "#T~=hX^L|*&".IndexOf(c) >= 0;
    }

    public void Redraw() { BuildMap(); RefreshThings(); }

    void RefreshThings()
    {
        foreach (var t in things)
        {
            bool show = true; string key = t.kind + cfg.theme;
            if (QKinds.Contains(t.kind)) { show = QShow(t); t.lit = QLit(t); key += t.lit + "|" + QThingsKey(); }
            switch (t.kind)
            {
                case "stone": case "log": key += t.lit; break;
                case "item": show = !Has(t.name); break;
                case "mem": show = !Flag("got:" + t.name); break;
                case "scroll": show = !Flag("got:lamp.conf"); break;
                case "chest":
                    key += Has(t.name);
                    if (t.name == "ls") show = Flag("garden-clear") || Has("ls");
                    if (t.name == "chmod") show = Flag("forkDone");
                    break;
                case "hydra": key += Flag("hydra-gone"); break;
                case "hatch": key += Flag("vaultKnown"); break;
                case "plate": key += Flag("unit:lift.socket"); break;
                case "lamp": key += Flag("unit:power"); break;
                case "exit": show = Flag("inc1-fixed"); break;
            }
            if (t.vk != key || !t.vis) { BuildThing(t); t.vk = key; }
            t.hidden = !show; t.go.SetActive(show);
        }
    }

    // ---------- zones ----------
    Zone ZoneAt(Vector2 p)
    {
        var t = TileOf(p);
        foreach (var z in Content.Zones) if (z.map == mapName && t.x >= z.x0 && t.x <= z.x1 && t.y >= z.y0 && t.y <= z.y1) return z;
        return null;
    }
    public static Vector2Int TileOf(Vector2 p) => new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(-p.y));
    public string Pwd => zone?.path ?? "/";
    bool InZone(Vector2Int t, Zone z) => z != null && z.map == mapName && t.x >= z.x0 && t.x <= z.x1 && t.y >= z.y0 && t.y <= z.y1;
    bool InBossRoom() => !Quest && mapName == "vault" && TileOf(hero).y <= 7;

    // Where `cd PATH` puts you.
    public static readonly Dictionary<string, (string map, int x, int y)> Arrivals = new()
    {
        ["/home/you"] = ("overworld", 36, 39), ["/home/you/garden"] = ("overworld", 38, 30), ["/home/you/.trash"] = ("overworld", 45, 11), ["/home/you/.cache"] = ("overworld", 51, 38),
        ["/home/you/bin"] = ("overworld", 30, 8), ["/etc"] = ("overworld", 12, 9), ["/var/log"] = ("overworld", 11, 22), ["/etc/systemd/system"] = ("vault", 19, 37),
        ["/usr"] = ("bazaar", 21, 44), ["/usr/bin"] = ("bazaar", 17, 32), ["/usr/share"] = ("bazaar", 37, 31), ["/usr/lib64"] = ("bazaar", 36, 14),
        ["/usr/share/man"] = ("library", 15, 22), ["/tmp"] = ("workshop", 17, 24), ["/proc"] = ("proc", 15, 22),
    };

    public void Travel(string path)
    {
        var a = Arrivals[path];
        if (a.map != mapName) { LoadMap(a.map); }
        hero = new Vector2(a.x + .5f, -a.y - .9f); PlaceHero(true); synth.Play("door");
        synth.Music(MusicHere()); SaveGame();
        if (Quest) return;
        if (a.map == "vault" && !Flag("intro:vault")) { SetFlag("intro:vault"); RegionCard(1); }
        if (a.map == "bazaar" && !Flag("intro:bazaar")) { SetFlag("intro:bazaar"); RegionCard(2); }
    }

    // ---------- the loop ----------
    void Update()
    {
        float dt = Time.deltaTime;
        animT += dt * Mathf.Max(Motion, 0.0001f);
        if (Motion > 0 && animT > .45f) { animT = 0; animFrame ^= 1; }
        AnimateWorld(dt); BWorldTick(dt);
        bool demoHasInput = DemoTick();
        if (!demoHasInput) HandleGlobalKeys();
        if (screen == "play") { if (!demoHasInput) HandleWorldPointer(); Tick(dt); FacePending(); S.seconds += dt; }
        if (booth) BoothTick(dt);
        UpdateCamera(dt);
        UpdateHud(dt);
        publishT -= Time.unscaledDeltaTime; if (publishT <= 0) { publishT = .2f; Publish(); }
        saveT += dt; if (saveT > 20) { saveT = 0; if (screen == "play") SaveGame(); }
    }

    void Tick(float dt)
    {
        fireCool -= dt; iframes -= dt;
        // movement
        // Movement goes tile by tile: a press (or a held key) steps to the next tile, so you always stop in the middle of
        // a tile, next to things, never half inside a wall. A tap or click walks a path there.
        Vector2 move = ReadMove();
        if (move.sqrMagnitude > .01f && (walkPath == null || walkPath.Count == 0 || !stepWalk))
        {
            var d = Mathf.Abs(move.x) > Mathf.Abs(move.y) ? (move.x < 0 ? Vector2Int.left : Vector2Int.right) : (move.y > 0 ? Vector2Int.down : Vector2Int.up); // map rows grow downward
            facing = d == Vector2Int.down ? 0 : d == Vector2Int.up ? 1 : d == Vector2Int.left ? 2 : 3;
            var cur = TileOf(hero + new Vector2(0, .2f)); var n = cur + d;
            bool free = !SolidCell(n.x, n.y) && !things.Any(t => t.solid && !t.hidden && t.t == n);
            walkPath = free ? new List<Vector2Int> { n } : null;
            if (!free) { QBump(n); var c = new Vector2(cur.x + .5f, -cur.y - .9f); if ((c - hero).sqrMagnitude > .0004f) walkPath = new List<Vector2Int> { cur }; } // settle on this tile
            stepWalk = true; walking = walkPath != null; walkStuckT = 0; walkLast = hero; pendingAct = false; pendingFace = null; PlaceHero();
        }
        move = Vector2.zero;
        if (walkPath != null && walkPath.Count > 0)
        {
            var tgt = new Vector2(walkPath[0].x + .5f, -walkPath[0].y - .9f); var d = tgt - hero;
            if (d.magnitude < .12f) { if (walkPath.Count == 1) hero = tgt; walkPath.RemoveAt(0); if (walkPath.Count == 0) { walkPath = null; walking = false; stepWalk = false; } }
            else move = d.normalized * Mathf.Min(1f, d.magnitude / Mathf.Max(5.2f * dt, 1e-4f)); // never step past the waypoint (slow frames)
            // a walk that makes no progress (something in the way) gives up after 1.5 s
            if ((hero - walkLast).sqrMagnitude > .01f) { walkLast = hero; walkStuckT = 0; }
            else if ((walkStuckT += dt) > 1.5f) { walkPath = null; walking = false; move = Vector2.zero; }
        }
        if (move.sqrMagnitude > .01f)
        {
            idleT = 0;
            if (!stepWalk) { if (Mathf.Abs(move.x) > Mathf.Abs(move.y)) facing = move.x < 0 ? 2 : 3; else facing = move.y > 0 ? 0 : 1; }
            var step = move.normalized * Mathf.Min(1f, move.magnitude) * 5.2f * dt;
            TryMove(ref hero, new Vector2(step.x, 0), .3f, .18f); TryMove(ref hero, new Vector2(0, step.y), .3f, .18f);
            walkT += dt;
        }
        else walkT = 0;
        PlaceHero();
        // pick up things you walk over
        var ht = TileOf(hero + new Vector2(0, .2f));
        foreach (var t in things) if (!t.hidden && !t.solid && t.t == ht) Touch(t);
        // zone changes
        var z = ZoneAt(hero + new Vector2(0, .2f));
        if (z != null && z.path != zonePath)
        {
            zonePath = z.path; zone = z; if (!S.visited.Contains(z.path)) S.visited.Add(z.path);
            Toast(z.path + "  ·  " + z.title); SaveGame();
        }
        if (mapName != "overworld") synth.Music(MusicHere());
        float wdt = promptFocused ? dt * .25f : dt; // the world slows to a quarter while you type a command
        TickMobs(wdt); TickBoss(wdt); TickShots(wdt);
        // plate: traffic on the socket
        if (mapName == "vault") foreach (var t in things) if (t.kind == "plate" && t.t == ht && Flag("unit:lift.socket") && !Flag("unit:lift"))
                { SetFlag("unit:lift"); SetFlag("lift-by-socket"); Redraw(); synth.Play("door"); Say("Traffic on port 9090: systemd starts lift.service for you.", "ok"); Dialog("lift.socket", "You stepped onto the port. systemd saw the traffic and started lift.service on its own: socket activation. The lift is up."); }
        if (!Beginner && Flag("garden-clear") == false && mapName == "overworld" && !mobs.Any(m => m.kind == "runaway" && m.id.StartsWith("overworld")))
        { SetFlag("garden-clear"); RefreshThings(); synth.Play("ok"); Say("The garden is quiet. A package appeared.", "ok"); }
    }

    Vector2 ReadMove()
    {
        if (promptFocused && !Beginner) return Vector2.zero;
        Vector2 v = Vector2.zero; var k = Keyboard.current;
        if (k != null && !promptFocused) // while the terminal has the cursor the keys type; Esc gives them back to walking
        {
            // wasPressedThisFrame too: a quick tap shorter than a frame still takes a step
            static bool On(UnityEngine.InputSystem.Controls.KeyControl a, UnityEngine.InputSystem.Controls.KeyControl b) => a.isPressed || a.wasPressedThisFrame || b.isPressed || b.wasPressedThisFrame;
            if (On(k.leftArrowKey, k.aKey)) v.x -= 1; if (On(k.rightArrowKey, k.dKey)) v.x += 1;
            if (On(k.upArrowKey, k.wKey)) v.y += 1; if (On(k.downArrowKey, k.sKey)) v.y -= 1;
        }
        var g = Gamepad.current; if (g != null) { var s = g.leftStick.ReadValue(); if (s.magnitude > .25f) v += s; v += g.dpad.ReadValue(); }
        v += padMove;
        return Vector2.ClampMagnitude(v, 1f);
    }

    bool BoxFree(Vector2 feet, float hw, float hh)
    {
        float y0 = feet.y + .02f, y1 = feet.y + .02f + hh * 2;
        for (int i = 0; i < 4; i++)
        {
            float x = i % 2 == 0 ? feet.x - hw : feet.x + hw, y = i < 2 ? y0 : y1;
            var t = TileOf(new Vector2(x, y)); if (SolidCell(t.x, t.y)) return false;
            foreach (var th in things) if (th.solid && !th.hidden && th.t == t) return false;
        }
        if (bossGo && !Flag("boss") || bossGo && Flag("boss")) { var d = feet - bossPos - new Vector2(0, 1.1f); if (Mathf.Abs(d.x) < 1.5f && Mathf.Abs(d.y) < 1.2f) return false; }
        return true;
    }
    void TryMove(ref Vector2 p, Vector2 d, float hw, float hh) { var n = p + d; if (BoxFree(n, hw, hh)) p = n; }
    bool Walkable(Vector2 p) => BoxFree(p, .3f, .18f);

    void ZoneNow() { var z = ZoneAt(hero + new Vector2(0, .2f)); if (z != null) { zone = z; zonePath = z.path; if (!S.visited.Contains(z.path)) S.visited.Add(z.path); } }

    void PlaceHero(bool snapCam = false)
    {
        if (snapCam) ZoneNow();
        PlaceHeroVis();
        if (snapCam) camSnap = true;
    }

    bool camSnap = true;
    void UpdateCamera(float dt)
    {
        float ortho = OrthoSize(), halfW = ortho * cam.aspect, halfH = ortho;
        Vector2 target = hero + new Vector2(0, .6f);
        // keep the hero clear of the console and pad at the bottom of the screen
        target.y -= halfH * BottomShift();
        float minX = halfW, maxX = W - halfW, minY = -H + halfH, maxY = -halfH;
        target.x = minX > maxX ? W / 2f : Mathf.Clamp(target.x, minX, maxX);
        target.y = minY > maxY ? -H / 2f : Mathf.Clamp(target.y, minY - halfH * .4f, maxY);
        float d = CamDist(), p = Pitch * Mathf.Deg2Rad;
        var want = W3(target) + new Vector3(0, d * Mathf.Sin(p), -d * Mathf.Cos(p));
        var cur = cam.transform.position;
        var next = camSnap || Motion == 0 ? want : Vector3.Lerp(cur, want, 1f - Mathf.Exp(-dt * 8f));
        camSnap = false; cam.transform.position = next; cam.transform.rotation = Quaternion.Euler(Pitch, 0, 0);
        RenderSettings.fogStartDistance = d * 1.25f; RenderSettings.fogEndDistance = d * 2.6f;
    }
    float OrthoSize()
    {
        var css = Platform.CssSize; if (css.x <= 0) css = new Vector2(Screen.width, Screen.height);
        float shortCss = Mathf.Min(css.x, css.y);
        float tiles = shortCss < 500 ? 9f : shortCss < 900 ? 10.5f : 12f; // tiles across the shorter side, at the hero
        return Screen.height >= Screen.width ? tiles / 2f / cam.aspect : tiles / 2f;
    }

    // ---------- interaction ----------
    public Thing Facing(float reach = 1.35f)
    {
        Thing best = null; float bd = 99;
        Vector2 f = hero + new Vector2(0, .4f) + FacingVec() * .6f;
        foreach (var t in things)
        {
            if (t.hidden) continue; var c = new Vector2(t.t.x + .5f, -t.t.y - .5f);
            float d = Vector2.Distance(c, f); if (d < reach && d < bd) { bd = d; best = t; }
        }
        return best;
    }
    // What E uses: a thing on a tile next to you (or under you), the one you face first. It is labelled "E" on the map.
    static readonly HashSet<string> Usable = new() { "stone", "sign", "log", "chest", "npc", "hydra", "hatch", "lamp", "plate", "shrine", "guard", "ghost", "crate", "gate", "glitch" };
    public Thing NearUsable()
    {
        var me = TileOf(hero + new Vector2(0, .2f)); var f = me + (facing switch { 0 => Vector2Int.down, 1 => Vector2Int.up, 2 => Vector2Int.left, _ => Vector2Int.right });
        Thing best = null; int bs = 99;
        foreach (var t in things)
        {
            if (t.hidden || !Usable.Contains(t.kind) || t.kind == "chest" && Has(t.name)) continue;
            int d = Mathf.Abs(t.t.x - me.x) + Mathf.Abs(t.t.y - me.y); if (d > 1 && !(t.kind == "hydra" && d <= 2)) continue;
            int score = t.t == f ? 0 : d + 1; if (score < bs) { bs = score; best = t; }
        }
        return best;
    }
    Vector2 FacingVec() => facing switch { 0 => Vector2.up, 1 => Vector2.down, 2 => Vector2.left, _ => Vector2.right };

    public void Act()
    {
        if (screen == "dialog") { DialogNext(); return; }
        if (screen != "play") return;
        var t = NearUsable();
        if (t != null) { Interact(t); return; }
        if (InsideLinux) { Say("Walk up to something that shows E.", ""); return; }
        if (S.learned.Count > 0) { OpenBuilder(null, null, null); return; }
        Say("Nothing here. Walk up to something and press E.", "");
    }

    void Interact(Thing t)
    {
        if (BInteract(t)) return;
        if (A1Interact(t)) return;
        switch (t.kind)
        {
            case "stone": case "sign": case "log":
                if (!Has("cat")) { Say("It's a file, but you can't read it yet.", "err"); return; }
                OpenBuilder(null, null, t.name); break;
            case "chest": OpenChest(t); break;
            case "npc": if (t.name == "manifest") TalkClerk(); else TalkCron(); break;
            case "hydra": Say(Flag("hydra-gone") ? "An empty pedestal. Nothing grows here now." : "The hydra's body. Its heads are libraries nothing needs. Read lair.txt.", ""); break;
            case "hatch":
                if (Flag("vaultKnown")) Dialog("hatch", Has("cd") ? "The hatch hums. It opens for a process that changes into its directory: cd /etc/systemd/system. Press E anywhere and build it." : "The hatch hums, but you need a way to change directory. Someone in town might help.");
                else Dialog("hatch", "A sealed hatch. No label you can read. The brass plate next to it might say more.");
                break;
            case "lamp": if (Has("systemctl")) OpenBuilder(null, null, "power"); else Say("A lamp wired to power.service.", ""); break;
            case "plate": Say("A port plate. Nothing listens on it yet.", ""); break;
        }
    }

    void OpenChest(Thing t)
    {
        if (t.name == "dnf" && !Has("dnf") && !Flag("rpmqf")) { Say("The lantern stall's keeper only helps the package's owner. Whose crate is lying in the street?", ""); return; }
        if (Has(t.name)) { Say("The package is empty: you already have " + t.name + ".", ""); return; }
        Learn(t.name); synth.Play("pickup"); RefreshThings();
        Lesson(t.name);
        SaveGame();
    }
    public void Learn(string ability) { if (!S.learned.Contains(ability)) S.learned.Add(ability); RefreshHud(); }

    void Touch(Thing t)
    {
        switch (t.kind)
        {
            case "item": Learn(t.name); synth.Play("pickup"); RefreshThings(); Lesson(t.name); SaveGame(); break;
            case "mem": SetFlag("got:" + t.name); S.maxMem++; S.mem = S.maxMem; synth.Play("pickup"); RefreshThings(); Dialog("Memory", Content.Clean(Content.Pickups["mem"])); SaveGame(); break;
            case "scroll": SetFlag("got:lamp.conf"); synth.Play("pickup"); RefreshThings(); Dialog("lamp.conf", Content.Clean(Content.Pickups["lamp.conf"])); SaveGame(); break;
            case "exit": if (Flag("inc1-fixed")) { Travel("/etc"); Say("Back in /etc.", "ok"); } break;
        }
    }

    void TalkClerk()
    {
        if (Flag("hydra-gone")) { DialogLines("Manifest", Content.ClerkDone); return; }
        if (!Has("rpm")) DialogLines("Manifest", Content.ClerkTalk, () => { Learn("rpm"); synth.Play("pickup"); Lesson("rpm"); SaveGame(); });
        else DialogLines("Manifest", Content.ClerkAgain);
    }

    void TalkCron()
    {
        if (Flag("boss")) { DialogLines("cron", Content.CronDone); return; }
        if (!Flag("cron-met")) { SetFlag("cron-met"); DialogLines("cron", Content.CronTalk, () => { if (!Has("cd")) { Learn("cd"); synth.Play("pickup"); Lesson("cd"); SaveGame(); } }); }
        else DialogLines("cron", Content.CronAgain);
    }

    // ---------- processes and signals ----------
    public void Signal(Mob m, string sig, bool group = false)
    {
        if (m.armored && sig == "TERM")
        {
            if (Time.time > m.noTermUntil) { Say("PID " + m.pid + " caught TERM and kept running.", "err"); m.noTermUntil = Time.time + 2; }
            synth.Play("error"); m.hurt = .2f; SetFlag("term-caught"); Miss("term-caught"); return;
        }
        synth.Play("hit");
        if (m.kind == "orphan")
        {
            synth.Play("split"); int n = mobs.Count(x => x.kind == "orphan");
            if (n < 9) for (int k = 0; k < 2; k++) { var c = AddMob("orphan", "orphan-s" + rng.Next(999999), m.pos + new Vector2(k == 0 ? -.5f : .5f, 0)); c.label = m.label; c.hurt = -1; c.t = -0.9f; }
            Say("bash: kill: (" + m.pid + ") - " + m.label + " isn't a process, it's a package. The sign only scatters it" + (n < 9 ? ": now there are two." : "."), "err");
            Miss("orphan-kill");
            if (n >= 9) return; // the lair is full: nothing changes
        }
        else Say((sig == "KILL" ? "Killed" : "Terminated") + ": PID " + m.pid + (m.kind == "fork" ? (m.parent ? " (the parent)" : " (a copy, parent " + m.ppid + ")") : ""), "ok");
        RemoveMob(m);
        if (m.kind == "impostor") { SetFlag("impostor-dead"); Say("Port 8080 is free.", "ok"); }
        if (m.kind == "stray") { SetFlag("inc1-stray-dead"); Say("Port " + IncPort + " is free.", "ok"); SaveGame(); }
        if (m.kind == "fork")
        {
            if (m.parent)
            {
                foreach (var c in mobs.Where(x => x.kind == "fork")) c.ppid = "1";
                if (!group && mobs.Any(x => x.kind == "fork")) Say("The parent is gone, so no new copies. Its copies keep running: PID 1 adopted them [F35]. Stop each one, or the whole group: kill -- -" + m.pgid, "ok");
            }
            else if (!group && mobs.Any(x => x.kind == "fork" && x.parent)) { var par = mobs.First(x => x.kind == "fork" && x.parent); par.forkT = Mathf.Min(par.forkT, 1.2f); Miss("fork-child"); }
            if (!mobs.Any(x => x.kind == "fork")) ForkDone();
        }
    }

    void RemoveMob(Mob m) { Burst(m.pos, m.kind == "orphan" ? Hex("#9cff9c") : m.kind == "fork" ? Hex("#ff9b42") : C(Art.P.enemy)); if (!m.id.StartsWith("fork") && m.kind != "orphan") S.dead.Add(m.id); mobs.Remove(m); Destroy(m.go); }

    void ForkDone()
    {
        SetFlag("forkDone"); Redraw(); synth.Play("ok");
        if (booth) { BoothFinish(); return; }
        Dialog("All copies stopped", "Every forkling is gone, and the trash is quiet. A gate opened to the west, and a package appeared.");
        SaveGame();
    }

    // A forkling parent forks a copy every few seconds while you're in .trash (at most five at a time).
    void ForkTick(Mob m, float dt)
    {
        if (!m.parent || Pwd != "/home/you/.trash" || screen != "play") return;
        m.forkT -= dt; if (m.forkT > 0) return;
        m.forkT = Easy ? 4.5f : 3.2f;
        if (mobs.Count(x => x.kind == "fork" && !x.parent) >= 5) return;
        var c = AddMob("fork", "fork-c" + rng.Next(999999), m.pos + new Vector2((float)rng.NextDouble() - .5f, -.3f));
        c.gen = 1; c.ppid = m.pid; c.pgid = m.pgid; c.speed = 2.0f; c.hurt = -1; c.t = -0.6f; c.dir = RandomDir();
        synth.Play("split");
    }

    void TickMobs(float dt)
    {
        foreach (var m in mobs.ToArray())
        {
            m.t += dt; m.hurt -= dt;
            if (m.hidden) { m.go.SetActive(false); continue; }
            if (m.kind == "fork") ForkTick(m, dt);
            m.go.SetActive(true);
            var toHero = hero - m.pos; float dist = toHero.magnitude;
            bool sameZone = ZoneAt(m.pos) == zone;
            m.think -= dt;
            if (m.kind == "runaway" && sameZone && dist < 5.5f) m.dir = toHero.normalized;
            else if (m.parent && m.think <= 0) { m.think = 1.6f; m.dir = rng.NextDouble() < .5 ? Vector2.zero : RandomDir(); }
            else if (m.think <= 0) { m.think = 1.2f + (float)rng.NextDouble(); if (m.kind != "fork") m.dir = rng.NextDouble() < .3 ? Vector2.zero : RandomDir(); }
            var step = m.dir * m.speed * (Easy ? .6f : 1f) * dt; var p = m.pos;
            var nx = p + new Vector2(step.x, 0); if (MobFree(nx)) p = nx; else if (m.kind == "fork") m.dir.x = -m.dir.x; else m.think = 0;
            var ny = p + new Vector2(0, step.y); if (MobFree(ny)) p = ny; else if (m.kind == "fork") m.dir.y = -m.dir.y; else m.think = 0;
            m.pos = p;
            if (dist < .7f && iframes <= 0 && screen == "play" && m.t > 0) Hurt(m.pos);
            PlaceMobVis(m);
        }
    }
    bool MobFree(Vector2 p) { var t = TileOf(p + new Vector2(0, .2f)); if (SolidCell(t.x, t.y)) return false; var t2 = TileOf(p + new Vector2(.3f, .2f)); var t3 = TileOf(p + new Vector2(-.3f, .2f)); var z = ZoneAt(p); return !SolidCell(t2.x, t2.y) && !SolidCell(t3.x, t3.y) && z != null && (mapName != "bazaar" || z.path == "/usr/lib64"); }

    void Hurt(Vector2 from)
    {
        if (iframes > 0) return;
        if (Easy) { iframes = .8f; var bump = (hero - from).normalized * .5f; TryMove(ref hero, new Vector2(bump.x, 0), .3f, .18f); TryMove(ref hero, new Vector2(0, bump.y), .3f, .18f); if (!Flag("tip-easy-bump")) { SetFlag("tip-easy-bump"); Say(mapName == "bazaar" ? "Bump! On Easy, nothing here can hurt you." : "Bump! On Easy, runaways can't hurt you. Stop them with kill.", ""); } return; }
        S.mem--; iframes = 1.1f; synth.Play("hurt"); var push = (hero - from).normalized * .6f; TryMove(ref hero, new Vector2(push.x, 0), .3f, .18f); TryMove(ref hero, new Vector2(0, push.y), .3f, .18f);
        if (Motion > 0) shake = .18f;
        RefreshHud();
        if (S.mem <= 0) OutOfMemory();
    }
    float shake;

    void OutOfMemory()
    {
        S.mem = S.maxMem; walkPath = null; walking = false; stepWalk = false;
        foreach (var s in shots) Destroy(s.go); shots.Clear();
        var back = Arrivals.TryGetValue(Pwd, out var here) ? here : mapName == "vault" ? Arrivals["/etc/systemd/system"] : Arrivals["/home/you"];
        if (mapName == "vault" && InBossRoom()) back = ("vault", 19, 10);
        hero = new Vector2(back.x + .5f, -back.y - .9f); PlaceHero(true);
        RefreshHud();
        ShowRecap("loss");
    }

    // ---------- the boss: hungd ----------
    void MakeBoss()
    {
        bossGo = new GameObject("hungd"); bossGo.transform.position = W3(bossPos + new Vector2(0, 1.1f)); BuildBoss(); bossFire = 2; bossRing = 6;
    }
    void TickBoss(float dt)
    {
        if (!bossGo) return;
        bossT += dt; bossStun -= dt;
        bool calm = Flag("boss");
        int mood = calm ? 2 : bossStun > 0 ? 1 : 0;
        SetBossMood(mood);
        float bob = Motion > 0 ? Mathf.Sin(bossT * 2f) * .1f : 0; bossVis.localPosition = new Vector3(0, 1.45f + bob, 0);
        if (Motion > 0) bossGear.localRotation = Quaternion.Euler(0, 0, bossT * (calm ? 15f : bossStun > 0 ? 0f : 55f));
        if (calm || !InBossRoom() || bossStun > 0 || screen != "play") return;
        bossFire -= dt; bossRing -= dt;
        var origin = bossPos + new Vector2(0, 1.4f);
        if (bossFire <= 0)
        {
            bossFire = Flag("journal-hungd") ? 1.5f : 1.9f;
            var aim = (hero + new Vector2(0, .4f) - origin).normalized; float baseA = Mathf.Atan2(aim.y, aim.x);
            for (int k = -2; k <= 2; k++) { float a = baseA + k * .22f; BossShot(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 4.2f); }
        }
        if (bossRing <= 0) { bossRing = 6.5f; for (int k = 0; k < 12; k++) { float a = k * Mathf.PI / 6f; BossShot(origin, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3.2f); } }
    }
    // The hungd boss throws log lines; one that reaches you costs memory (Expert). Your own commands aren't shots.
    void TickShots(float dt)
    {
        for (int i = shots.Count - 1; i >= 0; i--)
        {
            var s = shots[i]; s.pos += s.vel * dt; s.life -= dt; bool gone = s.life <= 0;
            var t = TileOf(s.pos); if (SolidCell(t.x, t.y)) gone = true;
            if (!gone && Vector2.Distance(hero + new Vector2(0, .4f), s.pos) < .45f) { Hurt(s.pos); gone = true; }
            if (gone) { Destroy(s.go); shots.RemoveAt(i); continue; }
            s.go.transform.position = W3(s.pos, .7f);
            if (Motion > 0) s.go.transform.rotation = Quaternion.Euler(0, Time.time * 360f, 0);
        }
    }
    void BossShot(Vector2 at, Vector2 v) { var s = new Shot { pos = at, vel = v, mine = false, life = 5f }; s.go = new GameObject("logline"); ShotVis(s); s.go.transform.position = W3(at, .7f); shots.Add(s); }
    void HitBoss()
    {
        bossStun = 2.2f; bossHits++; synth.Play("hit");
        Say(bossHits == 1 ? "hungd stops for a moment... and systemd starts it again." : "hungd stalls, then restarts. Hitting it won't fix it. What do its logs say?", "");
    }
    public void CalmBoss()
    {
        SetFlag("boss"); foreach (var s in shots) Destroy(s.go); shots.Clear(); synth.Play("ok"); synth.Music("vault");
        S.maxMem++; S.mem = S.maxMem; RefreshThings(); RefreshHud();
        DialogLines("hungd", Content.HungdCalm, StartIncident1);
        SaveGame();
    }

    // ---------- path walking (used by tests, and by "go there" taps later) ----------
    float walkStuckT; Vector2 walkLast;
    public bool WalkTo(int tx, int ty)
    {
        var start = TileOf(hero + new Vector2(0, .2f)); var goal = new Vector2Int(tx, ty);
        var prev = new Dictionary<Vector2Int, Vector2Int>(); var q = new Queue<Vector2Int>(); q.Enqueue(start); prev[start] = start;
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
        while (q.Count > 0)
        {
            var c = q.Dequeue(); if (c == goal) break;
            foreach (var d in dirs) { var n = c + d; if (prev.ContainsKey(n) || SolidCell(n.x, n.y) || things.Any(t => t.solid && !t.hidden && t.t == n && n != goal)) continue; prev[n] = c; q.Enqueue(n); }
        }
        if (!prev.ContainsKey(goal)) return false;
        var path = new List<Vector2Int>(); for (var c = goal; c != start; c = prev[c]) path.Add(c); path.Reverse();
        // A solid object (a box, a stone, the owl) can't be stood on: stop next to it and face it.
        if (things.Any(t => t.solid && !t.hidden && t.t == goal)) { if (path.Count > 0) path.RemoveAt(path.Count - 1); pendingFace = goal; }
        walkPath = path; walking = path.Count > 0; walkStuckT = 0; walkLast = hero; return true;
    }

    // ---------- booth ----------
    void BoothTick(float dt)
    {
        idleT += Time.unscaledDeltaTime;
        if (screen == "play" || screen == "dialog" || screen == "ring") boothT += dt;
        float limit = screen == "booth-attract" ? float.MaxValue : 60f;
        if (idleT > limit && screen != "staff" && screen != "pin") { idleT = 0; ShowBoothAttract(); }
    }
    public void BoothStart() { boothT = 0; idleT = 0; NewGame(0); Dialog("Booth route", Beginner ? "Three minutes. Your mission: get into the vault of a computer whose owner vanished. Glowing shrines teach commands; things in your way ask questions you answer with them. Break the three seals on the garden gate and beat the Glitch.\nArrows walk. Walk into things (or press E) to use them." : InsideLinux ? "Three minutes. You'll learn who can use a file on Linux: read a lock plate, open the smallest lock that works, and fix a teammate's script.\nMove with the arrows, WASD, the pad or a gamepad: one press, one step. Walk up to something and press E (or A, or tap it)." : "Three minutes. You'll learn to read a file with cat, find hidden files with ls -a, and stop a process, and a whole family of copies, with kill.\nMove with the arrows, WASD, the pad or a gamepad: one press, one step. E (or A) next to something lets you build a command for it, no typing. Space builds a kill."); }
    void BoothFinish() { ShowBoothEnd(boothT); }

    // In play the arrows walk. A button clicked with the mouse (or one the builder focused) keeps keyboard focus, and
    // UI Toolkit then moves focus with the arrows, until it lands in the prompt, where Up recalls old commands and
    // the hero stops. So during play nothing in the UI keeps focus except the prompt you opened on purpose.
    void DropUiFocus()
    {
        if (screen != "play") return;
        var f = root?.panel?.focusController?.focusedElement as VisualElement;
        if (f != null && f != prompt && !prompt.Contains(f)) f.Blur();
    }

    void HandleGlobalKeys()
    {
        var k = Keyboard.current; var g = Gamepad.current;
        if (k != null && k.anyKey.wasPressedThisFrame || g != null && (g.buttonSouth.wasPressedThisFrame || g.startButton.wasPressedThisFrame)) idleT = 0;
        if (k != null && k.leftCtrlKey.isPressed && k.leftAltKey.isPressed && k.sKey.wasPressedThisFrame) { OpenStaff(); return; }
        if (promptFocused && Beginner && g != null && screen == "play") { if (g.startButton.wasPressedThisFrame) { ShowPause(); return; } if (g.buttonSouth.wasPressedThisFrame) Act(); } // the gamepad still works while the terminal has the cursor
        if (promptFocused) return;
        if (screen == "talk") { if ((k != null && k.escapeKey.wasPressedThisFrame || g != null && g.buttonEast.wasPressedThisFrame) && Time.frameCount > promptCloseFrame + 1) QClose(); return; } // the pop-up terminal has the keys
        DropUiFocus();
        if (screen == "less") { if (k != null) LessKeys(k); return; }
        if (screen == "booth-attract") { if (k != null && k.anyKey.wasPressedThisFrame && !k.leftCtrlKey.isPressed || g != null && g.buttonSouth.wasPressedThisFrame) BoothStart(); return; }
        if (k != null)
        {
            if (k.lKey.wasPressedThisFrame && screen != "pin") ToggleTheme();
            if (k.mKey.wasPressedThisFrame && screen != "pin") ToggleMotion();
            if (k.escapeKey.wasPressedThisFrame && Time.frameCount > promptCloseFrame + 1) Back(); // the Esc that closed the prompt is not a second Esc
            if (screen == "play")
            {
                if (k.eKey.wasPressedThisFrame) Act();
                // Space: the builder with kill chosen (pick the form and the PID)
                if (k.spaceKey.wasPressedThisFrame) { if (Has("kill") && !InsideLinux) OpenBuilder("kill", null, null); else Act(); }
                // Open the prompt on release, so the key that opens it never lands in it, and only for a press made in play
                // (the Enter that submits a command closes the prompt on its press; its release must not reopen it).
                if (Quest && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && Time.frameCount > promptCloseFrame + 1) Act(); // Enter uses what's in front of you, like E
                else if (Beginner && coachSee && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && Time.frameCount > promptCloseFrame + 1) { CoachNext(); promptCloseFrame = Time.frameCount; } // Enter is Next while the card explains
                else if ((!InsideLinux || Beginner) && (k.enterKey.wasPressedThisFrame || k.slashKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && Time.frameCount > promptCloseFrame + 1) promptArmed = true;
                if (promptArmed && (k.enterKey.wasReleasedThisFrame || k.slashKey.wasReleasedThisFrame || k.numpadEnterKey.wasReleasedThisFrame)) { promptArmed = false; FocusPrompt(); }
                if (!InsideLinux && (k.qKey.wasPressedThisFrame || k.tabKey.wasPressedThisFrame)) OpenRing();
                if (k.bKey.wasPressedThisFrame) ShowBook();
                if (k.hKey.wasPressedThisFrame) ShowHint();
            }
            else if (screen == "dialog") { if (k.eKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) DialogNext(); }
        }
        if (g != null)
        {
            if (g.startButton.wasPressedThisFrame) { if (screen == "play") ShowPause(); else Back(); }
            if (g.buttonEast.wasPressedThisFrame && screen != "play") Back(); // B goes back; in the world it does nothing
            if (screen == "play") { if (g.buttonSouth.wasPressedThisFrame) Act(); if (!InsideLinux) { if (g.buttonWest.wasPressedThisFrame && Has("kill")) OpenBuilder("kill", null, null); if (g.buttonNorth.wasPressedThisFrame) OpenRing(); } }
            else if (screen == "dialog" && g.buttonSouth.wasPressedThisFrame) DialogNext();
        }
    }

    bool stepWalk, pendingAct;
    public void ToggleTheme() { cfg.theme = cfg.theme == "light" ? "dark" : "light"; ApplyTheme(); SaveSettings(); Say("Theme: " + cfg.theme + " (L)", ""); }
    public void ApplyTheme() { Art.SetTheme(cfg.theme == "light"); ApplyLook(); Redraw(); BuildMotes(); if (bossGo) BuildBoss(); if (guideBuilt) BuildMarker(); PlaceHero(); ApplyHudTheme(); Platform.Theme(cfg.theme == "light"); }
    public void ToggleMotion() { cfg.motion = !cfg.motion; cfg.motionSet = true; SaveSettings(); Say(cfg.motion ? "Motion on (M)" : "Motion paused (M)", ""); RefreshHud(); }

    // ---------- test hook (web build): window.userland, and commands via SendMessage('Game', 'TestCmd', json) ----------
    [Serializable] class TestIn { public string cmd, text, value; public int x, y, n; public float f; }
    public void TestCmd(string json)
    {
        if (!testing) return; // the hooks can unlock areas and fake progress, so players never get them
        var c = JsonUtility.FromJson<TestIn>(json);
        switch (c.cmd)
        {
            case "new": skipWelcome = c.value != "welcome"; NewGame(c.n); break;
            case "continue": Continue(c.n); break;
            case "type": if (Beginner) { PwdBefore = Pwd; int e0 = errs; RunCommand(c.text, false); CoachAfter(c.text, e0); } else RunCommand(c.text, false); break;
            case "coachnext": CoachNext(); break;
            case "level": StartLevel(c.n); break;
            case "coachhint": CoachHint(); break;
            case "qopen": { var qs = QSpots.FirstOrDefault(x => x.id == c.text); if (qs != null) QOpen(qs); break; }
            case "qtype": QSubmit(c.text); break;
            case "qgo": { var qs = QSpots.FirstOrDefault(x => x.id == c.text); if (qs != null) { if (qs.map != mapName) LoadMap(qs.map); hero = new Vector2(qs.at.x + .5f, -(qs.at.y + 1) - .9f); facing = 1; walkPath = null; PlaceHero(true); } break; }
            case "qlearn": foreach (var qc in c.n > 1 ? QAreaOf(c.n).keys : QCommands) SetFlag("q:learn:" + qc); RefreshThings(); break;
            case "qarea": // tests: every area before n done, then go to area n
                for (int a = 1; a < c.n; a++) { foreach (var k in QAreaOf(a).keys) SetFlag("q:learn:" + k); foreach (var sp in QSpots.Where(x => x.area == a && x.seal != null)) SetFlag("q:" + sp.seal); SetFlag(GateFlag(a)); SetFlag(BossFlag(a)); SetFlag(DoneFlag(a)); SetFlag("q:intro:" + a); if (a == 7) SetFlag("bridge"); }
                SetFlag("q:intro:" + c.n); SaveGame(); HideScreens(); screen = "play";
                { var st = QAreaOf(c.n).start ?? "/home/you/garden"; if (Arrivals.ContainsKey(st)) Travel(st); }
                Redraw(); RefreshHud(); break;
            case "qquit": QPagerQuit(); break;
            case "legible": testResult = LegibilityReport(); break;
            case "welcome": Welcome(); break;
            case "qspots": testResult = string.Join(",", QSpots.Where(q => q.area == c.n).Select(q => q.id)); break;
            case "qbook": QToggleBook(); break;
            case "qdone": ShowAreaDone(c.n); break;
            case "qclose": QClose(); break;
            case "lstep": SetValue("lstep", c.n.ToString()); coachSee = false; coachHint = 0; SaveGame(); break;
            case "walkto": testResult = WalkTo(c.x, c.y) ? "ok" : "nopath"; break;
            case "teleport": walkPath = null; walking = false; stepWalk = false; hero = new Vector2(c.x + .5f, -c.y - .9f); PlaceHero(true); break;
            case "face": facing = c.n; break;
            case "act": Act(); break;
            case "answer": AnswerCheck(c.n); break;
            case "next": DialogNext(); break;
            case "closeall": for (int i = 0; i < 40 && (screen == "dialog" || screen == "check"); i++) { if (screen == "check") AnswerCheck(0); else DialogNext(); } break;
            case "timescale": Time.timeScale = c.f; break;
            case "theme": cfg.theme = c.value; ApplyTheme(); break;
            case "motion": cfg.motion = c.value == "on"; RefreshHud(); break;
            case "pad": cfg.pad = c.value; RefreshHud(); break;
            case "screen": ShowNamed(c.value); break;
            case "boothstart": BoothStart(); break;
            case "idle": idleT += c.f; break;
            case "demoidle": titleQuiet += c.f; break;
            case "qr": { var m = Qr.Encode(c.text); var sb = new System.Text.StringBuilder(); int n = m.GetLength(0); for (int r = 0; r < n; r++) { for (int q = 0; q < n; q++) sb.Append(m[r, q] ? '1' : '0'); sb.Append('/'); } testResult = sb.ToString(); break; }
            case "key": TestKey(c.value); break;
            case "initials": SubmitInitials(c.value); break;
            case "dumpui": testResult = DumpOverflow(); break;
            case "buttons": testResult = DumpButtons(); break;
            case "screenpos": { var sp = cam.WorldToScreenPoint(W3(new Vector2(c.x + .5f, -c.y - .5f))); testResult = $"{sp.x / Platform.Dpr:0},{(Screen.height - sp.y) / Platform.Dpr:0}"; break; }
            case "learn": foreach (var a in c.value.Split(',')) Learn(a); break;
            case "flag": foreach (var f in c.value.Split(',')) SetFlag(f); Redraw(); break;
            case "map": LoadMap(c.value); hero = new Vector2(c.x + .5f, -c.y - .9f); PlaceHero(true); break;
            case "gfx": SetQuality(c.n); testResult = "verts " + mapVerts; break;
            case "clearstore": for (int i = 1; i <= 3; i++) Platform.Del(SlotKey(i)); Platform.Del("userland-booth"); break;
        }
        Publish();
    }
    string testResult = "";

    [Serializable] class Pub { public int lvl, lstep, lights, mapped, notes, seals, learnedN, bossRound, area, aseals, alearned, around; public bool apaging, agate, aboss; public bool vaultOpen, gateOpen, bossBeaten; public string objective, qhud, talk; public string coach, coachSaid; public string screen, map, zone, dialogTitle, dialogText, testResult, theme, version, goal, goalTitle, goalHow, promptText, goalMap, goalCmd, checkId, goalTag, goalUse, screenText, ringLine, ringTitle, ringSub; public bool sudo; public int x, y, mem, maxMem, mobsLeft, goalX, goalY; public bool demo, demoLoop, demoLabel, locked; public bool booth, walking, motion, pad, ready, promptOpen, music, sfx, easy, marker, edgeArrow; public float seconds, boothT, panelScale; public List<string> learned, flags, console, mobs, labels, ring, overflow, checkOptions, cardText; public int sw, sh; }
    Goal pubGoal;
    void Publish()
    {
        pubGoal = guideBuilt ? CurrentGoal() : null;
        var t = TileOf(hero + new Vector2(0, .2f));
        var p = new Pub
        {
            ready = true, demo = demo, demoLoop = demoLoop, demoLabel = demo && demoLabelOn && !demoWrap.ClassListContains("hidden"), locked = Platform.Locked, version = Content.Version, screen = screen, map = mapName, zone = Pwd, x = t.x, y = t.y, mem = S.mem, maxMem = S.maxMem, booth = booth, walking = walking, motion = cfg.motion, theme = cfg.theme,
            learned = S.learned, flags = S.flags, seconds = S.seconds, boothT = boothT, testResult = testResult, dialogTitle = dialogTitleText, dialogText = dialogBodyText,
            console = consoleLines.Select(l => l.text).ToList(), mobs = mobs.Select(m => $"{m.kind}:{m.pid}:{TileOf(m.pos).x},{TileOf(m.pos).y}:{(m.hidden ? "hidden" : "seen")}:{m.ppid}:{(m.parent ? "parent" : "")}").ToList(),
            mobsLeft = mobs.Count, checkId = checkNow?.id ?? "", checkOptions = checkOrder, cardText = cardTexts, goalTag = guideBuilt ? goalTag.text : "", pad = padVisible, promptOpen = promptFocused, music = cfg.music, sfx = cfg.sfx, easy = Easy, goal = goalId, goalX = pubGoal != null && pubGoal.hasTarget ? pubGoal.target.x : -1, goalY = pubGoal != null && pubGoal.hasTarget ? pubGoal.target.y : -1, goalMap = pubGoal?.map ?? "", goalCmd = pubGoal?.cmd ?? "", goalUse = pubGoal?.use ?? "", screenText = screen is "play" or "ring" || screenWrap == null ? "" : string.Join("\n", screenWrap.Query<Label>().ToList().Select(l => l.text)), goalTitle = guideBuilt ? goalTitle.text : "", goalHow = guideBuilt ? goalHow.text : "", marker = guideBuilt && marker.activeSelf, edgeArrow = guideBuilt && edgeArrow.resolvedStyle.display == DisplayStyle.Flex, promptText = prompt != null ? prompt.value : "", panelScale = panelScale, ring = ringItems, ringLine = ringLine?.text ?? "", ringTitle = ringTitle?.text ?? "", ringSub = ringSub?.text ?? "", sudo = bSudo, overflow = lastOverflow, sw = Screen.width, sh = Screen.height,
            labels = labelTexts, lvl = Beginner ? Lvl : 0, lstep = LvlStep, seals = SealsBroken, learnedN = LearnedCount, bossRound = GlitchRound, gateOpen = GateOpenQ, bossBeaten = GlitchBeaten, area = CurArea, aseals = SealsOf(CurArea), alearned = LearnedOf(CurArea), around = RoundOf(CurArea), agate = Flag(GateFlag(CurArea)), aboss = Flag(BossFlag(CurArea)), apaging = qPager != null, qhud = qHud != null ? qHud.text : "", talk = screen == "talk" && qAsk != null ? qTitle + "|" + qAsk.text + "|" + qNote.text + "|" + qOut.text : "", lights = LightsOn, mapped = PlacesMapped, notes = NotesRead, vaultOpen = VaultOpen, objective = coachObj != null ? coachObj.text : "", coach = coachBox == null ? "" : coachTag.text + "|" + coachTitle.text + "|" + coachLearn.text + "|" + coachNoteLbl.text + "|" + coachHintLbl.text, coachSaid = coachSee && coachSeeLbl != null ? coachSeeLbl.text : "",
        };
        Platform.Publish(JsonUtility.ToJson(p));
    }
}
