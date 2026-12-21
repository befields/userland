using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

// The quest's own small Linux: a file system, processes, services and packages, and a shell that runs the commands the
// ten areas teach the way bash and GNU coreutils do (the output is shortened, never made up: see docs/facts.md). Every
// command that changes something is kept in the save, and replayed when a game loads.
public partial class Game
{
    sealed class QNode
    {
        public string name, text = "", mode, owner = "root", group = "root"; public bool dir; public QNode parent;
        public SortedDictionary<string, QNode> kids = new(StringComparer.Ordinal);
        public string Path => parent == null ? "/" : (parent.parent == null ? "" : parent.Path) + "/" + name;
    }
    sealed class QProc { public int pid; public string user, cmd; public float cpu, mem; public bool catchTerm; public string stat = "S"; }
    sealed class QUnit { public string name, desc, active = "inactive", sub = "dead"; public bool enabled; public List<string> log = new(); public string failWhy; }

    QNode qRoot; string qCwd = "/home/you"; bool qSu; bool qMut; bool qReplaying; object qFsFor;
    List<QProc> qProcs; Dictionary<string, QUnit> qUnits; HashSet<string> qPkgs;
    // the result of one command line
    List<string> qLines = new(); bool qFail; List<string> qPagerLines; string qPagerTitle; bool qClear; string qLastWord;

    const string QHome = "/home/you";
    static readonly string QDate = "Dec 17 09:12";

    // ---------- the world's files ----------
    static readonly (string path, string text, string mode, string owner)[] QFiles =
    {
        ("/home/you/README", "Welcome to /home/you, your home folder.\nThe owner left in a hurry. Look around.", null, "you"),
        ("/home/you/todo.txt", "1. find out who I am\n2. find out where I am\n3. look around", null, "you"),
        ("/home/you/garden/", null, null, "you"),
        ("/home/you/garden/plants.txt", "tomatoes\nbasil\nmint\nroses", null, "you"),
        ("/home/you/garden/.secret-seeds", "Moonflower seeds. Plant them where nobody looks.", null, "you"),
        ("/home/you/.cache/", null, null, "you"),
        ("/home/you/.cache/old-map.txt", "A map of the house, folded many times.\nSomeone wrote on it: the notes are in the trash.", null, "you"),
        ("/home/you/.trash/", null, null, "you"),
        ("/home/you/.trash/note.txt", "If you're reading this, I've gone into the system to fix it.\nRead my journal. It's long. The last line matters.", null, "you"),
        ("/home/you/.trash/journal.txt", null, null, "you"), // filled in by QJournal()
        ("/home/you/.trash/orders.txt", "1. learn to read the manuals\n2. tidy the workshop in /tmp\n3. search the logs in /var/log\n4. fix the bridge in ~/bin\n5. get the tools from /usr\n6. calm the processes in /proc\n7. wake the vault in /etc/systemd/system\n8. do not panic\n9. really, do not panic\n10. bring snacks\n11. feed the cat\n12. the end", null, "you"),
        ("/home/you/.trash/key.txt", "lantern\nThe word above opens the gate west of here.", null, "you"),
        ("/home/you/bin/", null, null, "you"),
        ("/home/you/bin/bridge.sh", "#!/bin/bash\n# rebuilds the bridge to /etc\necho \"Rebuilding the bridge... done.\"", "-rw-r--r--", "you"),
        ("/home/you/bin/lamp.sh", "#!/bin/bash\necho \"The lamps along the path light up.\"", "-rwxr-xr-x", "you"),
        ("/home/you/bin/plank.sh", "#!/bin/bash\necho \"A plank slides into place.\"", "-rw-r--r--", "you"),
        ("/home/you/bin/notes.txt", "Scripts need permission to run.\nls -l shows who may do what.", null, "you"),
        ("/tmp/", null, "drwxrwxrwt", "root"),
        ("/tmp/recipe.txt", "Soup\n1 onion\n2 carrots\nwater\nsalt", null, "you"),
        ("/tmp/draft.txt", "This is the final version. Probably.", null, "you"),
        ("/tmp/junk.log", "junk junk junk", null, "you"),
        ("/tmp/scrap.txt", "nothing worth keeping", null, "you"),
        ("/tmp/old-notes.txt", "notes nobody needs", null, "you"),
        ("/var/", null, null, "root"),
        ("/var/log/", null, null, "root"),
        ("/var/log/messages", "Dec 17 09:00:01 userland systemd[1]: Starting lamp.service - Garden lamp...\nDec 17 09:00:01 userland systemd[1]: Started lamp.service - Garden lamp.\nDec 17 09:00:07 userland kernel: usb 1-1: new device found\nDec 17 09:01:12 userland sshd[812]: error: could not load host key\nDec 17 09:02:40 userland systemd[1]: Starting door.service - Vault door...\nDec 17 09:02:41 userland door[903]: error: /etc/door.conf: No such file or directory\nDec 17 09:02:41 userland systemd[1]: door.service: Failed with result 'exit-code'.\nDec 17 09:05:00 userland CROND[1201]: (you) CMD (backup.sh)\nDec 17 09:06:33 userland kernel: eth0: link up\nDec 17 09:08:19 userland sshd[812]: Accepted publickey for you\nDec 17 09:10:02 userland hungd[1337]: error: out of patience\nDec 17 09:11:45 userland systemd[1]: Reached target multi-user.target.", null, "root"),
        ("/var/log/cron", "Dec 17 08:00:01 userland CROND[1101]: (you) CMD (backup.sh)\nDec 17 08:15:01 userland CROND[1102]: (you) CMD (water-plants.sh)\nDec 17 08:30:01 userland CROND[1103]: (you) CMD (backup.sh)\nDec 17 08:45:01 userland CROND[1104]: (you) CMD (water-plants.sh)\nDec 17 09:00:01 userland CROND[1105]: (you) CMD (backup.sh)\nDec 17 09:15:01 userland CROND[1106]: (you) CMD (water-plants.sh)\nDec 17 09:30:01 userland CROND[1107]: (you) CMD (backup.sh)", null, "root"),
        ("/var/log/boot.log", "[  OK  ] Started lamp.service - Garden lamp.\n[  OK  ] Reached target network.target.\n[FAILED] Failed to start door.service - Vault door.\n[  OK  ] Started sshd.service - OpenSSH server daemon.\n[FAILED] Failed to start hungd.service - Hung daemon.", null, "root"),
        ("/var/log/garden.log", "watering: ok\nweeding: ok\nfence: fail, a rabbit got in\nharvest: ok", null, "root"),
        ("/var/log/visitors.log", "mole\nghost\nfrog\nbadger\nowl\nant", null, "root"),
        ("/usr/", null, null, "root"),
        ("/usr/bin/", null, null, "root"),
        ("/usr/share/", null, null, "root"),
        ("/usr/share/man/", null, null, "root"),
        ("/usr/share/man/man1/", null, null, "root"),
        ("/usr/share/man/man8/", null, null, "root"),
        ("/proc/", null, "dr-xr-xr-x", "root"),
        ("/etc/", null, null, "root"),
        ("/etc/systemd/", null, null, "root"),
        ("/etc/systemd/system/", null, null, "root"),
    };
    static readonly string[] QBins = { "bash", "cat", "chmod", "cp", "echo", "grep", "head", "journalctl", "kill", "less", "ls", "man", "mkdir", "mv", "ps", "pwd", "rm", "sort", "sudo", "systemctl", "top", "touch", "wc", "whoami", "dnf" };

    static string QJournal()
    {
        var sb = new StringBuilder();
        var days = new[] { "The garden is growing well.", "Fixed a leak in /var/log. Lots of errors.", "The processes in /proc are restless.", "Read the manual for ls today.", "Somebody keeps leaving junk in /tmp.", "The bridge in ~/bin needs a script.", "Installed a few tools from /usr.", "The hung daemon won't stop complaining.", "Made soup.", "The cat sat on the keyboard again." };
        for (int i = 1; i <= 79; i++) sb.Append("Day " + i + ": " + days[(i * 7) % days.Length] + "\n");
        sb.Append("Day 80: the vault opens for whoever can run this machine. Meet me there.");
        return sb.ToString();
    }

    static readonly (string name, string desc, string pkg, string what)[] QPackages =
    {
        ("tree", "lists folders as a tree", "tree", "tree"), ("cowsay", "a cow that says what you type", "cowsay", "cowsay"),
        ("fortune-mod", "prints a random saying", "fortune-mod", "fortune"), ("figlet", "prints text in big letters", "figlet", "figlet"),
        ("telnet", "an old remote login client", "telnet", "telnet"), ("nano", "a small text editor", "nano", "nano"),
    };

    // ---------- build and replay ----------
    void QEnsureShell()
    {
        if (qRoot != null && ReferenceEquals(qFsFor, S)) return;
        qFsFor = S; qRoot = new QNode { name = "", dir = true, mode = "dr-xr-xr-x" };
        foreach (var (path, text, mode, owner) in QFiles)
        {
            bool dir = path.EndsWith("/"); var p = path.TrimEnd('/');
            var n = QMake(p, dir, owner); if (n == null) continue;
            if (!dir) n.text = path == "/home/you/.trash/journal.txt" ? QJournal() : text;
            if (mode != null) n.mode = mode;
        }
        foreach (var b in QBins) { var n = QMake("/usr/bin/" + b, false, "root"); n.mode = "-rwxr-xr-x"; n.text = "\u007fELF"; }
        foreach (var m in new[] { "ls", "cat", "head", "less", "man", "mkdir", "touch", "echo", "cp", "mv", "rm", "grep", "wc", "sort", "chmod", "ps", "top", "kill", "whoami", "pwd" }) QMake("/usr/share/man/man1/" + m + ".1.gz", false, "root");
        foreach (var m in new[] { "sudo", "dnf" }) QMake("/usr/share/man/man8/" + m + ".8.gz", false, "root");
        qProcs = new List<QProc>
        {
            new QProc { pid = 1, user = "root", cmd = "/usr/lib/systemd/systemd", cpu = 0.0f, mem = 0.4f },
            new QProc { pid = 812, user = "root", cmd = "sshd", cpu = 0.0f, mem = 0.2f },
            new QProc { pid = 1337, user = "root", cmd = "hungd", cpu = 0.3f, mem = 0.5f },
            new QProc { pid = 2001, user = "you", cmd = "bash", cpu = 0.0f, mem = 0.1f },
            new QProc { pid = 4242, user = "you", cmd = "hog", cpu = 97.0f, mem = 0.1f, stat = "R" },
            new QProc { pid = 666, user = "you", cmd = "stubborn", cpu = 12.0f, mem = 0.2f, catchTerm = true, stat = "R" },
            new QProc { pid = 3141, user = "you", cmd = "thief", cpu = 4.0f, mem = 1.2f },
            new QProc { pid = 5151, user = "you", cmd = "sleep", cpu = 0.0f, mem = 0.1f },
            new QProc { pid = 7001, user = "you", cmd = "forkstorm", cpu = 33.0f, mem = 0.6f, stat = "R" },
            new QProc { pid = 7002, user = "you", cmd = "forkstorm", cpu = 33.0f, mem = 0.6f, catchTerm = true, stat = "R" },
        };
        foreach (var p in qProcs) { var d = QMake("/proc/" + p.pid, true, p.user); d.mode = "dr-xr-xr-x"; QMake("/proc/" + p.pid + "/status", false, p.user).text = "Name:\t" + p.cmd.Split('/').Last() + "\nPid:\t" + p.pid; }
        qUnits = new Dictionary<string, QUnit>();
        void U(string n, string d, string act, bool en, string why = null) { var u = new QUnit { name = n, desc = d, enabled = en, failWhy = why }; QSetUnit(u, act); qUnits[n] = u; var f = QMake("/etc/systemd/system/" + n, false, "root"); f.text = "[Unit]\nDescription=" + d + "\n\n[Service]\nExecStart=/usr/bin/" + n.Replace(".service", "") + "\n\n[Install]\nWantedBy=multi-user.target"; }
        U("lamp.service", "Vault lamp", "inactive", false); U("alarm.service", "Vault alarm", "active", true); U("door.service", "Vault door", "failed", false, "/etc/door.conf: No such file or directory");
        U("vault.service", "The owner's vault", "inactive", false); U("hungd.service", "Hung daemon", "active", true);
        qUnits["door.service"].log.AddRange(new[] { "Dec 17 09:02:40 userland systemd[1]: Starting door.service - Vault door...", "Dec 17 09:02:41 userland door[903]: error: /etc/door.conf: No such file or directory", "Dec 17 09:02:41 userland systemd[1]: door.service: Main process exited, code=exited, status=1/FAILURE", "Dec 17 09:02:41 userland systemd[1]: door.service: Failed with result 'exit-code'." });
        qUnits["hungd.service"].log.AddRange(new[] { "Dec 17 09:00:03 userland systemd[1]: Started hungd.service - Hung daemon.", "Dec 17 09:10:02 userland hungd[1337]: error: out of patience", "Dec 17 09:10:02 userland hungd[1337]: warning: shouting at the vault" });
        qUnits["alarm.service"].log.AddRange(new[] { "Dec 17 09:00:02 userland systemd[1]: Started alarm.service - Vault alarm.", "Dec 17 09:00:02 userland alarm[1220]: RING RING RING" });
        qPkgs = new HashSet<string> { "telnet" };
        // replay what this save changed
        var log = FlagValue("q:fs", ""); if (log.Length == 0) return;
        qReplaying = true; var cwd0 = qCwd;
        try { foreach (var entry in log.Split('\u001e')) { var k = entry.IndexOf('\u001f'); if (k < 0) continue; if (k == 0) { QRestorePath(entry.Substring(1)); continue; } qCwd = entry.Substring(0, k); QRun(entry.Substring(k + 1)); } }
        finally { qReplaying = false; qCwd = cwd0; }
    }

    // A world file that a task still needs comes back if the player deleted or moved it, so no puzzle is left without its file.
    // Restores are logged with an empty folder so a reload replays them in order.
    List<string> QRestoreFor(string answer)
    {
        var back = new List<string>(); if (string.IsNullOrEmpty(answer)) return back;
        foreach (var w in answer.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            if (w.StartsWith("-")) continue; var abs = QAbs(w);
            if (QExists(abs) || !QFiles.Any(f => f.path.TrimEnd('/') == abs)) continue;
            QRestorePath(abs); back.Add(w.TrimEnd('/'));
            var log = FlagValue("q:fs", ""); SetValue("q:fs", (log.Length > 0 ? log + "\u001e" : "") + "\u001f" + abs);
        }
        return back;
    }
    void QRestorePath(string abs)
    {
        foreach (var (path, text, mode, owner) in QFiles)
        {
            var p = path.TrimEnd('/'); if (p != abs && !p.StartsWith(abs + "/") || QExists(p)) continue;
            bool dir = path.EndsWith("/"); var n = QMake(p, dir, owner);
            if (!dir) n.text = path == "/home/you/.trash/journal.txt" ? QJournal() : text;
            if (mode != null) n.mode = mode;
        }
    }

    QNode QMake(string path, bool dir, string owner)
    {
        var parts = path.Split('/', StringSplitOptions.RemoveEmptyEntries); var cur = qRoot;
        for (int i = 0; i < parts.Length; i++)
        {
            bool last = i == parts.Length - 1;
            if (!cur.kids.TryGetValue(parts[i], out var n))
            {
                bool d = !last || dir;
                n = new QNode { name = parts[i], dir = d, parent = cur, owner = owner, group = owner, mode = d ? "drwxr-xr-x" : "-rw-r--r--" };
                cur.kids[parts[i]] = n;
            }
            cur = n;
        }
        return cur;
    }

    string QAbs(string raw)
    {
        if (raw == "~" || raw == "$HOME") raw = QHome; else if (raw.StartsWith("~/")) raw = QHome + raw.Substring(1);
        var start = raw.StartsWith("/") ? new List<string>() : qCwd.Split('/', StringSplitOptions.RemoveEmptyEntries).ToList();
        foreach (var part in raw.Split('/', StringSplitOptions.RemoveEmptyEntries))
        {
            if (part == ".") continue;
            if (part == "..") { if (start.Count > 0) start.RemoveAt(start.Count - 1); continue; }
            start.Add(part);
        }
        return "/" + string.Join("/", start);
    }
    QNode QGet(string raw)
    {
        var cur = qRoot;
        foreach (var part in QAbs(raw).Split('/', StringSplitOptions.RemoveEmptyEntries)) { if (!cur.dir || !cur.kids.TryGetValue(part, out cur)) return null; }
        return cur;
    }
    bool QExists(string abs) => QGet(abs) != null;
    string QText(string abs) => QGet(abs)?.text;
    bool QCanWrite(QNode dir) => qSu || dir.owner == "you" || dir.mode.Length > 8 && dir.mode[8] == 'w';

    // ---------- running a line ----------
    // Runs one command line; the result is in qLines (and qPagerLines for less, man and top).
    void QRun(string line)
    {
        QEnsureShell();
        qLines = new List<string>(); qFail = false; qPagerLines = null; qPagerTitle = null; qClear = false; qMut = false;
        var stages = QSplitPipe(line);
        if (stages == null) { QErr("bash: syntax error near unexpected token `|'"); return; }
        List<string> input = null;
        for (int i = 0; i < stages.Count; i++)
        {
            var words = QWords(stages[i], out var redirect, out var append);
            if (words == null) { QErr("bash: syntax error: unexpected end of line"); return; }
            if (words.Count == 0) { QErr("bash: syntax error near unexpected token `|'"); return; }
            qSu = false;
            if (words[0] == "sudo")
            {
                if (words.Count == 1) { QErr("usage: sudo COMMAND"); return; }
                words.RemoveAt(0); qSu = true;
            }
            if (i == 0) qLastWord = words[0];
            words = QGlob(words);
            var outp = new List<string>(); bool last = i == stages.Count - 1;
            QExec(words, input, outp, piped: !last || redirect != null);
            if (redirect != null)
            {
                var target = QGet(redirect); var parentPath = QAbs(redirect); var dirNode = QGet(parentPath.Substring(0, Math.Max(1, parentPath.LastIndexOf('/'))));
                if (target != null && target.dir) { QErr("bash: " + redirect + ": Is a directory"); return; }
                if (dirNode == null) { QErr("bash: " + redirect + ": No such file or directory"); return; }
                if (target == null && !QCanWrite(dirNode) || target != null && target.owner != "you" && !qSu) { QErr("bash: " + redirect + ": Permission denied"); return; }
                var n = target ?? QMake(parentPath, false, "you");
                var text = string.Join("\n", outp);
                n.text = append && n.text.Length > 0 ? n.text + "\n" + text : text; qMut = true; outp.Clear();
            }
            input = outp;
            if (last) qLines.AddRange(outp);
        }
        if (qMut && !qReplaying) { var log = FlagValue("q:fs", ""); SetValue("q:fs", (log.Length > 0 ? log + "\u001e" : "") + qCwd + "\u001f" + line); }
    }

    void QErr(string s) { qFail = true; qLines.Add(s); }

    static List<string> QSplitPipe(string line)
    {
        var parts = new List<string>(); var sb = new StringBuilder(); char q = '\0';
        foreach (var ch in line)
        {
            if (q != '\0') { if (ch == q) q = '\0'; sb.Append(ch); continue; }
            if (ch == '"' || ch == '\'') { q = ch; sb.Append(ch); continue; }
            if (ch == '|') { parts.Add(sb.ToString()); sb.Clear(); continue; }
            sb.Append(ch);
        }
        parts.Add(sb.ToString());
        return parts.Any(p => p.Trim().Length == 0) && parts.Count > 1 ? null : parts;
    }

    // words, with quotes removed and a trailing > FILE or >> FILE taken out
    static List<string> QWords(string s, out string redirect, out bool append)
    {
        redirect = null; append = false;
        var words = new List<string>(); var sb = new StringBuilder(); char q = '\0'; bool any = false;
        void Flush() { if (any) words.Add(sb.ToString()); sb.Clear(); any = false; }
        for (int i = 0; i < s.Length; i++)
        {
            char ch = s[i];
            if (q != '\0') { if (ch == q) q = '\0'; else sb.Append(ch); continue; }
            if (ch == '"' || ch == '\'') { q = ch; any = true; continue; }
            if (ch == ' ' || ch == '\t') { Flush(); continue; }
            if (ch == '>') { Flush(); if (i + 1 < s.Length && s[i + 1] == '>') { append = true; i++; } words.Add("\u0000>"); continue; }
            sb.Append(ch); any = true;
        }
        if (q != '\0') return null;
        Flush();
        int k = words.IndexOf("\u0000>");
        if (k >= 0) { if (k != words.Count - 2) return null; redirect = words[k + 1]; words.RemoveRange(k, 2); }
        return words;
    }

    // * and ? match names in the folder (hidden names only when the pattern starts with a dot), as bash does
    List<string> QGlob(List<string> words)
    {
        var res = new List<string>();
        foreach (var w in words)
        {
            if (w.IndexOfAny(new[] { '*', '?' }) < 0 || w.StartsWith("-")) { res.Add(w); continue; }
            int k = w.LastIndexOf('/'); var dirRaw = k >= 0 ? (k == 0 ? "/" : w.Substring(0, k)) : "."; var pat = k >= 0 ? w.Substring(k + 1) : w;
            var dir = QGet(dirRaw);
            var rx = new System.Text.RegularExpressions.Regex("^" + System.Text.RegularExpressions.Regex.Escape(pat).Replace("\\*", ".*").Replace("\\?", ".") + "$");
            var hits = dir == null || !dir.dir ? new List<string>() : dir.kids.Keys.Where(n => rx.IsMatch(n) && (!n.StartsWith(".") || pat.StartsWith("."))).Select(n => k >= 0 ? (dirRaw == "/" ? "/" : dirRaw + "/") + n : n).ToList();
            if (hits.Count == 0) res.Add(w); else res.AddRange(hits);
        }
        return res;
    }

    // ---------- the commands ----------
    void QExec(List<string> a, List<string> input, List<string> o, bool piped)
    {
        var cmd = a[0]; var args = a.Skip(1).ToList();
        if (args.Contains("--help") && QHelp.ContainsKey(cmd)) { o.AddRange(QHelp[cmd].Split('\n')); return; }
        if (cmd.Contains('/')) { QRunScript(cmd, o); return; }
        if (cmd.EndsWith(".sh") && QGet(cmd) != null) { QErr("bash: " + cmd + ": command not found"); return; }
        if (qPkgs.Contains(cmd) || QPackages.Any(p => p.what == cmd && qPkgs.Contains(p.pkg))) { QPkgRun(cmd, args, o); return; }
        switch (cmd)
        {
            case "whoami": o.Add(qSu ? "root" : "you"); return;
            case "pwd": o.Add(qCwd); return;
            case "clear": qClear = true; return;
            case "help": { var got = QAllKeys().Where(Learned).Select(k => k.Split(' ')[0]).Distinct().ToList(); o.Add("Commands in your Command Book: " + (got.Count == 0 ? "none yet. Glowing shrines teach commands." : string.Join(", ", got))); return; }
            case "echo": o.Add(string.Join(" ", args)); return;
            case "ls": QLs(args, o, piped); return;
            case "cd": QCd(args); return;
            case "cat":
                if (args.Count == 0) { if (input != null) o.AddRange(input); else QErr("cat: give it a file name: cat FILE"); return; }
                foreach (var f in args) { var n = QGet(f); if (n == null) QErr("cat: " + f + ": No such file or directory"); else if (n.dir) QErr("cat: " + f + ": Is a directory"); else o.AddRange(n.text.Split('\n')); }
                return;
            case "less":
                {
                    if (args.Count == 0) { if (input != null) { qPagerLines = input; qPagerTitle = "(standard input)"; } else QErr("Missing filename (\"less --help\" for help)"); return; }
                    var n = QGet(args[0]); if (n == null) { QErr(args[0] + ": No such file or directory"); return; }
                    if (n.dir) { QErr(args[0] + " is a directory"); return; }
                    if (piped) { o.AddRange(n.text.Split('\n')); return; }
                    qPagerLines = n.text.Split('\n').ToList(); qPagerTitle = args[0]; return;
                }
            case "head": QHead(args, input, o); return;
            case "man":
                {
                    if (args.Count == 0) { QErr("What manual page do you want?\nFor example, try 'man man'."); return; }
                    var page = args.Last();
                    if (!QMan.TryGetValue(page, out var text)) { QErr("No manual entry for " + page); return; }
                    if (piped) { o.AddRange(text.Split('\n')); return; }
                    qPagerLines = text.Split('\n').ToList(); qPagerTitle = "man " + page; return;
                }
            case "mkdir":
                {
                    bool p = args.Remove("-p"); if (args.Count == 0) { QErr("mkdir: missing operand"); return; }
                    foreach (var d in args)
                    {
                        var abs = QAbs(d); if (QGet(abs) != null) { if (!p) QErr("mkdir: cannot create directory '" + d + "': File exists"); continue; }
                        var par = QGet(abs.Substring(0, Math.Max(1, abs.LastIndexOf('/'))));
                        if (par == null && !p) { QErr("mkdir: cannot create directory '" + d + "': No such file or directory"); continue; }
                        if (par != null && !QCanWrite(par)) { QErr("mkdir: cannot create directory '" + d + "': Permission denied"); continue; }
                        QMake(abs, true, qSu ? "root" : "you"); qMut = true;
                    }
                    return;
                }
            case "touch":
                if (args.Count == 0) { QErr("touch: missing file operand"); return; }
                foreach (var f in args)
                {
                    if (QGet(f) != null) { qMut = true; continue; }
                    var abs = QAbs(f); var par = QGet(abs.Substring(0, Math.Max(1, abs.LastIndexOf('/'))));
                    if (par == null) { QErr("touch: cannot touch '" + f + "': No such file or directory"); continue; }
                    if (!QCanWrite(par)) { QErr("touch: cannot touch '" + f + "': Permission denied"); continue; }
                    QMake(abs, false, qSu ? "root" : "you"); qMut = true;
                }
                return;
            case "cp": case "mv": QCopyMove(cmd, args); return;
            case "rm": QRm(args); return;
            case "grep": QGrep(args, input, o); return;
            case "wc":
                {
                    bool l = args.Remove("-l"); var files = args.Where(x => !x.StartsWith("-")).ToList();
                    string Count(List<string> lines, string name) { int n = lines.Count; int w = lines.Sum(x => x.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length); int b = lines.Sum(x => Encoding.UTF8.GetByteCount(x) + 1); return (l ? n.ToString() : n + " " + w + " " + b) + (name != null ? " " + name : ""); }
                    if (files.Count == 0) { if (input == null) { QErr("wc: name a file: wc -l FILE"); return; } o.Add(Count(input, null)); return; }
                    foreach (var f in files) { var n = QGet(f); if (n == null) QErr("wc: " + f + ": No such file or directory"); else if (n.dir) QErr("wc: " + f + ": Is a directory"); else o.Add(Count(n.text.Split('\n').ToList(), f)); }
                    return;
                }
            case "sort":
                {
                    bool r = args.Remove("-r"); var lines = new List<string>();
                    if (args.Count == 0) { if (input == null) { QErr("sort: name a file: sort FILE"); return; } lines.AddRange(input); }
                    foreach (var f in args) { var n = QGet(f); if (n == null) { QErr("sort: cannot read: " + f + ": No such file or directory"); return; } lines.AddRange(n.text.Split('\n')); }
                    lines.Sort(StringComparer.OrdinalIgnoreCase); if (r) lines.Reverse(); o.AddRange(lines); return;
                }
            case "chmod": QChmod(args); return;
            case "dnf": QDnf(args, o); return;
            case "ps": QPs(args, o); return;
            case "top": QTop(o, piped); return;
            case "kill": QKill(args); return;
            case "systemctl": QSystemctl(args, o); return;
            case "journalctl": QJournalctl(args, o); return;
            case "bash": case "sh": QErr("Userland's shell is already running bash."); return;
        }
        QErr("bash: " + cmd + ": command not found");
    }

    static string QSortKey(string n) => n.TrimStart('.').ToLowerInvariant();

    void QLs(List<string> args, List<string> o, bool piped)
    {
        bool all = false, lng = false; var paths = new List<string>();
        foreach (var x in args) { if (x.StartsWith("-") && x.Length > 1) { if (x.Contains('a')) all = true; if (x.Contains('l')) lng = true; if (x.Trim('-', 'a', 'l').Length > 0) { QErr("ls: invalid option -- '" + x.Trim('-', 'a', 'l')[0] + "'"); return; } } else paths.Add(x); }
        if (paths.Count == 0) paths.Add(".");
        foreach (var p in paths)
        {
            var n = QGet(p);
            if (n == null) { QErr("ls: cannot access '" + p + "': No such file or directory"); continue; }
            if (paths.Count > 1) o.Add(p + ":");
            if (!n.dir) { o.Add(lng ? QLong(n, p) : p); continue; }
            var kids = n.kids.Values.Where(k => all || !k.name.StartsWith(".")).OrderBy(k => QSortKey(k.name), StringComparer.Ordinal).ToList();
            if (lng)
            {
                o.Add("total " + (kids.Count * 4 + (all ? 8 : 0)));
                if (all) { o.Add(QLong(n, ".")); o.Add(QLong(n.parent ?? n, "..")); }
                foreach (var k in kids) o.Add(QLong(k, k.name));
            }
            else
            {
                var names = new List<string>(); if (all) names.AddRange(new[] { "./", "../" });
                names.AddRange(kids.Select(k => k.dir ? k.name + "/" : k.name));
                if (piped) o.AddRange(names); else o.Add(names.Count == 0 ? "" : string.Join("  ", names));
            }
        }
    }
    static string QLong(QNode n, string shown) => n.mode + " " + (n.dir ? 2 : 1) + " " + n.owner + " " + n.group + " " + (n.dir ? 4096 : Encoding.UTF8.GetByteCount(n.text)).ToString().PadLeft(4) + " " + QDate + " " + shown;

    void QCd(List<string> args)
    {
        var raw = args.Count == 0 ? "~" : args[0]; var n = QGet(raw);
        if (n == null) { QErr("bash: cd: " + raw + ": No such file or directory"); return; }
        if (!n.dir) { QErr("bash: cd: " + raw + ": Not a directory"); return; }
        qCwd = QAbs(raw);
    }

    void QHead(List<string> args, List<string> input, List<string> o)
    {
        int count = 10; var files = new List<string>();
        for (int i = 0; i < args.Count; i++)
        {
            var x = args[i];
            if (x == "-n" && i + 1 < args.Count && int.TryParse(args[i + 1], out var c)) { count = c; i++; }
            else if (x.StartsWith("-n") && int.TryParse(x.Substring(2), out var c2)) count = c2;
            else if (x.StartsWith("-") && int.TryParse(x.Substring(1), out var c3)) count = c3;
            else if (x.StartsWith("-")) { QErr("head: invalid option -- '" + x.TrimStart('-') + "'"); return; }
            else files.Add(x);
        }
        if (files.Count == 0) { if (input == null) { QErr("head: name a file: head FILE"); return; } o.AddRange(input.Take(count)); return; }
        foreach (var f in files)
        {
            var n = QGet(f); if (n == null) { QErr("head: cannot open '" + f + "' for reading: No such file or directory"); continue; }
            if (n.dir) { QErr("head: error reading '" + f + "': Is a directory"); continue; }
            if (files.Count > 1) o.Add("==> " + f + " <==");
            o.AddRange(n.text.Split('\n').Take(count));
        }
    }

    void QCopyMove(string cmd, List<string> args)
    {
        bool rec = args.RemoveAll(x => x == "-r" || x == "-R") > 0; args.RemoveAll(x => x == "-i" || x == "-v");
        if (args.Count < 2) { QErr(cmd + ": " + (args.Count == 0 ? "missing file operand" : "missing destination file operand after '" + args[0] + "'")); return; }
        var dest = args.Last(); var dnode = QGet(dest);
        foreach (var src in args.Take(args.Count - 1))
        {
            var s = QGet(src); if (s == null) { QErr(cmd + ": cannot stat '" + src + "': No such file or directory"); continue; }
            if (s.dir && cmd == "cp" && !rec) { QErr("cp: -r not specified; omitting directory '" + src + "'"); continue; }
            var targetAbs = dnode != null && dnode.dir ? QAbs(dest) + "/" + s.name : QAbs(dest);
            if (targetAbs == s.Path) { QErr(cmd + ": '" + src + "' and '" + dest + "' are the same file"); continue; }
            var par = QGet(targetAbs.Substring(0, Math.Max(1, targetAbs.LastIndexOf('/'))));
            if (par == null) { QErr(cmd + ": cannot create regular file '" + dest + "': No such file or directory"); continue; }
            if (!QCanWrite(par) || cmd == "mv" && !QCanWrite(s.parent)) { QErr(cmd + ": cannot " + (cmd == "mv" ? "move" : "create regular file") + " '" + dest + "': Permission denied"); continue; }
            var old = QGet(targetAbs); if (old != null) { if (old.dir) { QErr(cmd + ": cannot overwrite directory '" + dest + "' with non-directory"); continue; } old.parent.kids.Remove(old.name); }
            var name = targetAbs.Substring(targetAbs.LastIndexOf('/') + 1);
            if (cmd == "mv") { s.parent.kids.Remove(s.name); s.name = name; s.parent = par; par.kids[name] = s; }
            else par.kids[name] = QClone(s, par, name, qSu ? "root" : "you");
            qMut = true;
        }
    }
    QNode QClone(QNode s, QNode parent, string name, string owner)
    {
        var c = new QNode { name = name, dir = s.dir, text = s.text, mode = s.mode, owner = owner, group = owner, parent = parent };
        foreach (var k in s.kids.Values) c.kids[k.name] = QClone(k, c, k.name, owner);
        return c;
    }

    void QRm(List<string> args)
    {
        bool rec = false, force = false; var files = new List<string>();
        foreach (var x in args) { if (x.StartsWith("-") && x.Length > 1) { if (x.Contains('r') || x.Contains('R')) rec = true; if (x.Contains('f')) force = true; } else files.Add(x); }
        if (files.Count == 0) { if (!force) QErr("rm: missing operand"); return; }
        foreach (var f in files)
        {
            var n = QGet(f);
            if (n == null) { if (!force) QErr("rm: cannot remove '" + f + "': No such file or directory"); continue; }
            if (n.parent == null || n.Path == QHome || QAbs(f) == qCwd || f == "." || f == "..") { QErr("rm: refusing to remove '" + f + "'"); continue; }
            if (n.dir && !rec) { QErr("rm: cannot remove '" + f + "': Is a directory"); continue; }
            if (!QCanWrite(n.parent)) { QErr("rm: cannot remove '" + f + "': Permission denied"); continue; }
            n.parent.kids.Remove(n.name); qMut = true;
        }
    }

    void QGrep(List<string> args, List<string> input, List<string> o)
    {
        bool i = false, c = false, v = false; var rest = new List<string>();
        foreach (var x in args) { if (x.StartsWith("-") && x.Length > 1 && rest.Count == 0) { if (x.Contains('i')) i = true; if (x.Contains('c')) c = true; if (x.Contains('v')) v = true; } else rest.Add(x); }
        if (rest.Count == 0) { QErr("Usage: grep [OPTION]... PATTERNS [FILE]..."); return; }
        var pat = rest[0]; var files = rest.Skip(1).ToList();
        bool Hit(string l) => (l.IndexOf(pat, i ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal) >= 0) != v;
        if (files.Count == 0)
        {
            if (input == null) { QErr("grep: no file named. Name the files: grep " + pat + " FILE"); return; }
            var hits = input.Where(Hit).ToList(); if (c) o.Add(hits.Count.ToString()); else o.AddRange(hits);
            if (hits.Count == 0) qFail = true; return;
        }
        bool any = false;
        foreach (var f in files)
        {
            var n = QGet(f); if (n == null) { QErr("grep: " + f + ": No such file or directory"); continue; }
            if (n.dir) { QErr("grep: " + f + ": Is a directory"); continue; }
            var hits = n.text.Split('\n').Where(Hit).ToList(); any |= hits.Count > 0;
            var pre = files.Count > 1 ? f + ":" : "";
            if (c) o.Add(pre + hits.Count); else o.AddRange(hits.Select(h => pre + h));
        }
        if (!any) qFail = true;
    }

    void QChmod(List<string> args)
    {
        if (args.Count < 2) { QErr("chmod: missing operand"); return; }
        var mode = args[0];
        foreach (var f in args.Skip(1))
        {
            var n = QGet(f); if (n == null) { QErr("chmod: cannot access '" + f + "': No such file or directory"); continue; }
            if (n.owner != "you" && !qSu) { QErr("chmod: changing permissions of '" + f + "': Operation not permitted"); continue; }
            var bits = n.mode.ToCharArray();
            if (System.Text.RegularExpressions.Regex.IsMatch(mode, "^[0-7]{3}$"))
            {
                for (int k = 0; k < 3; k++) { int d = mode[k] - '0'; bits[1 + k * 3] = (d & 4) != 0 ? 'r' : '-'; bits[2 + k * 3] = (d & 2) != 0 ? 'w' : '-'; bits[3 + k * 3] = (d & 1) != 0 ? 'x' : '-'; }
            }
            else
            {
                foreach (var clause in mode.Split(','))
                {
                    var m = System.Text.RegularExpressions.Regex.Match(clause, "^([ugoa]*)([+=-])([rwx]*)$");
                    if (!m.Success) { QErr("chmod: invalid mode: '" + mode + "'"); return; }
                    var who = m.Groups[1].Value.Length == 0 || m.Groups[1].Value.Contains('a') ? "ugo" : m.Groups[1].Value;
                    foreach (var w in who)
                    {
                        int b = w == 'u' ? 1 : w == 'g' ? 4 : 7;
                        for (int k = 0; k < 3; k++)
                        {
                            char p = "rwx"[k]; bool on = m.Groups[3].Value.Contains(p);
                            if (m.Groups[2].Value == "+" && on) bits[b + k] = p; else if (m.Groups[2].Value == "-" && on) bits[b + k] = '-'; else if (m.Groups[2].Value == "=") bits[b + k] = on ? p : '-';
                        }
                    }
                }
            }
            n.mode = new string(bits); qMut = true;
        }
    }

    // ./script: runs only with the execute bit, as bash does
    void QRunScript(string path, List<string> o)
    {
        var n = QGet(path);
        if (n == null) { QErr("bash: " + path + ": No such file or directory"); return; }
        if (n.dir) { QErr("bash: " + path + ": Is a directory"); return; }
        bool x = n.owner == "you" || qSu ? n.mode[3] == 'x' : n.mode[9] == 'x';
        if (!x) { QErr("bash: " + path + ": Permission denied"); return; }
        if (n.Path.StartsWith("/usr/bin/")) { QExec(new List<string> { n.name }, null, o, false); return; }
        var echo = n.text.Split('\n').Where(l => l.StartsWith("echo ")).Select(l => l.Substring(5).Trim('"')).ToList();
        o.AddRange(echo); qMut = true; SetFlag("q:ran:" + n.name);
    }

    // ---------- software ----------
    void QDnf(List<string> args, List<string> o)
    {
        if (args.Count == 0) { QErr("dnf: a command is needed: dnf search WORD, dnf install PACKAGE, dnf remove PACKAGE"); return; }
        var sub = args[0]; var names = args.Skip(1).Where(x => !x.StartsWith("-")).ToList();
        switch (sub)
        {
            case "search":
                {
                    if (names.Count == 0) { QErr("Error: dnf search needs a word to look for."); return; }
                    var hits = QPackages.Where(p => names.Any(w => p.name.Contains(w) || p.desc.Contains(w))).ToList();
                    if (hits.Count == 0) { o.Add("No matches found."); return; }
                    o.Add("Matched packages:"); foreach (var p in hits) o.Add(p.name + ".x86_64 : " + p.desc); return;
                }
            case "install": case "remove":
                {
                    if (!qSu) { QErr("Error: This command has to be run with superuser privileges (under the root user on most systems)."); return; }
                    if (names.Count == 0) { QErr("Error: Need to pass a list of pkgs to " + sub); return; }
                    foreach (var name in names)
                    {
                        var p = QPackages.FirstOrDefault(x => x.name == name);
                        if (sub == "install")
                        {
                            if (p.name == null) { QErr("No match for argument: " + name); QErr("Error: Unable to find a match: " + name); continue; }
                            if (qPkgs.Contains(name)) { o.Add("Package " + name + " is already installed."); o.Add("Dependencies resolved."); o.Add("Nothing to do."); o.Add("Complete!"); continue; }
                            qPkgs.Add(name); var b = QMake("/usr/bin/" + p.what, false, "root"); b.mode = "-rwxr-xr-x"; b.text = "\u007fELF"; qMut = true;
                            o.Add("Installing:"); o.Add("  " + name); o.Add("Installed: " + name); o.Add("Complete!");
                        }
                        else
                        {
                            if (!qPkgs.Contains(name)) { o.Add("No match for argument: " + name); o.Add("No packages marked for removal."); continue; }
                            qPkgs.Remove(name); var b = QGet("/usr/bin/" + (p.what ?? name)); if (b != null) b.parent.kids.Remove(b.name); qMut = true;
                            o.Add("Removing:"); o.Add("  " + name); o.Add("Removed: " + name); o.Add("Complete!");
                        }
                    }
                    return;
                }
            case "list":
                o.Add("Installed Packages"); foreach (var p in qPkgs.OrderBy(x => x)) o.Add(p + ".x86_64"); return;
        }
        QErr("No such command: " + sub + ". Userland's dnf knows search, install, remove and list.");
    }

    void QPkgRun(string cmd, List<string> args, List<string> o)
    {
        switch (cmd)
        {
            case "tree":
                {
                    var dir = QGet(args.FirstOrDefault() ?? "."); if (dir == null || !dir.dir) { QErr((args.FirstOrDefault() ?? ".") + " [error opening dir]"); return; }
                    o.Add(args.FirstOrDefault() ?? "."); int dirs = 0, files = 0;
                    void Walk(QNode n, string pre) { var ks = n.kids.Values.Where(k => !k.name.StartsWith(".")).ToList(); for (int i = 0; i < ks.Count; i++) { bool last = i == ks.Count - 1; o.Add(pre + (last ? "└── " : "├── ") + ks[i].name); if (ks[i].dir) { dirs++; Walk(ks[i], pre + (last ? "    " : "│   ")); } else files++; } }
                    Walk(dir, ""); o.Add(""); o.Add(dirs + " directories, " + files + " files"); return;
                }
            case "cowsay":
                {
                    var t = args.Count == 0 ? "Moo." : string.Join(" ", args);
                    o.Add(" " + new string('_', t.Length + 2)); o.Add("< " + t + " >"); o.Add(" " + new string('-', t.Length + 2));
                    o.Add("        \\   ^__^"); o.Add("         \\  (oo)\\_______"); o.Add("            (__)\\       )\\/\\"); o.Add("                ||----w |"); o.Add("                ||     ||"); return;
                }
            case "fortune": o.Add("Read the manual. Then read it again."); return;
            case "figlet": o.Add(string.Join(" ", args).ToUpperInvariant()); return;
            case "telnet": QErr("telnet: give it a host name: telnet HOST"); return;
            case "nano": QErr("nano is installed, but Userland has no editor screen. Use echo TEXT > FILE."); return;
        }
    }

    // ---------- processes ----------
    void QPs(List<string> args, List<string> o)
    {
        bool all = args.Any(x => x.Contains('a') || x.Contains('e') || x.Contains('A'));
        if (!all)
        {
            o.Add("    PID TTY          TIME CMD"); o.Add("   2001 pts/0    00:00:00 bash"); o.Add("   2002 pts/0    00:00:00 ps"); return;
        }
        o.Add("USER       PID %CPU %MEM TTY  STAT TIME COMMAND");
        foreach (var p in qProcs) o.Add(p.user.PadRight(6) + p.pid.ToString().PadLeft(8) + (p.cpu.ToString("0.0")).PadLeft(5) + p.mem.ToString("0.0").PadLeft(5) + " " + (p.user == "root" ? "?   " : "pts0") + " " + p.stat.PadRight(4) + " 0:01 " + p.cmd);
        o.Add("you        2002  0.0  0.1 pts0 R+   0:00 ps " + string.Join(" ", args));
    }
    void QTop(List<string> o, bool piped)
    {
        var lines = new List<string> { "top - 09:12:00 up 3 days,  1 user,  load average: 2.10, 1.05, 0.50", "Tasks: " + (qProcs.Count + 1) + " total, " + qProcs.Count(p => p.stat == "R") + " running", "", "    PID USER      %CPU %MEM COMMAND" };
        foreach (var p in qProcs.OrderByDescending(p => p.cpu)) lines.Add(p.pid.ToString().PadLeft(7) + " " + p.user.PadRight(8) + p.cpu.ToString("0.0").PadLeft(6) + p.mem.ToString("0.0").PadLeft(5) + " " + p.cmd.Split('/').Last());
        if (piped) { o.AddRange(lines); return; }
        qPagerLines = lines; qPagerTitle = "top";
    }
    void QKill(List<string> args)
    {
        string sig = "TERM"; var pids = new List<string>();
        for (int i = 0; i < args.Count; i++)
        {
            var x = args[i];
            if (x == "-s" && i + 1 < args.Count) { sig = args[++i].ToUpperInvariant().Replace("SIG", ""); continue; }
            if (x == "-9" || x.ToUpperInvariant() == "-KILL" || x.ToUpperInvariant() == "-SIGKILL") { sig = "KILL"; continue; }
            if (x == "-15" || x.ToUpperInvariant() == "-TERM" || x.ToUpperInvariant() == "-SIGTERM") { sig = "TERM"; continue; }
            if (x.StartsWith("-") && x.Length > 1) { QErr("bash: kill: " + x.Substring(1) + ": invalid signal specification"); return; }
            pids.Add(x);
        }
        if (sig == "9") sig = "KILL";
        if (pids.Count == 0) { QErr("kill: usage: kill [-s sigspec | -signum] pid"); return; }
        foreach (var raw in pids)
        {
            if (!int.TryParse(raw, out var pid)) { QErr("bash: kill: " + raw + ": arguments must be process or job IDs"); continue; }
            var p = qProcs.FirstOrDefault(x => x.pid == pid);
            if (p == null) { QErr("bash: kill: (" + pid + ") - No such process"); continue; }
            if (p.user == "root" && !qSu) { QErr("bash: kill: (" + pid + ") - Operation not permitted"); continue; }
            qMut = true;
            if (sig == "TERM" && p.catchTerm) { SetFlag("q:termed:" + pid); continue; } // it caught TERM and kept running
            qProcs.Remove(p); var d = QGet("/proc/" + pid); if (d != null) d.parent.kids.Remove(d.name);
            if (p.cmd == "hungd") QSetUnit(qUnits["hungd.service"], "inactive");
        }
    }
    bool QAlive(int pid) { QEnsureShell(); return qProcs.Any(p => p.pid == pid); }

    // ---------- services ----------
    void QSetUnit(QUnit u, string active) { u.active = active; u.sub = active == "active" ? "running" : active == "failed" ? "failed" : "dead"; }
    string QUnitName(string raw) => raw.Contains('.') ? raw : raw + ".service";
    void QSystemctl(List<string> args, List<string> o)
    {
        if (args.Count == 0) { o.Add("UNIT                 LOAD   ACTIVE   SUB     DESCRIPTION"); foreach (var u in qUnits.Values) o.Add(u.name.PadRight(20) + " loaded " + u.active.PadRight(8) + " " + u.sub.PadRight(7) + " " + u.desc); return; }
        var sub = args[0];
        if (args.Count < 2 && sub != "list-units") { QErr("Too few arguments."); return; }
        if (sub == "list-units") { QSystemctl(new List<string>(), o); return; }
        var name = QUnitName(args[1]);
        if (!qUnits.TryGetValue(name, out var unit))
        {
            if (sub == "status") QErr("Unit " + name + " could not be found."); else QErr("Failed to " + sub + " " + name + ": Unit " + name + " not found.");
            return;
        }
        switch (sub)
        {
            case "status":
                o.Add("● " + name + " - " + unit.desc);
                o.Add("     Loaded: loaded (/etc/systemd/system/" + name + "; " + (unit.enabled ? "enabled" : "disabled") + "; preset: disabled)");
                o.Add("     Active: " + unit.active + " (" + unit.sub + ")" + (unit.active == "failed" ? " since Wed 2026-12-17 09:02:41" : ""));
                if (unit.log.Count > 0) { o.Add(""); o.AddRange(unit.log.TakeLast(3)); }
                if (unit.active == "failed") qFail = true;
                return;
            case "start": case "stop": case "restart": case "enable": case "disable":
                if (!qSu) { QErr("Failed to " + sub + " " + name + ": Interactive authentication required."); QErr("See system logs and 'systemctl status " + name + "' for details."); return; }
                qMut = true;
                if (sub == "enable") { if (!unit.enabled) { unit.enabled = true; o.Add("Created symlink /etc/systemd/system/multi-user.target.wants/" + name + " → /etc/systemd/system/" + name + "."); } return; }
                if (sub == "disable") { if (unit.enabled) { unit.enabled = false; o.Add("Removed \"/etc/systemd/system/multi-user.target.wants/" + name + "\"."); } return; }
                if (sub == "stop") { QSetUnit(unit, "inactive"); unit.log.Add("Dec 17 09:13:00 userland systemd[1]: Stopped " + name + " - " + unit.desc + "."); if (name == "hungd.service") qProcs.RemoveAll(p => p.cmd == "hungd"); return; }
                if (unit.failWhy != null) { QSetUnit(unit, "failed"); unit.log.Add("Dec 17 09:13:00 userland " + name.Replace(".service", "") + "[990]: error: " + unit.failWhy); QErr("Job for " + name + " failed because the control process exited with error code."); QErr("See \"systemctl status " + name + "\" and \"journalctl -xeu " + name + "\" for details."); return; }
                QSetUnit(unit, "active"); unit.log.Add("Dec 17 09:13:00 userland systemd[1]: Started " + name + " - " + unit.desc + "."); return;
        }
        QErr("Unknown command verb '" + sub + "'.");
    }
    void QJournalctl(List<string> args, List<string> o)
    {
        int k = args.IndexOf("-u"); string unitRaw = k >= 0 && k + 1 < args.Count ? args[k + 1] : args.FirstOrDefault(a => a.StartsWith("--unit="))?.Substring(7);
        if (unitRaw == null) { foreach (var u in qUnits.Values) o.AddRange(u.log); if (o.Count == 0) o.Add("-- No entries --"); return; }
        var name = QUnitName(unitRaw);
        if (!qUnits.TryGetValue(name, out var unit) || unit.log.Count == 0) { o.Add("-- No entries --"); return; }
        o.AddRange(unit.log);
    }
    bool QUnitActive(string n) { QEnsureShell(); return qUnits.TryGetValue(n, out var u) && u.active == "active"; }
    bool QUnitEnabled(string n) { QEnsureShell(); return qUnits.TryGetValue(n, out var u) && u.enabled; }
    bool QInstalled(string p) { QEnsureShell(); return qPkgs.Contains(p); }

    // ---------- manuals and --help ----------
    // NAME lines as the man pages give them; the rest is a short summary written for the game (see docs/facts.md).
    static readonly Dictionary<string, string> QMan = new()
    {
        ["ls"] = "LS(1)                  User Commands                  LS(1)\n\nNAME\n       ls - list directory contents\n\nSYNOPSIS\n       ls [OPTION]... [FILE]...\n\nDESCRIPTION\n       List information about the FILEs (the current\n       directory by default).\n\n       -a, --all\n              do not ignore entries starting with .\n\n       -l     use a long listing format",
        ["cat"] = "CAT(1)                 User Commands                 CAT(1)\n\nNAME\n       cat - concatenate files and print on the standard output\n\nSYNOPSIS\n       cat [OPTION]... [FILE]...\n\nDESCRIPTION\n       Concatenate FILE(s) to standard output.",
        ["head"] = "HEAD(1)                User Commands                HEAD(1)\n\nNAME\n       head - output the first part of files\n\nSYNOPSIS\n       head [OPTION]... [FILE]...\n\nDESCRIPTION\n       Print the first 10 lines of each FILE to standard output.\n\n       -n, --lines=[-]NUM\n              print the first NUM lines instead of the first 10",
        ["less"] = "LESS(1)                General Commands               LESS(1)\n\nNAME\n       less - opposite of more\n\nSYNOPSIS\n       less [options] [file]...\n\nDESCRIPTION\n       Shows a file one screen at a time.\n       SPACE   forward one screen\n       b       backward one screen\n       q       quit",
        ["man"] = "MAN(1)                Manual pager utils              MAN(1)\n\nNAME\n       man - an interface to the system reference manuals\n\nSYNOPSIS\n       man [man options] [[section] page ...] ...\n\nDESCRIPTION\n       man is the system's manual pager. Each page argument\n       is normally the name of a program. The page opens in\n       a pager: Space goes down, q quits.",
        ["mkdir"] = "MKDIR(1)               User Commands               MKDIR(1)\n\nNAME\n       mkdir - make directories\n\nSYNOPSIS\n       mkdir [OPTION]... DIRECTORY...\n\nDESCRIPTION\n       Create the DIRECTORY(ies), if they do not already exist.\n\n       -p, --parents\n              no error if existing, make parent directories as needed",
        ["touch"] = "TOUCH(1)               User Commands               TOUCH(1)\n\nNAME\n       touch - change file timestamps\n\nSYNOPSIS\n       touch [OPTION]... FILE...\n\nDESCRIPTION\n       A FILE argument that does not exist is created empty.",
        ["echo"] = "ECHO(1)                User Commands                ECHO(1)\n\nNAME\n       echo - display a line of text\n\nSYNOPSIS\n       echo [SHORT-OPTION]... [STRING]...\n\nDESCRIPTION\n       Echo the STRING(s) to standard output.",
        ["cp"] = "CP(1)                  User Commands                  CP(1)\n\nNAME\n       cp - copy files and directories\n\nSYNOPSIS\n       cp [OPTION]... SOURCE DEST\n\nDESCRIPTION\n       Copy SOURCE to DEST.\n\n       -r, -R, --recursive\n              copy directories recursively",
        ["mv"] = "MV(1)                  User Commands                  MV(1)\n\nNAME\n       mv - move (rename) files\n\nSYNOPSIS\n       mv [OPTION]... SOURCE DEST\n\nDESCRIPTION\n       Rename SOURCE to DEST, or move SOURCE(s) to DIRECTORY.",
        ["rm"] = "RM(1)                  User Commands                  RM(1)\n\nNAME\n       rm - remove files or directories\n\nSYNOPSIS\n       rm [OPTION]... [FILE]...\n\nDESCRIPTION\n       rm removes each specified file. By default, it does\n       not remove directories.\n\n       -r, -R, --recursive\n              remove directories and their contents recursively",
        ["grep"] = "GREP(1)                User Commands                GREP(1)\n\nNAME\n       grep, egrep, fgrep, rgrep - print lines that match patterns\n\nSYNOPSIS\n       grep [OPTION...] PATTERNS [FILE...]\n\nDESCRIPTION\n       grep searches for PATTERNS in each FILE.\n\n       -i, --ignore-case\n              Ignore case distinctions in patterns and input data\n       -c, --count\n              print a count of matching lines",
        ["wc"] = "WC(1)                  User Commands                  WC(1)\n\nNAME\n       wc - print newline, word, and byte counts for each file\n\nSYNOPSIS\n       wc [OPTION]... [FILE]...\n\nDESCRIPTION\n       -l, --lines\n              print the newline counts",
        ["sort"] = "SORT(1)                User Commands                SORT(1)\n\nNAME\n       sort - sort lines of text files\n\nSYNOPSIS\n       sort [OPTION]... [FILE]...\n\nDESCRIPTION\n       Write sorted concatenation of all FILE(s) to standard\n       output.\n\n       -r, --reverse\n              reverse the result of comparisons",
        ["chmod"] = "CHMOD(1)               User Commands               CHMOD(1)\n\nNAME\n       chmod - change file mode bits\n\nSYNOPSIS\n       chmod [OPTION]... MODE[,MODE]... FILE...\n\nDESCRIPTION\n       u is the user who owns the file, g the group, o others,\n       a all. + adds, - removes. r read, w write, x execute.",
        ["ps"] = "PS(1)                  User Commands                  PS(1)\n\nNAME\n       ps - report a snapshot of the current processes.\n\nSYNOPSIS\n       ps [options]\n\nDESCRIPTION\n       ps shows the processes of your terminal.\n       ps aux shows every process on the system.",
        ["top"] = "TOP(1)                 User Commands                 TOP(1)\n\nNAME\n       top - display Linux processes\n\nSYNOPSIS\n       top\n\nDESCRIPTION\n       A live, updating view of the running processes,\n       busiest first. q quits.",
        ["kill"] = "KILL(1)                User Commands                KILL(1)\n\nNAME\n       kill - send a signal to a process\n\nSYNOPSIS\n       kill [-signal|-s signal] pid...\n\nDESCRIPTION\n       The default signal is TERM, which a process may catch.\n       KILL (kill -9) cannot be caught.",
        ["whoami"] = "WHOAMI(1)              User Commands              WHOAMI(1)\n\nNAME\n       whoami - print effective user name\n\nSYNOPSIS\n       whoami [OPTION]...",
        ["pwd"] = "PWD(1)                 User Commands                 PWD(1)\n\nNAME\n       pwd - print name of current/working directory\n\nSYNOPSIS\n       pwd [OPTION]...",
        ["sudo"] = "SUDO(8)            System Manager's Manual            SUDO(8)\n\nNAME\n       sudo, sudoedit — execute a command as another user\n\nSYNOPSIS\n       sudo command\n\nDESCRIPTION\n       Runs one command as the superuser, root. By default\n       it asks for your own password, not root's.",
        ["dnf"] = "DNF(8)                       DNF                       DNF(8)\n\nNAME\n       dnf - DNF Command Reference\n\nSYNOPSIS\n       dnf [options] <command> [<args>...]\n\nDESCRIPTION\n       search WORD      find packages\n       install PACKAGE  install a package (as root)\n       remove PACKAGE   remove a package (as root)",
        ["systemctl"] = "SYSTEMCTL(1)                systemctl                SYSTEMCTL(1)\n\nNAME\n       systemctl - Control the systemd system and service manager\n\nSYNOPSIS\n       systemctl [OPTIONS...] COMMAND [UNIT...]\n\nDESCRIPTION\n       status UNIT    show a unit's state and latest log lines\n       start UNIT     start it now\n       stop UNIT      stop it now\n       enable UNIT    start it at every boot",
        ["journalctl"] = "JOURNALCTL(1)              journalctl              JOURNALCTL(1)\n\nNAME\n       journalctl - Print log entries from the systemd journal\n\nSYNOPSIS\n       journalctl [OPTIONS...]\n\nDESCRIPTION\n       -u UNIT    show the messages of one unit",
    };
    static readonly Dictionary<string, string> QHelp = new()
    {
        ["ls"] = "Usage: ls [OPTION]... [FILE]...\nList information about the FILEs (the current directory by default).\n  -a, --all                  do not ignore entries starting with .\n  -l                         use a long listing format",
        ["head"] = "Usage: head [OPTION]... [FILE]...\nPrint the first 10 lines of each FILE to standard output.\n  -n, --lines=[-]NUM       print the first NUM lines instead of the first 10",
        ["cat"] = "Usage: cat [OPTION]... [FILE]...\nConcatenate FILE(s) to standard output.",
        ["mkdir"] = "Usage: mkdir [OPTION]... DIRECTORY...\nCreate the DIRECTORY(ies), if they do not already exist.\n  -p, --parents     no error if existing, make parent directories as needed",
        ["cp"] = "Usage: cp [OPTION]... [-T] SOURCE DEST\nCopy SOURCE to DEST, or multiple SOURCE(s) to DIRECTORY.",
        ["mv"] = "Usage: mv [OPTION]... [-T] SOURCE DEST\nRename SOURCE to DEST, or move SOURCE(s) to DIRECTORY.",
        ["rm"] = "Usage: rm [OPTION]... [FILE]...\nRemove (unlink) the FILE(s).\n  -r, -R, --recursive   remove directories and their contents recursively",
        ["touch"] = "Usage: touch [OPTION]... FILE...\nA FILE argument that does not exist is created empty.",
        ["wc"] = "Usage: wc [OPTION]... [FILE]...\n  -l, --lines            print the newline counts",
        ["sort"] = "Usage: sort [OPTION]... [FILE]...\nWrite sorted concatenation of all FILE(s) to standard output.",
        ["grep"] = "Usage: grep [OPTION]... PATTERNS [FILE]...\nSearch for PATTERNS in each FILE.\n  -i, --ignore-case         ignore case distinctions in patterns and data",
        ["chmod"] = "Usage: chmod [OPTION]... MODE[,MODE]... FILE...\nChange the mode of each FILE to MODE.",
        ["whoami"] = "Usage: whoami [OPTION]...\nPrint the user name associated with the current effective user ID.",
        ["pwd"] = "Usage: pwd [OPTION]...\nPrint the full filename of the current working directory.",
    };
}
