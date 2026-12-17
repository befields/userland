using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Area 1 as a free-roaming quest. You walk anywhere; nothing on screen asks you to type. Glowing shrines teach one
// command each (the only place the game shows a command) and put it in your Command Book. Things in your way ask a
// question, not a command: a lost ghost asks where you are. Walk into one (or press E) and a small terminal opens right
// there; answer with a command you learned somewhere else, and it clears. Three seals lock the garden gate; cd opens
// it; the Glitch waits in the garden.
public partial class Game
{
    public const bool Quest = true;

    sealed class QSpot
    {
        public string id, kind, name, cmd, learn, practice, does, ask, need, see, seal, where; public Vector2Int at;
        public Func<string, bool> ok;
    }

    // what each command does, in a few words (the nudge after a wrong answer, and the Command Book)
    static readonly Dictionary<string, string> QDoes = new()
    {
        ["whoami"] = "prints your user name", ["pwd"] = "prints the folder you're in", ["ls"] = "lists what's in a folder",
        ["cd"] = "moves you into another folder", ["clear"] = "clears the screen", ["cat"] = "prints a file", ["help"] = "lists the commands you can use here",
    };
    static readonly string[] QCommands = { "whoami", "pwd", "ls", "cd" };

    static readonly QSpot[] QSpots =
    {
        new QSpot { id = "shrine-whoami", kind = "shrine", name = "Shrine of whoami", cmd = "whoami", at = new(31, 36), where = "in the north-west corner of the house",
            learn = "Every Linux user has a user name. whoami prints yours: who the computer thinks you are.", practice = "whoami",
            see = "That's you: your user name is you [B1]." },
        new QSpot { id = "shrine-pwd", kind = "shrine", name = "Shrine of pwd", cmd = "pwd", at = new(45, 40), where = "in the south-east corner of the house",
            learn = "You're always in a folder. pwd (print working directory) prints which one, as a path: each / goes one folder deeper.", practice = "pwd",
            see = "/home/you: the folder you is inside the folder home. That's your home folder [B2]." },
        new QSpot { id = "shrine-ls", kind = "shrine", name = "Shrine of ls", cmd = "ls", at = new(40, 41), where = "by the south wall of the house",
            learn = "ls lists what's in the folder you're in. A name ending in / is a folder.", practice = "ls",
            see = "README and todo.txt are files; garden/ is a folder [B5]." },
        new QSpot { id = "shrine-cd", kind = "shrine", name = "Shrine of cd", cmd = "cd", at = new(45, 35), where = "in the north-east corner of the house",
            learn = "cd (change directory) moves you into a folder: cd, a space, then the folder's name, like cd garden. cd on its own takes you home.", practice = "cd",
            see = "cd on its own goes home. You're already home, so you stayed put. Remember cd FOLDER for later [B6]." },

        new QSpot { id = "guard", kind = "guard", name = "gatekeeper", cmd = "whoami", seal = "seal-guard", at = new(44, 38), where = "on the east side of the house",
            ask = "\"Halt! Nobody passes without a name. Who are you, according to this computer?\"", need = "The gatekeeper wants your user name.",
            ok = l => l == "whoami", see = "\"Ah, you. Pass, friend.\" The first seal breaks." },
        new QSpot { id = "ghost", kind = "ghost", name = "lost ghost", cmd = "pwd", seal = "seal-ghost", at = new(32, 39), where = "on the west side of the house",
            ask = "\"I'm lost... Which folder are we in? Tell me the whole path.\"", need = "The ghost wants the path of the folder you're in.",
            ok = l => l == "pwd", see = "\"/home/you... home at last!\" The ghost fades away, smiling. The second seal breaks." },
        new QSpot { id = "crate", kind = "crate", name = "sealed crate", cmd = "ls", seal = "seal-crate", at = new(34, 35), where = "near the north wall, west of the gate",
            ask = "The label says: \"I open for whoever lists everything in this folder.\"", need = "The crate wants a list of what's in this folder.",
            ok = l => l == "ls" || l.StartsWith("ls "), see = "The crate pops open. The third seal breaks." },
        new QSpot { id = "gate", kind = "gate", name = "garden gate", cmd = "cd", at = new(37, 33), where = "in the middle of the north wall",
            ask = "The three seals are broken. \"I open for whoever changes directory into the garden.\"", need = "Move into the garden folder with cd and the folder's name.",
            ok = l => l == "cd garden" || l == "cd garden/", see = "The gate swings open and you step through into the garden." },
        new QSpot { id = "glitch", kind = "glitch", name = "the Glitch", at = new(38, 26), where = "in the middle of the garden" },
    };
    static readonly (string ask, string cmd, string need)[] GlitchRounds =
    {
        ("\"WHO... ARE... YOU?\"", "whoami", "The Glitch wants your user name."),
        ("\"WHERE... ARE... WE?\"", "pwd", "The Glitch wants the path of the folder you're in."),
        ("\"WHAT'S... HERE?\"", "ls", "The Glitch wants a list of what's in this folder."),
    };
    static readonly HashSet<string> QKinds = new() { "shrine", "guard", "ghost", "crate", "gate", "glitch" };

    QSpot QSpotOf(Thing t) => QSpots.FirstOrDefault(s => s.id == t.qid);
    bool Learned(string cmd) => Flag("q:learn:" + cmd);
    int SealsBroken => QSpots.Count(s => s.seal != null && Flag("q:" + s.seal));
    int LearnedCount => QCommands.Count(Learned);
    bool GateOpenQ => Flag("q:gate");
    bool GlitchBeaten => Flag("q:boss");
    int GlitchRound => Mathf.Clamp(int.TryParse(FlagValue("q:boss-round", "0"), out var v) ? v : 0, 0, GlitchRounds.Length);

    // ---------- the world ----------
    void QPlace()
    {
        foreach (var s in QSpots) { var t = AddThing('q', s.kind, s.name, s.at); t.qid = s.id; }
    }
    bool QShow(Thing t) => t.kind switch
    {
        "guard" or "ghost" or "crate" => !Flag("q:" + QSpotOf(t)?.seal),
        "gate" => !GateOpenQ,
        "glitch" => !GlitchBeaten,
        _ => true,
    };
    string QLabel(Thing t)
    {
        var s = QSpotOf(t); if (s == null) return t.name;
        if (t.kind == "shrine") return Learned(s.cmd) ? "shrine · " + s.cmd + " ✓" : "shrine · " + s.cmd;
        if (t.kind == "gate") return SealsBroken < 3 ? $"garden gate · {SealsBroken} of 3 seals broken" : "garden gate · unsealed";
        if (t.kind == "glitch") return "the Glitch";
        return s.name;
    }
    bool QLit(Thing t) => t.kind == "shrine" ? !Learned(QSpotOf(t)?.cmd ?? "") : QShow(t);

    float qBumpT;
    void QBump(Vector2Int n)
    {
        if (!Quest || mapName != "overworld" || Time.time < qBumpT || screen != "play") return;
        var t = things.FirstOrDefault(x => !x.hidden && x.t == n && QKinds.Contains(x.kind));
        if (t == null && Cell(n.x, n.y) == 'U') t = things.FirstOrDefault(x => x.kind == "gate" && !x.hidden);
        if (t == null) return;
        qBumpT = Time.time + .8f; Interact(t);
    }

    bool QInteract(Thing t)
    {
        if (!Quest) return false;
        var s = QSpotOf(t);
        if (s != null) { QOpen(s); return true; }
        if (t.kind is "stone" or "sign" or "log") { Say(t.name + " is a file. You'll learn to read files in area 2.", ""); return true; }
        return false;
    }

    // ---------- the pop-up terminal ----------
    QSpot qNow; int qWrong; TextField qField; Label qAsk, qOut, qNote, qPs; VisualElement qBookBox, qBtns; bool qDone; List<string> qCap;
    public string qTitle = "", qAskText = "", qNoteText = "", qOutText = "";

    void QOpen(QSpot s)
    {
        qNow = s; qWrong = 0; qDone = false;
        var c = Card("talk", false); c.AddToClassList("talkcard");
        Lbl(s.kind == "shrine" ? s.name : s.kind == "glitch" ? "The Glitch" : char.ToUpper(s.name[0]) + s.name.Substring(1), "h2", c);
        qAsk = Lbl("", "p talkask", c);
        qOut = Lbl("", "mono talkout", c);
        qNote = Lbl("", "p talknote", c);
        var row = El("talkrow", c); qPs = Lbl("you@userland $", "talkps", row);
        qField = new TextField(); qField.AddToClassList("talkfield"); row.Add(qField);
        qField.RegisterCallback<KeyDownEvent>(QKey, TrickleDown.TrickleDown);
        qBookBox = El("talkbook", c); qBookBox.style.display = DisplayStyle.None;
        qBtns = El("btns", c);
        QFill();
        qField.schedule.Execute(() => { if (screen == "talk") qField.Focus(); }).ExecuteLater(60);
    }

    void QFill()
    {
        var s = qNow; qBtns.Clear(); bool typing = true;
        if (s.kind == "shrine")
        {
            qAsk.text = Content.Clean(s.learn) + "\nType it and press Enter:  " + s.practice;
            if (qDone) { typing = false; Btn("Got it", QClose, "btn-primary", qBtns); }
        }
        else if (s.kind == "gate" && SealsBroken < 3)
        {
            typing = false;
            var left = QSpots.Where(x => x.seal != null && !Flag("q:" + x.seal)).Select(x => "the " + x.name + " (" + x.where + ")");
            qAsk.text = $"Three seals lock this gate. {SealsBroken} of 3 broken.\nStill to break: {string.Join(", ", left)}.";
            Btn("OK", QClose, "btn-primary", qBtns);
        }
        else if (s.kind == "glitch")
        {
            if (qDone) { typing = false; Btn("Continue", () => { HideScreens(); screen = "play"; ShowAreaDone(); }, "btn-primary", qBtns); }
            else { var r = GlitchRounds[GlitchRound]; qAsk.text = $"{r.ask}\nAnswer its three questions to break it. Hits: {GlitchRound} of 3."; }
        }
        else
        {
            qAsk.text = s.ask;
            if (qDone) { typing = false; Btn("Continue", QClose, "btn-primary", qBtns); }
        }
        var need = s.kind == "glitch" ? (qDone ? null : GlitchRounds[GlitchRound].cmd) : s.kind == "shrine" ? null : s.cmd;
        if (typing && need != null && !Learned(need) && qWrong == 0) qNote.text = "You haven't learned a command for this yet. Glowing shrines teach commands: explore and come back.";
        if (typing) { Btn("Command Book", QToggleBook, null, qBtns); Btn("Leave (Esc)", QClose, null, qBtns); }
        qField.parent.style.display = typing ? DisplayStyle.Flex : DisplayStyle.None;
        if (!typing) FocusFirst();
        qTitle = s.name; qAskText = qAsk.text; qNoteText = qNote.text; qOutText = qOut.text;
    }

    void QKey(KeyDownEvent e)
    {
        if (e.character == '\n' || e.character == '\r') { e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { var v = qField.value; qField.SetValueWithoutNotify(""); QSubmit(v); e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.Escape) { e.StopImmediatePropagation(); QClose(); return; }
        if (e.keyCode == KeyCode.Tab) { qField.SetValueWithoutNotify(Complete(qField.value)); qField.schedule.Execute(() => { qField.Focus(); qField.SelectRange(qField.value.Length, qField.value.Length); }); e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.UpArrow && history.Count > 0) { qField.SetValueWithoutNotify(history[history.Count - 1]); e.StopImmediatePropagation(); }
        idleT = 0;
    }

    public void QSubmit(string raw)
    {
        var s = qNow; if (s == null || qDone || screen != "talk") return;
        var line = Norm(raw); if (line == "") return;
        int e0 = errs; qCap = new List<string>(); PwdBefore = Pwd;
        RunCommand(raw, false);
        var outLines = qCap.Where(l => !l.StartsWith("$ ")).ToList(); qCap = null;
        qOut.text = "$ " + raw.Trim() + (outLines.Count > 0 ? "\n" + string.Join("\n", outLines.TakeLast(6)) : "");
        var word = line.Split(' ')[0];
        bool right;
        if (s.kind == "shrine") right = line == s.practice;
        else if (s.kind == "glitch") right = line == GlitchRounds[GlitchRound].cmd;
        else right = s.ok(line);
        if (!right)
        {
            qWrong++; synth.Play("error");
            var need = s.kind == "glitch" ? GlitchRounds[GlitchRound].need : s.need;
            string note = s.kind == "shrine" ? "Type exactly: " + s.practice
                : errs > e0 && outLines.Any(l => l.Contains("command not found")) ? $"Linux doesn't know \"{word}\". Check the spelling. {need}"
                : QDoes.TryGetValue(word, out var d) ? $"{word} {d}. {need}" : need;
            if (s.kind == "glitch") note = "The Glitch cackles. " + note;
            if (qWrong >= 2 && s.kind != "shrine") note += " Stuck? Open your Command Book.";
            qNote.text = note; QFill(); qNote.text = note; qNoteText = note; return;
        }
        // right
        if (QCommands.Contains(word) && !Learned(word)) SetFlag("q:learn:" + word); // knew it already: counts as learned
        synth.Play("ok");
        if (s.kind == "shrine") { SetFlag("q:learn:" + s.cmd); qDone = true; qNote.text = Content.Clean(s.see) + "\nLearned! " + s.cmd + " is in your Command Book (B)."; Toast("New command: " + s.cmd); }
        else if (s.kind == "glitch")
        {
            int r = GlitchRound + 1; SetValue("q:boss-round", r.ToString()); Burst(TileCenter(s.at), Hex("#ff3df2"), 14);
            if (r >= GlitchRounds.Length) { SetFlag("q:boss"); qDone = true; qNote.text = "The Glitch shatters into a thousand pixels. Area 1 is clear!"; synth.Play("door"); RefreshThings(); }
            else qNote.text = $"Hit! The Glitch flickers. ({r} of 3)";
        }
        else if (s.kind == "gate")
        {
            SetFlag("q:gate"); qDone = true; qNote.text = s.see; Redraw(); synth.Play("door");
        }
        else
        {
            SetFlag("q:" + s.seal); qDone = true; qNote.text = s.see + $"  ({SealsBroken} of 3 seals)"; Burst(TileCenter(s.at), Hex("#5dff9e"), 18); RefreshThings();
            if (SealsBroken == 3) Toast("All three seals are broken. The garden gate is waiting!");
        }
        SaveGame(); var keep = qNote.text; QFill(); qNote.text = keep; qNoteText = keep;
    }

    void QToggleBook()
    {
        bool show = qBookBox.style.display == DisplayStyle.None; qBookBox.Clear(); qBookBox.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        if (show) QBookInto(qBookBox, true);
        qField.schedule.Execute(() => { if (screen == "talk") qField.Focus(); }).ExecuteLater(30);
    }
    void QBookInto(VisualElement c, bool small)
    {
        var got = QCommands.Where(Learned).ToList();
        if (got.Count == 0) { Lbl("Empty so far. Glowing shrines teach commands.", "p", c); return; }
        foreach (var cmd in got) { var s = QSpots.First(x => x.kind == "shrine" && x.cmd == cmd); Lbl(cmd + "  ·  " + QDoes[cmd], small ? "p mono" : "h3", c); if (!small) Lbl(Content.Clean(s.learn), "p", c); }
        if (got.Count < QCommands.Length) Lbl($"{QCommands.Length - got.Count} more to find at shrines.", "p small", c);
    }
    void QClose() { if (screen != "talk") return; qNow = null; HideScreens(); screen = "play"; promptCloseFrame = Time.frameCount; RefreshHud(); }

    public void ShowQBook()
    {
        var c = Card("book"); Lbl("Command Book", "h2", c);
        Lbl("Commands you've learned at shrines. Things in your way never show the command: remember it, or look it up here.", "p small", c);
        QBookInto(c, false);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }

    // ---------- the objective, hints, the end of the area ----------
    string QObjective()
    {
        if (GlitchBeaten) return "AREA 1 CLEAR · More areas are coming";
        if (GateOpenQ) return "AREA 1 · Beat the Glitch in the garden";
        return $"AREA 1 · Break the 3 seals on the garden gate · seals {SealsBroken}/3 · commands {LearnedCount}/4";
    }
    (string q, string nudge, string answer) QHint()
    {
        QSpot Next()
        {
            if (!GateOpenQ)
            {
                foreach (var s in QSpots.Where(x => x.seal != null && !Flag("q:" + x.seal))) { if (Learned(s.cmd)) return s; }
                var sh = QSpots.FirstOrDefault(x => x.kind == "shrine" && !Learned(x.cmd)); if (sh != null) return sh;
                var o = QSpots.FirstOrDefault(x => x.seal != null && !Flag("q:" + x.seal)); if (o != null) return o;
                return QSpots.First(x => x.kind == "gate");
            }
            return GlitchBeaten ? null : QSpots.First(x => x.kind == "glitch");
        }
        var n = Next();
        if (n == null) return ("Area 1 is clear.", "Walk around: area 2 is coming.", "Nothing left to do here.");
        if (n.kind == "shrine") return ($"There's a glowing shrine {n.where}.", "Walk into it: it teaches a command.", $"The {n.name} teaches {n.cmd}.");
        var ask = n.kind == "glitch" ? "The Glitch asks three questions you know the answers to." : n.need;
        return ($"The {n.name} is {n.where}.", ask, "Answer with " + (n.kind == "glitch" ? "whoami, pwd and ls" : n.kind == "gate" ? "cd garden" : n.cmd) + ".");
    }

    void ShowAreaDone()
    {
        SetFlag("area-done:1");
        if (booth) { BoothFinish(); return; }
        var c = Card("done");
        Lbl("Area 1 clear: home", "h2", c);
        Lbl("You broke the three seals, opened the garden gate and beat the Glitch. The owner's vault is still ahead.", "p learn", c);
        Lbl("You can now…", "h3", c);
        foreach (var x in new[] { "find out who you are: whoami", "find out which folder you're in: pwd", "list a folder: ls", "move into a folder: cd FOLDER, and go home: cd" }) Lbl("• " + x, "p", c);
        var check = Content.Checks["lv-pwd-what"];
        if (!Flag("asked:" + check.id)) { checkMissKey = null; ShowCheck(check, "One question", c); }
        Lbl("The real commands", "h3", c);
        foreach (var (t, url) in new[] { ("whoami prints your user name.", "https://man7.org/linux/man-pages/man1/whoami.1.html"), ("pwd prints the folder you're in.", "https://man7.org/linux/man-pages/man1/pwd.1.html"), ("ls lists a folder.", "https://man7.org/linux/man-pages/man1/ls.1.html"), ("cd changes folder; cd alone goes home.", "https://man7.org/linux/man-pages/man1/bash.1.html") })
            Lbl("• " + t + "  " + url, "p small", c);
        Lbl("Next: area 2 (reading files, hidden folders and the owner's vault) is being built.", "p", c);
        Btn("Keep exploring", () => { HideScreens(); screen = "play"; RefreshHud(); }, "btn-primary", El("btns", c)); FocusFirst();
    }

    void QWelcome()
    {
        DialogLines("Welcome to Userland", new[]
        {
            "The owner of this computer has vanished and locked their last file in a vault. Your mission: get into the vault. On the way you'll learn Linux from the very first command; no experience needed.",
            "Walk anywhere with the arrow keys or WASD (or click a spot). The world is the computer: every place is a folder.",
            "Glowing shrines teach commands. Walk into one, type the command once, and it goes into your Command Book (B).",
            "Things in your way ask questions, not commands: a lost ghost asks where you are. Walk into it, type the command that answers, press Enter. Area 1: break the three seals on the garden gate.",
        }, () => { });
    }

    // the objective line and the animated quest things
    Label qHud;
    void QTick()
    {
        if (coachBox != null) coachBox.style.display = DisplayStyle.None;
        if (qHud == null) { qHud = Lbl("", "qhud", hudLayer); qHud.pickingMode = PickingMode.Ignore; }
        bool inPlay = screen is "play" or "dialog" or "ring";
        qHud.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None; qHud.text = QObjective();
        float hw = hudLayer.resolvedStyle.width; if (hw > 0) qHud.style.maxWidth = Mathf.Min(560f, hw - 24f); // wraps on a phone instead of running off the edge
        float t = Time.time;
        foreach (var th in things)
        {
            if (th.hidden || !th.vis || !QKinds.Contains(th.kind) || Motion <= 0) continue;
            var spin = th.vis.Find("spin");
            if (th.kind == "shrine" && spin) spin.localRotation = Quaternion.Euler(0, t * 70f, 0);
            if (th.kind == "ghost") th.vis.localPosition = new Vector3(0, .12f + Mathf.Sin(t * 2.2f) * .1f, 0);
            if (th.kind == "glitch") th.vis.localPosition = new Vector3(Mathf.Sin(t * 37f) * .03f, 0, Mathf.Cos(t * 29f) * .03f);
        }
    }

    // ---------- the look of the quest things ----------
    bool BuildQThing(Thing t, Transform v)
    {
        if (!QKinds.Contains(t.kind)) return false;
        var P = Art.P; var gold = Hex(IsLight ? "#e0a800" : "#ffd34d"); var cyan = Hex(IsLight ? "#139c88" : "#2ee6c8");
        switch (t.kind)
        {
            case "shrine":
                {
                    bool got = Learned(QSpotOf(t)?.cmd ?? "");
                    Part(v, Cyl, new(0, .12f, 0), new(.8f, .12f, .8f), L(C(P.stoneDark), .25f));
                    Part(v, Cube, new(0, .5f, 0), new(.34f, .75f, .34f), L(C(P.stone), .25f));
                    var sp = Spin(v, 1.2f);
                    Part(sp, Cube, Vector3.zero, Vector3.one * .3f, Gl(got ? cyan : gold, got ? 1.6f : 4f), new(45, 0, 45), false);
                    if (!got) Part(v, Cyl, new(0, .26f, 0), new(1.1f, .01f, 1.1f), Gl(gold, 1.4f), default, false);
                    break;
                }
            case "guard":
                Part(v, Cyl, new(0, .45f, 0), new(.42f, .45f, .42f), L(Hex("#5b6c8f"), .4f, .3f));
                Part(v, Ball, new(0, 1.05f, 0), Vector3.one * .34f, L(Hex("#c9b48a"), .4f));
                Part(v, Cube, new(0, 1.28f, 0), new(.38f, .1f, .38f), L(Hex("#3a4560"), .4f));
                Part(v, Cyl, new(.32f, .75f, 0), new(.04f, .75f, .04f), L(C(P.woodDark)));
                Part(v, Cube, new(.32f, 1.55f, 0), new(.1f, .16f, .02f), Gl(gold, 2.4f), default, false);
                break;
            case "ghost":
                Part(v, Ball, new(0, .75f, 0), new(.56f, .7f, .56f), Gl(Hex(IsLight ? "#9fb4d8" : "#cfe0ff"), 1.4f));
                Part(v, Ball, new(-.1f, .88f, -.24f), Vector3.one * .07f, L(Hex("#1b1f33")), default, false);
                Part(v, Ball, new(.1f, .88f, -.24f), Vector3.one * .07f, L(Hex("#1b1f33")), default, false);
                break;
            case "crate":
                Part(v, Cube, new(0, .32f, 0), Vector3.one * .64f, L(C(P.wood), .3f));
                Part(v, Cube, new(0, .32f, 0), new(.66f, .1f, .66f), L(C(P.woodDark)));
                Part(v, Cube, new(0, .4f, -.33f), new(.22f, .22f, .02f), Gl(Hex("#ff5a5a"), 2.8f), new(0, 0, 45), false);
                break;
            case "gate":
                Part(v, Cube, new(0, 1.7f, -.2f), new(.5f, .5f, .04f), Gl(SealsBroken < 3 ? Hex("#ff5a5a") : Hex("#5dff9e"), 3f), new(0, 0, 45), false);
                break;
            case "glitch":
                {
                    var mag = Hex("#ff3df2");
                    for (int k = 0; k < 7; k++)
                    {
                        float a = k * 0.9f; var p = new Vector3(Mathf.Cos(a) * .35f, .5f + (k % 3) * .35f, Mathf.Sin(a) * .35f);
                        Part(v, Cube, p, Vector3.one * (.32f + (k % 2) * .14f), k % 2 == 0 ? Gl(mag, 2.6f) : L(Hex("#2a1640"), .5f), new(k * 23, k * 41, k * 13));
                    }
                    Part(v, Cube, new(0, 1.0f, -.3f), new(.5f, .08f, .02f), Gl(Color.white, 3f), default, false);
                    break;
                }
        }
        return true;
    }
}
