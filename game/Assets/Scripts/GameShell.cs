// The command line: every command the hero can type, what it prints, and how it changes the world.
// Commands only act on the game's own world; nothing here runs on your computer.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class Game
{
    static readonly string[] VaultUnits = { "hall.service", "lift.socket", "lift.service", "power.service", "bridge.service", "lamp.service", "hungd.service" };
    IEnumerable<string> UnitsHere() => mapName == "vault" ? (Flag("inc1") ? VaultUnits.Append("exit.service") : VaultUnits) : mapName == "bazaar" ? new[] { "lantern.service" } : new string[0];

    int errs; bool asRoot; List<string> capture; bool sudoNoted;

    public void RunCommand(string line, bool fromAct)
    {
        line = (line ?? "").Trim(); if (line.Length == 0) return;
        if (screen != "play" && screen != "ring" && screen != "talk") return; // talk: the pop-up terminal of area 1
        if (screen == "ring") CloseRing();
        Say("$ " + line, "cmd"); synth.Play("blip");
        if (!fromAct) { history.Remove(line); history.Add(line); histPos = history.Count; }
        var pipe = line.Split('|');
        if (pipe.Length > 2) { Err("Userland's shell takes one pipe: COMMAND | grep WORD"); return; }
        if (pipe.Length == 2)
        {
            var right = Words(pipe[1]);
            if (right.Length == 0 || right[0] != "grep") { Err("After a pipe, Userland's shell knows grep: COMMAND | grep WORD"); return; }
            if (!Has("grep")) { Err("You haven't found grep yet. Keep exploring."); return; }
            capture = new List<string>();
            try { Exec(Words(pipe[0])); } finally { var got = capture; capture = null; GrepLines(right, got); }
            return;
        }
        Exec(Words(line));
    }
    static string[] Words(string s) => s.Trim().Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries);

    void Exec(string[] a)
    {
        if (a.Length == 0) { Err("bash: syntax error near unexpected token `|'"); return; }
        asRoot = false;
        if (Beginner)
        {
            var bc = a[0];
            if (bc.Contains('/')) { Err("bash: " + bc + ": No such file or directory"); return; }
            if (BExec(a)) return;
            if (!BCommands.Contains(bc)) { Err(Content.AbilityById(bc) != null || bc == "sudo" ? bc + " is a real Linux command. You'll meet it in a later level." : "bash: " + bc + ": command not found"); return; }
            switch (bc) { case "help": Help(); return; case "pwd": Say(Pwd, "ok"); return; case "clear": consoleLines.Clear(); RedrawConsole(); return; case "cat": Cat(a); return; case "ls": Ls(a); return; case "cd": Cd(a); return; }
        }
        if (a[0] == "sudo")
        {
            if (a.Length < 2) { Err("usage: sudo COMMAND"); return; }
            a = a.Skip(1).ToArray(); asRoot = true;
            if (!sudoNoted) { sudoNoted = true; Say("(sudo: running as root. A real sudo asks for your own password first.)", ""); }
        }
        var cmd = a[0];
        if (cmd.StartsWith("./") || cmd.StartsWith("/") && cmd.EndsWith(".sh")) { RunScript(cmd); return; }
        if (cmd.EndsWith(".sh")) { Err("bash: " + cmd + ": command not found"); if (FilesHere().Any(f => f.name == cmd)) Miss("dotslash"); return; }
        if ((cmd == "sh" || cmd == "bash") && a.Length > 1 && a[1].EndsWith(".sh")) { Say("On a real machine that runs it too: " + cmd + " reads the script itself, so it needs no execute bit. Here the bridge answers only to ./bridge.sh, which does.", ""); return; }
        bool isAbility = Content.AbilityById(cmd) != null;
        if (isAbility && !Has(cmd)) { Err("You haven't found " + cmd + " yet. Keep exploring."); return; }
        if (!isAbility && !Content.Builtins.Contains(cmd)) { Err((asRoot ? "sudo: " : "bash: ") + cmd + ": command not found"); return; }
        int e0 = errs;
        switch (cmd)
        {
            case "help": Help(); break;
            case "sudo": Err("sudo: sudo once is enough"); break;
            case "pwd": Say(Pwd, "ok"); break;
            case "clear": consoleLines.Clear(); RedrawConsole(); break;
            case "cat": Cat(a); break;
            case "ls": Ls(a); break;
            case "kill": Kill(a); break;
            case "chmod": Chmod(a); break;
            case "cd": Cd(a); break;
            case "grep": Grep(a); break;
            case "systemctl": Systemctl(a); break;
            case "journalctl": Journalctl(a); break;
            case "ss": Ss(a); break;
            case "rpm": Rpm(a); break;
            case "dnf": Dnf(a); break;
        }
        if (errs == e0) { var k = UseKey(a); if (k != null && !Flag("used:" + k)) { SetFlag("used:" + k); if (k == "kill -9" || k == "kill group") SetFlag("used:kill"); } }
    }

    // Which command form a successful command used: the Goal box shows only the form once you've used it.
    static string UseKey(string[] a)
    {
        string v(int i) => a.Length > i ? a[i] : "";
        switch (a[0])
        {
            case "cat": return a.Length > 1 ? "cat" : null;
            case "ls": return a.Skip(1).Any(x => x.StartsWith("-") && x.Contains('a')) ? "ls -a" : null;
            case "kill": return a.Any(x => x == "--") || a.Skip(2).Any(x => x.StartsWith("-") && x.Length > 1 && char.IsDigit(x[1])) ? "kill group" : a.Any(x => x is "-9" or "-KILL" or "-SIGKILL") ? "kill -9" : "kill";
            case "chmod": return v(1).Contains('x') ? "chmod +x" : null;
            case "grep": return "grep";
            case "cd": return "cd";
            case "systemctl": return v(1) == "status" ? "systemctl status" : v(1) is "start" or "stop" or "restart" ? "systemctl change" : null;
            case "journalctl": return a.Contains("-u") ? "journalctl -u" : null;
            case "ss": return "ss";
            case "rpm": return v(1) == "-qf" ? "rpm -qf" : v(1) is "-q" or "-qi" ? "rpm -q" : null;
            case "dnf": return v(1) == "history" ? (v(2) == "undo" ? "dnf history undo" : "dnf history") : v(1) is "search" or "install" or "provides" or "autoremove" ? "dnf " + v(1) : null;
        }
        return null;
    }

    void Err(string s) { errs++; Say(s, "err"); synth.Play("error"); }
    // A changing command run without sudo: say what a real system says, and teach it once.
    bool NotRoot(string msg, string missKey) { if (asRoot) return false; Err(msg); Miss(missKey); return true; }

    void Help()
    {
        if (Beginner) { Say("Commands in these levels: " + string.Join(", ", BCommands), ""); return; }
        var parts = new List<string> { "help, pwd, clear, sudo COMMAND" };
        foreach (var ab in Content.Abilities) if (Has(ab.id)) parts.Add(ab.syntax);
        Dialog("help", "Commands you have:\n" + string.Join("\n", parts) + "\n\nE uses what's in front of you. Q lists the command forms you know. B opens your ability book. H gives a hint.");
    }

    IEnumerable<Thing> FilesHere() => things.Where(t => !t.hidden && (t.kind is "stone" or "sign" or "log") && InZone(t.t, zone));

    string FileText(Thing t)
    {
        if (Beginner && BFiles.TryGetValue(t.name, out var bf)) return bf;
        if (t.kind == "log") return Content.LogLines[t.index];
        if (t.name == "bridge.sh" && Flag("bridge-x")) return Content.Clean(Content.Files["bridge.sh+x"]);
        return Content.Files.TryGetValue(t.name, out var s) ? Content.Clean(s) : "";
    }

    // A path as cd reads it: ~, relative or absolute.
    string Resolve(string raw)
    {
        string path;
        if (raw == "~" || raw == "~/" || raw == "$HOME") path = "/home/you";
        else if (raw.StartsWith("~/")) path = "/home/you/" + raw.Substring(2);
        else if (raw == "..") path = Pwd.LastIndexOf('/') > 0 ? Pwd.Substring(0, Pwd.LastIndexOf('/')) : "/";
        else if (raw == ".") path = Pwd;
        else if (raw.StartsWith("/")) path = raw;
        else path = (Pwd == "/" ? "" : Pwd) + "/" + raw;
        path = path.Replace("/./", "/").TrimEnd('/'); return path == "" ? "/" : path;
    }

    // Files you can name: one here by name, one anywhere on this map by its path, and a few files that aren't drawn.
    (string name, string text, Thing thing) FindFile(string raw)
    {
        if (!raw.Contains('/')) { var t = FilesHere().FirstOrDefault(f => f.name == raw); return t == null ? (null, null, null) : (t.name, FileText(t), t); }
        var path = Resolve(raw); int k = path.LastIndexOf('/'); var dir = k <= 0 ? "/" : path.Substring(0, k); var name = path.Substring(k + 1);
        var z = Content.Zones.FirstOrDefault(q => q.map == mapName && q.path == dir);
        if (z != null) { var t = things.FirstOrDefault(f => !f.hidden && (f.kind is "stone" or "sign" or "log") && f.name == name && InZone(f.t, z)); if (t != null) return (t.name, FileText(t), t); }
        if (path == "/etc/lamp.conf" && Flag("got:lamp.conf")) return ("lamp.conf", Content.Files["lamp.conf"], null);
        if (path == "/usr/share/lantern/wicks.conf" && Installed("lantern-wicks")) return ("wicks.conf", "# /usr/share/lantern/wicks.conf\nwicks=12\nflame=steady\n", null);
        if (mapName == "vault" && dir == "/etc/systemd/system" && UnitState(name) != null)
            return (name, name == "bridge.service" ? Content.Clean(Content.Files["bridge.service"]) : name == "lift.socket" ? Content.Clean(Content.Files["lift.socket"]) : "[Unit]\nDescription=" + UnitDesc(name) + "\n\n[Service]\nExecStart=/usr/bin/" + name.Split('.')[0] + "\n\n[Install]\nWantedBy=multi-user.target", null);
        return (null, null, null);
    }

    void Cat(string[] a)
    {
        if (a.Length < 2) { Err("cat: give it a file name. Try ls to see what's here."); return; }
        var name = a[1]; var f = FindFile(name);
        if (f.name == null) { Err("cat: " + name + ": No such file or directory"); return; }
        if (Beginner) { if (BLocked(f.name)) { Err("cat: " + f.name + ": Permission denied"); return; } Say(f.text, ""); SetFlag("read:" + f.name); return; }
        var t = f.thing;
        if (capture != null) { Say(f.text, ""); if (t != null && t.kind == "log" && t.index == Content.VaultLogIndex) FoundVault(); return; }
        if (t != null && t.kind == "log") { Say(f.text, ""); if (t.index == Content.VaultLogIndex) FoundVault(); return; }
        if (f.name == "README") SetFlag("read:README");
        Dialog(f.name, f.text, t == null || t.kind == "sign" && t.name.Contains('.') && !t.name.EndsWith(".txt"));
        if (f.name == "wall.txt" && !Has("ss")) { Learn("ss"); synth.Play("pickup"); Lesson("ss"); SaveGame(); }
    }

    void FoundVault()
    {
        if (Flag("vaultKnown")) return;
        SetFlag("vaultKnown"); RefreshThings(); synth.Play("ok");
        Say("You know the way to /etc/systemd/system now.", "ok");
    }

    void Ls(string[] a)
    {
        bool all = a.Skip(1).Any(x => x.StartsWith("-") && x.Contains('a'));
        var names = new List<string>();
        foreach (var t in FilesHere()) names.Add(t.name);
        if (mapName == "vault" && Pwd == "/etc/systemd/system") names.AddRange(UnitsHere().Where(u => u != "lift.service"));
        foreach (var z in Content.Zones)
        {
            if (z.path == Pwd || !z.path.StartsWith(Pwd + "/")) continue;
            if (Beginner && !LevelDirs.Contains(z.path)) continue;
            var rest = z.path.Substring(Pwd.Length + 1); if (rest.Contains('/')) continue;
            if (rest.StartsWith(".") && !all) continue; names.Add(rest + "/");
        }
        if (all) names.InsertRange(0, new[] { "./", "../" });
        // into a pipe, ls prints one name per line (as GNU ls does when its output isn't a terminal)
        if (capture != null) foreach (var n in names.Distinct()) Say(n, "");
        else Say(names.Count == 0 ? "(nothing here)" : string.Join("  ", names.Distinct()), "");
        labelsUntil = Time.time + 8f;
        if (all) RevealHidden();
    }

    void RevealHidden()
    {
        // every hidden path that touches this directory appears
        var seeds = new List<Vector2Int>();
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) if (grid[x, y] == 'h' && InZone(new Vector2Int(x, y), zone)) seeds.Add(new Vector2Int(x, y));
        var seen = new HashSet<Vector2Int>(seeds); var q = new Queue<Vector2Int>(seeds);
        while (q.Count > 0) { var c = q.Dequeue(); foreach (var d in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right }) { var n = c + d; if (n.x < 0 || n.y < 0 || n.x >= W || n.y >= H || seen.Contains(n) || grid[n.x, n.y] != 'h') continue; seen.Add(n); q.Enqueue(n); } }
        bool any = false; foreach (var c in seen) { if (!Revealed(c.x, c.y)) { SetFlag("reveal:" + c.x + "," + c.y); any = true; } }
        if (any) { Redraw(); synth.Play("door"); Say("A hidden path appears: its name starts with a dot.", "ok"); SaveGame(); }
    }

    // kill [-SIGNAL | -s SIGNAL] [--] PID... ; after -- (or a signal) a negative number is a process group.
    void Kill(string[] a)
    {
        string sig = "TERM"; bool sigGiven = false, dashdash = false; var pids = new List<string>(); var groups = new List<string>();
        for (int i = 1; i < a.Length; i++)
        {
            var t = a[i];
            if (!dashdash && t == "--") { dashdash = true; continue; }
            if (!dashdash && t == "-s" && i + 1 < a.Length) { sig = SigName(a[++i]); sigGiven = true; if (sig == null) { Err("bash: kill: " + a[i] + ": invalid signal specification"); return; } continue; }
            if (t.StartsWith("-") && t.Length > 1 && (dashdash || sigGiven))
            {
                if (t.Skip(1).All(char.IsDigit)) { groups.Add(t.Substring(1)); continue; }
                Err("bash: kill: " + t + ": arguments must be process or job IDs"); return;
            }
            if (t.StartsWith("-") && t.Length > 1)
            {
                var name = SigName(t.Substring(1));
                if (name == null) { Err("bash: kill: " + t.Substring(1) + ": invalid signal specification"); if (t.Skip(1).All(char.IsDigit) && mobs.Any(m => m.pid == t.Substring(1))) Miss("kill-group"); return; }
                sig = name; sigGiven = true; continue;
            }
            pids.Add(t);
        }
        if (pids.Count == 0 && groups.Count == 0) { Err("kill: usage: kill [-s SIGNAL | -SIGNAL] PID ...   (which process? give its PID)"); Miss("kill-nopid"); return; }
        foreach (var g in groups)
        {
            var members = mobs.Where(m => !m.hidden && m.pgid == g && Vector2.Distance(m.pos, hero) < 16f).ToList();
            if (members.Count == 0) { Err("bash: kill: (-" + g + ") - No such process"); continue; }
            Say("Signalling process group " + g + ": " + members.Count + (members.Count == 1 ? " process." : " processes."), "ok");
            foreach (var m in members) Signal(m, sig, true);
        }
        foreach (var pid in pids)
        {
            var m = mobs.FirstOrDefault(x => x.pid == pid && !x.hidden);
            if (m == null || Vector2.Distance(m.pos, hero) > 14f) { Err("bash: kill: (" + pid + ") - No such process"); continue; }
            Signal(m, sig, false);
        }
    }
    static string SigName(string s) { s = s.ToUpperInvariant(); if (s.StartsWith("SIG")) s = s.Substring(3); return s switch { "9" or "KILL" => "KILL", "15" or "TERM" => "TERM", _ => null }; }

    void Chmod(string[] a)
    {
        if (a.Length < 3) { Err("chmod: missing operand. Try chmod +x FILE"); return; }
        var mode = a[1]; var name = a[2];
        var f = FindFile(name); var t = f.thing;
        if (f.name == null) { Err("chmod: cannot access '" + name + "': No such file or directory"); return; }
        bool x = mode is "+x" or "u+x" or "a+x" or "ugo+x" or "755" or "0755" or "700" or "750" or "775";
        if (!x) { Say("chmod " + mode + ": the mode changed, but the file still isn't executable. Executable needs x: +x", ""); return; }
        if (t == null || t.name != "bridge.sh") { Say(f.name + " is now executable, but it isn't a program. Nothing happens.", ""); return; }
        if (Flag("bridge-x")) { Say("bridge.sh is already executable: -rwxr-xr-x", ""); return; }
        SetFlag("bridge-x"); synth.Play("ok");
        Say("bridge.sh is executable now: -rwxr-xr-x. Making it executable doesn't run it. Run it by its path: ./bridge.sh", "ok"); SaveGame();
    }

    void RunScript(string cmd)
    {
        var raw = cmd.StartsWith("./") ? cmd.Substring(2) : cmd;
        var f = FindFile(cmd.StartsWith("./") ? raw : cmd);
        if (f.name == null) { Err("bash: " + cmd + ": No such file or directory"); return; }
        if (f.name != "bridge.sh") { Err("bash: " + cmd + ": Permission denied"); return; }
        if (!Flag("bridge-x")) { Err("bash: " + cmd + ": Permission denied"); Miss("denied"); return; }
        if (!Flag("used:./")) SetFlag("used:./");
        if (Flag("bridge")) { Say("bridge.sh: the bridge is already across.", ""); return; }
        SetFlag("bridge"); Redraw(); synth.Play("door");
        Say("bridge.sh: extending the bridge... done. It reaches across the river.", "ok"); SaveGame();
    }

    void Cd(string[] a)
    {
        var raw = a.Length < 2 ? "~" : a[1]; var path = Resolve(raw);
        if (Beginner) { if (!LevelDirs.Contains(path)) { Err("bash: cd: " + raw + ": No such file or directory" + (path.StartsWith("/") && !path.StartsWith(HomeDir) ? " here. These levels stay inside /home/you." : "")); return; } if (path == Pwd) { Say("You're already in " + path + ".", ""); return; } Travel(path); return; }
        if (path == "/etc/systemd") path = "/etc/systemd/system";
        if (!Arrivals.ContainsKey(path)) { Err("cd: " + raw + ": No such directory here"); return; }
        bool known = S.visited.Contains(path) || (path == "/etc/systemd/system" && Flag("vaultKnown")) || (path == "/usr" && Flag("inc1-fixed"));
        if (!known) { Err("cd: " + raw + ": you haven't found the way there yet"); return; }
        if (path == Pwd) { Say("You're already in " + path + ".", ""); return; }
        Travel(path);
        Say(Pwd, "ok");
    }

    // grep [-i] [-r] PATTERN [FILE...]: lines from files here, or from what came through the pipe.
    void Grep(string[] a)
    {
        var opts = a.Skip(1).Where(x => x.StartsWith("-")).ToList(); var rest = a.Skip(1).Where(x => !x.StartsWith("-")).Select(x => x.Trim('"', '\'')).ToList();
        if (rest.Count == 0) { Err("usage: grep [OPTION]... PATTERNS [FILE]..."); return; }
        bool rec = opts.Any(o => o.Contains('r') || o.Contains('R'));
        var word = rest[0]; var names = rest.Skip(1).ToList();
        var files = new List<(string name, string text, Thing t)>();
        if (names.Count == 0 && !rec) { Err("grep: no file named, so grep reads standard input and a real shell would wait here. Name the files: grep " + word + " FILE, or grep " + word + " *"); Miss("grep-nofile"); return; }
        if (rec && (names.Count == 0 || names.All(n => n == "." || Resolve(n) == Pwd))) files.AddRange(FilesHere().Select(t => (t.name, FileText(t), t)));
        else foreach (var n in names)
        {
            if (n == "*") { files.AddRange(FilesHere().Select(t => (t.name, FileText(t), t))); continue; }
            if (n.EndsWith("*")) { var pre = n.TrimEnd('*'); files.AddRange(FilesHere().Where(t => t.name.StartsWith(pre)).Select(t => (t.name, FileText(t), t))); continue; }
            var f = FindFile(n); if (f.name == null) { Err("grep: " + n + ": No such file or directory"); continue; } files.Add(f);
        }
        bool prefix = files.Count > 1 || rec; int hits = 0;
        foreach (var f in files)
            foreach (var l in f.text.Split('\n'))
                if (l.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hits++; Say((prefix ? f.name + ":" : "") + l, "ok");
                    if (f.t != null) { f.t.lit = true; f.t.litUntil = Time.time + 25f; if (f.t.kind == "log" && f.t.index == Content.VaultLogIndex) FoundVault(); }
                }
        RefreshThings();
        if (hits == 0) Say("(no lines match \"" + word + "\")", ""); else labelsUntil = Time.time + 8f;
    }
    void GrepLines(string[] g, List<string> lines)
    {
        var word = g.Skip(1).Where(x => !x.StartsWith("-")).Select(x => x.Trim('"', '\'')).FirstOrDefault();
        if (word == null) { Err("usage: COMMAND | grep WORD"); return; }
        int hits = 0; foreach (var l in lines) if (l.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0) { Say(l, "ok"); hits++; }
        if (hits == 0) Say("(no lines match \"" + word + "\")", "");
        if (!Flag("used:grep")) SetFlag("used:grep");
    }

    // ---------- systemd units: the vault's gates, the vault's exit, the market's lantern ----------
    string UnitName(string s) { if (s == null) return null; if (!s.Contains('.')) s += ".service"; return s; }
    string UnitState(string u) => u switch
    {
        "hall.service" when mapName == "vault" => Flag("unit:hall") ? "active (running)" : "inactive (dead)",
        "lift.socket" when mapName == "vault" => Flag("unit:lift.socket") ? "active (listening)" : "inactive (dead)",
        "lift.service" when mapName == "vault" => Flag("unit:lift") ? "active (running)" : "inactive (dead)",
        "power.service" when mapName == "vault" => Flag("unit:power") ? "active (running)" : "inactive (dead)",
        "bridge.service" when mapName == "vault" => Flag("unit:bridge") ? "active (running)" : "inactive (dead)",
        "lamp.service" when mapName == "vault" => Flag("unit:lamp") ? "active (running)" : "failed (Result: exit-code)",
        "hungd.service" when mapName == "vault" => Flag("boss") ? "active (running)" : "activating (auto-restart) (Result: exit-code)",
        "exit.service" when mapName == "vault" && Flag("inc1") => Flag("inc1-fixed") ? "active (running)" : "failed (Result: exit-code)",
        "lantern.service" when mapName == "bazaar" => Flag("inc2") && !Flag("inc2-fixed") ? "failed (Result: exit-code)" : "active (running)",
        _ => null,
    };
    string IncPort => FlagValue("inc1:port", "8443");
    string IncPid => FlagValue("inc1:pid", "4242");
    string FlagValue(string key, string def) { var f = S.flags.FirstOrDefault(x => x.StartsWith(key + "=")); return f == null ? def : f.Substring(key.Length + 1); }

    // The unit's journal: what journalctl -u prints, and the last lines systemctl status shows.
    List<(string text, string cls)> JournalLines(string u)
    {
        var L = new List<(string, string)>(); void J(string t, string c = "") => L.Add(("Dec 16 " + t, c));
        switch (u)
        {
            case "lamp.service":
                if (Flag("unit:lamp")) { J("08:31:02 lamp[640]: started, brightness=high"); break; }
                J("08:14:15 lamp[612]: cannot read /etc/lamp.conf: No such file or directory", "err"); J("08:14:15 systemd[1]: lamp.service: Failed with result 'exit-code'.", "err"); break;
            case "hungd.service":
                if (Flag("boss")) { J("08:40:12 hungd[733]: listening on port 8080"); J("08:40:12 systemd[1]: Started hungd.service - hungd, the vault's old daemon."); break; }
                J("08:19:45 hungd[700]: bind to port 8080 failed: Address already in use", "err"); J("08:19:45 systemd[1]: hungd.service: Main process exited, code=exited, status=1/FAILURE", "err");
                J("08:19:50 systemd[1]: hungd.service: Scheduled restart job, restart counter is at 7."); break;
            case "exit.service":
                if (Flag("inc1-fixed")) { J("08:44:30 exit[820]: listening on port " + IncPort); break; }
                J("08:41:07 exit[812]: bind to port " + IncPort + " failed: Address already in use", "err"); J("08:41:07 systemd[1]: exit.service: Failed with result 'exit-code'.", "err"); break;
            case "lantern.service":
                if (!Flag("inc2") || Flag("inc2-fixed")) { J("09:02:10 lantern[903]: wicks lit, flame steady"); break; }
                J("09:00:41 lantern[903]: cannot open /usr/share/lantern/wicks.conf: No such file or directory", "err"); J("09:00:41 systemd[1]: lantern.service: Failed with result 'exit-code'.", "err"); break;
            default:
                if (UnitState(u) != null && UnitState(u).StartsWith("active")) J("08:30:00 systemd[1]: Started " + u + " - " + UnitDesc(u) + ".");
                break;
        }
        return L;
    }
    // Seeing a unit's log lines (from status or journalctl) counts as knowing why it failed.
    void SawLog(string u)
    {
        switch (u)
        {
            case "lamp.service": if (!Flag("unit:lamp")) SetFlag("journal-lamp"); break;
            case "hungd.service": if (!Flag("boss")) SetFlag("journal-hungd"); break;
            case "exit.service": if (Flag("inc1")) SetFlag("inc1-log"); break;
            case "lantern.service": if (Flag("inc2")) SetFlag("inc2-log"); break;
        }
    }

    void Systemctl(string[] a)
    {
        if (a.Length < 2) { Err("usage: systemctl status UNIT  ·  sudo systemctl start|stop|restart UNIT"); return; }
        var verb = a[1]; var u = UnitName(a.Length > 2 ? a[2] : null);
        if (verb is "list-units" or "list") { var us = UnitsHere().ToList(); if (us.Count == 0) { Say("0 loaded units listed (none in this part of the world).", ""); return; } Say("UNIT".PadRight(16) + "ACTIVE", ""); foreach (var x in us) Say(x.PadRight(16) + UnitState(x), ""); return; }
        if (u == null) { Err("systemctl " + verb + ": which unit? For example: systemctl " + verb + " hall"); return; }
        if (UnitState(u) == null) { Err("Unit " + u + " could not be found."); return; }
        switch (verb)
        {
            case "status": Status(u); break;
            case "start": case "restart":
                if (NotRoot("Failed to " + verb + " " + u + ": Access denied", "sudo-unit")) return;
                StartUnit(u, verb == "restart"); break;
            case "stop":
                if (NotRoot("Failed to stop " + u + ": Access denied", "sudo-unit")) return;
                if (u is "hungd.service" or "exit.service" or "lantern.service" or "lamp.service") { Say(UnitState(u).StartsWith("active") ? "Better not: the world needs " + u + " running." : u + " isn't running.", ""); break; }
                var key = UnitKey(u); if (!Flag(key)) { Say(u + " is already stopped.", ""); break; }
                ClearFlag(key); Redraw(); synth.Play("door"); Say("Stopped " + u + ".", ""); break;
            case "enable": Say("enable makes a unit start at boot; it doesn't start it now. In here, start is what opens gates.", ""); break;
            default: Err("Unknown command verb " + verb + ". Try status, or sudo with start, stop or restart."); break;
        }
    }

    // A status block in the shape the real one has: name, Loaded, Active, the process, then the latest log lines.
    void Status(string u)
    {
        var st = UnitState(u); bool vendor = u == "lantern.service"; bool failed = st.StartsWith("failed") || st.StartsWith("activating");
        var cls = st.StartsWith("active") ? "ok" : failed ? "err" : "";
        Say("● " + u + " - " + UnitDesc(u), "");
        Say("     Loaded: loaded (" + (vendor ? "/usr/lib/systemd/system/" : "/etc/systemd/system/") + u + "; enabled; preset: " + (vendor ? "enabled" : "disabled") + ")", "");
        Say("     Active: " + st + (st.StartsWith("inactive") ? "" : " since Wed 2026-12-16 08:4" + (u.Length % 10) + ":07 UTC; 6s ago"), cls);
        var bin = u.Split('.')[0];
        if (u.EndsWith(".socket")) { if (st.StartsWith("active")) Say("     Listen: [::]:9090 (Stream)", ""); }
        else if (failed) Say("    Process: " + (700 + u.Length) + " ExecStart=/usr/bin/" + bin + " (code=exited, status=1/FAILURE)", "err");
        else if (st.StartsWith("active")) Say("   Main PID: " + (640 + u.Length * 3) + " (" + bin + ")", "");
        var log = JournalLines(u); if (log.Count > 0) { Say("", ""); foreach (var (t, c) in log.Skip(Mathf.Max(0, log.Count - 3))) Say(t, c); SawLog(u); }
        if (u == "lamp.service") SetFlag("lamp-failed-seen");
        BuildMap();
    }
    string UnitKey(string u) => u switch { "lift.service" => "unit:lift", _ => "unit:" + u.Replace(".service", "") };
    string UnitDesc(string u) => u switch
    {
        "hall.service" => "Vault hall gate", "lift.socket" => "Lift socket (port 9090)", "lift.service" => "Vault lift", "power.service" => "Vault power",
        "bridge.service" => "Vault bridge", "lamp.service" => "Lamp by the north door", "hungd.service" => "hungd, the vault's old daemon",
        "exit.service" => "The vault's way out", "lantern.service" => "Lights the market street", _ => u,
    };
    bool LogKnown(string u) => u switch { "lamp.service" => Flag("journal-lamp"), "hungd.service" => Flag("journal-hungd"), "exit.service" => Flag("inc1-log"), "lantern.service" => Flag("inc2-log"), _ => true };

    void StartUnit(string u, bool restart)
    {
        string verb = restart ? "Restarted" : "Started";
        bool failNow = u switch { "lamp.service" => !Flag("got:lamp.conf"), "hungd.service" => !Flag("impostor-dead"), "exit.service" => !Flag("inc1-stray-dead") && !Flag("inc1-fixed"), "lantern.service" => Flag("inc2") && !Flag("inc2-fixed") && !Installed("lantern-wicks"), _ => false };
        if (failNow)
        {
            bool blind = !LogKnown(u);
            Err("Job for " + u + " failed because the control process exited with error code.");
            Say("See \"systemctl status " + u + "\" and \"journalctl -xeu " + u + "\" for details.", "");
            if (u == "lamp.service") { SetFlag("lamp-failed-seen"); BuildMap(); }
            if (blind && (u != "lamp.service" || Flag("lamp-failed-seen") && Flag("tried:lamp"))) Miss("log-first");
            if (u == "lamp.service") SetFlag("tried:lamp");
            return;
        }
        switch (u)
        {
            case "hall.service": OpenUnit("unit:hall", verb + " hall.service: the gate opens."); break;
            case "lift.socket": if (Flag("unit:lift.socket")) { Say("lift.socket is already listening on port 9090.", ""); break; } SetFlag("unit:lift.socket"); RefreshThings(); synth.Play("ok"); Say(verb + " lift.socket: listening on port 9090. lift.service will start when traffic arrives.", "ok"); break;
            case "lift.service": if (!Flag("unit:lift")) { SetFlag("unit:lift"); Redraw(); synth.Play("door"); Say(verb + " lift.service by hand. The lift is up. (lift.socket could have started it for you, only when needed.)", "ok"); } else Say("lift.service is already running.", ""); break;
            case "power.service": OpenUnit("unit:power", verb + " power.service: the lamp by the east gate glows."); break;
            case "bridge.service":
                if (!Flag("unit:power")) { SetFlag("unit:power"); Say("Starting power.service (bridge.service Requires= it)... started.", "ok"); }
                OpenUnit("unit:bridge", verb + " bridge.service: the east gate opens."); break;
            case "lamp.service": OpenUnit("unit:lamp", verb + " lamp.service: the lamp lights, and the north gate opens."); break;
            case "hungd.service":
                if (Flag("boss")) { Say("hungd.service is already running.", ""); break; }
                Say(verb + " hungd.service: active (running).", "ok"); CalmBoss(); break;
            case "exit.service":
                if (Flag("inc1-fixed")) { Say("exit.service is already running.", ""); break; }
                SetFlag("inc1-fixed"); SetFlag("used:incident1"); Redraw(); synth.Play("door"); Say(verb + " exit.service: active (running). The way out opens.", "ok"); SaveGame();
                DialogLines("Incident closed", new[] { "exit.service is active (running). You read its log, found what held its port, stopped it, and started the service again, with nobody telling you how.", "That's the whole job: status, log, cause, fix, restart." }, ShowRegionDone);
                break;
            case "lantern.service":
                if (!Flag("inc2") || Flag("inc2-fixed")) { Say("lantern.service is already running.", ""); break; }
                SetFlag("inc2-fixed"); Redraw(); synth.Play("door"); Say(verb + " lantern.service: active (running). The market street lights up.", "ok"); SaveGame();
                DialogLines("Incident closed", new[] { "lantern.service is active (running). Its log named a missing file; you found the package that provides it, put it back, and restarted the service on your own." }, ShowRegionDone);
                break;
        }
    }
    void OpenUnit(string flag, string msg) { if (Flag(flag)) { Say(msg.Split(':')[0].Replace("Started", "").Replace("Restarted", "").Trim() + " is already running.", ""); return; } SetFlag(flag); Redraw(); synth.Play("door"); Say(msg, "ok"); SaveGame(); }

    void Journalctl(string[] a)
    {
        int i = System.Array.IndexOf(a, "-u"); string u = i >= 0 && i + 1 < a.Length ? a[i + 1] : a.Skip(1).FirstOrDefault(x => x.StartsWith("--unit="))?.Substring(7);
        if (u == null) { Say("journalctl on its own prints the whole journal, every unit at once. Try journalctl -u UNIT for one unit.", ""); return; }
        u = UnitName(u);
        if (UnitState(u) == null) { Say("-- No entries --", ""); return; }
        var log = JournalLines(u); if (log.Count == 0) { Say("-- No entries --", ""); return; }
        foreach (var (t, c) in log) Say(t, c);
        SawLog(u);
        if (u == "lamp.service" && !Flag("got:lamp.conf") && capture == null) Say("(The config file is missing. Is it lying around somewhere in the vault?)", "");
    }

    // ss -ltnp: listening TCP sockets here, and (as root) the process holding each.
    void Ss(string[] a)
    {
        var o = string.Concat(a.Skip(1).Where(x => x.StartsWith("-") && !x.StartsWith("--")).Select(x => x.Substring(1)));
        bool l = o.Contains('l'), p = o.Contains('p'), n = o.Contains('n');
        if (!l) { Say("State  Recv-Q Send-Q Local Address:Port  Peer Address:Port Process", ""); Say("(no -l: ss shows connections, and listening sockets are left out. Add -l.)", ""); return; }
        var rows = new List<(string port, string proc, string pid)>();
        if (mapName == "vault")
        {
            if (!Flag("impostor-dead")) rows.Add(("8080", "impostor", "31337")); else if (Flag("boss")) rows.Add(("8080", "hungd", "733"));
            if (Flag("unit:lift.socket")) rows.Add(("9090", "systemd", "1"));
            if (Flag("inc1") && !Flag("inc1-stray-dead")) rows.Add((IncPort, "stray", IncPid)); else if (Flag("inc1-fixed")) rows.Add((IncPort, "exit", "820"));
        }
        if (mapName == "bazaar" && (!Flag("inc2") || Flag("inc2-fixed"))) rows.Add(("80", "lantern", "903"));
        Say("State  Recv-Q Send-Q Local Address:Port  Peer Address:Port " + (p ? "Process" : ""), "");
        foreach (var r in rows)
        {
            var port = n ? r.port : r.port switch { "80" => "http", "8080" => "http-alt", "9090" => "websm", "8443" => "pcsync-https", _ => r.port };
            Say("LISTEN 0      128   0.0.0.0:" + port.PadRight(12) + "0.0.0.0:*   " + (p && asRoot ? "users:((\"" + r.proc + "\",pid=" + r.pid + ",fd=3))" : ""), p && asRoot && (r.proc is "impostor" or "stray") ? "err" : "");
        }
        if (rows.Count == 0) Say("(nothing listens here)", "");
        if (p && !asRoot && rows.Count > 0 && capture == null) { Say("(The Process column is empty: these sockets belong to other users, and only root may see whose they are.)", ""); Miss("ss-nosudo"); }
        if (!p && capture == null) Say("(Add -p to see the process behind each socket.)", "");
        if (p && asRoot && mapName == "vault")
        {
            if (!Flag("impostor-dead") && !Flag("ss-impostor")) { SetFlag("ss-impostor"); foreach (var m in mobs) if (m.kind == "impostor") m.hidden = false; synth.Play("ok"); Say("Port 8080 is held by PID 31337, called impostor. Now you can see it in the room.", "ok"); }
            if (Flag("inc1") && !Flag("inc1-stray-dead") && !Flag("inc1-seen")) { SetFlag("inc1-seen"); foreach (var m in mobs) if (m.kind == "stray") m.hidden = false; synth.Play("ok"); }
        }
    }

    // ---------- completion and the command list ----------
    public string Complete(string text)
    {
        var parts = text.Split(' '); var last = parts[parts.Length - 1];
        int ci = parts.Length > 1 && parts[0] == "sudo" ? 1 : 0;
        IEnumerable<string> pool;
        if (parts.Length == ci + 1) pool = Content.Builtins.Concat(Content.Abilities.Where(x => Has(x.id)).Select(x => x.id));
        else
        {
            var c = parts[ci]; int argn = parts.Length - ci - 1; string p1 = parts.Length > ci + 1 ? parts[ci + 1] : "";
            pool = c switch
            {
                "cat" or "chmod" or "grep" => FilesHere().Select(f => f.name),
                "cd" => S.visited.Concat(Flag("vaultKnown") ? new[] { "/etc/systemd/system" } : new string[0]).Concat(Flag("inc1-fixed") ? new[] { "/usr" } : new string[0]),
                "rpm" => argn == 1 ? new[] { "-q", "-qf", "-qa" } : p1 == "-qf" ? Content.Packages.Select(p => p.file) : Content.Packages.Select(p => p.name),
                "dnf" => argn == 1 ? new[] { "search", "info", "provides", "install", "remove", "history", "autoremove" } : p1 == "history" ? new[] { "undo", "list" } : p1 == "provides" ? Content.Packages.Select(p => p.file) : Content.Packages.Select(p => p.name),
                "kill" => mobs.Where(m => !m.hidden && Vector2.Distance(m.pos, hero) < 14).Select(m => m.pid),
                "systemctl" => argn == 1 ? new[] { "start", "stop", "restart", "status" } : UnitsHere().Select(u => u.Replace(".service", "")),
                "journalctl" => argn == 1 ? new[] { "-u" } : UnitsHere().Select(u => u.Replace(".service", "")),
                "ss" => new[] { "-ltnp" },
                _ => new string[0],
            };
        }
        var m2 = pool.Where(p => p.StartsWith(last)).Distinct().ToList();
        if (m2.Count == 0) return text;
        string common = m2[0]; foreach (var s in m2) { int k = 0; while (k < common.Length && k < s.Length && common[k] == s[k]) k++; common = common.Substring(0, k); }
        if (m2.Count > 1) Say(string.Join("  ", m2), "");
        parts[parts.Length - 1] = m2.Count == 1 ? m2[0] + " " : common;
        return string.Join(" ", parts);
    }

    // The command list: every form you know (not the answer for this spot). Builtins first.
    public List<string> Suggestions()
    {
        var list = new List<string>();
        foreach (var (ab, form) in Content.Forms) if (Has(ab)) list.Add(form);
        list.Add("pwd"); list.Add("help");
        return list;
    }
    static readonly string[] Placeholders = { "FILE", "PID", "PGID", "DIR", "UNIT", "NAME", "PACKAGE", "ID", "WORD", "SCRIPT" };
    public static string PlaceholderIn(string form) { var m = System.Text.RegularExpressions.Regex.Match(form, @"\b(" + string.Join("|", Placeholders) + @")\b"); return m.Success ? m.Value : null; }
    // Everything that could fill the placeholder here: the player still chooses.
    public List<string> Candidates(string form)
    {
        var ph = PlaceholderIn(form); var near = mobs.Where(m => !m.hidden && Vector2.Distance(m.pos, hero) < 14).OrderBy(m => Vector2.Distance(m.pos, hero));
        IEnumerable<string> c = ph switch
        {
            "FILE" => form.StartsWith("rpm") || form.StartsWith("dnf") ? Content.Packages.Select(p => p.file) : FilesHere().Select(f => f.name),
            "SCRIPT" => FilesHere().Where(f => f.name.EndsWith(".sh")).Select(f => f.name),
            "PID" or "PGID" => near.Select(m => m.pid),
            "DIR" => S.visited.Where(v => v != Pwd).Concat(Flag("vaultKnown") ? new[] { "/etc/systemd/system" } : new string[0]).Concat(Flag("inc1-fixed") ? new[] { "/usr" } : new string[0]),
            "UNIT" => UnitsHere().Select(u => u.Replace(".service", "")),
            "NAME" or "PACKAGE" => Content.Packages.Select(p => p.name),
            "ID" => Enumerable.Range(1, Transactions().Count).Select(i => i.ToString()),
            "WORD" => form.StartsWith("grep") ? Content.GrepWords : Content.SearchWords,
            _ => new string[0],
        };
        return c.Distinct().Take(14).ToList();
    }
    public static string Fill(string form, string value) { var ph = PlaceholderIn(form); int k = System.Text.RegularExpressions.Regex.Match(form, @"\b" + ph + @"\b").Index; return form.Substring(0, k) + value + form.Substring(k + ph.Length); }

    // ---------- packages in the Bazaar ----------
    (string name, string ver, string arch, string summary, string file, string dep) Pkg(string n) => Content.Packages.FirstOrDefault(x => x.name == n);
    string Nevra(string n) { var p = Pkg(n); return p.name + "-" + p.ver + "." + p.arch; }
    bool Installed(string n) => n switch
    {
        "bash" or "lantern" => true,
        "lantern-wicks" => !Flag("wicks-removed"),
        "ferry" or "oars" => Flag("pkg:ferry"),
        "keyring" => Flag("pkg:keyring"),
        "fogmaker" => !Flag("fog-gone"),
        "libmoss" or "libfern" or "libreed" => !Flag("hydra-gone"),
        _ => false,
    };
    void SetInstalled(string n, bool on)
    {
        if (n == "lantern-wicks") { if (on) ClearFlag("wicks-removed"); else SetFlag("wicks-removed"); }
        else if (n == "fogmaker") { if (on) ClearFlag("fog-gone"); else SetFlag("fog-gone"); }
        else if (on) SetFlag("pkg:" + n); else ClearFlag("pkg:" + n);
    }
    // transactions: 1 is the old market's fogmaker; every change adds one
    List<string> Transactions()
    {
        var list = new List<string> { "install fogmaker" };
        foreach (var f in S.flags) if (f.StartsWith("tx:")) list.Add(f.Substring(3).Split('|')[1]);
        return list;
    }
    void AddTx(string what) { SetFlag("tx:" + (Transactions().Count + 1).ToString("000") + "|" + what); }

    void Rpm(string[] a)
    {
        var opt = a.Length > 1 ? a[1] : ""; var arg = a.Length > 2 ? a[2] : null;
        if (opt == "-qa") { foreach (var p in Content.Packages) if (Installed(p.name)) Say(Nevra(p.name), ""); return; }
        if (opt == "-qf")
        {
            if (arg == null) { Err("rpm: -qf needs a file, for example: rpm -qf /usr/bin/lantern"); return; }
            var p = Content.Packages.FirstOrDefault(x => x.file == arg);
            if (p.name == null) { Say("file " + arg + " is not owned by any package", ""); return; }
            if (!Installed(p.name)) { Say("error: file " + arg + ": No such file or directory", ""); return; }
            Say(Nevra(p.name), "ok");
            if (p.name == "lantern" && !Flag("rpmqf")) { SetFlag("rpmqf"); synth.Play("ok"); Say("The crate belongs to the lantern package. Over at the lantern stall, west end of the street, the lamps light up.", "ok"); RefreshThings(); SaveGame(); }
            return;
        }
        if (opt == "-q" || opt == "-qi")
        {
            if (arg == null) { Err("rpm: -q needs a package name, for example: rpm -q bash"); return; }
            if (!Installed(arg) || Pkg(arg).name == null) { Say("package " + arg + " is not installed", ""); return; }
            Say(Nevra(arg), "ok");
            if (arg.StartsWith("lib") && !Flag("hydra-gone")) { Say("(installed as a dependency of old-market, which is gone; nothing requires it now)", ""); SetFlag("orphan-seen"); }
            if (arg == "bash" && mapName == "bazaar" && !Flag("rpmq")) { SetFlag("rpmq"); Redraw(); synth.Play("door"); Say("bash is installed. The market gate swings open.", "ok"); SaveGame(); }
            return;
        }
        Err("rpm: try  rpm -q NAME,  rpm -qf FILE  or  rpm -qa");
    }

    const string DnfRoot = "Error: This command has to be run with superuser privileges (under the root user on most systems).";
    void Dnf(string[] a)
    {
        var verb = a.Length > 1 ? a[1] : ""; var args = a.Skip(2).Where(x => !x.StartsWith("-")).ToList();
        if (mapName != "bazaar" && verb != "history") { Say("The repositories are in the Bazaar. cd /usr first.", ""); return; }
        switch (verb)
        {
            case "search":
                if (args.Count == 0) { Err("dnf search: give it a word, for example: dnf search ferry"); return; }
                int hits = 0; foreach (var p in Content.Packages) if (p.name.Contains(args[0]) || p.summary.IndexOf(args[0], System.StringComparison.OrdinalIgnoreCase) >= 0) { Say(p.name + "." + p.arch + " : " + p.summary, "ok"); hits++; }
                if (hits == 0) Say("No matches found.", "");
                if (args[0] == "ferry" && !Flag("searched-ferry")) { SetFlag("searched-ferry"); SaveGame(); }
                return;
            case "info":
                if (args.Count == 0 || Pkg(args[0]).name == null) { Err("Error: No matching packages to list"); return; }
                { var p = Pkg(args[0]); Say("Name         : " + p.name, ""); Say("Version      : " + p.ver, ""); Say("Architecture : " + p.arch, ""); Say("Summary      : " + p.summary, ""); Say(Installed(p.name) ? "Installed" : "Available", "ok"); }
                return;
            case "provides": case "whatprovides":
                if (args.Count == 0) { Err("dnf provides: give it a file, for example: dnf provides /usr/bin/unlock"); return; }
                { var f = args[0]; var p = Content.Packages.FirstOrDefault(x => x.file == f || x.file.EndsWith("/" + f));
                  if (p.name == null) { Say("Error: No matches found.", ""); return; }
                  Say(Nevra(p.name) + " : " + p.summary, "ok"); Say("Matched from:", ""); Say("Filename : " + p.file, "");
                  if (p.name == "keyring" && !Flag("provided-unlock")) { SetFlag("provided-unlock"); SaveGame(); }
                  if (p.name == "lantern-wicks" && Flag("inc2")) SetFlag("inc2-provides"); }
                return;
            case "install":
                if (args.Count == 0) { Err("dnf install: which package?"); return; }
                if (NotRoot(DnfRoot, "sudo-dnf")) return;
                foreach (var n in args)
                {
                    var p = Pkg(n);
                    if (p.name == null) { Err("Error: Unable to find a match: " + n); continue; }
                    if (Installed(n)) { Say("Package " + Nevra(n) + " is already installed.", ""); continue; }
                    if (n.StartsWith("lib")) { Err("Error: Unable to find a match: " + n + " (the old market's libraries aren't in any repository)"); continue; }
                    if (n == "fogmaker") { Say("You'd rather not bring the fog back.", ""); continue; }
                    if (n == "ferry-docs" || n == "oars") { Say("Installed: " + Nevra(n) + ". (It works best with ferry.)", ""); continue; }
                    Say("Dependencies resolved.", ""); Say("Installing:  " + Nevra(n), "");
                    if (p.dep != null) Say("Installing dependencies:  " + Nevra(p.dep), "");
                    Say("Complete!", "ok"); SetInstalled(n, true); AddTx("install " + n); Redraw(); synth.Play("door");
                    if (n == "ferry") Say("The ferry glides into the crossing, oars and all: dnf installed the dependency for you.", "ok");
                    if (n == "keyring") Say("/usr/bin/unlock is here now. The north gate opens.", "ok");
                    if (n == "lantern-wicks") Say("/usr/share/lantern/wicks.conf is back.", "ok");
                    SaveGame();
                }
                return;
            case "remove": case "erase":
                if (args.Count == 0) { Err("dnf remove: which package?"); return; }
                if (NotRoot(DnfRoot, "sudo-dnf")) return;
                foreach (var n in args)
                {
                    if (n is "bash" or "lantern" or "dnf" or "rpm") { Say("Better not: the Bazaar needs " + n + ".", "err"); continue; }
                    if (n.StartsWith("lib") && !Flag("hydra-gone")) { Say("Removing " + n + " by name works too, but there are many. dnf autoremove finds every one at once.", ""); continue; }
                    if (Pkg(n).name != null && Installed(n) && n != "oars" && n != "ferry-docs")
                    {
                        SetInstalled(n, false); AddTx("remove " + n); Say("Removing: " + Nevra(n) + (n == "ferry" ? "\nRemoving unused dependencies: " + Nevra("oars") : "") + "\nComplete!", "ok"); Redraw(); synth.Play("door");
                        if (n == "fogmaker") Say("The fog lifts.", "ok");
                        SaveGame(); continue;
                    }
                    Say("No match for argument: " + n, "");
                }
                return;
            case "history":
                if (args.Count == 0 || args[0] == "list")
                {
                    var tx = Transactions(); Say("ID | Command line           | Date and time    | Action(s) | Altered", "");
                    for (int i = tx.Count - 1; i >= 0; i--)
                    {
                        // an undo transaction shows what it did: an undone install removes, an undone remove installs (as DNF 4 lists it)
                        var what = tx[i]; var done = what; if (what.StartsWith("undo ") && int.TryParse(what.Substring(5), out int u) && u >= 1 && u <= tx.Count) done = tx[u - 1].StartsWith("install") ? "remove" : "install";
                        var act = done.StartsWith("install") ? "Install" : "Removed"; int alt = what == "install ferry" || what == "autoremove" ? (what == "autoremove" ? 3 : 2) : 1;
                        var line = what.StartsWith("undo ") ? "history " + what : what;
                        Say((i + 1).ToString().PadLeft(2) + " | " + line.PadRight(22) + " | 2026-12-" + (10 + Mathf.Min(i, 6)).ToString() + " 0" + Mathf.Min(9, 8 + i / 4) + ":" + (10 + i * 7 % 50).ToString("00") + " | " + act.PadRight(9) + " | " + alt, i == 0 && !Flag("fog-gone") ? "err" : "");
                    }
                    if (mapName == "bazaar" && !Flag("history-seen")) SetFlag("history-seen");
                    return;
                }
                if (args[0] == "rollback") { if (NotRoot(DnfRoot, "sudo-dnf")) return; Say("rollback ID undoes every transaction after ID and keeps ID itself. Here, undo one transaction at a time: sudo dnf history undo ID", ""); return; }
                if (args[0] == "undo")
                {
                    var tx = Transactions(); if (args.Count < 2 || !int.TryParse(args[1], out int id) || id < 1 || id > tx.Count) { Err("dnf history undo: which ID? See dnf history."); return; }
                    if (NotRoot(DnfRoot, "sudo-dnf")) return;
                    var what = tx[id - 1]; var parts = what.Split(' ');
                    if (parts.Length < 2 || (parts[0] != "install" && parts[0] != "remove")) { Say("Transaction " + id + " (" + what + ") can't be undone here. Undo an install or a remove.", ""); return; }
                    var pk = parts[1];
                    if (parts[0] == "install")
                    {
                        if (!Installed(pk)) { Say("Nothing to undo: " + pk + " is not installed any more.", ""); return; }
                        SetInstalled(pk, false); AddTx("undo " + id); Say("Undoing transaction " + id + ": removing " + Nevra(pk) + ". Complete!", "ok");
                        if (pk == "fogmaker") Say("The fog lifts from the fountain square.", "ok");
                    }
                    else
                    {
                        if (pk == "fogmaker") { Say("You'd rather not bring the fog back.", ""); return; }
                        if (Installed(pk)) { Say("Nothing to undo: " + pk + " is installed.", ""); return; }
                        SetInstalled(pk, true); AddTx("undo " + id); Say("Undoing transaction " + id + ": installing " + Nevra(pk) + ". Complete!", "ok");
                    }
                    Redraw(); synth.Play("door"); SaveGame(); return;
                }
                Err("dnf history: try  dnf history  or  sudo dnf history undo ID"); return;
            case "autoremove":
                if (args.Count > 0) { Say("dnf autoremove with a name removes that package and what it pulled in. Try it on its own.", ""); return; }
                if (NotRoot(DnfRoot, "sudo-dnf")) return;
                if (Flag("hydra-gone")) { Say("Nothing to do.", ""); return; }
                Say("Removing unused dependencies:", ""); foreach (var n in Content.OrphanNames) Say("  " + Nevra(n), ""); Say("Complete!", "ok");
                AddTx("autoremove"); HydraGone(); return;
            case "": Err("usage: dnf search|info|provides|install|remove|history|autoremove"); return;
            default: Err("No such command: " + verb + ". Try dnf search, install, provides, remove, history or autoremove."); return;
        }
    }

    void HydraGone()
    {
        SetFlag("hydra-gone"); foreach (var m in mobs.Where(x => x.kind == "orphan").ToList()) { mobs.Remove(m); Destroy(m.go); }
        synth.Play("ok"); synth.Music("home"); S.maxMem++; S.mem = S.maxMem; RefreshThings(); RefreshHud();
        DialogLines("Orphaned libraries", Content.HydraGone, StartIncident2);
        SaveGame();
    }

    // ---------- hints: a question, a nudge, then the answer (the answer fades like the Goal box) ----------
    public (string q, string nudge, string answer) NextHint()
    {
        if (Beginner) return Quest ? QHint() : BHint();
        if (InsideLinux) return A1Hint();
        if (!Has("cat")) return ("What's that glowing thing next to you?", "Walk onto it to pick it up.", "Step right onto the glowing item: that's cat.");
        if (!Flag("read:README")) return ("What does the stone next to you say?", "Stand by it and press E, or type cat.", "cat README");
        if (!Has("kill")) return ("How will you stop runaway processes?", "There's a package in the clearing.", "Open the package east of the README: it holds kill.");
        if (!Flag("garden-clear")) return ("What's in the garden to the north?", "Runaway processes, each with a PID.", "Press Space, add a runaway's PID, press Enter: kill PID");
        if (!Has("ls")) return ("The garden is quiet. What appeared?", "A package, near the top of the garden.", "Open the package at the north end of the garden: ls.");
        if (!Flag("revealed-garden") && !Revealed(48, 15)) return ("How do you see what's hidden?", "Hidden names start with a dot.", "In the garden, type: ls -a");
        if (!Flag("forkDone")) return ("Why do the copies keep coming back?", "Read the labels: each copy has a PPID, its parent's PID.", "Stop the parent first (kill PID of the parent), or the whole group: kill -- -PGID");
        if (!Has("chmod")) return ("What did the forklings leave behind?", "A package in .trash.", "Open the package in .trash: chmod.");
        if (!Flag("bridge-x")) return ("Why won't the bridge script run?", "It isn't executable. Which command changes a file's mode?", "By the river: chmod +x bridge.sh");
        if (!Flag("bridge")) return ("The script is executable. Now what?", "Making it executable doesn't run it. Run it by its path.", "./bridge.sh");
        if (!Flag("cron-met")) return ("Who lives in /etc?", "Someone who wakes on schedule.", "Talk to cron, the owl in town (press E).");
        if (!Has("grep")) return ("How do you search many files at once?", "There's a package in town.", "Open the package in the south-east of /etc: grep.");
        if (!Flag("vaultKnown")) return ("Where does the hatch lead?", "The marsh's logs know. Search them all at once.", "In /var/log: grep vault *");
        if (!Flag("boss") && mapName != "vault") return ("How do you get through the hatch?", "Change into its directory.", "cd /etc/systemd/system");
        if (!Has("systemctl")) return ("How do you open a unit's gate?", "There's a package in the entry hall.", "Open the package in the hall: systemctl.");
        if (!Flag("unit:hall")) return ("Which unit is this gate?", "Read units.txt, or use ls. Changing a unit needs root.", "sudo systemctl start hall");
        if (!Flag("unit:lift")) return ("How do you cross the pit?", "Read lift.socket. Start the socket, not the service.", "sudo systemctl start lift.socket, then step on the port plate.");
        if (!Flag("unit:bridge")) return ("Which unit opens the east gate?", "Read bridge.service. What does it require?", "sudo systemctl start bridge (power starts with it).");
        if (!Has("journalctl")) return ("How do you find out why a unit failed?", "There's a package in the east room.", "Open the package in the east room: journalctl.");
        if (!Flag("got:lamp.conf")) return ("Why did lamp.service fail?", "Read its log.", "journalctl -u lamp, then pick up lamp.conf in the east room.");
        if (!Flag("unit:lamp")) return ("The config is back. Now what?", "Start the unit again.", "sudo systemctl restart lamp");
        if (!Flag("journal-hungd")) return ("Why does hungd keep restarting?", "Every failing unit leaves a log.", "journalctl -u hungd");
        if (!Has("ss")) return ("Something holds port 8080. How do you find out what?", "Read the wall in the antechamber.", "cat wall.txt");
        if (!Flag("ss-impostor") && !Flag("impostor-dead")) return ("Which process holds port 8080?", "List the listening sockets, with their processes. As root.", "sudo ss -ltnp");
        if (!Flag("impostor-dead")) return ("PID 31337 holds the port. How do you stop it?", "If it catches TERM, which signal can't be caught?", "kill -9 31337");
        if (!Flag("boss")) return ("The port is free. What does hungd need?", "Start it again.", "sudo systemctl restart hungd");
        if (!Flag("inc1-fixed")) return ("exit.service failed. What do you look at first?", "Its status and its log name the cause. Then: what holds the port, and what stops it?", null);
        if (mapName != "bazaar" && !Flag("hydra-gone")) return ("hungd mentioned somewhere new. Where?", "The Package Bazaar is in /usr.", "cd /usr");
        if (!Has("rpm")) return ("Who keeps track of the Bazaar's packages?", "The clerk in the plaza.", "Talk to Manifest, the ledger in the plaza (press E).");
        if (!Flag("rpmq")) return ("What does the market gate want to know?", "Read gate.txt. rpm -q asks about one package.", "rpm -q bash");
        if (!Flag("rpmqf")) return ("Whose crate is lying in the street?", "rpm can ask which package owns a file.", "rpm -qf /usr/bin/lantern");
        if (!Has("dnf")) return ("The lantern's owner is known. Now what?", "The lantern stall has a package for you.", "Open the package at the lantern stall, west end of the street.");
        if (!Flag("searched-ferry")) return ("How do you cross the canal?", "Read ferry.txt. Search the packages.", "dnf search ferry");
        if (!Flag("pkg:ferry")) return ("You found a ferry package. Now?", "Install it. dnf brings what it needs. Installing needs root.", "sudo dnf install ferry");
        if (!Flag("fog-gone")) return ("Where did the fog come from?", "Read fountain.txt. Every install is in the history.", "dnf history, then sudo dnf history undo 1");
        if (!Flag("provided-unlock")) return ("Which package has /usr/bin/unlock?", "dnf can tell which package provides a file.", "dnf provides /usr/bin/unlock");
        if (!Flag("pkg:keyring")) return ("You know the package. Now?", "Install it.", "sudo dnf install keyring");
        if (!Flag("hydra-gone")) return ("What are the hydra's heads?", "Read lair.txt. They're libraries nothing needs.", "sudo dnf autoremove");
        if (!Flag("inc2-fixed")) return ("lantern.service failed. What does its log say?", "A file is missing. Which package provides it, and how do you get it back? (dnf history knows who removed it.)", null);
        return ("You cleaned the Bazaar!", "Explore, or find the secret near home.", "In /home/you: ls -a");
    }
}
