// The guide: what to do next and why. One list of goals drives the Goal box at the top, the yellow marker on the
// map (or the arrow at the screen's edge when the target is off screen), the "Show me" button, the lessons
// shown when you find a command, and the welcome on a new game. Easy mode (the default) shows the exact command
// for every goal; Expert shows only the goal and leaves the rest to the hint (H).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public sealed class Goal
{
    public string id, title, where, cmd, use, why, map = "overworld";
    public Vector2Int target; public bool hasTarget, incident;
}

public sealed partial class Game
{
    public bool Easy => booth || cfg.difficulty != "expert";

    // where: what to do in words; cmd: the exact command, shown (with "Show me") only the first time its form
    // (use) is needed; after that the Goal box shows only the form, from Content.Patterns.
    static Goal G(string id, string title, string where, string cmd = null, string use = null, string why = null, string map = "overworld", int x = -1, int y = -1)
        => new Goal { id = id, title = title, where = where, cmd = cmd, use = use, why = why, map = map, target = new Vector2Int(x, y), hasTarget = x >= 0 };

    Mob NearestMob(string kind) => mobs.Where(m => m.kind == kind && !m.hidden).OrderBy(m => Vector2.Distance(m.pos, hero)).FirstOrDefault();
    // A goal's command is shown in full only until its form has been used once.
    public bool ShowsCmd(Goal g) => g.cmd != null && !g.incident && (g.use == null || !Flag("used:" + g.use));

    public Goal CurrentGoal()
    {
        if (InsideLinux) return A1Goal();
        if (!Has("cat")) return G("get-cat", "Pick up your first command", "Walk onto the glowing item just to your right.", null, null,
            "In Linux you do things with commands. Here, every command you find is a tool that opens a new part of the map.", x: 38, y: 39);
        if (!Flag("read:README")) return G("read-readme", "Read the stone", "Stand next to the stone and press E (or tap it). Pick cat, then README.", "cat README", "cat",
            "cat shows what is inside a file. Files are drawn as stones and scrolls.", x: 34, y: 38);
        if (!Has("kill")) return G("get-kill", "Find a way to stop runaway programs", "Walk to the box in the clearing to the east and press E to open it.", null, null, null, x: 44, y: 36);
        if (!Flag("garden-clear"))
        {
            var r = NearestMob("runaway");
            return G("clear-garden", "Stop the runaway programs in the garden", "Go north into the garden. Each runaway shows its number, its PID. Tap one, or press Space, to build a kill.",
                r != null ? "kill " + r.pid : null, "kill", "A running program is a process, and every process has a number, its PID. kill asks a process to stop.",
                x: r != null ? TileOf(r.pos).x : 39, y: r != null ? TileOf(r.pos).y : 28);
        }
        if (!Has("ls")) return G("get-ls", "Open the box that appeared in the garden", "It's at the north end of the garden. Walk to it and press E.", null, null, null, x: 40, y: 23);
        if (!Flag("revealed-garden") && !Revealed(48, 15)) return G("ls-a", "Look for something hidden", "In the garden, show hidden names too.", "ls -a", "ls -a",
            "ls lists what is in a folder. Names that start with a dot are hidden, and ls -a shows them.", x: 48, y: 21);
        if (!Flag("forkDone"))
        {
            var f = mobs.FirstOrDefault(m => m.kind == "fork" && m.parent) ?? NearestMob("fork"); bool there = Pwd == "/home/you/.trash";
            return G("forklings", there ? "Stop the forkling and every copy it makes" : "Follow the hidden path to .trash",
                there ? "Each label shows a PID and its parent's PID (PPID). Read them before you choose." : "Walk north along the dotted path.",
                there && f != null ? "kill " + f.pid : null, "kill", there ? "A process can fork copies of itself. While the parent runs, it keeps forking." : null,
                x: there && f != null ? TileOf(f.pos).x : 48, y: there && f != null ? TileOf(f.pos).y : 13);
        }
        if (!Has("chmod")) return G("get-chmod", "Open the box the forklings left", "It's at the top of .trash. Walk to it and press E.", null, null, null, x: 45, y: 4);
        if (!Flag("bridge-x")) return G("bridge", "Make the bridge script executable", "Go west to the river and stand next to the stone bridge.sh.", "chmod +x bridge.sh", "chmod +x",
            "A script only runs if it is marked executable. chmod +x adds that mark.", x: 26, y: 6);
        if (!Flag("bridge")) return G("run-bridge", "Run the bridge script", "Making it executable doesn't run it. Run it by its path.", "./bridge.sh", "./",
            "bash looks for a bare name only in PATH. ./ means: the file right here.", x: 26, y: 6);
        if (!Flag("cron-met")) return G("cron", "Meet cron, the owl", "Cross the bridge into /etc, the town, and press E next to the owl.", null, null, null, x: 12, y: 6);
        if (!Has("grep")) return G("get-grep", "Open the box in town", "It's in the south-east of /etc. Walk to it and press E.", null, null, null, x: 17, y: 15);
        if (!Flag("vaultKnown")) return G("grep-vault", "Find the way to the vault", "Go south into the marsh, /var/log, and search every log file there for the word vault.", "grep vault *", "grep",
            "grep finds the lines that contain a word, in the files you name. * means every file here.", x: 11, y: 23);
        if (!Flag("boss") && mapName != "vault") return G("enter-vault", "Enter the Unit Vault", "Change into the directory the log named (from anywhere).", "cd /etc/systemd/system", "cd",
            "cd changes the folder you are in. /etc/systemd/system is where admins keep their own service files.", x: 4, y: 3);
        if (!Has("systemctl")) return G("get-systemctl", "Open the box in the entry hall", "It's to your right. Walk to it and press E.", null, null,
            "In the vault every door is a service: a program that runs in the background.", "vault", 23, 34);
        if (!Flag("unit:hall")) return G("hall", "Open the first gate", "The gate is hall.service. Starting a unit needs root.", "sudo systemctl start hall", "systemctl change",
            "systemctl starts and stops services, with sudo. systemctl status shows whether one is running.", "vault", 19, 32);
        if (!Flag("unit:lift.socket") && !Flag("unit:lift")) return G("socket", "Get across the pit", "Start the listener, not the lift. Read lift.socket.", "sudo systemctl start lift.socket", "systemctl change",
            "A socket unit listens. When something knocks, systemd starts the matching service by itself.", "vault", 19, 28);
        if (!Flag("unit:lift")) return G("plate", "Knock on the port", "Step on the glowing plate. The lift starts by itself.", null, null, null, "vault", 23, 29);
        if (!Flag("unit:bridge")) return G("east-gate", "Open the east gate", "The east gate is bridge.service. Read it: it needs power, and starts it too.", "sudo systemctl start bridge", "systemctl change",
            "A unit can require another one. Starting it starts what it requires.", "vault", 30, 17);
        if (!Has("journalctl")) return G("get-journalctl", "Open the box in the east room", "Walk through the east gate to the box and press E.", null, null, null, "vault", 34, 14);
        if (!Flag("got:lamp.conf"))
            return Flag("journal-lamp")
                ? G("lamp-conf", "Bring back the lamp's missing file", "Pick up lamp.conf, the scroll in the east room.", null, null, null, "vault", 35, 21)
                : G("lamp-log", "Find out why the north gate won't open", "The north gate is lamp.service, and it failed. Read its log.", "journalctl -u lamp", "journalctl -u",
                    "When a service fails, its log says why. journalctl -u shows one service's log.", "vault", 19, 13);
        if (!Flag("unit:lamp")) return G("lamp", "Start the lamp again", "The file is back. Start the unit again.", "sudo systemctl restart lamp", "systemctl change", null, "vault", 19, 13);
        if (!Flag("journal-hungd")) return G("hungd-log", "Find out why hungd is stuck", "Go through the north gate to the big room. Read hungd's log.", "journalctl -u hungd", "journalctl -u",
            "hungd is a service that keeps failing. Its log says why.", "vault", 19, 8);
        if (!Has("ss")) return G("wall", "Find out what holds hungd's port", "The log says Address already in use, but not by whom. Read the wall in the antechamber.", "cat wall.txt", "cat", null, "vault", 16, 10);
        if (!Flag("ss-impostor") && !Flag("impostor-dead")) return G("port", "Find what holds port 8080", "List the listening sockets and the processes behind them, as root.", "sudo ss -ltnp", "ss",
            "ss -ltnp: listening TCP sockets, numeric ports, and the process holding each.", "vault", 19, 6);
        if (!Flag("impostor-dead"))
            return Flag("term-caught")
                ? G("impostor", "PID 31337 caught TERM", "TERM is a request, and it caught it. Which signal can't be caught? (Your ability book, B, has it.)", null, null, null, "vault", 28, 5)
                : G("impostor", "Stop the process on hungd's port", "ss named it: PID 31337.", "kill 31337", "kill", null, "vault", 28, 5);
        if (!Flag("boss")) return G("hungd", "Start hungd again", "The port is free. Start the unit again.", "sudo systemctl restart hungd", "systemctl change", null, "vault", 19, 3);
        if (!Flag("inc1-fixed")) return new Goal { id = "incident1", title = "INCIDENT: exit.service has failed", where = "No steps this time. Find out why and fix it. (H asks a question, but won't give the answer.)", map = "vault", incident = true };
        if (!Flag("hydra-gone"))
        {
            const string B = "bazaar";
            if (mapName != B) return Has("rpm")
                ? G("back-bazaar", "Go back to the Package Bazaar", "It's /usr.", "cd /usr", "cd", null, "overworld")
                : G("enter-bazaar", "Visit the Package Bazaar", "hungd said it's open now. It's /usr (from anywhere).", "cd /usr", "cd",
                    "/usr holds what packages install: programs in /usr/bin, their files in /usr/share, libraries in /usr/lib64.", "overworld");
            if (!Has("rpm")) return G("clerk", "Meet the clerk", "Walk to Manifest, the ledger in the plaza, and press E.", null, null,
                "A package is a bundle of files plus a label: its name, version and what it needs.", B, 25, 42);
            if (!Flag("rpmq")) return G("rpm-q", "Open the market gate", "Next to the gate, ask whether bash is installed.", "rpm -q bash", "rpm -q",
                "rpm -q asks the RPM database whether a package is installed, and which version.", B, 21, 39);
            if (!Flag("rpmqf")) return G("rpm-qf", "Find out whose crate this is", "The crate is stamped /usr/bin/lantern. Ask which package owns that file.", "rpm -qf /usr/bin/lantern", "rpm -qf",
                "rpm -qf names the package a file belongs to.", B, 16, 36);
            if (!Has("dnf")) return G("get-dnf", "Open the package at the lantern stall", "It's at the west end of the street. Walk to it and press E.", null, null, null, B, 8, 32);
            if (!Flag("searched-ferry")) return G("search", "Find a way across the canal", "Go to the canal, east of the street, and search the packages for a ferry.", "dnf search ferry", "dnf search",
                "dnf search looks for a word in package names and summaries.", B, 28, 33);
            if (!Flag("pkg:ferry")) return G("ferry", "Install the ferry", "Install it, as root, and watch what else it brings.", "sudo dnf install ferry", "dnf install",
                "When a package needs others, dnf installs those too: it resolves the dependencies.", B, 29, 33);
            if (!Flag("fog-gone"))
                return Flag("history-seen")
                    ? G("undo", "Lift the fog", "Transaction 1 installed fogmaker. Take that one transaction back.", "sudo dnf history undo 1", "dnf history undo",
                        "dnf history undo reverts one transaction: what it installed is removed.", B, 37, 27)
                    : G("history", "Find out where the fog came from", "Cross the canal on the ferry, then list every install and removal.", "dnf history", "dnf history",
                        "dnf remembers every change it makes, each with an ID.", B, 37, 28);
            if (!Flag("provided-unlock")) return G("provides", "Find the key to the north gate", "The gate opens for whoever has /usr/bin/unlock. Which package provides it?", "dnf provides /usr/bin/unlock", "dnf provides",
                "dnf provides names the package that has a file.", B, 36, 18);
            if (!Flag("pkg:keyring")) return G("keyring", "Open the north gate", "Install the package that provides /usr/bin/unlock.", "sudo dnf install keyring", "dnf install", null, B, 36, 17);
            if (!Flag("orphan-seen")) return G("orphans", "See what the heads are", "Go through the north gate. Each head is a library: ask the RPM database about libmoss.", "rpm -q libmoss", "rpm -q",
                "rpm -q shows libmoss is installed, but nothing needs it any more: it's an orphan.", B, 36, 14);
            return G("autoremove", "Remove the orphaned libraries", "They aren't processes, so kill only scatters them. Remove every dependency nothing needs.", "sudo dnf autoremove", "dnf autoremove",
                "dnf autoremove removes every package installed only as a dependency that nothing needs any more.", B, 23, 12);
        }
        if (!Flag("inc2-fixed")) return new Goal { id = "incident2", title = "INCIDENT: lantern.service has failed", where = "The market street went dark. Find out why and fix it. (H asks a question, but won't give the answer.)", map = "bazaar", incident = true };
        if (!Flag("got:mem-cache")) return G("secret", "One secret left, near home", "Go home and show the hidden places there.", mapName != "overworld" || Pwd != "/home/you" ? "cd ~" : "ls -a", mapName != "overworld" || Pwd != "/home/you" ? "cd" : "ls -a", null,
            x: 52, y: 38);
        return G("all-done", "All done for now", "Explore, or press Esc and start a new game on Expert. More regions are coming.", null, null);
    }
    public string GoalHow(Goal g)
    {
        if (!Easy) return g.incident ? g.where : "Stuck? Press H for a hint.";
        if (g.incident || g.cmd == null) return g.where;
        if (ShowsCmd(g)) return g.where + "  Run  " + g.cmd;
        return g.where + "  You've done this before:  " + (Content.Patterns.TryGetValue(g.use, out var p) ? p : g.cmd.Split(' ')[0] + " ...");
    }

    // ---------- the Goal box ----------
    VisualElement goalBox, goalHowRow, edgeArrow; Label goalTitle, goalHow, goalTag; float goalNewUntil; Button goalDo; string lastGoalId; GameObject marker;
    bool guideBuilt;

    void BuildGuide(VisualElement parent)
    {
        goalBox = El("goal", parent); if (Beginner) BuildCoach(parent);
        var head = El("goalhead", goalBox); goalTag = Lbl("GOAL", "goaltag", head); goalTitle = Lbl("", "goaltitle", head);
        goalHowRow = El("goalhowrow", goalBox); goalHow = Lbl("", "goalhow", goalHowRow);
        goalDo = Btn("Show me", () => { var g = CurrentGoal(); if (ShowsCmd(g)) ShowMeBuilder(g.cmd); }, "btn-small goaldo", goalHowRow);
        goalDo.tooltip = "Opens the command builder with this command chosen for you, this once.";
        edgeArrow = El("edgearrow", hudLayer); edgeArrow.pickingMode = PickingMode.Ignore; edgeArrow.style.backgroundImage = new StyleBackground(Arrow(0));
        marker = new GameObject("GoalMarker"); BuildMarker();
        guideBuilt = true;
    }

    public void FillPrompt(string text)
    {
        if (screen != "play") return;
        promptFocusFrame = Time.frameCount; PromptFocusable(true); prompt.Focus(); promptFocused = true;
        prompt.SetValueWithoutNotify(text);
        // the key that opened the prompt (Space) can still deliver its character to the field a frame later: drop it
        void Settle() { if (prompt.value != text && prompt.value.Trim() == text.Trim()) prompt.SetValueWithoutNotify(text); PromptFocusable(true); prompt.Focus(); prompt.SelectRange(text.Length, text.Length); }
        prompt.schedule.Execute(Settle); prompt.schedule.Execute(Settle).ExecuteLater(80);
    }

    void UpdateGuide()
    {
        if (!guideBuilt) return;
        if (Beginner) { goalBox.style.display = DisplayStyle.None; marker.SetActive(false); edgeArrow.style.display = DisplayStyle.None; goalId = "lvl" + Lvl + "." + LvlStep; if (Quest) QTick(); else CoachTick(); return; }
        A1Tick();
        bool inPlay = screen is "play" or "dialog" or "ring";
        var g = CurrentGoal();
        goalBox.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None;
        goalTitle.text = g.title;
        goalHow.text = GoalHow(g);
        var verb = g.cmd == null ? null : g.cmd.StartsWith("sudo ") ? g.cmd.Split(' ')[1] : g.cmd.StartsWith("./") ? "chmod" : g.cmd.Split(' ')[0];
        goalDo.style.display = Easy && ShowsCmd(g) && Has(verb) ? DisplayStyle.Flex : DisplayStyle.None;
        // a new goal: a sound, a line in the console, and the box's tag says NEW for a moment (a toast would cover the map)
        // a goal reached during a dialog is announced when play resumes; the goal is marked seen before a question
        // can open, so closing the question doesn't count the same goal twice
        if (lastGoalId != null && lastGoalId != g.id && screen == "play") { lastGoalId = g.id; synth.Play("ok"); Say("Done! Next: " + g.title, "ok"); goalNewUntil = Time.unscaledTime + 3f; goalsDone++; MaybeCheck(); }
        if (screen == "play" || lastGoalId == null) lastGoalId = g.id;
        goalId = g.id;
        bool fresh = Time.unscaledTime < goalNewUntil; goalTag.text = g.incident ? "INCIDENT" : fresh ? "NEW" : "GOAL"; goalBox.EnableInClassList("goalnew", fresh);
        // the marker on the map, or an arrow at the edge of the screen
        bool show = inPlay && Easy && g.hasTarget && g.map == mapName && !g.incident;
        var ground = W3(TileCenter(g.target)); var wp = ground + new Vector3(0, 1.55f + (Motion > 0 ? Mathf.Sin(Time.time * 4f) * .12f : 0f), 0);
        marker.SetActive(show); edgeArrow.style.display = DisplayStyle.None;
        if (!show) return;
        marker.transform.position = ground; markerVis.localPosition = new Vector3(0, wp.y, 0);
        if (Motion > 0) markerVis.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
        var vp = cam.WorldToViewportPoint(wp);
        // the marker hidden under the Goal box: an arrow just below the box, pointing up at it
        var gb = goalBox.worldBound; var rb0 = root.worldBound;
        float mx = vp.x * rb0.width, my = (1 - vp.y) * rb0.height;
        if (vp.x >= 0.02f && vp.x <= 0.98f && vp.y <= 0.98f && mx > gb.xMin && mx < gb.xMax && my < gb.yMax + 6)
        {
            edgeArrow.style.display = DisplayStyle.Flex; edgeArrow.style.left = mx - 22; edgeArrow.style.top = gb.yMax + 4;
            edgeArrow.style.rotate = new Rotate(new Angle(0, AngleUnit.Degree)); return;
        }
        if (vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f)
        {
            var c = new Vector2(.5f, .5f); var d = new Vector2(vp.x, vp.y) - c; if (d.sqrMagnitude < 1e-6f) return;
            float k = Mathf.Min(.42f / Mathf.Max(Mathf.Abs(d.x), 1e-4f), .40f / Mathf.Max(Mathf.Abs(d.y), 1e-4f)); var e = c + d * k;
            var rb = root.worldBound; edgeArrow.style.display = DisplayStyle.Flex;
            edgeArrow.style.left = rb.width * e.x - 22; edgeArrow.style.top = rb.height * (1 - e.y) - 22;
            edgeArrow.style.rotate = new Rotate(new Angle(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, AngleUnit.Degree));
        }
    }
    string goalId = "";

    // ---------- tap or click the world ----------
    // Click a runaway: its kill command goes in the prompt. Click a place: walk there. Click an object: walk next to it.
    void HandleWorldPointer()
    {
        if (screen != "play" || cam == null) return;
        Vector2? press = null;
        if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) press = Mouse.current.position.ReadValue();
        else if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) press = Touchscreen.current.primaryTouch.position.ReadValue();
        if (press == null) return;
        var sp = press.Value;
        // ignore presses on the interface (buttons, the console, the Goal box, the pad)
        var panelPos = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(sp.x, Screen.height - sp.y));
        var picked = root.panel.Pick(panelPos);
        if (picked != null && picked != root && picked.pickingMode == PickingMode.Position && !(picked == hudLayer || picked == labelsLayer)) return;
        var ray = cam.ScreenPointToRay(new Vector3(sp.x, sp.y, 0));
        Vector2 OnPlane(float h) { float k = Mathf.Abs(ray.direction.y) < 1e-4f ? 0 : (h - ray.origin.y) / ray.direction.y; var q = ray.origin + ray.direction * k; return new Vector2(q.x, q.z); }
        var w = OnPlane(0); var wm = OnPlane(.45f); // the ground, and the height of a process's body
        var m = mobs.Where(x => !x.hidden && x.kind != "impostor-hidden").OrderBy(x => Vector2.Distance(x.pos + new Vector2(0, .25f), wm)).FirstOrDefault();
        if (m != null && Vector2.Distance(m.pos + new Vector2(0, .25f), wm) < .9f && Has("kill"))
        {
            OpenBuilder("kill", null, m.pid); // you still pick the form; its PID is offered first
            return;
        }
        var t = TileOf(w);
        // tap a thing you can use: walk next to it and use it; tap the ground: walk there
        var th = things.FirstOrDefault(x => !x.hidden && x.t == t && Usable.Contains(x.kind));
        if (th != null) { if (Mathf.Abs(th.t.x - TileOf(hero + new Vector2(0, .2f)).x) + Mathf.Abs(th.t.y - TileOf(hero + new Vector2(0, .2f)).y) <= 1) { pendingFace = th.t; FacePending(); Act(); } else if (WalkTo(t.x, t.y)) { stepWalk = false; pendingAct = true; } return; }
        if (!SolidCell(t.x, t.y) && WalkTo(t.x, t.y)) { stepWalk = false; pendingAct = false; }
    }
    Vector2Int? pendingFace;
    void FacePending()
    {
        if (pendingFace == null || walking) return;
        var d = pendingFace.Value - TileOf(hero + new Vector2(0, .2f)); pendingFace = null;
        facing = d.y < 0 ? 0 : d.y > 0 ? 1 : d.x < 0 ? 2 : 3; PlaceHero();
        if (pendingAct) { pendingAct = false; if (screen == "play") Act(); }
    }

    // ---------- welcome and lessons ----------
    void Welcome()
    {
        if (Beginner) { if (Quest) QWelcome(); else BWelcome(); return; }
        if (InsideLinux)
        {
            DialogLines("Welcome to Userland", new[]
            {
                "You are a brand-new process: a program that just started on a Linux computer. The computer is drawn as a map. This is home.",
                "Here you'll learn who can use a file. Every file has a lock plate: who owns it, and who can read, change or run it.",
                "The Goal box at the top says what to do next. Move with the arrows or WASD (one press, one step), or tap where you want to go. Walk up to something and press E, or tap it.",
            });
            return;
        }
        DialogLines("Welcome to Userland", new[]
        {
            "You are a brand-new process: a program that has just started running on a Linux computer. The computer is drawn as a map, and every folder is a place you can walk to.",
            "In Linux, people get things done with commands. Here, every command you find is a tool, and each tool opens a new part of the map. You have none yet.",
            "Your goal: find nine commands, reach the Unit Vault and get the stuck service, hungd, running again, then fix the next failure on your own. Then the Package Bazaar opens.",
            "Here at home you'll learn to:\n• " + string.Join("\n• ", Content.Objectives[0].lines),
            "The Goal box at the top says what to do next. The first time you need a command it shows the whole command; after that, only its form, so you remember it yourself.\nMove with the arrow keys or WASD (one press, one step), or click where you want to go. Things you can use show E when you stand next to them. You never have to type: E opens a card where you build the command from choices. Runaways can't hurt you on Easy.",
        });
    }

    // A command you just found: what it is, what it does, how to use it here. Then the Goal box takes over.
    void Lesson(string ability)
    {
        var a = Content.Abilities.FirstOrDefault(x => x.name == ability);
        var pages = new List<string> { Content.Clean(Content.Pickups[ability]) };
        if (Content.Lessons.TryGetValue(ability, out var more)) pages.Add(Content.Clean(more));
        DialogLines("New command: " + ability, pages.ToArray(), () => { if (Easy) { var g = CurrentGoal(); if (ShowsCmd(g) && g.cmd.Contains(ability)) Say("Tip: the first time, the Goal box has a \"Show me\" button.", ""); } });
    }

    // ---------- region cards: what you'll learn here ----------
    void RegionCard(int n)
    {
        var (region, lines) = Content.Objectives[n];
        Dialog(region + ": what you'll learn", "• " + string.Join("\n• ", lines) + (n == 1 ? "\n\nAt the end, a unit fails and nobody tells you how to fix it." : n == 2 ? "\n\nAt the end, another service fails: fix it on your own." : ""));
    }

    // ---------- incidents: a unit fails, and the Goal box gives no steps ----------
    void IncidentSetup1() { SetFlag("inc1"); SetFlag("inc1:port=" + (8400 + rng.Next(10, 90))); SetFlag("inc1:pid=" + rng.Next(2100, 4900)); }
    void StartIncident1()
    {
        if (!Flag("inc1")) IncidentSetup1();
        if (mapName == "vault" && !Flag("inc1-stray-dead") && !mobs.Any(m => m.kind == "stray")) { var m = AddMob("stray", "stray", new Vector2(13.5f, -4.9f)); if (m != null) { m.pid = IncPid; m.hidden = !Flag("inc1-seen"); m.speed = .9f; } }
        synth.Play("error"); SaveGame();
        DialogLines("Incident", new[] { "exit.service, the vault's way out, has failed.", "No steps in the Goal box this time. Find out why it failed and fix it, with what you've learned. Your ability book (B) has every form." });
    }
    void IncidentSetup2() { SetFlag("inc2"); SetFlag("wicks-removed"); AddTx("remove lantern-wicks"); }
    void StartIncident2()
    {
        if (!Flag("inc2")) IncidentSetup2();
        Redraw(); synth.Play("error"); SaveGame();
        DialogLines("Incident", new[] { "The market street went dark: lantern.service has failed.", "No steps this time. Find out why it failed and fix it on your own." });
    }

    // ---------- mistakes: a why card that waits for you, then the same idea comes back as a check ----------
    int goalsDone; Content.Check checkNow; List<string> checkOrder = new(); public List<string> cardTexts = new(); string checkMissKey;
    public void Miss(string key)
    {
        if (!Content.Misses.TryGetValue(key, out var m)) return;
        if (Flag("miss:" + key)) { Say("Why: " + Content.Clean(m.why), "err"); return; }
        SetFlag("miss:" + key); SetFlag("due:" + key + "=" + goalsDone);
        Dialog("Why that didn't work", Content.Clean(m.what + "\n" + m.why));
        SaveGame();
    }
    // After a later goal is done, a missed idea comes back as a question (at most twice).
    void MaybeCheck()
    {
        if (screen != "play" || checkNow != null) return;
        var due = S.flags.FirstOrDefault(f => f.StartsWith("due:") && int.TryParse(f.Split('=')[1], out var at) && goalsDone > at);
        if (due == null) return;
        var key = due.Substring(4).Split('=')[0];
        if (Content.Misses.TryGetValue(key, out var m) && Content.Checks.TryGetValue(m.check, out var c)) { checkMissKey = key; ShowCheck(c, "A second try", null); }
        else S.flags.Remove(due);
    }
    void ShowCheck(Content.Check c, string heading, VisualElement into)
    {
        checkNow = c; int rot = (goalsDone + c.id.Length) % c.options.Length; checkOrder = c.options.Skip(rot).Concat(c.options.Take(rot)).ToList();
        var box = into ?? Card("check");
        if (into == null) { Lbl(heading, "h2", box); Lbl("Earlier you made a mistake about this. What's the right call?", "small", box); }
        else Lbl(heading, "h3", box);
        Lbl(c.q, "p", box);
        if (c.block != null) Lbl(c.block, "p mono block", box);
        var result = Lbl("", "p", box); result.style.display = DisplayStyle.None;
        var row = El("btns stack", box); row.style.flexDirection = FlexDirection.Column;
        var opts = new List<Button>();
        for (int i = 0; i < checkOrder.Count; i++) { int k = i; opts.Add(Btn(checkOrder[k], () => Answer(k, result, opts, into == null), "mono", row)); }
        checkResult = result; checkButtons = opts; checkInCard = into == null;
        if (into == null) FocusFirst();
    }
    Label checkResult; List<Button> checkButtons; bool checkInCard;
    public void AnswerCheck(int right) // tests: 0 = pick the right answer, 1 = a wrong one
    {
        if (checkNow == null) return;
        int idx = checkOrder.IndexOf(right == 0 ? checkNow.options[0] : checkNow.options[1]);
        Answer(idx, checkResult, checkButtons, checkInCard);
        if (screen == "check") Resume();
    }
    void Answer(int k, Label result, List<Button> opts, bool card)
    {
        var c = checkNow; if (c == null) return;
        var pick = checkOrder[k]; int oi = System.Array.IndexOf(c.options, pick); bool right = oi == 0;
        result.style.display = DisplayStyle.Flex;
        result.text = right ? "Right. " + Content.Clean(c.why) : "Not quite: " + c.wrongWhy[oi] + "\nRight: " + c.options[0] + ". " + Content.Clean(c.why);
        result.EnableInClassList("good", right); result.EnableInClassList("bad", !right);
        cardTexts.Add(result.text);
        for (int i = 0; i < opts.Count; i++) { opts[i].SetEnabled(false); opts[i].AddToClassList("answered"); opts[i].EnableInClassList("rightopt", checkOrder[i] == c.options[0]); opts[i].EnableInClassList("pickedopt", i == k); } // answered: still readable, the right one marked
        synth.Play(right ? "ok" : "error");
        var due = checkMissKey == null ? null : S.flags.FirstOrDefault(f => f.StartsWith("due:" + checkMissKey + "="));
        if (checkMissKey != null)
        {
            if (due != null) S.flags.Remove(due);
            if (right) SetFlag("fixed:" + checkMissKey);
            else if (!Flag("retry:" + checkMissKey)) { SetFlag("retry:" + checkMissKey); SetFlag("due:" + checkMissKey + "=" + goalsDone); }
        }
        else if (!right) SetFlag("missq:" + c.id);
        SetFlag("asked:" + c.id);
        checkNow = null; checkMissKey = null; SaveGame();
        if (card) { var row = El("btns", screenWrap.Q<ScrollView>()?.contentContainer ?? screenWrap); Btn("Back to the game", Resume, "btn-primary", row); FocusFirst(); }
    }

    // ---------- the teaching end card: win, loss or quit ----------
    void Recap(VisualElement c, int region)
    {
        if (Beginner) { BRecap(c); Lbl(Content.NextGame, "p", c); return; }
        var can = Content.CanNow.Where(x => Flag("used:" + x.key)).Select(x => x.line).ToList();
        Lbl("You can now…", "h3", c);
        if (can.Count == 0 && InsideLinux) Lbl("• say that every file has an owner, a group and a lock plate. Next time: read the README stone.", "p", c);
        else if (can.Count == 0) Lbl("• say what a process is: a running program with a number, its PID. Next time: " + Content.Objectives[0].lines[0], "p", c);
        foreach (var l in can.Skip(Mathf.Max(0, can.Count - 3))) Lbl("• " + l, "p", c);
        var misses = S.flags.Where(f => f.StartsWith("miss:")).Select(f => f.Substring(5)).Where(Content.Misses.ContainsKey).ToList();
        var missedQs = S.flags.Where(f => f.StartsWith("missq:")).Select(f => f.Substring(6)).Where(Content.Checks.ContainsKey).ToList();
        Lbl(misses.Count + missedQs.Count == 0 ? "No mistakes yet" : "What you missed, and the right way", "h3", c);
        foreach (var k in misses) { var m = Content.Misses[k]; Lbl("• " + m.what + (Flag("fixed:" + k) ? " (you got it right on the second try)" : ""), "p", c); Lbl("   Right: " + m.right + ". " + Content.Clean(m.why), "p mono", c); }
        foreach (var q in missedQs) { var ch = Content.Checks[q]; Lbl("• " + ch.q, "p", c); Lbl("   Right: " + ch.options[0] + ". " + Content.Clean(ch.why), "p mono", c); }
        var sheet = Content.Abilities.Where(a => Has(a.id)).Select(a => a.syntax).ToList();
        if (sheet.Count > 0) { Lbl("Cheat sheet", "h3", c); Lbl(string.Join("\n", sheet), "p mono block", c); }
        Lbl("Go deeper", "h3", c);
        if (InsideLinux) Lbl("ls -l shows a file's plate · man chmod · man 7 path_resolution · the RHEL 10 docs at docs.redhat.com", "p", c); else
        Lbl((region == 2 ? "man rpm · man dnf · " : "man kill · man systemctl · man journalctl · man ss · ") + "the RHEL 10 docs at docs.redhat.com", "p", c);
        Lbl(Content.NextGame, "p", c);
    }
    public void ShowRecap(string why)
    {
        var c = Card("recap"); int region = mapName == "bazaar" ? 2 : 1;
        Lbl(why == "loss" ? "Out of memory" : "Before you go", "h2", c);
        Lbl(why == "loss" ? "Your memory ran out, and the kernel's OOM killer picked you. You'll start again at this area's entrance, with full memory. Here's what you have so far." : "Your game is saved. Here's what you take with you.", "p", c);
        Recap(c, region);
        var b = El("btns", c);
        if (why == "loss") Btn("Try again", Resume, "btn-primary", b); else Btn("Go to the title screen", ShowTitle, "btn-primary", b);
        FocusFirst();
    }
}
