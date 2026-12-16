// The command line: every command the hero can type, what it prints, and how it changes the world.
// Commands only act on the game's own world; nothing here runs on your computer.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public sealed partial class Game
{
    static readonly string[] VaultUnits = { "hall.service", "lift.socket", "lift.service", "power.service", "bridge.service", "lamp.service", "hungd.service" };

    public void RunCommand(string line, bool fromAct)
    {
        line = (line ?? "").Trim(); if (line.Length == 0) return;
        if (screen != "play" && screen != "ring") return;
        if (screen == "ring") CloseRing();
        Say("$ " + line, "cmd"); synth.Play("blip");
        if (!fromAct) { history.Remove(line); history.Add(line); histPos = history.Count; }
        var a = line.Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var cmd = a[0];
        bool isAbility = Content.AbilityById(cmd) != null;
        if (isAbility && !Has(cmd)) { Err("You haven't found " + cmd + " yet. Keep exploring."); return; }
        if (!isAbility && !Content.Builtins.Contains(cmd)) { Err("bash: " + cmd + ": command not found"); return; }
        switch (cmd)
        {
            case "help": Help(); break;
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
            case "rpm": Rpm(a); break;
            case "dnf": Dnf(a); break;
        }
    }

    void Err(string s) { Say(s, "err"); synth.Play("error"); }

    void Help()
    {
        var parts = new List<string> { "help, pwd, clear" };
        foreach (var ab in Content.Abilities) if (Has(ab.id)) parts.Add(ab.syntax);
        Dialog("help", "Commands you have:\n" + string.Join("\n", parts) + "\n\nE uses what's in front of you. Q opens the command list. B opens your ability book. H gives a hint.");
    }

    IEnumerable<Thing> FilesHere() => things.Where(t => !t.hidden && (t.kind is "stone" or "sign" or "log") && InZone(t.t, zone));

    string FileText(Thing t)
    {
        if (t.kind == "log") return Content.LogLines[t.index];
        if (t.name == "bridge.sh" && Flag("bridge")) return Content.Clean(Content.Files["bridge.sh+x"]);
        return Content.Files.TryGetValue(t.name, out var s) ? Content.Clean(s) : "";
    }

    void Cat(string[] a)
    {
        if (a.Length < 2) { Err("cat: give it a file name. Try ls to see what's here."); return; }
        var name = a[1]; var t = FilesHere().FirstOrDefault(f => f.name == name);
        if (t == null) { Err("cat: " + name + ": No such file or directory"); return; }
        var text = FileText(t);
        if (t.kind == "log") { Say(text, ""); if (t.index == Content.VaultLogIndex) FoundVault(); return; }
        if (t.name == "README") SetFlag("read:README");
        Dialog(name, text, t.kind == "sign" && t.name.Contains('.') && !t.name.EndsWith(".txt"));
    }

    void FoundVault()
    {
        if (Flag("vaultKnown")) return;
        SetFlag("vaultKnown"); if (!S.visited.Contains("/etc/systemd/system")) { } RefreshThings(); synth.Play("ok");
        Say("You know the way to /etc/systemd/system now.", "ok");
    }

    void Ls(string[] a)
    {
        bool all = a.Skip(1).Any(x => x.StartsWith("-") && x.Contains('a'));
        var names = new List<string>();
        foreach (var t in FilesHere()) names.Add(t.name);
        if (mapName == "vault") names.AddRange(VaultUnits.Where(u => u != "lift.service"));
        foreach (var z in Content.Zones)
        {
            if (z.path == Pwd || !z.path.StartsWith(Pwd + "/")) continue;
            var rest = z.path.Substring(Pwd.Length + 1); if (rest.Contains('/')) continue;
            if (rest.StartsWith(".") && !all) continue; names.Add(rest + "/");
        }
        if (all) names.InsertRange(0, new[] { "./", "../" });
        Say(names.Count == 0 ? "(nothing here)" : string.Join("  ", names.Distinct()), "");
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

    void Kill(string[] a)
    {
        bool nine = a.Contains("-9") || a.Contains("-KILL") || a.Contains("-SIGKILL");
        var pids = a.Skip(1).Where(x => !x.StartsWith("-")).ToList();
        if (pids.Count == 0) { if (nine) Err("kill: which PID? Try kill -9 PID"); else { Fire(); Say("(TERM sent where you face. To aim at a process, type kill and its PID.)", ""); } return; }
        foreach (var pid in pids)
        {
            var m = mobs.FirstOrDefault(x => x.pid == pid && !x.hidden);
            if (m == null || Vector2.Distance(m.pos, hero) > 14f) { Err("kill: (" + pid + ") - No such process"); continue; }
            Signal(m, nine ? "KILL" : "TERM");
        }
    }

    void Chmod(string[] a)
    {
        if (a.Length < 3) { Err("chmod: missing operand. Try chmod +x FILE"); return; }
        var mode = a[1]; var name = a[2];
        var t = FilesHere().FirstOrDefault(f => f.name == name);
        if (t == null) { Err("chmod: cannot access '" + name + "': No such file or directory"); return; }
        if (mode != "+x" && mode != "u+x" && mode != "a+x" && mode != "755" && mode != "0755" && mode != "ugo+x") { Say("chmod " + mode + " changes the mode, but this file needs to be executable: +x", ""); return; }
        if (name != "bridge.sh") { Say(name + " is now executable, but it isn't a program. Nothing happens.", ""); return; }
        if (Flag("bridge")) { Say("bridge.sh is already executable.", ""); return; }
        SetFlag("bridge"); Redraw(); synth.Play("door");
        Say("bridge.sh is executable now. It runs, and the bridge reaches across the river.", "ok"); SaveGame();
    }

    void Cd(string[] a)
    {
        var raw = a.Length < 2 ? "~" : a[1]; string path;
        if (raw == "~" || raw == "~/" || raw == "$HOME") path = "/home/you";
        else if (raw.StartsWith("~/")) path = "/home/you/" + raw.Substring(2);
        else if (raw == "..") path = Pwd.Contains('/') && Pwd.LastIndexOf('/') > 0 ? Pwd.Substring(0, Pwd.LastIndexOf('/')) : "/";
        else if (raw == ".") path = Pwd;
        else if (raw.StartsWith("/")) path = raw;
        else path = (Pwd == "/" ? "" : Pwd) + "/" + raw;
        path = path.TrimEnd('/'); if (path == "") path = "/";
        if (path == "/etc/systemd" || path == "/etc/systemd/system") path = "/etc/systemd/system";
        if (!Arrivals.ContainsKey(path)) { Err("cd: " + raw + ": No such directory here"); return; }
        bool known = S.visited.Contains(path) || (path == "/etc/systemd/system" && Flag("vaultKnown")) || (path == "/usr" && Flag("boss"));
        if (!known) { Err("cd: " + raw + ": you haven't found the way there yet"); return; }
        if (path == Pwd) { Say("You're already in " + path + ".", ""); return; }
        if (path == "/etc/systemd/system" && mapName != "vault" && !Flag("vault-entered")) { SetFlag("vault-entered"); }
        Travel(path);
        Say(Pwd, "ok");
    }

    void Grep(string[] a)
    {
        if (a.Length < 2) { Err("usage: grep WORD"); return; }
        var word = string.Join(" ", a.Skip(1).Where(x => !x.StartsWith("-"))).Trim('"', '\''); if (word.Length == 0) { Err("usage: grep WORD"); return; }
        int hits = 0;
        foreach (var t in FilesHere())
        {
            var text = FileText(t);
            foreach (var l in text.Split('\n')) if (l.IndexOf(word, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    hits++; Say(t.name + ": " + l, "ok"); t.lit = true; t.litUntil = Time.time + 25f;
                    if (t.kind == "log" && t.index == Content.VaultLogIndex) FoundVault();
                }
        }
        RefreshThings();
        if (hits == 0) Say("(no lines match \"" + word + "\" in " + Pwd + ")", "");
        else labelsUntil = Time.time + 8f;
    }

    // ---------- systemd units in the vault ----------
    string UnitName(string s) { if (s == null) return null; if (!s.Contains('.')) s += ".service"; return s; }
    string UnitState(string u) => u switch
    {
        "hall.service" => Flag("unit:hall") ? "active (running)" : "inactive (dead)",
        "lift.socket" => Flag("unit:lift.socket") ? "active (listening)" : "inactive (dead)",
        "lift.service" => Flag("unit:lift") ? "active (running)" : "inactive (dead)",
        "power.service" => Flag("unit:power") ? "active (running)" : "inactive (dead)",
        "bridge.service" => Flag("unit:bridge") ? "active (running)" : "inactive (dead)",
        "lamp.service" => Flag("unit:lamp") ? "active (running)" : "failed (Result: exit-code)",
        "hungd.service" => Flag("boss") ? "active (running)" : "activating (auto-restart)",
        _ => null,
    };

    void Systemctl(string[] a)
    {
        if (a.Length < 2) { Err("usage: systemctl start|stop|restart|status UNIT"); return; }
        var verb = a[1]; var u = UnitName(a.Length > 2 ? a[2] : null);
        if (verb == "list-units" || verb == "list" ) { if (mapName != "vault") { Say("No vault units here.", ""); return; } foreach (var x in VaultUnits) Say(x.PadRight(16) + UnitState(x), ""); return; }
        if (u == null) { Err("systemctl " + verb + ": which unit? For example: systemctl " + verb + " hall"); return; }
        if (mapName != "vault" || UnitState(u) == null) { Err("Unit " + u + " not found."); return; }
        switch (verb)
        {
            case "status": Say("• " + u + " - " + UnitDesc(u), ""); Say("     Active: " + UnitState(u), UnitState(u).StartsWith("active") ? "ok" : UnitState(u).StartsWith("failed") ? "err" : ""); if (u == "lamp.service") SetFlag("lamp-failed-seen"); BuildMap(); break;
            case "start": StartUnit(u, false); break;
            case "restart": StartUnit(u, true); break;
            case "stop":
                if (u == "hungd.service") { Say("hungd.service isn't running: it keeps failing to start.", ""); break; }
                if (u == "lamp.service" && !Flag("unit:lamp")) { Say("lamp.service isn't running.", ""); break; }
                var key = UnitKey(u); if (!Flag(key)) { Say(u + " is already stopped.", ""); break; }
                ClearFlag(key); Redraw(); synth.Play("door"); Say("Stopped " + u + ".", ""); break;
            case "enable": Say("enable makes a unit start at boot. In here, start is what opens gates.", ""); break;
            default: Err("Unknown command verb " + verb + ". Try start, stop, restart or status."); break;
        }
    }
    string UnitKey(string u) => u switch { "lift.service" => "unit:lift", _ => "unit:" + u.Replace(".service", "") };
    string UnitDesc(string u) => u switch
    {
        "hall.service" => "Vault hall gate", "lift.socket" => "Lift socket (port 9090)", "lift.service" => "Vault lift", "power.service" => "Vault power",
        "bridge.service" => "Vault bridge (Requires=power.service)", "lamp.service" => "Lamp by the north door", "hungd.service" => "hungd, the vault's old daemon", _ => u,
    };

    void StartUnit(string u, bool restart)
    {
        string verb = restart ? "Restarted" : "Started";
        switch (u)
        {
            case "hall.service": OpenUnit("unit:hall", verb + " hall.service: the gate opens."); break;
            case "lift.socket": if (Flag("unit:lift.socket")) { Say("lift.socket is already listening on port 9090.", ""); break; } SetFlag("unit:lift.socket"); RefreshThings(); synth.Play("ok"); Say(verb + " lift.socket: listening on port 9090. lift.service will start when traffic arrives.", "ok"); break;
            case "lift.service": if (!Flag("unit:lift")) { SetFlag("unit:lift"); Redraw(); synth.Play("door"); Say(verb + " lift.service by hand. The lift is up. (lift.socket could have started it for you, only when needed.)", "ok"); } else Say("lift.service is already running.", ""); break;
            case "power.service": OpenUnit("unit:power", verb + " power.service: the lamp by the east gate glows."); break;
            case "bridge.service":
                if (!Flag("unit:power")) { SetFlag("unit:power"); Say("Starting power.service (bridge.service Requires= it)... started.", "ok"); }
                OpenUnit("unit:bridge", verb + " bridge.service: the east gate opens."); break;
            case "lamp.service":
                if (!Flag("got:lamp.conf")) { SetFlag("lamp-failed-seen"); BuildMap(); Err("Job for lamp.service failed because the control process exited with error code."); Say("See \"systemctl status lamp.service\" and \"journalctl -u lamp\" for details.", ""); break; }
                OpenUnit("unit:lamp", verb + " lamp.service: the lamp lights, and the north gate opens."); break;
            case "hungd.service":
                if (!Flag("impostor-dead")) { Err("Job for hungd.service failed because the control process exited with error code."); Say("See \"journalctl -u hungd\" for details.", ""); break; }
                if (Flag("boss")) { Say("hungd.service is already running.", ""); break; }
                Say(verb + " hungd.service: active (running).", "ok"); CalmBoss(); break;
        }
    }
    void OpenUnit(string flag, string msg) { if (Flag(flag)) { Say(msg.Split(':')[0].Replace("Started", "").Replace("Restarted", "").Trim() + " is already running.", ""); return; } SetFlag(flag); Redraw(); synth.Play("door"); Say(msg, "ok"); SaveGame(); }

    void Journalctl(string[] a)
    {
        int i = System.Array.IndexOf(a, "-u"); string u = i >= 0 && i + 1 < a.Length ? a[i + 1] : a.Skip(1).FirstOrDefault(x => x.StartsWith("--unit="))?.Substring(7);
        if (u == null) { Say("journalctl on its own prints the whole journal. Try journalctl -u UNIT for one unit.", ""); return; }
        u = UnitName(u);
        if (mapName != "vault" || UnitState(u) == null) { Say("-- No entries --", ""); return; }
        switch (u)
        {
            case "lamp.service":
                if (Flag("unit:lamp")) { Say("lamp[640]: started, brightness=high", ""); break; }
                Say("lamp[612]: cannot read /etc/lamp.conf: file missing", "err"); Say("systemd[1]: lamp.service: Failed with result 'exit-code'.", "err");
                SetFlag("journal-lamp"); if (!Flag("got:lamp.conf")) Say("(The config file is missing. Is it lying around somewhere in the vault?)", ""); break;
            case "hungd.service":
                Say("hungd[700]: starting", ""); Say("hungd[700]: bind to port 8080 failed: Address already in use", "err");
                Say("hungd[700]: port 8080 is held by PID 31337", "err"); Say("systemd[1]: hungd.service: Scheduled restart job.", "");
                if (!Flag("journal-hungd")) { SetFlag("journal-hungd"); foreach (var m in mobs) if (m.kind == "impostor") m.hidden = false; synth.Play("ok"); Say("Now you can see PID 31337, hiding in the room.", "ok"); }
                break;
            case "hall.service": Say(Flag("unit:hall") ? "systemd[1]: Started hall.service - Vault hall gate." : "-- No entries --", ""); break;
            default: Say(UnitState(u).StartsWith("active") ? "systemd[1]: Started " + u + "." : "-- No entries --", ""); break;
        }
    }

    // ---------- completion and the command list ----------
    public string Complete(string text)
    {
        var parts = text.Split(' '); var last = parts[parts.Length - 1];
        IEnumerable<string> pool;
        if (parts.Length == 1) pool = Content.Builtins.Concat(Content.Abilities.Where(x => Has(x.id)).Select(x => x.id));
        else
        {
            var c = parts[0];
            pool = c switch
            {
                "cat" or "chmod" => FilesHere().Select(f => f.name),
                "cd" => S.visited.Concat(Flag("vaultKnown") ? new[] { "/etc/systemd/system" } : new string[0]).Concat(Flag("boss") ? new[] { "/usr" } : new string[0]),
                "rpm" => parts.Length == 2 ? new[] { "-q", "-qf", "-qa" } : parts[1] == "-qf" ? Content.Packages.Select(p => p.file) : Content.Packages.Select(p => p.name),
                "dnf" => parts.Length == 2 ? new[] { "search", "info", "provides", "install", "remove", "history", "autoremove" } : parts[1] == "history" ? new[] { "undo", "list" } : parts[1] == "provides" ? Content.Packages.Select(p => p.file) : Content.Packages.Select(p => p.name),
                "kill" => mobs.Where(m => !m.hidden && Vector2.Distance(m.pos, hero) < 14).Select(m => m.pid),
                "systemctl" => parts.Length == 2 ? new[] { "start", "stop", "restart", "status" } : VaultUnits.Select(u => u.Replace(".service", "")),
                "journalctl" => parts.Length == 2 ? new[] { "-u" } : VaultUnits.Select(u => u.Replace(".service", "")),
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

    public List<string> Suggestions()
    {
        var list = new List<string>();
        var near = Facing(2.2f);
        if (Has("cat")) { if (near != null && near.kind is "stone" or "sign" or "log") list.Add("cat " + near.name); foreach (var f in FilesHere().Take(6)) list.Add("cat " + f.name); }
        if (Has("ls")) { list.Add("ls"); list.Add("ls -a"); }
        if (Has("kill"))
        {
            foreach (var m in mobs.Where(m => !m.hidden).OrderBy(m => Vector2.Distance(m.pos, hero)).Take(3)) if (Vector2.Distance(m.pos, hero) < 14) list.Add((m.armored && Flag("journal-hungd") ? "kill -9 " : "kill ") + m.pid);
            if (mobs.Any(m => m.armored && !m.hidden)) list.Add("kill -9 31337");
        }
        if (Has("chmod")) foreach (var f in FilesHere()) if (f.name.EndsWith(".sh")) list.Add("chmod +x " + f.name);
        if (Has("grep") && zone != null && zone.path == "/var/log") { list.Add("grep vault"); list.Add("grep hungd"); }
        if (Flag("boss") && mapName != "bazaar" && Has("cd")) list.Add("cd /usr");
        if (Has("rpm") && mapName == "bazaar") { list.Add("rpm -q bash"); if (Flag("rpmq")) list.Add("rpm -qf /usr/bin/lantern"); foreach (var m in mobs.Where(m => m.kind == "orphan").Take(1)) list.Add("rpm -q " + m.label); }
        if (Has("dnf") && mapName == "bazaar")
        {
            if (!Flag("pkg:ferry")) { list.Add("dnf search ferry"); list.Add("dnf install ferry"); }
            list.Add("dnf history"); if (!Flag("fog-gone")) list.Add("dnf history undo 1");
            if (!Flag("pkg:keyring")) { list.Add("dnf provides /usr/bin/unlock"); list.Add("dnf install keyring"); }
            if (!Flag("hydra-gone")) list.Add("dnf autoremove");
        }
        if (Has("systemctl") && mapName == "vault")
        {
            if (!Flag("unit:hall")) list.Add("systemctl start hall");
            if (!Flag("unit:lift.socket") && !Flag("unit:lift")) { list.Add("systemctl start lift.socket"); }
            if (!Flag("unit:bridge")) list.Add("systemctl start bridge");
            list.Add("systemctl status lamp"); if (!Flag("unit:lamp")) list.Add("systemctl restart lamp");
            if (!Flag("boss")) { list.Add("systemctl status hungd"); list.Add("systemctl restart hungd"); }
        }
        if (Has("journalctl") && mapName == "vault") { if (!Flag("unit:lamp")) list.Add("journalctl -u lamp"); if (!Flag("boss")) list.Add("journalctl -u hungd"); }
        if (Has("cd")) { list.Add("cd ~"); foreach (var v in S.visited.Where(v => v != Pwd && v != "/home/you").Take(5)) list.Add("cd " + v); if (Flag("vaultKnown") && mapName != "vault") list.Add("cd /etc/systemd/system"); }
        list.Add("pwd"); list.Add("help");
        return list.Distinct().ToList();
    }

    // ---------- hints: a question, a nudge, then the answer ----------
    // ---------- packages in the Bazaar ----------
    (string name, string ver, string summary, string file, string dep) Pkg(string n) => Content.Packages.FirstOrDefault(x => x.name == n);
    bool Installed(string n) => n switch
    {
        "bash" or "lantern" => true,
        "ferry" or "oars" => Flag("pkg:ferry"),
        "keyring" => Flag("pkg:keyring"),
        "fogmaker" => !Flag("fog-gone"),
        "libmoss" or "libfern" or "libreed" => !Flag("hydra-gone"),
        _ => false,
    };
    // transactions: 1 is the old market's fogmaker; every change the player makes adds one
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
        if (opt == "-qa") { foreach (var p in Content.Packages) if (Installed(p.name)) Say(p.name + "-" + p.ver + ".x86_64", ""); return; }
        if (opt == "-qf")
        {
            if (arg == null) { Err("rpm: -qf needs a file, for example: rpm -qf /usr/bin/lantern"); return; }
            var p = Content.Packages.FirstOrDefault(x => x.file == arg && Installed(x.name));
            if (p.name == null) { Say("file " + arg + " is not owned by any package", ""); return; }
            Say(p.name + "-" + p.ver + ".x86_64", "ok");
            if (p.name == "lantern" && !Flag("rpmqf")) { SetFlag("rpmqf"); synth.Play("ok"); Say("The crate belongs to the lantern package. Over at the lantern stall, west end of the street, the lamps light up.", "ok"); RefreshThings(); SaveGame(); }
            return;
        }
        if (opt == "-q" || opt == "-qi")
        {
            if (arg == null) { Err("rpm: -q needs a package name, for example: rpm -q bash"); return; }
            if (!Installed(arg)) { Say("package " + arg + " is not installed", ""); return; }
            var p = Pkg(arg); Say((p.name ?? arg) + "-" + (p.ver ?? "1.0-1.el10") + ".x86_64", "ok");
            if (arg.StartsWith("lib") && !Flag("hydra-gone")) { Say("(installed as a dependency of old-market, which is gone; nothing requires it now)", ""); SetFlag("orphan-seen"); }
            if (arg == "bash" && mapName == "bazaar" && !Flag("rpmq")) { SetFlag("rpmq"); Redraw(); synth.Play("door"); Say("bash is installed. The market gate swings open.", "ok"); SaveGame(); }
            return;
        }
        Err("rpm: try  rpm -q NAME,  rpm -qf FILE  or  rpm -qa");
    }

    void Dnf(string[] a)
    {
        var verb = a.Length > 1 ? a[1] : ""; var args = a.Skip(2).Where(x => !x.StartsWith("-")).ToList();
        if (mapName != "bazaar" && verb != "history") { Say("The repositories are in the Bazaar. cd /usr first.", ""); return; }
        switch (verb)
        {
            case "search":
                if (args.Count == 0) { Err("dnf search: give it a word, for example: dnf search ferry"); return; }
                int hits = 0; foreach (var p in Content.Packages) if (p.name.Contains(args[0]) || p.summary.IndexOf(args[0], System.StringComparison.OrdinalIgnoreCase) >= 0) { Say(p.name + ".noarch : " + p.summary, "ok"); hits++; }
                if (hits == 0) Say("No matches found.", "");
                if (args[0] == "ferry" && !Flag("searched-ferry")) { SetFlag("searched-ferry"); SaveGame(); }
                return;
            case "info":
                if (args.Count == 0 || Pkg(args[0]).name == null) { Err("Error: No matching packages to list"); return; }
                { var p = Pkg(args[0]); Say("Name    : " + p.name, ""); Say("Version : " + p.ver, ""); Say("Summary : " + p.summary, ""); Say(Installed(p.name) ? "Installed" : "Available", "ok"); }
                return;
            case "provides": case "whatprovides":
                if (args.Count == 0) { Err("dnf provides: give it a file, for example: dnf provides /usr/bin/unlock"); return; }
                { var f = args[0]; var p = Content.Packages.FirstOrDefault(x => x.file == f || x.file.EndsWith("/" + f));
                  if (p.name == null) { Say("Error: No matches found.", ""); return; }
                  Say(p.name + "-" + p.ver + ".noarch : " + p.summary, "ok"); Say("Matched from:  Filename : " + p.file, "");
                  if (p.name == "keyring" && !Flag("provided-unlock")) { SetFlag("provided-unlock"); SaveGame(); } }
                return;
            case "install":
                if (args.Count == 0) { Err("dnf install: which package?"); return; }
                foreach (var n in args)
                {
                    var p = Pkg(n);
                    if (p.name == null || n.StartsWith("lib") || n == "bash" || n == "lantern") { if (p.name != null && Installed(n)) Say("Package " + n + " is already installed.", ""); else Err("Error: Unable to find a match: " + n); continue; }
                    if (Installed(n)) { Say("Package " + n + "-" + p.ver + " is already installed.", ""); continue; }
                    if (n == "fogmaker") { Say("You'd rather not bring the fog back.", ""); continue; }
                    if (n == "ferry-docs" || n == "oars") { Say("Installed: " + n + ". (It works best with ferry.)", ""); continue; }
                    Say("Dependencies resolved.", ""); Say("Installing:  " + p.name + "-" + p.ver, "");
                    if (p.dep != null) Say("Installing dependencies:  " + p.dep + "-" + Pkg(p.dep).ver, "");
                    Say("Complete!", "ok"); SetFlag("pkg:" + n); AddTx("install " + n); Redraw(); synth.Play("door");
                    if (n == "ferry") Say("The ferry glides into the crossing, oars and all: dnf installed the dependency for you.", "ok");
                    if (n == "keyring") Say("/usr/bin/unlock is here now. The north gate opens.", "ok");
                    SaveGame();
                }
                return;
            case "remove": case "erase":
                if (args.Count == 0) { Err("dnf remove: which package?"); return; }
                foreach (var n in args)
                {
                    if (n == "bash" || n == "lantern" || n == "dnf" || n == "rpm") { Say("Better not: the Bazaar needs " + n + ".", "err"); continue; }
                    if (n.StartsWith("lib") && !Flag("hydra-gone")) { Say("Removing " + n + " by name works too, but there are many. dnf autoremove finds every one at once.", ""); continue; }
                    if (n == "fogmaker" && !Flag("fog-gone")) { SetFlag("fog-gone"); AddTx("remove fogmaker"); Say("Removing: fogmaker. Complete!", "ok"); Redraw(); synth.Play("door"); Say("The fog lifts.", "ok"); SaveGame(); continue; }
                    if ((n == "ferry" || n == "keyring") && Installed(n)) { ClearFlag("pkg:" + n); AddTx("remove " + n); Say("Removing: " + n + (n == "ferry" ? "\nRemoving unused dependencies: oars" : "") + "\nComplete!", ""); Redraw(); synth.Play("door"); SaveGame(); continue; }
                    Say("No match for argument: " + n, "");
                }
                return;
            case "history":
                if (args.Count == 0 || args[0] == "list")
                {
                    var tx = Transactions(); Say("ID | Command line      | Action(s)", "");
                    for (int i = tx.Count - 1; i >= 0; i--) Say((i + 1).ToString().PadRight(2) + " | " + tx[i].PadRight(17) + " | " + (tx[i].StartsWith("install") ? "Install" : "Removed"), i == 0 && !Flag("fog-gone") ? "err" : "");
                    if (mapName == "bazaar" && !Flag("history-seen")) SetFlag("history-seen");
                    return;
                }
                if (args[0] == "undo")
                {
                    var tx = Transactions(); if (args.Count < 2 || !int.TryParse(args[1], out int id) || id < 1 || id > tx.Count) { Err("dnf history undo: which ID? See dnf history."); return; }
                    var what = tx[id - 1]; var parts = what.Split(' ');
                    if (parts.Length < 2 || (parts[0] != "install" && parts[0] != "remove")) { Say("Transaction " + id + " (" + what + ") can't be undone here. Undo an install or a remove.", ""); return; }
                    var pk = parts[1];
                    if (parts[0] == "install")
                    {
                        if (!Installed(pk)) { Say("Nothing to undo: " + pk + " is not installed any more.", ""); return; }
                        if (pk == "fogmaker") SetFlag("fog-gone"); else ClearFlag("pkg:" + pk);
                        AddTx("undo " + id); Say("Undoing transaction " + id + ": removing " + pk + ". Complete!", "ok");
                        if (pk == "fogmaker") Say("The fog lifts from the fountain square.", "ok");
                    }
                    else
                    {
                        if (pk == "fogmaker") { Say("You'd rather not bring the fog back.", ""); return; }
                        if (Installed(pk)) { Say("Nothing to undo: " + pk + " is installed.", ""); return; }
                        SetFlag("pkg:" + pk); AddTx("undo " + id); Say("Undoing transaction " + id + ": installing " + pk + ". Complete!", "ok");
                    }
                    Redraw(); synth.Play("door"); SaveGame(); return;
                }
                Err("dnf history: try  dnf history  or  dnf history undo ID"); return;
            case "autoremove":
                if (args.Count > 0) { Say("dnf autoremove with a name removes that package and what it pulled in. Try it on its own.", ""); return; }
                if (Flag("hydra-gone")) { Say("Nothing to do.", ""); return; }
                Say("Removing unused dependencies:", ""); foreach (var n in Content.OrphanNames) Say("  " + n + "-" + Pkg(n).ver, ""); Say("Complete!", "ok");
                AddTx("autoremove"); HydraGone(); return;
            case "": Err("usage: dnf search|info|provides|install|remove|history|autoremove"); return;
            default: Err("No such command: " + verb + ". Try dnf search, install, provides, remove, history or autoremove."); return;
        }
    }

    void HydraGone()
    {
        SetFlag("hydra-gone"); foreach (var m in mobs.Where(x => x.kind == "orphan").ToList()) { mobs.Remove(m); Destroy(m.go); }
        synth.Play("ok"); synth.Music("home"); S.maxMem++; S.mem = S.maxMem; RefreshThings(); RefreshHud();
        DialogLines("Orphaned libraries", Content.HydraGone, () => { ShowRegionDone(); });
        SaveGame();
    }

    public (string q, string nudge, string answer) NextHint()
    {
        if (!Has("cat")) return ("What's that glowing thing next to you?", "Walk onto it to pick it up.", "Step right onto the glowing item: that's cat.");
        if (!Flag("read:README")) return ("What does the stone next to you say?", "Stand by it and press E, or type cat.", "cat README");
        if (!Has("kill")) return ("How will you stop runaway processes?", "There's a package in the clearing.", "Open the package east of the README: it holds kill.");
        if (!Flag("garden-clear")) return ("What's in the garden to the north?", "Runaway processes. Press Space to send TERM.", "Face each runaway and press Space, or type kill and its PID.");
        if (!Has("ls")) return ("The garden is quiet. What appeared?", "A package, near the top of the garden.", "Open the package at the north end of the garden: ls.");
        if (!Flag("revealed-garden") && !Revealed(48, 15)) return ("How do you see what's hidden?", "Hidden names start with a dot.", "In the garden, type: ls -a");
        if (!Flag("forkDone")) return ("Where does the hidden path lead?", "North, to .trash. Something there keeps copying itself.", "Follow the dotted path north and hit every forkling with TERM.");
        if (!Has("chmod")) return ("What did the forklings leave behind?", "A package in .trash.", "Open the package in .trash: chmod.");
        if (!Flag("bridge")) return ("How do you cross the river?", "The bridge script won't run. Why not?", "By the river: chmod +x bridge.sh");
        if (!Flag("cron-met")) return ("Who lives in /etc?", "Someone who wakes on schedule.", "Talk to cron, the owl in town (press E).");
        if (!Has("grep")) return ("How do you search many files at once?", "There's a package in town.", "Open the package in the south-east of /etc: grep.");
        if (!Flag("vaultKnown")) return ("Where does the hatch lead?", "The marsh's logs know. Search them.", "In /var/log: grep vault");
        if (!Flag("boss") && mapName != "vault") return ("How do you get through the hatch?", "Change into its directory.", "cd /etc/systemd/system");
        if (!Has("systemctl")) return ("How do you open a unit's gate?", "There's a package in the entry hall.", "Open the package in the hall: systemctl.");
        if (!Flag("unit:hall")) return ("Which unit is this gate?", "Read units.txt, or use ls.", "systemctl start hall");
        if (!Flag("unit:lift")) return ("How do you cross the pit?", "Read lift.socket. Start the socket, not the service.", "systemctl start lift.socket, then step on the port plate.");
        if (!Flag("unit:bridge")) return ("Which unit opens the east gate?", "Read bridge.service. What does it require?", "systemctl start bridge (power starts with it).");
        if (!Has("journalctl")) return ("How do you find out why a unit failed?", "There's a package in the east room.", "Open the package in the east room: journalctl.");
        if (!Flag("got:lamp.conf")) return ("Why did lamp.service fail?", "Read its log.", "journalctl -u lamp, then pick up lamp.conf in the east room.");
        if (!Flag("unit:lamp")) return ("The config is back. Now what?", "Start the unit again.", "systemctl restart lamp");
        if (!Flag("journal-hungd")) return ("Why does hungd keep restarting?", "Every failing unit leaves a log.", "journalctl -u hungd");
        if (!Flag("impostor-dead")) return ("Something holds port 8080. What now?", "It catches TERM. Read the wall in the antechamber.", "kill -9 31337");
        if (!Flag("boss")) return ("The port is free. What does hungd need?", "Start it again.", "systemctl restart hungd");
        if (mapName != "bazaar") return ("hungd mentioned somewhere new. Where?", "The Package Bazaar is in /usr.", "cd /usr");
        if (!Has("rpm")) return ("Who keeps track of the Bazaar's packages?", "The clerk in the plaza.", "Talk to Manifest, the ledger in the plaza (press E).");
        if (!Flag("rpmq")) return ("What does the market gate want to know?", "Read gate.txt. rpm -q asks about one package.", "rpm -q bash");
        if (!Flag("rpmqf")) return ("Whose crate is lying in the street?", "rpm can ask which package owns a file.", "rpm -qf /usr/bin/lantern");
        if (!Has("dnf")) return ("The lantern's owner is known. Now what?", "The lantern stall has a package for you.", "Open the package at the lantern stall, west end of the street.");
        if (!Flag("searched-ferry")) return ("How do you cross the canal?", "Read ferry.txt. Search the packages.", "dnf search ferry");
        if (!Flag("pkg:ferry")) return ("You found a ferry package. Now?", "Install it. dnf brings what it needs.", "dnf install ferry");
        if (!Flag("fog-gone")) return ("Where did the fog come from?", "Read fountain.txt. Every install is in the history.", "dnf history, then dnf history undo 1");
        if (!Flag("provided-unlock")) return ("Which package has /usr/bin/unlock?", "dnf can tell which package provides a file.", "dnf provides /usr/bin/unlock");
        if (!Flag("pkg:keyring")) return ("You know the package. Now?", "Install it.", "dnf install keyring");
        if (!Flag("hydra-gone")) return ("What are the hydra's heads?", "Read lair.txt. They're libraries nothing needs.", "dnf autoremove");
        return ("You cleaned the Bazaar!", "Explore, or find the secret near home.", "In /home/you: ls -a");
    }
}
