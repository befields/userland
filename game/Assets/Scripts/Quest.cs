using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Userland as a free-roaming quest in ten areas (the areas are in QAreas.cs, the quest's own shell in QShell.cs). You
// walk anywhere; nothing on screen asks you to type. Glowing shrines teach one command each (the only place the game
// shows a command) and put it in your Command Book. Things in your way ask a question, not a command. Walk into one (or
// press E) and a small terminal opens right there; answer with a command you learned somewhere else, and it clears.
// When every seal of an area is broken its gate opens to a command, and a boss asks three questions in a row.
public partial class Game
{
    public const bool Quest = true;

    sealed class QSpot
    {
        public string id, kind, name, cmd, learn, practice, ask, need, see, seal, where, map, travel, path, answer; public Vector2Int at; public char tile; public Vector2Int[] tiles; public int area;
        public Func<string, bool> ok;
    }
    static readonly HashSet<string> QKinds = new() { "shrine", "guard", "ghost", "crate", "gate", "glitch", "imp", "golem", "bird", "sage", "frog", "boss", "qfile" };

    QSpot QSpotOf(Thing t) => QSpots.FirstOrDefault(s => s.id == t.qid);
    bool Learned(string key) => Flag("q:learn:" + key);
    static string GateFlag(int n) => n == 1 ? "q:gate" : "q:gate:" + n;
    static string BossFlag(int n) => n == 1 ? "q:boss" : "q:boss:" + n;
    static string RoundFlag(int n) => n == 1 ? "q:boss-round" : "q:boss-round:" + n;
    static string DoneFlag(int n) => "area-done:" + n;
    bool Unlocked(int n) => n <= 1 || Flag(DoneFlag(n - 1));
    int CurArea { get { for (int n = 1; n <= 10; n++) if (!Flag(DoneFlag(n))) return n; return 10; } }
    bool AllDone => Flag(DoneFlag(10));
    int SealsOf(int n) => QSpots.Count(s => s.area == n && s.seal != null && Flag("q:" + s.seal));
    int SealsN(int n) => QSpots.Count(s => s.area == n && s.seal != null);
    int LearnedOf(int n) => QAreaOf(n).keys.Count(Learned);
    int RoundOf(int n) => Mathf.Clamp(int.TryParse(FlagValue(RoundFlag(n), "0"), out var v) ? v : 0, 0, QRounds[n].Length);
    IEnumerable<string> QAllKeys() => QAreas.SelectMany(a => a.keys);
    static string Up1(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);
    QSpot QBossOf(int n) => QSpots.First(s => s.area == n && (s.kind == "glitch" || s.kind == "boss"));
    QSpot QGateOf(int n) => QSpots.First(s => s.area == n && s.kind == "gate");
    // area 1, by its old names (tests and saves use them)
    int SealsBroken => SealsOf(1);
    int LearnedCount => LearnedOf(1);
    bool GateOpenQ => Flag(GateFlag(1));
    bool GlitchBeaten => Flag(BossFlag(1));
    int GlitchRound => RoundOf(1);
    string QThingsKey() => CurArea + ":" + SealsOf(CurArea) + ":" + string.Join("", Enumerable.Range(1, 10).Select(n => Flag(GateFlag(n)) ? "1" : "0"));

    // ---------- the world ----------
    void QPlace(string map)
    {
        foreach (var s in QSpots.Where(x => x.map == map)) { var t = AddThing('q', s.kind, s.name, s.at); t.qid = s.id; }
    }
    bool QShow(Thing t)
    {
        var s = QSpotOf(t); if (s == null || !Unlocked(s.area)) return false;
        return t.kind switch
        {
            "shrine" => true,
            "gate" => !Flag(GateFlag(s.area)),
            "glitch" or "boss" => !Flag(BossFlag(s.area)),
            "qfile" => QFileHere(s.path),
            _ => !Flag("q:" + s.seal),
        };
    }
    bool QFileHere(string path) { QEnsureShell(); return QExists(path); }
    string QLabel(Thing t)
    {
        var s = QSpotOf(t); if (s == null) return t.name;
        if (t.kind == "shrine") return Learned(s.cmd) ? "shrine · " + s.cmd + " ✓" : "shrine · " + s.cmd;
        if (t.kind == "gate") { int b = SealsOf(s.area), n = SealsN(s.area); return b < n ? $"{s.name} · {b} of {n} seals broken" : s.name + " · unsealed"; }
        return s.name;
    }
    bool QLit(Thing t) => t.kind == "shrine" ? !Learned(QSpotOf(t)?.cmd ?? "") : QShow(t);

    // the gate a gate tile belongs to (on this map)
    QSpot QGateAt(Vector2Int n)
    {
        char c = grid[n.x, n.y];
        return QSpots.FirstOrDefault(s => s.kind == "gate" && s.map == mapName && s.tile == c && (s.tiles == null || s.tiles.Contains(n)));
    }
    public bool QGateOpen(char g) => g switch
    {
        'U' => Flag(GateFlag(1)), 'G' => Flag(GateFlag(3)), 'Q' => Flag(GateFlag(8)), 'D' => Flag(GateFlag(10)), 'A' => true,
        >= '4' and <= '9' => Flag(GateFlag(g - '0')), _ => false,
    };
    bool QRevealed(int x, int y)
    {
        if (mapName != "overworld") return Flag("reveal:" + x + "," + y);
        if (x >= 48 && x <= 49 && y >= 14 && y <= 21) return Flag(DoneFlag(2)); // the hidden path from the garden up to .trash
        if (y == 38 && x >= 47 && x <= 49) return Flag(GateFlag(2));            // the hedge in front of .cache
        return false;
    }

    float qBumpT;
    void QBump(Vector2Int n)
    {
        if (!Quest || Time.time < qBumpT || screen != "play") return;
        var t = things.FirstOrDefault(x => !x.hidden && x.t == n && QKinds.Contains(x.kind));
        if (t == null && n.x >= 0 && n.y >= 0 && n.x < W && n.y < H) { var g = QGateAt(n); if (g != null) t = things.FirstOrDefault(x => x.qid == g.id && !x.hidden); }
        if (t == null) return;
        qBumpT = Time.time + .8f; Interact(t);
    }

    bool QInteract(Thing t)
    {
        if (!Quest) return false;
        var s = QSpotOf(t);
        if (s != null) { QOpen(s); return true; }
        if (t.kind is "stone" or "sign" or "log") { Say(t.name + " is a file. " + (Learned("cat") ? "Read it with cat in any pop-up terminal." : "You'll learn to read files in area 3."), ""); return true; }
        return false;
    }

    // ---------- the pop-up terminal ----------
    QSpot qNow; int qWrong; TextField qField; Label qAsk, qOut, qNote, qPs; VisualElement qBookBox, qBtns; bool qDone; string qTravelOnClose;
    List<string> qPager; int qPagerTop; string qPagerName; Action qPagerThen; const int QPage = 12;
    public string qTitle = "", qAskText = "", qNoteText = "", qOutText = "";
    public bool QPaging => qPager != null;
    List<string> qCap; // the old shell's capture hook (unused by the quest's own shell)

    void QRestoreNeeded(QSpot s)
    {
        if (s.kind == "qfile") return;
        var back = QRestoreFor(s.kind == "shrine" ? s.practice : s.kind is "glitch" or "boss" ? QRoundNow(s).answer : s.answer);
        if (back.Count > 0) { Toast("A fresh copy of " + string.Join(" and ", back) + " is back for this task."); SaveGame(); }
    }

    void QOpen(QSpot s)
    {
        QEnsureShell();
        qNow = s; qWrong = 0; qDone = false; qPager = null; qPagerThen = null; qTravelOnClose = null;
        qCwd = Content.Zones.FirstOrDefault(z => InZone(s.at, z))?.path ?? Pwd; // you answer in the folder where the thing stands
        QRestoreNeeded(s);
        var c = Card("talk", false); c.AddToClassList("talkcard");
        Lbl(s.kind is "shrine" or "qfile" ? s.name : Up1(s.name), "h2", c);
        qAsk = Lbl("", "p talkask", c);
        qOut = Lbl("", "mono talkout", c);
        qNote = Lbl("", "p talknote", c);
        var row = El("talkrow", c); qPs = Lbl(QPrompt(), "talkps", row);
        qField = new TextField(); qField.AddToClassList("talkfield"); row.Add(qField);
        qField.RegisterCallback<KeyDownEvent>(QKey, TrickleDown.TrickleDown);
        qBookBox = El("talkbook", c); qBookBox.style.display = DisplayStyle.None;
        qBtns = El("btns", c);
        QFill();
        qField.schedule.Execute(() => { if (screen == "talk") qField.Focus(); }).ExecuteLater(60);
    }
    string QPrompt() { var d = qCwd == "/home/you" ? "~" : qCwd.StartsWith("/home/you/") ? "~" + qCwd.Substring(9) : qCwd; return (qSu ? "root" : "you") + "@userland " + d + (qSu ? " #" : " $"); }

    QRound QRoundNow(QSpot s) => QRounds[s.area][Mathf.Min(RoundOf(s.area), QRounds[s.area].Length - 1)];
    // which Command Book entry a typed line uses (the nudge after a wrong answer)
    static string QKeyOf(string line)
    {
        if (line.Contains("|")) return "|";
        if (line.StartsWith("./")) return "./";
        if (line.Contains("--help")) return "--help";
        var l = line.StartsWith("sudo ") ? line.Substring(5) : line;
        var k = QDoes.Keys.Where(x => x != "*" && (l == x || l.StartsWith(x + " ") || x == "echo >" && l.StartsWith("echo ") && l.Contains(">"))).OrderByDescending(x => x.Length).FirstOrDefault();
        if (k == null && line.StartsWith("sudo")) return "sudo";
        if (k == null && line.Contains("*")) return "*";
        return k;
    }

    void QFill()
    {
        var s = qNow; qBtns.Clear(); bool typing = true;
        if (qPager != null) { QFillPager(); return; }
        if (s.kind == "shrine")
        {
            qAsk.text = QClean(s.learn) + "\nType it and press Enter:  " + s.practice;
            if (qDone) { typing = false; Btn("Got it", QClose, "btn-primary", qBtns); }
        }
        else if (s.kind == "gate" && SealsOf(s.area) < SealsN(s.area))
        {
            typing = false; int n = SealsN(s.area);
            var left = QSpots.Where(x => x.area == s.area && x.seal != null && !Flag("q:" + x.seal)).Select(x => "the " + x.name + " (" + x.where + ")");
            qAsk.text = $"{(n == 3 ? "Three" : n == 4 ? "Four" : n.ToString())} seals lock this {s.name}. {SealsOf(s.area)} of {n} broken.\nStill to break: {string.Join(", ", left)}.";
            Btn("OK", QClose, "btn-primary", qBtns);
        }
        else if (s.kind is "glitch" or "boss")
        {
            if (qDone) { typing = false; var area = s.area; Btn("Continue", () => { qNow = null; HideScreens(); screen = "play"; ShowAreaDone(area); }, "btn-primary", qBtns); }
            else { var r = QRoundNow(s); qAsk.text = $"{r.ask}\nAnswer its three questions to break it. Hits: {RoundOf(s.area)} of 3."; }
        }
        else if (s.kind == "qfile")
        {
            var dir = s.path.Substring(0, s.path.LastIndexOf('/'));
            qAsk.text = $"This glowing stone is a file: {s.name}, in {dir}. Try any command from your Command Book on it.";
        }
        else
        {
            qAsk.text = s.ask;
            if (qDone) { typing = false; Btn("Continue", QClose, "btn-primary", qBtns); }
        }
        var need = s.kind is "glitch" or "boss" ? (qDone ? null : QKeyOf(QRoundNow(s).answer)) : s.kind is "shrine" or "qfile" ? null : s.cmd;
        if (typing && need != null && !Learned(need) && qWrong == 0 && string.IsNullOrEmpty(qNote.text)) qNote.text = "You haven't learned a command for this yet. Glowing shrines teach commands: explore and come back.";
        if (typing) { Btn("Command Book", QToggleBook, null, qBtns); Btn("Leave (Esc)", QClose, null, qBtns); }
        qField.parent.style.display = typing ? DisplayStyle.Flex : DisplayStyle.None;
        qPs.text = QPrompt();
        if (!typing) FocusFirst();
        qTitle = s.name; qAskText = qAsk.text; qNoteText = qNote.text; qOutText = qOut.text;
    }

    void QKey(KeyDownEvent e)
    {
        if (qPager != null) { QPagerKey(e); return; }
        if (e.character == '\n' || e.character == '\r') { e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { var v = qField.value; qField.SetValueWithoutNotify(""); QSubmit(v); e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.Escape) { e.StopImmediatePropagation(); QClose(); return; }
        if (e.keyCode == KeyCode.Tab) { qField.SetValueWithoutNotify(QComplete(qField.value)); qField.schedule.Execute(() => { qField.Focus(); qField.SelectRange(qField.value.Length, qField.value.Length); }); e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.UpArrow && history.Count > 0) { qField.SetValueWithoutNotify(history[history.Count - 1]); e.StopImmediatePropagation(); }
        idleT = 0;
    }

    // Tab completes the last word: a command name first, then names in the folder
    string QComplete(string v)
    {
        QEnsureShell();
        int k = v.LastIndexOf(' '); var head = k < 0 ? "" : v.Substring(0, k + 1); var word = v.Substring(k + 1);
        List<string> list;
        if (k < 0) list = QBins.Concat(new[] { "cd", "clear", "help", "pwd" }).Distinct().Where(b => b.StartsWith(word)).ToList();
        else
        {
            int j = word.LastIndexOf('/'); var dirRaw = j < 0 ? "." : (j == 0 ? "/" : word.Substring(0, j)); var pre = j < 0 ? "" : word.Substring(0, j + 1); var part = word.Substring(j + 1);
            var dir = QGet(dirRaw); if (dir == null || !dir.dir) return v;
            list = dir.kids.Values.Where(n => n.name.StartsWith(part) && (!n.name.StartsWith(".") || part.StartsWith("."))).Select(n => pre + n.name + (n.dir ? "/" : "")).ToList();
        }
        if (list.Count == 0) return v;
        if (list.Count == 1) return head + list[0] + (list[0].EndsWith("/") ? "" : " ");
        var common = list[0]; foreach (var c in list) { int i = 0; while (i < common.Length && i < c.Length && common[i] == c[i]) i++; common = common.Substring(0, i); }
        return head + common;
    }

    static string QClean(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", @"\s*\[[BFP]\d+(, ?[BFP]\d+)*\]", "");

    public void QSubmit(string raw)
    {
        var s = qNow; if (s == null || qDone || screen != "talk" || qPager != null) return;
        var line = Norm(raw); if (line == "") return;
        QRestoreNeeded(s);
        history.Remove(line); history.Add(line); histPos = history.Count;
        synth.Play("blip");
        QRun(line); qOutNow = new List<string>(qLines);
        qOut.text = qClear ? "" : "$ " + line + (qLines.Count > 0 ? "\n" + string.Join("\n", qLines.TakeLast(10)) : "");
        qNote.text = "";
        if (s.kind == "qfile") { SaveGame(); if (qPagerLines != null) QStartPager(null); else QFill(); RefreshThings(); return; }
        var word = line.Split(' ')[0];
        bool right;
        if (s.kind == "shrine") right = line == Norm(s.practice);
        else if (s.kind is "glitch" or "boss") right = QRoundNow(s).ok(line);
        else right = s.ok(line);
        if (!right)
        {
            qWrong++; synth.Play("error");
            var need = s.kind is "glitch" or "boss" ? QRoundNow(s).need : s.need;
            var key = QKeyOf(line);
            string note = s.kind == "shrine" ? "Type exactly: " + s.practice
                : qLines.Any(l => l.Contains("command not found")) ? $"Linux doesn't know \"{word}\". Check the spelling. {need}"
                : key != null && QDoes.TryGetValue(key, out var d) ? $"{key} {d}. {need}"
                : qFail && qLines.Count > 0 ? $"Linux said: {qLines.Last()} {need}" : need;
            if (s.kind == "glitch") note = "The Glitch cackles. " + note;
            else if (s.kind == "boss") note = Up1(s.name) + " laughs. " + note;
            if (qWrong >= 2 && s.kind != "shrine") note += " Stuck? Open your Command Book.";
            SaveGame(); RefreshThings();
            if (qPagerLines != null) { QStartPager(() => QShowNote(note)); return; }
            QShowNote(note); return;
        }
        if (qPagerLines != null) { QStartPager(() => QWin(s)); return; }
        QWin(s);
    }
    void QShowNote(string note) { qNote.text = note; QFill(); qNote.text = note; qNoteText = note; }

    void QWin(QSpot s)
    {
        if (s.cmd != null && s.kind != "shrine" && !Learned(s.cmd)) SetFlag("q:learn:" + s.cmd); // knew it already: counts as learned
        synth.Play("ok");
        string note;
        if (s.kind == "shrine") { SetFlag("q:learn:" + s.cmd); qDone = true; note = QClean(s.see) + "\nLearned! " + s.cmd + " is in your Command Book (B)."; Toast("New command: " + s.cmd); }
        else if (s.kind is "glitch" or "boss")
        {
            int n = s.area, r = RoundOf(n) + 1; SetValue(RoundFlag(n), r.ToString()); Burst(TileCenter(s.at), Hex(QAreaOf(n).color), 14);
            var who = s.kind == "glitch" ? "The Glitch" : Up1(s.name);
            if (r >= QRounds[n].Length) { SetFlag(BossFlag(n)); qDone = true; note = n == 1 ? "The Glitch shatters into a thousand pixels. Area 1 is clear!" : $"{who} breaks apart. Area {n} is clear!"; synth.Play("door"); }
            else note = $"Hit! {who} flickers. ({r} of 3)";
        }
        else if (s.kind == "gate")
        {
            SetFlag(GateFlag(s.area)); if (s.area == 7) SetFlag("bridge"); qDone = true; note = s.see; Redraw(); synth.Play("door"); if (s.travel != null && Arrivals.ContainsKey(s.travel)) Travel(s.travel);
        }
        else
        {
            SetFlag("q:" + s.seal); qDone = true; int n = SealsN(s.area);
            note = s.see + $"  ({SealsOf(s.area)} of {n} seals)"; Burst(TileCenter(s.at), Hex("#5dff9e"), 18);
            if (SealsOf(s.area) == n) Toast(s.area == 1 ? "All three seals are broken. The garden gate is waiting!" : $"Every seal is broken. The {QAreaOf(s.area).gateName} is waiting!");
        }
        RefreshThings(); SaveGame(); QShowNote(note);
    }

    // ---------- less, man and top, inside the box ----------
    void QStartPager(Action then) { qPager = qPagerLines; qPagerName = qPagerTitle; qPagerTop = 0; qPagerThen = then; QFill(); }
    void QFillPager()
    {
        int end = Mathf.Min(qPager.Count, qPagerTop + QPage); bool atEnd = end >= qPager.Count;
        qOut.text = string.Join("\n", qPager.Skip(qPagerTop).Take(QPage));
        qAsk.text = qPagerName + (qPager.Count > QPage ? $"  ·  lines {qPagerTop + 1}–{end} of {qPager.Count}" : "") + (atEnd ? "  (END)" : "");
        qNote.text = "Space: next page  ·  b: back  ·  q: quit";
        Btn("Next page (Space)", () => QPagerMove(QPage), atEnd ? null : "btn-primary", qBtns);
        Btn("Back (b)", () => QPagerMove(-QPage), null, qBtns);
        Btn("Quit (q)", QPagerQuit, atEnd ? "btn-primary" : null, qBtns);
        qField.parent.style.display = DisplayStyle.Flex; qField.SetValueWithoutNotify("");
        qTitle = qNow.name; qAskText = qAsk.text; qNoteText = qNote.text; qOutText = qOut.text;
        qField.schedule.Execute(() => { if (screen == "talk") qField.Focus(); }).ExecuteLater(20);
    }
    void QPagerMove(int d) { if (qPager == null) return; qPagerTop = Mathf.Clamp(qPagerTop + d, 0, Mathf.Max(0, qPager.Count - QPage)); qBtns.Clear(); QFillPager(); }
    void QPagerKey(KeyDownEvent e)
    {
        e.StopImmediatePropagation(); qField.SetValueWithoutNotify("");
        var ch = char.ToLowerInvariant(e.character);
        if (ch == 'q' || e.keyCode == KeyCode.Q || e.keyCode == KeyCode.Escape) { QPagerQuit(); return; }
        if (ch == ' ' || e.keyCode == KeyCode.Space || e.keyCode == KeyCode.PageDown || ch == 'f') { QPagerMove(QPage); return; }
        if (ch == 'b' || e.keyCode == KeyCode.B || e.keyCode == KeyCode.PageUp) { QPagerMove(-QPage); return; }
        if (e.keyCode == KeyCode.DownArrow || ch == 'j' || e.keyCode == KeyCode.Return) { QPagerMove(1); return; }
        if (e.keyCode == KeyCode.UpArrow || ch == 'k') { QPagerMove(-1); return; }
    }
    public void QPagerQuit()
    {
        if (qPager == null) return;
        qPager = null; qOut.text = "$ " + (history.Count > 0 ? history[history.Count - 1] : ""); qNote.text = "";
        var then = qPagerThen; qPagerThen = null;
        if (then != null) then(); else QFill();
    }

    void QToggleBook()
    {
        bool show = qBookBox.style.display == DisplayStyle.None; qBookBox.Clear(); qBookBox.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
        if (show) QBookInto(qBookBox, true);
        qField.schedule.Execute(() => { if (screen == "talk") qField.Focus(); }).ExecuteLater(30);
    }
    void QBookInto(VisualElement c, bool small)
    {
        if (!QAreas.SelectMany(a => a.keys).Any(Learned)) { Lbl("Empty so far. Glowing shrines teach commands.", "p", c); return; }
        int cur = CurArea;
        foreach (var a in QAreas)
        {
            var mine = a.keys.Where(Learned).ToList(); if (mine.Count == 0) continue;
            if (small && a.n != cur) { Lbl($"Area {a.n}: " + string.Join(", ", mine), "p small", c); continue; }
            if (!small) Lbl($"Area {a.n} · {a.title}", "h3", c);
            foreach (var key in mine)
            {
                Lbl(key + "  ·  " + QDoes[key], "p mono", c);
                var sh = QSpots.FirstOrDefault(x => x.kind == "shrine" && x.cmd == key);
                if (!small && sh != null) Lbl(QClean(sh.learn), "p small", c);
            }
        }
        var ca = QAreaOf(cur); int left = ca.keys.Count(k => !Learned(k));
        if (left > 0 && !AllDone) Lbl($"{left} more to find at shrines in area {cur}.", "p small", c);
    }
    void QClose()
    {
        if (screen != "talk") return;
        qNow = null; qPager = null; qPagerThen = null; HideScreens(); screen = "play"; promptCloseFrame = Time.frameCount;
        var go = qTravelOnClose; qTravelOnClose = null; if (go != null && Arrivals.ContainsKey(go)) Travel(go);
        RefreshHud();
        ShowPendingAreaDone();
    }
    // A boss beaten without pressing Continue (Esc, Leave or a reload) still owes its area card, which marks the area done and opens the next one.
    int PendingAreaDone() { for (int n = 1; n <= 10; n++) if (Flag(BossFlag(n)) && !Flag(DoneFlag(n))) return n; return 0; }
    void ShowPendingAreaDone() { int n = PendingAreaDone(); if (n > 0) ShowAreaDone(n); }

    public void ShowQBook()
    {
        var c = Card("book"); Lbl("Command Book", "h2", c);
        var cur = QAreaOf(CurArea);
        if (!AllDone && cur.start != null && Unlocked(cur.n) && Pwd != cur.start && Arrivals.ContainsKey(cur.start))
            Btn($"Go to area {cur.n}: {cur.start}", () => QGoToArea(cur.n), "btn-primary", El("btns", c));
        Lbl("Commands you've learned at shrines. Things in your way never show the command: remember it, or look it up here.", "p small", c);
        QBookInto(c, false);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }
    void QGoToArea(int n)
    {
        var a = QAreaOf(n); HideScreens(); screen = "play";
        if (a.start != null && Arrivals.ContainsKey(a.start) && Pwd != a.start) Travel(a.start);
        RefreshThings(); RefreshHud(); QIntro(n);
    }
    void QIntro(int n)
    {
        var a = QAreaOf(n); if (a.intro == null || Flag("q:intro:" + n)) return;
        SetFlag("q:intro:" + n); SaveGame(); DialogLines($"Area {n}: {a.title}", a.intro, () => { });
    }

    // ---------- the objective, hints, the end of an area ----------
    string QObjective()
    {
        if (AllDone) return "USERLAND CLEAR · The vault is open: this machine is yours";
        int n = CurArea; var a = QAreaOf(n);
        if (Flag(BossFlag(n))) return $"AREA {n} CLEAR";
        if (Flag(GateFlag(n))) return n == 1 ? "AREA 1 · Beat the Glitch in the garden" : $"AREA {n} · Beat {a.bossName}, {QBossOf(n).where}";
        if (SealsOf(n) == SealsN(n)) return $"AREA {n} · Open the {a.gateName}, {QGateOf(n).where} · commands {LearnedOf(n)}/{a.keys.Length}";
        return $"AREA {n} · {a.goal} · seals {SealsOf(n)}/{SealsN(n)} · commands {LearnedOf(n)}/{a.keys.Length}";
    }
    (string q, string nudge, string answer) QHint()
    {
        int area = CurArea; var a = QAreaOf(area);
        if (AllDone) return ("Userland is clear.", "Walk anywhere: every area stays open.", "Nothing left to do. The machine is yours.");
        if (a.start != null && Pwd != a.start && !QSpots.Any(x => x.area == area && x.map == mapName))
            return ($"Area {area} is in {a.start}.", "Open your Command Book (B) and choose Go.", $"In the Command Book: Go to area {area}.");
        QSpot Next()
        {
            if (Flag(BossFlag(area))) return null;
            if (Flag(GateFlag(area))) return QBossOf(area);
            var obs = QSpots.Where(x => x.area == area && x.seal != null && !Flag("q:" + x.seal)).ToList();
            foreach (var s in obs) if (Learned(s.cmd)) return s;
            var sh = QSpots.FirstOrDefault(x => x.area == area && x.kind == "shrine" && !Learned(x.cmd)); if (sh != null) return sh;
            return obs.Count > 0 ? obs[0] : QGateOf(area);
        }
        var nx = Next();
        if (nx == null) return ($"Area {area} is clear.", "The area card has the way on.", "Open the Command Book (B) and choose Go.");
        if (nx.kind == "shrine") return ($"There's a glowing shrine {nx.where}.", "Walk into it: it teaches a command.", $"The {nx.name} teaches {nx.cmd}.");
        bool boss = nx.kind is "glitch" or "boss";
        var ask = boss ? $"{Up1(nx.name)} asks three questions you know the answers to." : nx.need;
        var ans = boss ? (area == 1 ? "whoami, pwd and ls" : string.Join(", then ", QRounds[area].Select(r => r.answer))) : nx.answer ?? nx.cmd;
        return ($"The {nx.name} is {nx.where}.", ask, "Answer with " + ans + ".");
    }

    void ShowAreaDone() { int k = 0; for (int i = 10; i >= 1; i--) if (Flag(BossFlag(i))) { k = i; break; } ShowAreaDone(k > 0 ? k : CurArea); }
    void ShowAreaDone(int n)
    {
        SetFlag(DoneFlag(n)); SaveGame(); RefreshThings(); Redraw();
        if (booth && n == 1) { BoothFinish(); return; }
        var a = QAreaOf(n);
        var c = Card("done");
        Lbl(n == 10 ? "Userland clear!" : $"Area {n} clear: {a.title.ToLowerInvariant()}", "h2", c);
        Lbl(n == 1 ? "You broke the three seals, opened the garden gate and beat the Glitch. The owner's vault is still ahead."
            : n == 10 ? "The daemon is quiet and vault.service starts at every boot. The vault opens. Inside is the owner's last file: \"If you're reading this, you can run this machine now. It's yours. Read the manuals, check the logs, and don't panic.\""
            : $"You broke the seals, opened the {a.gateName} and beat {a.bossName}.", "p learn", c);
        Lbl("You can now…", "h3", c);
        foreach (var x in a.canNow) Lbl("• " + x, "p", c);
        var check = a.check;
        if (check != null && !Flag("asked:" + check.id)) { checkMissKey = null; ShowCheck(check, "One question", c); }
        Lbl("The real commands", "h3", c);
        foreach (var (t, url) in a.facts) Lbl("• " + t + "  " + url, "p small", c);
        var btns = El("btns", c);
        if (n < 10)
        {
            Lbl($"Next: area {n + 1}, {a.next}.", "p", c);
            Btn($"On to area {n + 1}", () => QGoToArea(n + 1), "btn-primary", btns);
            Btn("Keep exploring", () => { HideScreens(); screen = "play"; RefreshHud(); }, null, btns);
        }
        else Btn("Keep exploring", () => { HideScreens(); screen = "play"; RefreshHud(); }, "btn-primary", btns);
        FocusFirst();
    }

    void QWelcome()
    {
        DialogLines("Welcome to Userland", new[]
        {
            "The owner of this computer has vanished and locked their last file in a vault. Your mission: get into the vault. On the way you'll learn Linux from the very first command; no experience needed.",
            "Walk anywhere with the arrow keys or WASD (or click a spot). The world is the computer: every place is a folder. Ten areas lie between you and the vault.",
            "Glowing shrines teach commands. Walk into one, type the command once, and it goes into your Command Book (B).",
            "Things in your way ask questions, not commands: a lost ghost asks where you are. Walk into it, type the command that answers, press Enter. Area 1: break the three seals on the garden gate.",
        }, () => { });
    }

    // the objective line and the animated quest things
    Label qHud; VisualElement hudLeftCol;
    void QTick()
    {
        if (coachBox != null) coachBox.style.display = DisplayStyle.None;
        if (qHud == null) { qHud = Lbl("", "qhud", hudLeftCol ?? hudLayer); qHud.pickingMode = PickingMode.Ignore; }
        bool inPlay = screen is "play" or "dialog" or "ring";
        qHud.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None; qHud.text = QObjective();
        float hw = hudLayer.resolvedStyle.width; if (hw > 0) qHud.style.maxWidth = Mathf.Min(560f, hw - 170f); // wraps on a phone instead of running into the buttons
        float t = Time.time;
        foreach (var th in things)
        {
            if (th.hidden || !th.vis || !QKinds.Contains(th.kind) || Motion <= 0) continue;
            var spin = th.vis.Find("spin");
            if ((th.kind == "shrine" || th.kind == "qfile") && spin) spin.localRotation = Quaternion.Euler(0, t * 70f, 0);
            if (th.kind == "ghost" || th.kind == "bird") th.vis.localPosition = new Vector3(0, .12f + Mathf.Sin(t * 2.2f + th.t.x) * .1f, 0);
            if (th.kind == "glitch" || th.kind == "boss") th.vis.localPosition = new Vector3(Mathf.Sin(t * 37f) * .03f, 0, Mathf.Cos(t * 29f) * .03f);
            if (th.kind == "imp" || th.kind == "frog") th.vis.localPosition = new Vector3(0, Mathf.Abs(Mathf.Sin(t * 3f + th.t.y)) * .12f, 0);
        }
    }

    // ---------- the look of the quest things ----------
    bool BuildQThing(Thing t, Transform v)
    {
        if (!QKinds.Contains(t.kind)) return false;
        var P = Art.P; var gold = Hex(IsLight ? "#e0a800" : "#ffd34d"); var cyan = Hex(IsLight ? "#139c88" : "#2ee6c8");
        var sp0 = QSpotOf(t); var ac = Hex(sp0 != null ? QAreaOf(sp0.area).color : "#ff3df2");
        switch (t.kind)
        {
            case "shrine":
                {
                    bool got = Learned(sp0?.cmd ?? "");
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
            case "imp":
                Part(v, Ball, new(0, .4f, 0), new(.5f, .46f, .5f), L(Color.Lerp(ac, Hex("#3a2a2a"), .35f), .4f));
                Part(v, Ball, new(-.12f, .5f, -.22f), Vector3.one * .08f, Gl(Color.white, 2f), default, false);
                Part(v, Ball, new(.12f, .5f, -.22f), Vector3.one * .08f, Gl(Color.white, 2f), default, false);
                Part(v, Cube, new(-.16f, .68f, 0), new(.06f, .18f, .06f), L(Hex("#2a1a1a")), new(0, 0, 20));
                Part(v, Cube, new(.16f, .68f, 0), new(.06f, .18f, .06f), L(Hex("#2a1a1a")), new(0, 0, -20));
                break;
            case "golem":
                Part(v, Cube, new(0, .3f, 0), new(.6f, .5f, .5f), L(C(P.stone), .3f));
                Part(v, Cube, new(0, .78f, 0), new(.48f, .42f, .42f), L(C(P.stoneDark), .3f));
                Part(v, Cube, new(0, .82f, -.22f), new(.3f, .06f, .02f), Gl(ac, 2.6f), default, false);
                break;
            case "bird":
                Part(v, Cube, new(0, .7f, 0), new(.16f, .12f, .4f), L(Hex("#f2efe6"), .2f));
                Part(v, Cube, new(-.22f, .74f, 0), new(.34f, .02f, .24f), L(Hex("#f2efe6"), .2f), new(0, 0, 18));
                Part(v, Cube, new(.22f, .74f, 0), new(.34f, .02f, .24f), L(Hex("#f2efe6"), .2f), new(0, 0, -18));
                Part(v, Cube, new(0, .72f, -.24f), new(.06f, .06f, .1f), Gl(gold, 2f), default, false);
                break;
            case "sage":
                Part(v, Cyl, new(0, .45f, 0), new(.4f, .45f, .4f), L(Color.Lerp(ac, Hex("#2a2a4a"), .5f), .4f));
                Part(v, Ball, new(0, 1.0f, 0), Vector3.one * .3f, L(Hex("#e8d2b0"), .4f));
                Part(v, Cyl, new(0, 1.3f, 0), new(.32f, .2f, .32f), L(Color.Lerp(ac, Hex("#1a1a2a"), .6f), .4f));
                Part(v, Cube, new(.3f, .7f, -.1f), new(.22f, .28f, .06f), Gl(ac, 1.8f), default, false);
                break;
            case "frog":
                Part(v, Ball, new(0, .26f, 0), new(.6f, .38f, .52f), L(Hex("#3fae5a"), .4f));
                Part(v, Ball, new(-.14f, .46f, -.16f), Vector3.one * .14f, Gl(Color.white, 1.6f), default, false);
                Part(v, Ball, new(.14f, .46f, -.16f), Vector3.one * .14f, Gl(Color.white, 1.6f), default, false);
                break;
            case "qfile":
                {
                    Part(v, Cube, new(0, .22f, 0), new(.5f, .44f, .14f), L(C(P.stone), .3f));
                    var sp = Spin(v, .62f);
                    Part(sp, Cube, Vector3.zero, Vector3.one * .12f, Gl(cyan, 2.2f), new(45, 0, 45), false);
                    break;
                }
            case "gate":
                {
                    bool open = sp0 != null && SealsOf(sp0.area) >= SealsN(sp0.area);
                    Part(v, Cube, new(0, 1.7f, -.2f), new(.5f, .5f, .04f), Gl(open ? Hex("#5dff9e") : Hex("#ff5a5a"), 3f), new(0, 0, 45), false);
                    break;
                }
            case "glitch":
            case "boss":
                {
                    var mag = t.kind == "glitch" ? Hex("#ff3df2") : ac; int parts = t.kind == "glitch" ? 7 : 9; float r = t.kind == "glitch" ? .35f : .42f;
                    for (int k = 0; k < parts; k++)
                    {
                        float a = k * 0.9f; var p = new Vector3(Mathf.Cos(a) * r, .5f + (k % 3) * r, Mathf.Sin(a) * r);
                        Part(v, Cube, p, Vector3.one * (.32f + (k % 2) * .14f), k % 2 == 0 ? Gl(mag, 2.6f) : L(Color.Lerp(mag, Hex("#120a1e"), .8f), .5f), new(k * 23, k * 41, k * 13));
                    }
                    Part(v, Cube, new(0, 1.0f, -.3f), new(.5f, .08f, .02f), Gl(Color.white, 3f), default, false);
                    break;
                }
        }
        return true;
    }
}
