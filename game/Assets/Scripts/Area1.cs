// Inside Linux, Area 1: who can use a file. No commands to type: every file has a lock plate (owner, group,
// everyone; read, write, run) and you pick a lock or a row. What it means on a real machine is a grey footnote.
// Facts: docs/facts.md P1-P5 (path_resolution(7), chmod(1), execve(2), the GNU ls manual).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class Game
{
    // The commands-based regions are still in the code but walled off behind the gardeners' gate while
    // Inside Linux is built area by area.
    public static readonly bool InsideLinux = true;

    sealed class Plate { public string file, owner, group, kind, cmd; public bool[] bits; }
    Plate plate; string plateMsg = ""; bool plateGood, plateBad; int plateStage; int plateYou = -1;
    static readonly string[] PlateCols = { "read", "write", "run" };
    static string ModeOf(bool[] b) { var s = ""; for (int i = 0; i < 9; i++) s += b[i] ? "rwx"[i % 3] : '-'; return s; }
    static bool[] Bits(string m) { var b = new bool[9]; for (int i = 0; i < 9; i++) b[i] = m[i] != '-'; return b; }

    Plate MakePlate(string name) => name switch
    {
        "README" => new Plate { file = "README", owner = "you", group = "you", kind = "read", bits = Bits("rw-r--r--") },
        "keys.txt" => new Plate { file = "keys.txt", owner = "root", group = "root", kind = "denied", bits = Bits("rw-------") },
        "door.sh" => new Plate { file = "door.sh", owner = "you", group = "you", kind = "door", bits = Bits(!Flag("door-open") ? "rw-r--r--" : Flag("door-o") ? "rwxr--r-x" : "rwxr--r--") },
        "deploy.sh" => new Plate { file = "deploy.sh", owner = "you", group = "web", kind = "deploy", bits = Bits(!Flag("inc-a1-fixed") ? "rwxr--r--" : Flag("deploy-o") ? "rwxr--r-x" : "rwxr-xr--") },
        "garden-gate" => new Plate { file = "garden-gate", owner = "root", group = "gardeners", kind = "gate", bits = Bits("rwxr-x---") },
        _ => null,
    };

    // E (or a tap) on something in Area 1. Returns false for things the old regions still handle.
    bool A1Interact(Thing t)
    {
        if (!InsideLinux) return false;
        if (t.name == "message.txt") { SetFlag("clue:message"); Dialog("A message from your teammate", "\"I get Permission denied when I run deploy.sh. Can you fix it? I'm in the web group, same as you.\""); SaveGame(); return true; }
        if (t.name == "team.txt") { SetFlag("clue:team"); Dialog("The team board", "Group web: you, your teammate.\nGroup gardeners: you, the gardener."); SaveGame(); return true; }
        var p = MakePlate(t.name); if (p == null) return false;
        OpenPlate(p); return true;
    }

    void OpenPlate(Plate p)
    {
        if (screen != "play") return;
        plate = p; plateMsg = ""; plateGood = plateBad = false; plateStage = 0;
        plateYou = p.owner == "you" ? 0 : p.kind == "denied" ? 2 : -1; // the gate: you say which row is yours
        if (p.kind == "denied") { plateMsg = "You aren't root and aren't in group root, so Everyone counts. It's all shut: Permission denied."; plateBad = true; SetFlag("seen:keys"); SetFlag("used:perm-denied"); SaveGame(); }
        if (p.kind == "door" && Flag("door-open")) { plateMsg = "Its run lock is open. The door is open."; plateGood = true; }
        if (p.kind == "deploy" && Flag("inc-a1-fixed")) { plateMsg = "Fixed: your teammate can run it now."; plateGood = true; plateStage = 1; }
        if (p.kind == "deploy" && !Flag("inc-a1-fixed")) SetFlag("clue:plate");
        if (p.kind == "gate" && Flag("gate-ok")) { plateYou = 1; plateMsg = "Your row is the group row: r-x. You can run it."; plateGood = true; }
        synth.Play("blip");
        DrawPlate(); screen = "ring"; ringWrap.RemoveFromClassList("hidden"); RefreshHud();
    }

    string PlateAsk(Plate p) => p.kind switch
    {
        "read" => "This is yours. Your row has read open.",
        "denied" => "This belongs to root.",
        "door" => Flag("door-open") ? "door.sh opens the way to .cache." : "You own door.sh, but it won't run. Which lock lets you run it?",
        "deploy" => Flag("inc-a1-fixed") ? "Your teammate's script." : plateStage == 0 ? "Your teammate gets Permission denied running it. Why?" : "Fix it for your teammate. Open one lock.",
        "gate" => Flag("gate-ok") ? "The gardeners' gate." : "You're in the gardeners group. Which row decides what you can do?",
        _ => "",
    };

    // What to do right now, in plain words: every plate says it at the top.
    string PlateDo(Plate p, bool lockable) => p.kind switch
    {
        "read" => "Press Read it to read what the stone says.",
        "denied" => "Nothing to open here. You aren't root and you aren't in group root, so the Everyone row is yours, and its read lock is shut: Permission denied. Press Close and go on.",
        "door" => Flag("door-open") ? "Done: the door is open. Press Close." : "door.sh has to run. Click a + to open that lock. Only your row (the gold one) counts for you.",
        "deploy" => Flag("inc-a1-fixed") ? "Done: your teammate can run it. Press Close." : plateStage == 0 ? "Your teammate is in group web. Read the message stone and the team board if you need clues, then pick the reason below." : "Click the + that lets your teammate run it, and nobody else.",
        "gate" => Flag("gate-ok") ? "Press Go through." : "Pick the row below that Linux checks for you.",
        _ => "",
    };

    void DrawPlate()
    {
        var p = plate; ringGrid.Clear(); var items = new List<string>();
        ringSudo.style.display = DisplayStyle.None;
        ringTitle.text = p.file;
        ringSub.text = "A lock plate says who may use this file: read it, change it (write) or run it.\nOwner: " + p.owner + "  ·  Group: " + p.group + "  ·  " + PlateAsk(p);
        ringLine.text = "ls -l shows:  -" + ModeOf(p.bits) + "  " + p.owner + " " + p.group + "  " + p.file + (p.cmd != null ? "\nOn a real machine: " + p.cmd : "");
        bool lockable = !plateGood && (p.kind == "door" && !Flag("door-open") || p.kind == "deploy" && plateStage == 1 && !Flag("inc-a1-fixed"));
        var todo = El("platedo", ringGrid); Lbl("What to do", "platedo-h", todo); Lbl(PlateDo(p, lockable), "platedo-t", todo);
        var head = El("platerow", ringGrid); Lbl("", "platename", head);
        foreach (var c in PlateCols) Lbl(c, "platecol", head);
        string[] names = { p.owner == "you" ? "You (owner)" : "Owner (" + p.owner + ")", "Group (" + p.group + ")", "Everyone" };
        for (int r = 0; r < 3; r++)
        {
            var row = El("platerow", ringGrid); if (r == plateYou) row.AddToClassList("you");
            var nm = El("platename", row); Lbl(names[r], null, nm); if (r == plateYou) Lbl("YOU", "youbadge", nm);
            for (int c = 0; c < 3; c++)
            {
                int rr = r, cc = c; bool on = p.bits[r * 3 + c];
                string label = on ? "rwx"[c].ToString() : "-";
                if (lockable && !on)
                {
                    var b = Btn("+", () => PickLock(rr, cc), "lock", row); b.name = "lock-" + r + c;
                    b.tooltip = names[rr] + ": " + PlateCols[cc] + ", shut. Open it."; items.Add("lock " + r + c);
                }
                else { var l = Lbl(label, on ? "lock on" : "lock", row); l.tooltip = names[rr] + ": " + PlateCols[cc] + (on ? ", open" : ", shut"); }
            }
        }
        Lbl(lockable ? "A green letter is an open lock.  -  is shut.  +  is shut, and you can click it to open it." : "A green letter is an open lock.  -  is shut.", "small platekey", ringGrid);
        var msg = Lbl(plateMsg, "p platemsg", ringGrid); msg.EnableInClassList("good", plateGood); msg.EnableInClassList("bad", plateBad);
        if (plateMsg == "") msg.style.display = DisplayStyle.None;
        var btns = El("btns stack", ringGrid); btns.style.flexDirection = FlexDirection.Column;
        void Opt(string text, System.Action a, string cls = null) { items.Add(text); Btn(text, a, cls, btns); }
        if (p.kind == "read") Opt("Read it", ReadReadme, "btn-primary");
        if (p.kind == "deploy" && plateStage == 0 && !Flag("inc-a1-fixed"))
            foreach (var (o, k) in Rot(new[] { ("The group row has no run lock", 0), ("Your teammate isn't in group web", 1), ("deploy.sh belongs to root", 2) })) Opt(o, () => DeployCause(k));
        if (p.kind == "gate" && !Flag("gate-ok"))
            foreach (var (o, k) in Rot(new[] { ("Group (gardeners)", 1), ("Owner (root)", 0), ("Everyone", 2) })) Opt(o, () => GateRow(k));
        if (p.kind == "gate" && Flag("gate-ok")) Opt("Go through", () => { CloseRing(); A1Done(); }, "btn-primary");
        ringItems = items;
        ringGrid.schedule.Execute(() => { var f = ringGrid.Query<Button>().ToList().FirstOrDefault(); f?.Focus(); }).ExecuteLater(30);
    }
    // Answers aren't always in the same place: the right one moves with the number of goals done.
    List<(string, int)> Rot((string, int)[] a) { int k = goalsDone % a.Length; return a.Skip(k).Concat(a.Take(k)).ToList(); }

    void PlateSay(string msg, bool good, string miss = null, string cmd = null)
    {
        plateMsg = msg; plateGood = good; plateBad = !good; if (cmd != null) plate.cmd = cmd;
        if (miss != null) PlateMiss(miss);
        synth.Play(good ? "ok" : "error"); DrawPlate(); SaveGame();
    }
    // A mistake on a plate: the card itself says why (and waits); the idea comes back as a question later.
    void PlateMiss(string key)
    {
        if (!Content.Misses.ContainsKey(key) || Flag("miss:" + key)) return;
        SetFlag("miss:" + key); SetFlag("due:" + key + "=" + goalsDone);
    }

    void PickLock(int r, int c)
    {
        var p = plate;
        if (c == 1) { PlateSay("Write lets " + (r == 0 ? "you" : r == 1 ? "the group" : "everyone") + " change the file, not run it. You leave it shut.", false, "write-not-run"); return; }
        if (c == 0) { PlateSay("Read lets " + (r == 0 ? "you" : r == 1 ? "the group" : "everyone") + " look inside, not run it.", false, "write-not-run"); return; }
        if (p.kind == "door")
        {
            if (r == 1) { PlateSay("That's your group's lock. You're the owner, so only your row counts. You leave it shut.", false, "owner-row"); return; }
            p.bits[r * 3 + 2] = true; SetFlag("door-open"); SetFlag("used:perm-x");
            foreach (var x in new[] { 47, 48, 49 }) SetFlag("reveal:" + x + ",38");
            if (r == 2) { SetFlag("door-o"); PlateSay("It opens, but now everyone can run door.sh. Open the smallest lock that works: yours (u+x).", false, "too-much", "chmod o+x door.sh"); }
            else PlateSay("Your run lock is open. The door to .cache swings open.", true, null, "chmod u+x door.sh");
            Redraw(); return;
        }
        if (p.kind == "deploy")
        {
            p.bits[r * 3 + 2] = true; SetFlag("inc-a1-fixed"); SetFlag("used:inc-a1"); SetFlag("used:perm-group");
            if (r == 2) { SetFlag("deploy-o"); PlateSay("Your teammate can run it now, but so can everyone else. The group lock was enough (g+x).", false, "too-much", "chmod o+x deploy.sh"); }
            else PlateSay("Your teammate can run deploy.sh now, and nobody else gained anything.", true, null, "chmod g+x deploy.sh");
        }
    }

    void DeployCause(int k)
    {
        if (k == 0) { plateStage = 1; PlateSay("Right: your teammate is in group web, and the group row has no run lock.", true); plateGood = false; plateBad = false; DrawPlate(); return; }
        PlateSay(k == 1 ? "The team board says your teammate is in group web." : "The plate says the owner is you, not root.", false, "cause");
    }

    void GateRow(int k)
    {
        if (k == 1) { plateYou = 1; SetFlag("gate-ok"); SetFlag("used:perm-order"); PlateSay("Right. You aren't root, but you're in gardeners, so the group row counts: r-x. You can run it.", true); return; }
        PlateSay(k == 0 ? "The owner is root, and you aren't root." : "Everyone is for people who are neither the owner nor in the group. You're in gardeners.", false, "wrong-row");
    }

    void ReadReadme()
    {
        CloseRing(); SetFlag("read:README"); SetFlag("used:perm-owner"); SaveGame();
        DialogLines("README", new[]
        {
            "Everything on Linux is a file, and every file has an owner, a group, and a lock plate.",
            "The plate has three rows: the owner, the file's group, and everyone else. Each row has three locks: read (r), write (w) and run (x).",
            "Linux uses only one row for you: the owner's row if you own the file, else the group's if you're in its group, else everyone's.",
        });
    }

    // ---------- the goals ----------
    Goal A1Goal()
    {
        if (!Flag("read:README")) return G("a1-readme", "Read the README stone", "Walk to the stone and press E (or tap it).", x: 34, y: 38);
        if (!Flag("seen:keys")) return G("a1-keys", "Try the chest in the corner", "It isn't yours. Read its lock plate.", x: 44, y: 36);
        if (!Flag("door-open")) return G("a1-door", "Open the way to .cache", "door.sh opens it, but it won't run. Fix its lock plate.", x: 46, y: 37);
        if (!Flag("inc-a1-fixed")) return new Goal { id = "a1-incident", title = "INCIDENT: your teammate can't run deploy.sh", where = "No steps this time. Find out why, then fix it. (H asks a question.)", incident = true };
        if (!Flag("gate-ok")) return G("a1-gate", "Go through the gardeners' gate", "Read the gate's plate. Which row is yours?", x: 39, y: 34);
        return G("all-done", "Area 1 done", "The garden, Area 2, is being built. Explore, or start a new game on Expert.");
    }
    void A1Tick()
    {
        if (!InsideLinux || screen != "play" || booth && boothT < .5f) return;
        if (Flag("door-open") && !Flag("inc-a1"))
        {
            SetFlag("inc-a1"); synth.Play("error"); SaveGame();
            DialogLines("Incident", new[] { "Your teammate can't run deploy.sh.", "No steps this time. Look around home for clues, find out why, and fix it." });
        }
    }

    (string q, string nudge, string answer) A1Hint() => A1Goal().id switch
    {
        "a1-readme" => ("What does the stone say about files?", "Stand next to the README stone and press E.", "Press E next to the stone, then Read it."),
        "a1-keys" => ("Whose chest is it, and which row counts for you?", "Read the owner and group on its plate.", "Owner root, group root: you're neither, so Everyone counts, and it's all shut."),
        "a1-door" => ("Which row is yours, and which lock means run?", "You own door.sh. The run lock is x.", "Open your row's run lock (u+x)."),
        "a1-incident" => ("Who is your teammate to deploy.sh: owner, group or everyone?", "Read the message, the team board and deploy.sh's plate.", null),
        "a1-gate" => ("You aren't root. What else do you have in common with the gate?", "Look at the gate's group, then at the team board.", "The group row: you're in gardeners."),
        _ => ("Area 1 is done.", "Start a new game on Expert for no marker.", "The garden, Area 2, is coming next."),
    };

    // ---------- the end of Area 1 ----------
    void A1Done()
    {
        if (booth) { BoothFinish(); return; }
        SetFlag("a1-done"); SaveGame();
        var c = Card("done"); int m = (int)(S.seconds / 60);
        Lbl("Home is yours", "h2", c);
        Lbl($"In {m} min you read lock plates, opened the smallest lock that works, and fixed your teammate's script with no steps to follow.", "p", c);
        var check = Content.Checks["plate"];
        if (!Flag("asked:" + check.id)) { checkMissKey = null; ShowCheck(check, "One last question", c); }
        Recap(c, 0);
        Facts(c, Content.DebriefA1);
        Lbl("Next: Area 2, the garden (processes), is being built. Thanks for playing Area 1.", "p", c);
        Btn("Keep exploring", Resume, "btn-primary", El("btns", c)); FocusFirst();
    }

    void ShowA1Book()
    {
        var c = Card("book"); Lbl("What you've learned", "h2", c);
        void Entry(string name, string syn, string what, bool got)
        {
            var e = El(got ? "book" : "book locked", c); Lbl(got ? name : "???", "name", e);
            if (got) { Lbl(syn, "syn", e); Lbl(what, "p", e); } else Lbl("Not yet. Keep exploring.", "small", e);
        }
        Entry("The lock plate", "-rw-r--r--  you you  README", "Three rows: owner, group, everyone. Three locks each: read (r), write (w), run (x).", Flag("used:perm-owner"));
        Entry("Not yours", "-rw-------  root root  keys.txt", "If you're neither the owner nor in the group, the Everyone row counts. Shut means Permission denied.", Flag("used:perm-denied"));
        Entry("Run (x)", "chmod u+x door.sh", "A file runs only if your row has its run lock open. Write and read don't help.", Flag("used:perm-x"));
        Entry("Which row is yours", "owner, else group, else everyone", "Linux checks the owner row first, then the group row, then everyone's. Only one row counts.", Flag("used:perm-order"));
        Entry("The smallest lock", "chmod g+x deploy.sh", "Give only what's needed: the group's run lock, not everyone's.", Flag("used:perm-group"));
        Lbl("Sources: path_resolution(7) and chmod(1) at man7.org; the GNU ls manual.", "small", c);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }
}
