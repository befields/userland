// The guide: what to do next and why. One list of goals drives the Goal box at the top, the yellow marker on the
// map (or the arrow at the screen's edge when the target is off screen), the "Type it for me" button, the lessons
// shown when you find a command, and the welcome on a new game. Easy mode (the default) shows the exact command
// for every goal; Expert shows only the goal and leaves the rest to the hint (H).
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public sealed class Goal
{
    public string id, title, how, cmd, why, map = "overworld";
    public Vector2Int target; public bool hasTarget;
}

public sealed partial class Game
{
    public bool Easy => booth || cfg.difficulty != "expert";

    static Goal G(string id, string title, string how, string cmd = null, string why = null, string map = "overworld", int x = -1, int y = -1)
        => new Goal { id = id, title = title, how = how, cmd = cmd, why = why, map = map, target = new Vector2Int(x, y), hasTarget = x >= 0 };

    Mob NearestMob(string kind) => mobs.Where(m => m.kind == kind && !m.hidden).OrderBy(m => Vector2.Distance(m.pos, hero)).FirstOrDefault();

    public Goal CurrentGoal()
    {
        if (!Has("cat")) return G("get-cat", "Pick up your first command", "Walk onto the glowing item just to your right.", null,
            "In Linux you do things by typing commands. Here, every command you find is a tool that opens a new part of the map.", x: 38, y: 39);
        if (!Flag("read:README")) return G("read-readme", "Read the stone", "Stand next to the stone and type  cat README  then press Enter. (E does the same.)", "cat README",
            "cat shows what is inside a file. Files are drawn as stones and scrolls.", x: 34, y: 38);
        if (!Has("kill")) return G("get-kill", "Find a way to stop runaway programs", "Walk to the box in the clearing to the east and press E to open it.", null, null, x: 44, y: 36);
        if (!Flag("garden-clear"))
        {
            var r = NearestMob("runaway");
            return G("clear-garden", "Stop the runaway programs in the garden", "Go north into the garden. Each runaway shows its number, its PID. Type  kill  and that number, click the runaway, or face it and press Space.",
                r != null ? "kill " + r.pid : null, "A running program is a process, and every process has a number, its PID. kill asks a process to stop.",
                x: r != null ? TileOf(r.pos).x : 39, y: r != null ? TileOf(r.pos).y : 28);
        }
        if (!Has("ls")) return G("get-ls", "Open the box that appeared in the garden", "It's at the north end of the garden. Walk to it and press E.", null, null, x: 40, y: 23);
        if (!Flag("revealed-garden") && !Revealed(48, 15)) return G("ls-a", "Look for something hidden", "In the garden, type  ls -a  to show hidden names too.", "ls -a",
            "ls lists what is in a folder. Names that start with a dot are hidden, and ls -a shows them.", x: 48, y: 21);
        if (!Flag("forkDone"))
        {
            var f = NearestMob("fork"); bool there = Pwd == "/home/you/.trash";
            return G("forklings", there ? "Stop the forkling and every copy it makes" : "Follow the hidden path to .trash",
                there ? "Each hit makes copies. Keep going: type  kill  and a PID, click one, or press Space, until none are left." : "Walk north along the dotted path.",
                there && f != null ? "kill " + f.pid : null, there ? "A process that keeps starting copies of itself is a fork bomb. Stop every copy." : null,
                x: there && f != null ? TileOf(f.pos).x : 48, y: there && f != null ? TileOf(f.pos).y : 13);
        }
        if (!Has("chmod")) return G("get-chmod", "Open the box the forklings left", "It's at the top of .trash. Walk to it and press E.", null, null, x: 45, y: 4);
        if (!Flag("bridge")) return G("bridge", "Cross the river", "Go west to the river. Next to the stone bridge.sh, type  chmod +x bridge.sh", "chmod +x bridge.sh",
            "A script only runs if it is marked executable. chmod +x adds that mark.", x: 26, y: 6);
        if (!Flag("cron-met")) return G("cron", "Meet cron, the owl", "Cross the bridge into /etc, the town, and press E next to the owl.", null, null, x: 12, y: 6);
        if (!Has("grep")) return G("get-grep", "Open the box in town", "It's in the south-east of /etc. Walk to it and press E.", null, null, x: 17, y: 15);
        if (!Flag("vaultKnown")) return G("grep-vault", "Find the way to the vault", "Go south into the marsh, /var/log, and type  grep vault  to search the logs.", "grep vault",
            "grep finds the lines that contain a word. Logs are full of lines; grep finds the one you need.", x: 11, y: 23);
        if (!Flag("boss") && mapName != "vault") return G("enter-vault", "Enter the Unit Vault", "Type  cd /etc/systemd/system  to go there (from anywhere).", "cd /etc/systemd/system",
            "cd changes the folder you are in. /etc/systemd/system is where admins keep their own service files.", x: 4, y: 3);
        if (!Has("systemctl")) return G("get-systemctl", "Open the box in the entry hall", "It's to your right. Walk to it and press E.", null,
            "In the vault every door is a service: a program that runs in the background.", "vault", 23, 34);
        if (!Flag("unit:hall")) return G("hall", "Open the first gate", "Each gate is a service. Type  systemctl start hall", "systemctl start hall",
            "systemctl starts and stops services. systemctl status shows whether one is running.", "vault", 19, 32);
        if (!Flag("unit:lift.socket")) return G("socket", "Get across the pit", "Start the listener, not the lift:  systemctl start lift.socket", "systemctl start lift.socket",
            "A socket unit listens. When something knocks, systemd starts the matching service by itself.", "vault", 19, 28);
        if (!Flag("unit:lift")) return G("plate", "Knock on the port", "Step on the glowing plate. The lift starts by itself.", null, null, "vault", 23, 29);
        if (!Flag("unit:bridge")) return G("east-gate", "Open the east gate", "Type  systemctl start bridge  (it needs power, and starts it too).", "systemctl start bridge",
            "A unit can require another one. Starting it starts what it requires.", "vault", 30, 17);
        if (!Has("journalctl")) return G("get-journalctl", "Open the box in the east room", "Walk through the east gate to the box and press E.", null, null, "vault", 34, 14);
        if (!Flag("got:lamp.conf"))
            return Flag("journal-lamp")
                ? G("lamp-conf", "Bring back the lamp's missing file", "Pick up lamp.conf, the scroll in the east room.", null, null, "vault", 35, 21)
                : G("lamp-log", "Find out why the north gate won't open", "The north gate is lamp.service. Read its log:  journalctl -u lamp", "journalctl -u lamp",
                    "When a service fails, its log says why. journalctl -u shows one service's log.", "vault", 19, 13);
        if (!Flag("unit:lamp")) return G("lamp", "Start the lamp again", "The file is back. Type  systemctl restart lamp", "systemctl restart lamp", null, "vault", 19, 13);
        if (!Flag("journal-hungd")) return G("hungd-log", "Find out why hungd is stuck", "Go through the north gate to the big room. Read hungd's log:  journalctl -u hungd", "journalctl -u hungd",
            "hungd is a service that keeps failing. Its log says something else holds its port.", "vault", 19, 8);
        if (!Flag("impostor-dead")) return G("impostor", "Stop the impostor on hungd's port", "It ignores a polite stop. Force it:  kill -9 31337", "kill -9 31337",
            "kill asks a process to stop. kill -9 makes the system end it, even if it ignores the request.", "vault", 28, 5);
        if (!Flag("boss")) return G("hungd", "Start hungd again", "The port is free. Type  systemctl restart hungd", "systemctl restart hungd", null, "vault", 19, 3);
        if (!Flag("hydra-gone"))
        {
            const string B = "bazaar";
            if (mapName != B) return Has("rpm")
                ? G("back-bazaar", "Go back to the Package Bazaar", "Type  cd /usr", "cd /usr", null, "overworld")
                : G("enter-bazaar", "Visit the Package Bazaar", "hungd said it's open now. Type  cd /usr  (from anywhere).", "cd /usr",
                    "/usr holds what packages install: programs in /usr/bin, their files in /usr/share, libraries in /usr/lib64.", "overworld");
            if (!Has("rpm")) return G("clerk", "Meet the clerk", "Walk to Manifest, the ledger in the plaza, and press E.", null,
                "A package is a bundle of files plus a label: its name, version and what it needs.", B, 25, 42);
            if (!Flag("rpmq")) return G("rpm-q", "Open the market gate", "Next to the gate, type  rpm -q bash", "rpm -q bash",
                "rpm -q asks the RPM database whether a package is installed, and which version.", B, 21, 39);
            if (!Flag("rpmqf")) return G("rpm-qf", "Find out whose crate this is", "Walk to the crate in the street and type  rpm -qf /usr/bin/lantern", "rpm -qf /usr/bin/lantern",
                "rpm -qf names the package a file belongs to.", B, 16, 36);
            if (!Has("dnf")) return G("get-dnf", "Open the package at the lantern stall", "It's at the west end of the street. Walk to it and press E.", null, null, B, 8, 32);
            if (!Flag("searched-ferry")) return G("search", "Find a way across the canal", "Go to the canal, east of the street, and type  dnf search ferry", "dnf search ferry",
                "dnf search looks for a word in package names and summaries.", B, 28, 33);
            if (!Flag("pkg:ferry")) return G("ferry", "Install the ferry", "Type  dnf install ferry  and watch what else it brings.", "dnf install ferry",
                "When a package needs others, dnf installs those too: it resolves the dependencies.", B, 29, 33);
            if (!Flag("fog-gone"))
                return Flag("history-seen")
                    ? G("undo", "Lift the fog", "Transaction 1 installed fogmaker. Take it back:  dnf history undo 1", "dnf history undo 1",
                        "dnf history undo reverts one transaction: what it installed is removed.", B, 37, 27)
                    : G("history", "Find out where the fog came from", "Cross the canal on the ferry, then type  dnf history  to list every install.", "dnf history",
                        "dnf remembers every change it makes, each with an ID.", B, 37, 28);
            if (!Flag("provided-unlock")) return G("provides", "Find the key to the north gate", "The gate opens for whoever has /usr/bin/unlock. Type  dnf provides /usr/bin/unlock", "dnf provides /usr/bin/unlock",
                "dnf provides names the package that has a file.", B, 36, 18);
            if (!Flag("pkg:keyring")) return G("keyring", "Open the north gate", "Type  dnf install keyring", "dnf install keyring", null, B, 36, 17);
            if (!Flag("orphan-seen")) return G("orphans", "See what the heads are", "Go through the north gate. Each head is a library. Type  rpm -q libmoss", "rpm -q libmoss",
                "rpm -q shows libmoss is installed, but nothing needs it any more: it's an orphan.", B, 36, 14);
            return G("autoremove", "Remove the orphaned libraries", "They aren't processes, so kill only splits them. Type  dnf autoremove", "dnf autoremove",
                "dnf autoremove removes every package installed only as a dependency that nothing needs any more.", B, 23, 12);
        }
        if (!Flag("got:mem-cache")) return G("secret", "One secret left, near home", "Go home with  cd ~  and type  ls -a  to find a hidden place.", mapName != "overworld" || Pwd != "/home/you" ? "cd ~" : "ls -a", null,
            x: 52, y: 38);
        return G("all-done", "All done for now", "Explore, or press Esc and start a new game on Expert. More regions are coming.", null, null);
    }

    // ---------- the Goal box ----------
    VisualElement goalBox, goalHowRow, edgeArrow; Label goalTitle, goalHow, goalTag; float goalNewUntil; Button goalDo; string lastGoalId; GameObject marker;
    bool guideBuilt;

    void BuildGuide(VisualElement parent)
    {
        goalBox = El("goal", parent);
        var head = El("goalhead", goalBox); goalTag = Lbl("GOAL", "goaltag", head); goalTitle = Lbl("", "goaltitle", head);
        goalHowRow = El("goalhowrow", goalBox); goalHow = Lbl("", "goalhow", goalHowRow);
        goalDo = Btn("Type it for me", () => { var g = CurrentGoal(); if (g.cmd != null) FillPrompt(g.cmd); }, "btn-small goaldo", goalHowRow);
        goalDo.tooltip = "Puts the command in the prompt. Press Enter to run it.";
        edgeArrow = El("edgearrow", hudLayer); edgeArrow.pickingMode = PickingMode.Ignore; edgeArrow.style.backgroundImage = new StyleBackground(Arrow(0));
        marker = new GameObject("GoalMarker"); BuildMarker();
        guideBuilt = true;
    }

    public void FillPrompt(string text)
    {
        if (screen != "play") return;
        promptFocusFrame = Time.frameCount; prompt.Focus(); promptFocused = true;
        prompt.SetValueWithoutNotify(text);
        prompt.schedule.Execute(() => { prompt.Focus(); prompt.SelectRange(text.Length, text.Length); });
    }

    void UpdateGuide()
    {
        if (!guideBuilt) return;
        bool inPlay = screen is "play" or "dialog" or "ring";
        var g = CurrentGoal();
        goalBox.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None;
        goalTitle.text = g.title;
        goalHow.text = Easy ? g.how : "Stuck? Press H for a hint.";
        goalDo.style.display = Easy && g.cmd != null && Has(g.cmd.Split(' ')[0]) ? DisplayStyle.Flex : DisplayStyle.None;
        // a new goal: a sound, a line in the console, and the box's tag says NEW for a moment (a toast would cover the map)
        if (lastGoalId != null && lastGoalId != g.id && screen == "play") { synth.Play("ok"); Say("Done! Next: " + g.title, "ok"); goalNewUntil = Time.unscaledTime + 3f; }
        if (screen == "play" || lastGoalId == null) lastGoalId = g.id; // a goal reached during a dialog is announced when play resumes
        goalId = g.id;
        bool fresh = Time.unscaledTime < goalNewUntil; goalTag.text = fresh ? "NEW" : "GOAL"; goalBox.EnableInClassList("goalnew", fresh);
        // the marker on the map, or an arrow at the edge of the screen
        bool show = inPlay && Easy && g.hasTarget && g.map == mapName;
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
            FillPrompt(m.kind == "impostor" ? "kill -9 " + m.pid : "kill " + m.pid);
            if (Easy && !Flag("tip-click-kill")) { SetFlag("tip-click-kill"); Say("Clicking a process puts its kill command in the prompt. Press Enter to run it.", "ok"); }
            return;
        }
        var t = TileOf(w);
        if (!SolidCell(t.x, t.y)) WalkTo(t.x, t.y); // next to a solid object, facing it
    }
    Vector2Int? pendingFace;
    void FacePending()
    {
        if (pendingFace == null || walking) return;
        var d = pendingFace.Value - TileOf(hero + new Vector2(0, .2f)); pendingFace = null;
        facing = d.y < 0 ? 0 : d.y > 0 ? 1 : d.x < 0 ? 2 : 3; PlaceHero();
    }

    // ---------- welcome and lessons ----------
    void Welcome()
    {
        DialogLines("Welcome to Userland", new[]
        {
            "You are a brand-new process: a program that has just started running on a Linux computer. The computer is drawn as a map, and every folder is a place you can walk to.",
            "In Linux, people get things done by typing commands. Here, every command you find is a tool, and each tool opens a new part of the map. You have none yet.",
            "Your first goal: find eight commands, reach the Unit Vault and get the stuck service, hungd, running again. Then the Package Bazaar opens.\nThe Goal box at the top always says what to do next, and the yellow arrow points the way.",
            "Move with the arrow keys or WASD, or click where you want to go. Press E to use what is in front of you. Press Enter to type a command.\nRunaway programs can't hurt you on Easy. Settings has Expert if you want a challenge.",
        });
    }

    // A command you just found: what it is, what it does, how to use it here. Then the Goal box takes over.
    void Lesson(string ability)
    {
        var a = Content.Abilities.FirstOrDefault(x => x.name == ability);
        var pages = new List<string> { Content.Clean(Content.Pickups[ability]) };
        if (Content.Lessons.TryGetValue(ability, out var more)) pages.Add(Content.Clean(more));
        DialogLines("New command: " + ability, pages.ToArray(), () => { if (Easy) { var g = CurrentGoal(); if (g.cmd != null && g.cmd.StartsWith(ability)) Say("Tip: the Goal box has a \"Type it for me\" button.", ""); } });
    }
}
