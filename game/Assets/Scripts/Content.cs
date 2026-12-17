// Everything Userland says: places, files, people, abilities. Each fact is tagged [F#], the row in docs/facts.md.
// The tags are stripped before text reaches the screen.
using System.Collections.Generic;

public sealed class Ability
{
    public string id, name, syntax, what, doc, docUrl; public string[] facts;
}

public sealed class Zone { public string map, path, title; public int x0, y0, x1, y1; }

public static class Content
{
    public const string Version = "0.3.0";

    public static readonly Ability[] Abilities =
    {
        new Ability { id = "cat", name = "cat", syntax = "cat FILE", what = "Prints what is in a file. In Userland: read stones, signs and scrolls.", doc = "cat(1)", docUrl = "https://man7.org/linux/man-pages/man1/cat.1.html", facts = new[] { "F2" } },
        new Ability { id = "kill", name = "kill", syntax = "kill PID   ·   kill -9 PID   ·   kill -- -PGID", what = "Sends a signal to a process. With no signal named it sends TERM, which a process may catch. Nothing can catch KILL (-9). A negative number after -- is a process group: every process in it gets the signal.", doc = "kill(1), signal(7)", docUrl = "https://man7.org/linux/man-pages/man1/kill.1.html", facts = new[] { "F7", "F8", "F31" } },
        new Ability { id = "ls", name = "ls", syntax = "ls   ·   ls -a", what = "Lists what is in the directory you are in. -a also shows names that start with a dot, which ls hides.", doc = "ls(1)", docUrl = "https://man7.org/linux/man-pages/man1/ls.1.html", facts = new[] { "F1" } },
        new Ability { id = "chmod", name = "chmod", syntax = "chmod +x FILE   ·   ./FILE", what = "Changes a file's mode bits. +x lets the file be executed. Then run it by its path: ./FILE (bash looks for a bare name only in PATH, not in the folder you are in).", doc = "chmod(1), bash(1)", docUrl = "https://man7.org/linux/man-pages/man1/chmod.1.html", facts = new[] { "F5", "F30" } },
        new Ability { id = "cd", name = "cd", syntax = "cd DIR   ·   cd", what = "Changes your current directory. On its own it takes you home. In Userland: travel to any directory you have found.", doc = "bash(1)", docUrl = "https://man7.org/linux/man-pages/man1/bash.1.html", facts = new[] { "F3" } },
        new Ability { id = "grep", name = "grep", syntax = "grep WORD FILE...   ·   grep -r WORD .   ·   CMD | grep WORD", what = "Prints the lines that match a pattern, from the files you name, or from another command's output after a pipe. With no file and no -r, grep reads standard input: a real shell would just wait. In Userland the matching stones light up.", doc = "grep(1)", docUrl = "https://man7.org/linux/man-pages/man1/grep.1.html", facts = new[] { "F6", "F29" } },
        new Ability { id = "systemctl", name = "systemctl", syntax = "systemctl status UNIT   ·   sudo systemctl start|stop|restart UNIT", what = "Controls systemd units. status shows the state and the unit's latest log lines; changing a unit (start, stop, restart) needs root, so put sudo in front.", doc = "Manage system services with systemctl (RHEL 10)", docUrl = "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-managing_system_services_with_systemctl", facts = new[] { "F9", "F11", "F12", "F32", "F33" } },
        new Ability { id = "journalctl", name = "journalctl", syntax = "journalctl -u UNIT", what = "Shows the journal's log messages for one unit: the first place to look when a service fails.", doc = "journalctl(1)", docUrl = "https://man7.org/linux/man-pages/man1/journalctl.1.html", facts = new[] { "F10" } },
        new Ability { id = "ss", name = "ss", syntax = "sudo ss -ltnp", what = "Lists sockets. -l listening ones, -t TCP, -n numbers instead of names, -p the process using each. Only root sees every process, so use sudo. The way to find what holds a port.", doc = "ss(8)", docUrl = "https://man7.org/linux/man-pages/man8/ss.8.html", facts = new[] { "F34" } },
        new Ability { id = "rpm", name = "rpm", syntax = "rpm -q NAME   ·   rpm -qf FILE   ·   rpm -qa", what = "Asks the RPM database what is installed: -q a package by name, -qf the package that owns a file, -qa every package.", doc = "rpm(8)", docUrl = "https://man7.org/linux/man-pages/man8/rpm.8.html", facts = new[] { "F20", "F21" } },
        new Ability { id = "dnf", name = "dnf", syntax = "dnf search WORD · dnf provides FILE · dnf history   ·   sudo dnf install|remove PKG · sudo dnf history undo ID · sudo dnf autoremove", what = "Finds, installs and removes packages, and resolves their dependencies for you. dnf history lists what changed, and dnf history undo reverts one change. Anything that changes the system needs root: sudo.", doc = "Install, upgrade, and remove packages (RHEL 10)", docUrl = "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-installing_rhel_content", facts = new[] { "F22", "F23", "F24", "F25", "F26", "F27", "F28", "F33", "F36" } },
    };
    public static Ability AbilityById(string id) { foreach (var a in Abilities) if (a.id == id) return a; return null; }

    // Commands every process has from the start (they need no item).
    public static readonly string[] Builtins = { "help", "pwd", "clear", "sudo" };

    public static readonly Zone[] Zones =
    {
        new Zone { map = "overworld", path = "/home/you", title = "Home", x0 = 26, y0 = 32, x1 = 47, y1 = 43 },
        new Zone { map = "overworld", path = "/home/you/.cache", title = ".cache (hidden)", x0 = 48, y0 = 35, x1 = 55, y1 = 41 },
        new Zone { map = "overworld", path = "/home/you/garden", title = "The garden", x0 = 24, y0 = 14, x1 = 55, y1 = 31 },
        new Zone { map = "overworld", path = "/home/you/.trash", title = ".trash (hidden)", x0 = 37, y0 = 0, x1 = 55, y1 = 13 },
        new Zone { map = "overworld", path = "/home/you/bin", title = "The bridge path", x0 = 22, y0 = 0, x1 = 36, y1 = 13 },
        new Zone { map = "overworld", path = "/etc", title = "/etc, the town of settings", x0 = 0, y0 = 0, x1 = 21, y1 = 19 },
        new Zone { map = "overworld", path = "/var/log", title = "/var/log, the marsh of old lines", x0 = 0, y0 = 20, x1 = 21, y1 = 43 },
        new Zone { map = "vault", path = "/etc/systemd/system", title = "The Unit Vault", x0 = 0, y0 = 0, x1 = 39, y1 = 39 },
        new Zone { map = "bazaar", path = "/usr", title = "The Package Bazaar", x0 = 0, y0 = 39, x1 = 29, y1 = 48 },
        new Zone { map = "bazaar", path = "/usr/bin", title = "The market street", x0 = 0, y0 = 26, x1 = 29, y1 = 38 },
        new Zone { map = "bazaar", path = "/usr/share", title = "The east bank", x0 = 30, y0 = 16, x1 = 43, y1 = 48 },
        new Zone { map = "bazaar", path = "/usr/lib64", title = "The lair of orphaned libraries", x0 = 0, y0 = 0, x1 = 43, y1 = 15 },
        new Zone { map = "library", path = "/usr/share/man", title = "The library of manuals", x0 = 0, y0 = 0, x1 = 29, y1 = 25 },
        new Zone { map = "workshop", path = "/tmp", title = "The workshop", x0 = 0, y0 = 0, x1 = 33, y1 = 27 },
        new Zone { map = "proc", path = "/proc", title = "The hall of processes", x0 = 0, y0 = 0, x1 = 29, y1 = 25 },
    };

    // Files: what `cat NAME` prints near the object. Key = map:marker-or-name.
    public static readonly Dictionary<string, string> Files = new()
    {
        ["README"] = "Welcome, new process.\nYou were just started, and you live in /home/you.\nEverything here is a file, and you can read a file with cat [F2].\n\nRunaway processes roam the garden to the north. Find a way to stop them.",
        ["notes.txt"] = "Notes, found in the garden:\nSome paths here are hidden. Hidden files and directories have names that start with a dot, and a plain ls won't show them [F1].\nThere's an old path somewhere along the north wall.",
        ["bridge.sh"] = "#!/bin/sh\n# extends the bridge over the river\n\nMode: -rw-r--r--   (not executable)\nIt can't run until someone gives it +x [F5].",
        ["bridge.sh+x"] = "#!/bin/sh\n# extends the bridge over the river\n\nMode: -rwxr-xr-x   (executable)\nRun it by its path:  ./bridge.sh  [F30]",
        ["vault.txt"] = "A brass plate by the hatch:\nAdmins keep their own unit files in /etc/systemd/system [F19].\nThe hatch opens only for a process that changes into that directory.",
        ["units.txt"] = "The Unit Vault.\nEvery gate in here is a systemd unit. Start a unit and its gate opens.\nsystemctl starts, stops and restarts units, and shows their status [F9].",
        ["lift.socket"] = "[Socket]\nListenStream=9090\n\nsystemd listens on this socket and starts lift.service only when traffic arrives [F11].\nThe RHEL web console starts the same way: cockpit.socket, on port 9090.\nStart the socket, then step onto the port.",
        ["bridge.service"] = "[Unit]\nDescription=Vault bridge\nRequires=power.service\n\nRequires= is a strong dependency: start bridge.service, and power.service starts with it [F12].",
        ["wall.txt"] = "Scratched into the wall, next to a tool someone left behind:\n\"Address already in use? Then another process holds the port [F13]. The journal won't name it.\nss lists sockets: -l listening, -t TCP, -n numbers, -p the process behind each. Only root sees every process: sudo ss -ltnp\" [F34]",
        ["lamp.conf"] = "# /etc/lamp.conf\nbrightness=high\n",
        ["cron"] = "", // cron talks instead
        ["welcome.txt"] = "The Package Bazaar, /usr.\nEverything on this computer that you didn't write yourself came in a package: programs in /usr/bin, their files in /usr/share, their libraries in /usr/lib64.\nThe RPM database remembers every package that is installed, and which files belong to it.",
        ["gate.txt"] = "The market gate opens for a process that can ask the RPM database a question.\nIs bash installed? Ask with  rpm -q bash  [F20].",
        ["crate"] = "A crate lies in the street, stamped with a path: /usr/bin/lantern.\nWhich package does that file belong to?  rpm -qf /usr/bin/lantern  asks the database [F21].",
        ["ferry.txt"] = "The canal.\nThe old ferry was removed. Maybe a package still carries processes across.\ndnf search looks for a word in package names and summaries [F22].",
        ["fountain.txt"] = "The fountain square.\nThe fog came the day someone installed something here. dnf history lists every install and removal, with an ID for each [F25].\ndnf history undo ID takes one of them back [F26].",
        ["north-gate.txt"] = "The north gate.\nIt opens for any process that has the file /usr/bin/unlock.\nWhich package provides that file?  dnf provides /usr/bin/unlock  [F23].",
        ["trash.txt"] = "A note pinned to a bin:\n\"Every copy here was forked by one parent. A copy's label shows its own PID and its parent's, the PPID.\nWhile the parent runs, it forks a new copy for each one you stop.\"",
        ["lair.txt"] = "Scratched into the stone:\n\"The old market was removed with rpm -e. rpm removes only the package you name, so its libraries stayed behind: installed as dependencies, needed by nothing.\nThey aren't processes, so kill won't help.\ndnf autoremove removes every package installed only as a dependency that nothing needs any more\" [F28].",
    };

    // The marsh's log stones (in order of the 'l' markers in the map). One of them holds the way to the vault.
    public static readonly string[] LogLines =
    {
        "08:00:01 cron: ran the hourly job",
        "08:00:07 garden: four runaway processes seen",
        "08:01:12 home: a new process started",
        "08:02:30 bridge.sh: permission denied (not executable)",
        "08:03:44 cron: woke on time, as always",
        "08:05:10 river: the bridge is down",
        "08:06:58 trash: something keeps copying itself",
        "08:09:21 home: README was read",
        "08:10:03 marsh: fog rolling in",
        "08:13:37 vault: the old hatch in /etc leads to /etc/systemd/system. Enter it with cd",
        "08:14:15 lamp: cannot read /etc/lamp.conf",
        "08:15:40 hungd: restarting again",
        "08:16:00 cron: ran the quarter-hour job",
        "08:17:22 hungd: restarting again",
        "08:18:09 marsh: frogs, probably",
        "08:19:45 hungd: still restarting",
        "08:21:30 cron: all quiet",
    };
    public const int VaultLogIndex = 9;

    public static readonly string[] CronTalk =
    {
        "Hoo. You found me. I'm cron, the daemon that runs scheduled commands [F14]. I wake on time, every time.",
        "You walk everywhere? Take this: cd. It changes your directory, and cd on its own takes you home [F3]. Here, cd takes you to any place you've already been.",
        "There was once a hatch here into the Unit Vault, where systemd keeps the units that run this town. Where it leads is written somewhere in the marsh's logs, south of here. grep would find it faster than reading every stone.",
    };
    public static readonly string[] CronAgain = { "Hoo. The logs are south. grep for vault." };
    public static readonly string[] CronDone = { "Hoo! hungd is running again. I heard it from here. Well done, process." };

    public static readonly string[] HungdCalm =
    {
        "hungd.service: active (running).",
        "Thank you. Something else held my port, so I could never start, and systemd kept trying again. Now I can do my job.",
        "Take this spare memory. And listen: something else in here just failed. I can hear it.",
    };

    public static readonly string[] ClerkTalk =
    {
        "Welcome to the Bazaar! I'm Manifest. I keep the RPM database: the list of every package installed here, and every file each one put on disk.",
        "Take this: rpm. It asks the database questions.  rpm -q NAME  says whether a package is installed, and its version [F20].  rpm -qf FILE  says which package a file belongs to [F21].",
        "The market gate is just north of us. It wants to know whether bash is installed.",
    };
    public static readonly string[] ClerkAgain = { "Ask the gate's question with rpm -q. And if you find a stray file, rpm -qf tells you whose it is." };
    public static readonly string[] ClerkDone = { "The lair is clean! No orphans left. The whole Bazaar is breathing easier, process." };
    public static readonly string[] HydraGone =
    {
        "dnf autoremove: Removing unused dependencies. Complete!",
        "Every orphaned library is gone, and with them the hydra. Nothing needed them; now nothing has to carry them.",
        "Take this spare memory. But wait: the market street just went dark.",
    };
    // The packages the Bazaar knows: name, version, summary, the file it provides, and what it needs.
    public static readonly (string name, string ver, string arch, string summary, string file, string dep)[] Packages =
    {
        ("bash", "5.2.26-6.el10", "x86_64", "The GNU Bourne Again shell", "/usr/bin/bash", null),
        ("lantern", "2.1-1.el10", "x86_64", "Lights the market street", "/usr/bin/lantern", null),
        ("ferry", "1.0-3.el10", "x86_64", "Carries processes across the canal", "/usr/bin/ferry", "oars"),
        ("ferry-docs", "1.0-3.el10", "noarch", "Documentation for the ferry", "/usr/share/doc/ferry", null),
        ("oars", "0.4-1.el10", "x86_64", "Rows the ferry", "/usr/lib64/liboars.so.0", null),
        ("keyring", "1.4-2.el10", "x86_64", "Keys for the north gate", "/usr/bin/unlock", null),
        ("fogmaker", "0.1-1.el10", "x86_64", "Makes fog. Lots of it", "/usr/bin/fogmaker", null),
        ("lantern-wicks", "2.1-1.el10", "noarch", "Wicks and settings for lantern", "/usr/share/lantern/wicks.conf", null),
        ("libmoss", "0.9-1.el10", "x86_64", "Moss library (old market)", "/usr/lib64/libmoss.so.0", null),
        ("libfern", "0.9-1.el10", "x86_64", "Fern library (old market)", "/usr/lib64/libfern.so.0", null),
        ("libreed", "0.9-1.el10", "x86_64", "Reed library (old market)", "/usr/lib64/libreed.so.0", null),
    };
    public static readonly string[] OrphanNames = { "libmoss", "libfern", "libreed" };

    // Page 1 of a lesson: what the command is, in everyday words, and what it does on a real Linux system.
    public static readonly Dictionary<string, string> Pickups = new()
    {
        ["cat"] = "cat shows what is inside a file [F2].\nOn a real Linux computer,  cat notes.txt  prints the file notes.txt on the screen.",
        ["kill"] = "kill stops a running program [F7].\nEvery running program is a process, and every process has a number, its PID. kill PID sends TERM, a polite request that a process may catch. kill -9 PID sends KILL, which no process can catch [F8].",
        ["ls"] = "ls lists what is in the folder you are in [F1].\nNames that start with a dot are hidden. ls -a lists those too.",
        ["chmod"] = "chmod changes what may be done with a file [F5].\nA script only runs when it is marked executable. chmod +x adds that mark.",
        ["cd"] = "cd moves you to another folder [F3].\ncd ~ takes you home. Here you can cd to any place you have already been.",
        ["grep"] = "grep finds the lines that contain a word [F6].\nName the files to search after the word:  grep WORD FILE.  * means every file here. With no file, grep reads its input instead, so a real shell would just sit and wait [F29].",
        ["systemctl"] = "systemctl starts, stops and checks services [F9].\nA service is a program that runs in the background, like a web server. Anyone may look:  systemctl status NAME.  Changing a service needs root, so put sudo in front:  sudo systemctl start NAME  [F33].",
        ["journalctl"] = "journalctl reads the logs services write [F10].\nWhen a service fails, its log says why. journalctl -u NAME shows one service's log.",
        ["ss"] = "ss lists network sockets [F34].\nA service that listens on a port holds a socket. sudo ss -ltnp shows every listening TCP socket, its port as a number, and the process that holds it.",
        ["rpm"] = "rpm asks the RPM database what is installed [F20].\nEvery package installed on Red Hat Enterprise Linux is recorded there, with each file it put on disk. rpm -q asks about a package; rpm -qf asks who owns a file [F21].",
        ["dnf"] = "dnf finds, installs and removes packages [F22].\nWhen a package needs others, dnf installs those too: it resolves the dependencies for you [F24]. It remembers every change, so you can undo one [F26]. Looking is for anyone; changing the system needs sudo [F36].",
        ["mem"] = "A spare memory page! Your memory grows by one.",
        ["lamp.conf"] = "You found lamp.conf and put it back where it belongs: /etc/lamp.conf.",
    };

    // Page 2 of a lesson: how to use the command right here.
    public static readonly Dictionary<string, string> Lessons = new()
    {
        ["cat"] = "Try it: stand next to the stone and press E (or tap the stone). A card asks which command to run on it: pick cat.",
        ["kill"] = "Try it: in the garden, each runaway shows its PID. Press Space: the prompt opens with  kill  typed for you. Add the number, like  kill 8034,  and press Enter.\nTab completes a PID, and clicking a runaway puts its kill command in the prompt.",
        ["ls"] = "Try it: here in the garden, press E, pick ls, then ls -a, and watch for something new.",
        ["chmod"] = "Try it: go west to the river. Next to the stone bridge.sh, press E and build  chmod +x bridge.sh.  Then run the script by its path:  ./bridge.sh",
        ["cd"] = "Try it:  cd ~  goes home and  cd /etc  comes back here. You'll need cd to reach the vault later.",
        ["grep"] = "Try it: in the marsh, /var/log, press E and build  grep vault *  to search every log file there for the word vault.",
        ["systemctl"] = "Try it:  systemctl status hall  shows the first gate is stopped.  sudo systemctl start hall  opens it.",
        ["rpm"] = "Try it: at the market gate, just north, press E and build  rpm -q bash",
        ["ss"] = "Try it: in hungd's room, press E and build  sudo ss -ltnp  (switch sudo on), then look for port 8080.",
        ["dnf"] = "Try it: at the canal, east of the market street, press E and build  dnf search ferry",
        ["journalctl"] = "Try it: the north gate is lamp.service and it won't start. Press E and build  journalctl -u lamp  to see why.",
    };

    public static readonly string[] Hints =
    {
        // shown after a while without progress, keyed by the next goal
    };

    // The three facts on the end card, with their doc links (QR shows the first).
    // Area 1 of Inside Linux [P1-P5]
    public static readonly (string text, string url)[] DebriefA1 =
    {
        ("Linux uses one row of a file's plate for you: the owner's, else the group's, else everyone's.", "https://man7.org/linux/man-pages/man7/path_resolution.7.html"),
        ("Each row has read (r), write (w) and run (x); a file runs only if your row has x.", "https://man7.org/linux/man-pages/man1/chmod.1.html"),
        ("chmod u+x, g+x and o+x open the run lock for the owner, the group or everyone else.", "https://man7.org/linux/man-pages/man1/chmod.1.html"),
    };
    public static readonly (string text, string url)[] Debrief =
    {
        ("Hidden files start with a dot; ls -a shows them.", "https://man7.org/linux/man-pages/man1/ls.1.html"),
        ("kill sends TERM unless you name another signal.", "https://man7.org/linux/man-pages/man1/kill.1.html"),
        ("systemctl starts, stops and restarts units on RHEL.", "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-managing_system_services_with_systemctl"),
    };

    public static readonly (string text, string url)[] Debrief2 =
    {
        ("rpm -q asks whether a package is installed; rpm -qf names the package that owns a file.", "https://man7.org/linux/man-pages/man8/rpm.8.html"),
        ("dnf install resolves dependencies for you; dnf history undo reverts one transaction.", "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-reverting_dnf_transactions"),
        ("dnf autoremove removes packages installed only as dependencies that nothing needs.", "https://dnf.readthedocs.io/en/latest/command_ref.html"),
    };


    // ---------- what you'll learn: the title screen, each region's opening card, and the README ----------
    public static string[] LearnTitle => Game.Beginner ? LearnB : Game.InsideLinux ? LearnA1 : LearnOld;
    static readonly string[] LearnB =
    {
        "You'll learn Linux from the very first command: who and where you are, files and folders, permissions, software, processes and services.",
        "Ten areas, for people who have never used a terminal.",
    };
    static readonly string[] LearnA1 =
    {
        "You'll learn who can use a file on Linux: read a file's lock plate, and open only the lock that's needed.",
        "Coming next: processes, services and packages, each in its own area.",
    };
    static readonly string[] LearnOld =
    {
        "You'll learn to find and fix a broken service on Linux: read its status and its log, find what holds its port, and start it again.",
        "On the way: files and hidden files, processes and signals, scripts, and RPM packages with dnf.",
    };
    public static (string region, string[] lines)[] Objectives => Game.InsideLinux ? ObjA1 : ObjOld;
    static readonly (string region, string[] lines)[] ObjA1 =
    {
        ("Home", new[] { "Read a file's lock plate: owner, group, everyone.", "Open only the lock that's needed.", "Fix a Permission denied on your own." }),
        ("The Unit Vault", new string[0]), ("The Package Bazaar", new string[0]),
    };
    static readonly (string region, string[] lines)[] ObjOld =
    {
        ("Home", new[] { "Read files with cat and find hidden ones with ls -a.", "Stop a process by its PID with kill, and stop a whole family of copies.", "Make a script executable with chmod +x and run it with ./" }),
        ("The Unit Vault", new[] { "Check a unit with systemctl status and change it with sudo systemctl.", "Read why a unit failed with journalctl -u.", "Find what holds a port with sudo ss -ltnp, then fix the service on your own." }),
        ("The Package Bazaar", new[] { "Ask the RPM database what is installed with rpm -q and rpm -qf.", "Find, install and undo packages with dnf and sudo dnf.", "Clean up orphaned dependencies, then fix a failed service on your own." }),
    };

    // ---------- fading help: the form the Goal box shows once you have used a command ----------
    public static readonly Dictionary<string, string> Patterns = new()
    {
        ["cat"] = "cat FILE", ["ls -a"] = "ls __", ["kill"] = "kill PID", ["chmod +x"] = "chmod __ FILE", ["./"] = "./SCRIPT",
        ["grep"] = "grep WORD FILE...", ["cd"] = "cd DIR", ["systemctl change"] = "sudo systemctl _____ UNIT", ["systemctl status"] = "systemctl ______ UNIT",
        ["journalctl -u"] = "journalctl __ UNIT", ["ss"] = "sudo ss -____", ["rpm -q"] = "rpm __ NAME", ["rpm -qf"] = "rpm ___ FILE",
        ["dnf search"] = "dnf ______ WORD", ["dnf install"] = "sudo dnf _______ PACKAGE", ["dnf history"] = "dnf _______", ["dnf history undo"] = "sudo dnf history ____ ID",
        ["dnf provides"] = "dnf ________ FILE", ["dnf autoremove"] = "sudo dnf __________",
    };

    // ---------- the command list (Q): every form you know, not the answer for this spot ----------
    // A form with an UPPERCASE placeholder asks for that argument next (from what is here); one without runs at once.
    public static readonly (string ability, string form)[] Forms =
    {
        ("cat", "cat FILE"), ("ls", "ls"), ("ls", "ls -a"), ("kill", "kill PID"), ("kill", "kill -9 PID"), ("kill", "kill -- -PGID"),
        ("chmod", "chmod +x FILE"), ("chmod", "./SCRIPT"), ("cd", "cd DIR"), ("cd", "cd ~"), ("grep", "grep WORD *"),
        ("systemctl", "systemctl status UNIT"), ("systemctl", "sudo systemctl start UNIT"), ("systemctl", "sudo systemctl restart UNIT"), ("systemctl", "sudo systemctl stop UNIT"),
        ("journalctl", "journalctl -u UNIT"), ("ss", "sudo ss -ltnp"),
        ("rpm", "rpm -q NAME"), ("rpm", "rpm -qf FILE"), ("rpm", "rpm -qa"),
        ("dnf", "dnf search WORD"), ("dnf", "dnf provides FILE"), ("dnf", "sudo dnf install PACKAGE"), ("dnf", "sudo dnf remove PACKAGE"),
        ("dnf", "dnf history"), ("dnf", "sudo dnf history undo ID"), ("dnf", "sudo dnf autoremove"),
    };
    // ---------- the command builder (E, Q, tap): pick a command, then its form, then what it acts on ----------
    // No sudo in these forms: sudo is a switch on the card, so running as root is the player's call too.
    public static readonly (string verb, string[] forms)[] Builder =
    {
        ("cat", new[] { "cat FILE" }), ("ls", new[] { "ls", "ls -a" }), ("kill", new[] { "kill PID", "kill -9 PID", "kill -- -PGID" }),
        ("chmod", new[] { "chmod +x FILE", "chmod -x FILE" }), ("./", new[] { "./SCRIPT" }), ("cd", new[] { "cd DIR", "cd ~" }),
        ("grep", new[] { "grep WORD FILE", "grep WORD *", "grep -r WORD ." }),
        ("systemctl", new[] { "systemctl status UNIT", "systemctl start UNIT", "systemctl restart UNIT", "systemctl stop UNIT" }),
        ("journalctl", new[] { "journalctl -u UNIT" }), ("ss", new[] { "ss -ltnp", "ss -ltn" }),
        ("rpm", new[] { "rpm -q NAME", "rpm -qf FILE", "rpm -qa" }),
        ("dnf", new[] { "dnf search WORD", "dnf provides FILE", "dnf install PACKAGE", "dnf remove PACKAGE", "dnf history", "dnf history undo ID", "dnf autoremove" }),
        ("pwd", new[] { "pwd" }),
    };
    public static string BuilderAbility(string verb) => verb == "./" ? "chmod" : verb;

    public static readonly string[] GrepWords = { "vault", "hungd", "cron", "bridge", "lamp", "trash" };
    public static readonly string[] SearchWords = { "ferry", "lantern", "keys", "fog", "moss" };

    // ---------- mistakes: what happened, the right form, and why. Each one comes back later as a check ----------
    public sealed class Miss { public string what, right, why, check; }
    public static readonly Dictionary<string, Miss> Misses = new()
    {
        ["lv-pwd"] = new Miss { what = "You needed the answer to find your folder.", right = "pwd", why = "pwd prints the folder you're in [B2].", check = "lv-pwd-what" },
        ["lv-whoami"] = new Miss { what = "You needed the answer to find your user name.", right = "whoami", why = "whoami prints your user name [B1].", check = "lv-whoami" },
        ["lv-hidden"] = new Miss { what = "You needed the answer to reach the hidden folder.", right = "cd .cache, then ls", why = "Hidden names start with a dot; ls -a shows them and cd goes in [B6, B8].", check = "lv-hidden-q" },
        ["lv-cdhome"] = new Miss { what = "You needed the answer to go home.", right = "cd", why = "cd with no folder name goes home [B6].", check = "lv-cdhome-q" },
        ["lv-read"] = new Miss { what = "You needed the answer to read a note.", right = "cat notes.txt (or cat secret.txt in the vault)", why = "cat prints a whole short file [B9].", check = "lv-read-q" },
        ["too-much"] = new Miss { what = "You opened everyone's run lock when a smaller one was enough.", right = "the owner's (u+x) or the group's (g+x) run lock", why = "It works, but now everyone can run it. Open the smallest lock that works [P4].", check = "least" },
        ["write-not-run"] = new Miss { what = "You opened a read or write lock to run a file.", right = "the run lock (x)", why = "Read lets you look inside and write lets you change it; only x lets you run it [P2, P3].", check = "x-run" },
        ["owner-row"] = new Miss { what = "You opened the group's lock on a file you own.", right = "your own row's lock (u+x)", why = "When you own a file, only the owner row counts, whatever the group row says [P1].", check = "rows" },
        ["wrong-row"] = new Miss { what = "You picked the wrong row of the gate's plate.", right = "the group row", why = "You aren't the owner, but you're in the group, so the group row counts [P1].", check = "group-row" },
        ["cause"] = new Miss { what = "You guessed the cause before reading the clues.", right = "the group row has no run lock", why = "The team board says your teammate is in web, and the plate shows the group row has no x [P1, P2].", check = "least" },
        ["term-caught"] = new Miss { what = "You sent TERM to a process that catches it.", right = "kill -9 PID", why = "TERM is a request, and a process may catch it. KILL (-9) can't be caught or ignored [F8].", check = "term" },
        ["fork-child"] = new Miss { what = "You stopped a copy while its parent was still forking.", right = "kill PARENT, or kill -- -PGID", why = "The parent forks a new copy for each one you stop. Stop the parent, or signal the whole process group at once [F31].", check = "fork" },
        ["kill-nopid"] = new Miss { what = "You ran kill with no PID.", right = "kill PID", why = "kill needs to know which process: give it the PID [F7].", check = "nopid" },
        ["kill-group"] = new Miss { what = "kill read a negative number as a signal.", right = "kill -- -PGID", why = "A bare -812 looks like a signal to kill. Put -- (or a signal) first, then -PGID [F31].", check = "fork" },
        ["grep-nofile"] = new Miss { what = "You ran grep with no file to search.", right = "grep WORD FILE   (or grep WORD *)", why = "With no file and no -r, grep reads standard input, so a real shell would sit and wait [F29].", check = "grepfile" },
        ["denied"] = new Miss { what = "You ran a script that isn't executable.", right = "chmod +x FILE, then ./FILE", why = "bash answers Permission denied until the file has the execute bit [F5].", check = "denied" },
        ["dotslash"] = new Miss { what = "You ran a script by its bare name.", right = "./SCRIPT", why = "A name with no slash is looked up only in PATH, not in the folder you are in: give the path [F30].", check = "dotslash" },
        ["sudo-unit"] = new Miss { what = "You changed a unit without root.", right = "sudo systemctl start|restart|stop UNIT", why = "Starting, stopping and restarting units needs administrative privileges [F33].", check = "sudo-unit" },
        ["sudo-dnf"] = new Miss { what = "You changed packages without root.", right = "sudo dnf install|remove|history undo|autoremove", why = "dnf refuses to change the system without superuser privileges [F36].", check = "sudo-dnf" },
        ["log-first"] = new Miss { what = "You restarted a failed unit before reading why it failed.", right = "systemctl status UNIT, journalctl -u UNIT", why = "A failed unit fails the same way until its cause is fixed. Its log says why [F10].", check = "log-first" },
        ["ss-nosudo"] = new Miss { what = "You ran ss without root, so it hid the processes.", right = "sudo ss -ltnp", why = "ss can only show the processes you are allowed to look at; root sees them all [F34].", check = "port" },
        ["orphan-kill"] = new Miss { what = "You used kill on a library.", right = "sudo dnf autoremove", why = "A library is a package, not a process. dnf autoremove removes packages nothing needs [F28].", check = "orphan" },
    };

    // ---------- checks: a real decision with three believable choices (the first is right; the game shuffles them) ----------
    public sealed class Check { public string id, q, block, why; public string[] options, wrongWhy; }
    public static readonly Dictionary<string, Check> Checks = new()
    {
        ["lv-pwd-what"] = new Check { id = "lv-pwd-what", q = "What does pwd print?",
            options = new[] { "The folder you're in", "Your user name", "The files in this folder" },
            wrongWhy = new[] { "", "That's whoami.", "That's ls." }, why = "pwd prints the working directory: the folder you're in [B2]." },
        ["lv-whoami"] = new Check { id = "lv-whoami", q = "Which command prints your user name?",
            options = new[] { "whoami", "pwd", "ls" },
            wrongWhy = new[] { "", "pwd prints the folder you're in.", "ls lists what's in a folder." }, why = "whoami prints your user name [B1]." },
        ["lv-dotdot"] = new Check { id = "lv-dotdot", q = "You're in /home/you/garden. Where does cd .. take you?",
            options = new[] { "/home/you", "/", "Into a folder called .." },
            wrongWhy = new[] { "", "That's more than one folder up. .. is exactly one folder up.", ".. isn't a folder someone made: it always means the folder above." }, why = ".. is the folder above the one you're in [B7]." },
        ["lv-hidden-q"] = new Check { id = "lv-hidden-q", q = "Which command also shows names that start with a dot?",
            options = new[] { "ls -a", "ls", "cd ." },
            wrongWhy = new[] { "", "A plain ls skips names that start with a dot.", "cd . stays in the folder you're in." }, why = "-a (all) shows hidden names too [B8]." },
        ["lv-cdhome-q"] = new Check { id = "lv-cdhome-q", q = "What does cd do when you give it no folder name?",
            options = new[] { "Takes you to your home folder", "Nothing", "Lists the folders here" },
            wrongWhy = new[] { "", "It moves you: home, from anywhere.", "That's ls." }, why = "cd with no folder goes home [B6]." },
        ["lv-less-quit"] = new Check { id = "lv-less-quit", q = "You're reading a long file in less. How do you leave?",
            options = new[] { "Press q", "Press Enter", "Type exit" },
            wrongWhy = new[] { "", "Enter moves down one line.", "less isn't the terminal: it listens for q." }, why = "q quits less [B10]." },
        ["lv-read-q"] = new Check { id = "lv-read-q", q = "Which command shows a whole short file at once?",
            options = new[] { "cat", "less", "head" },
            wrongWhy = new[] { "", "less shows one screen at a time.", "head shows only the first 10 lines." }, why = "cat prints the whole file [B9]." },
        ["plate"] = new Check { id = "plate", q = "This is a script's plate. Can someone in its group change it?", block = "-rwxr-x---  you  web  build.sh",
            options = new[] { "No: the group can read and run it, not write", "Yes: the group row is rwx", "No: only the owner can even read it" },
            wrongWhy = new[] { "", "rwx is the owner's row. The group's row is r-x.", "The group row has r: the group can read it." }, why = "The rows are owner, group, everyone, three letters each [P1, P2]." },
        ["least"] = new Check { id = "least", q = "Someone in your group needs to run your script. Which lock do you open?",
            options = new[] { "The group's run lock (g+x)", "Everyone's run lock (o+x)", "The group's write lock (g+w)" },
            wrongWhy = new[] { "", "That works, but everyone else can run it too.", "Write lets them change it, not run it." }, why = "Open the smallest lock that works [P4]." },
        ["x-run"] = new Check { id = "x-run", q = "Which lock lets you run a script?",
            options = new[] { "Run (x)", "Write (w)", "Read (r)" }, wrongWhy = new[] { "", "Write lets you change it.", "Read lets you look inside." }, why = "A file runs only if your row has x; otherwise: Permission denied [P2, P3]." },
        ["rows"] = new Check { id = "rows", q = "You own a file. Which row of its plate decides what you can do?",
            options = new[] { "The owner row", "The group row", "Every row that's open" }, wrongWhy = new[] { "", "The group row is for group members who aren't the owner.", "Linux uses exactly one row." }, why = "Owner first, then group, then everyone; only one row counts [P1]." },
        ["group-row"] = new Check { id = "group-row", q = "You aren't a file's owner, but you're in its group. Which row counts?",
            options = new[] { "The group row", "The owner row", "Everyone's row" }, wrongWhy = new[] { "", "That row is for the owner only.", "Everyone's row is for people in neither." }, why = "Owner first, then group, then everyone [P1]." },
        ["term"] = new Check { id = "term", q = "PID 4242 caught TERM and is still running. Which command stops it?", options = new[] { "kill -9 4242", "kill 4242", "sudo systemctl stop 4242" }, wrongWhy = new[] { "", "That sends TERM again, and it catches TERM.", "systemctl works on units, not PIDs." }, why = "KILL (-9) can't be caught or ignored [F8]." },
        ["fork"] = new Check { id = "fork", q = "PID 812 keeps forking copies. Every copy is in process group 812. Which command stops them all at once?", options = new[] { "kill -- -812", "kill -812", "kill 812" }, wrongWhy = new[] { "", "kill reads a bare -812 as a signal, not a group.", "That stops the parent; its copies keep running, adopted by PID 1." }, why = "A negative PID after -- names a process group: every process in it gets the signal [F31]." },
        ["nopid"] = new Check { id = "nopid", q = "Which command asks process 950 to stop?", options = new[] { "kill 950", "kill", "stop 950" }, wrongWhy = new[] { "", "kill with no PID doesn't know which process to signal.", "There's no stop command; kill sends the signal." }, why = "kill PID sends TERM to that process [F7]." },
        ["grepfile"] = new Check { id = "grepfile", q = "Which command prints the lines of the file messages that contain error?", options = new[] { "grep error messages", "grep messages error", "grep error" }, wrongWhy = new[] { "", "The pattern comes first, then the files.", "With no file, grep reads standard input and waits." }, why = "grep PATTERN FILE... [F6, F29]" },
        ["denied"] = new Check { id = "denied", q = "./backup.sh answers: Permission denied. What do you run first?", options = new[] { "chmod +x backup.sh", "sudo ./backup.sh", "cat backup.sh" }, wrongWhy = new[] { "", "The file still has no execute bit.", "cat only prints the script." }, why = "A script runs only once it is marked executable [F5]." },
        ["dotslash"] = new Check { id = "dotslash", q = "deploy.sh is executable and in this folder. How do you run it?", options = new[] { "./deploy.sh", "deploy.sh", "run deploy.sh" }, wrongWhy = new[] { "", "bash looks for a bare name only in PATH, so: command not found.", "There's no run command." }, why = "A command name with a slash is run from that path [F30]." },
        ["sudo-unit"] = new Check { id = "sudo-unit", q = "systemctl start web answers: Access denied. What do you run?", options = new[] { "sudo systemctl start web", "systemctl start web --force", "chmod +x web.service" }, wrongWhy = new[] { "", "No option replaces root privileges.", "Unit files aren't run like scripts." }, why = "Changing units needs administrative privileges [F33]." },
        ["sudo-dnf"] = new Check { id = "sudo-dnf", q = "dnf install zip says it has to be run with superuser privileges. What do you run?", options = new[] { "sudo dnf install zip", "rpm -q zip", "dnf search zip" }, wrongWhy = new[] { "", "rpm -q only asks whether zip is installed.", "dnf search only looks; it installs nothing." }, why = "Installing changes the system, so it needs root [F36]." },
        ["log-first"] = new Check { id = "log-first", q = "web.service failed to start. What do you run first?", options = new[] { "journalctl -u web", "sudo systemctl restart web", "sudo dnf remove web" }, wrongWhy = new[] { "", "It fails the same way until the cause is fixed.", "Removing it fixes nothing and loses the service." }, why = "The unit's log says why it failed [F10]." },
        ["port"] = new Check { id = "port", q = "A service logs: Address already in use (port 8080). Which command shows what holds the port?", options = new[] { "sudo ss -ltnp", "journalctl -u 8080", "rpm -qf 8080" }, wrongWhy = new[] { "", "journalctl -u takes a unit name, not a port.", "rpm -qf asks who owns a file, not a port." }, why = "ss -l lists listening sockets and -p the process behind each; root sees them all [F34]." },
        ["orphan"] = new Check { id = "orphan", q = "Libraries that nothing needs are still installed. Which command removes them?", options = new[] { "sudo dnf autoremove", "kill -9 libmoss", "rpm -q libmoss" }, wrongWhy = new[] { "", "A library isn't a process.", "rpm -q only asks whether it is installed." }, why = "dnf autoremove removes packages installed only as dependencies that nothing needs [F28]." },
        ["status"] = new Check { id = "status", q = "What is wrong with web.service, and what fixes it?",
            block = "$ systemctl status web\n● web.service - Example web server\n     Loaded: loaded (/etc/systemd/system/web.service; enabled; preset: disabled)\n     Active: failed (Result: exit-code) since Wed 2026-12-16 08:21:30 UTC; 9s ago\n    Process: 1207 ExecStart=/usr/bin/web (code=exited, status=1/FAILURE)\n\nDec 16 08:21:30 web[1207]: cannot read /etc/web.conf: No such file or directory\nDec 16 08:21:30 systemd[1]: web.service: Failed with result 'exit-code'.",
            options = new[] { "Its config file is missing: put /etc/web.conf back, then sudo systemctl restart web", "It isn't enabled: sudo systemctl enable web", "Another process holds its port: kill it" },
            wrongWhy = new[] { "", "Loaded says enabled already, and enable only sets start at boot.", "The log says a file is missing, not Address already in use." }, why = "status shows the state and the latest log lines; the log line names the cause [F9, F32]." },
        ["history"] = new Check { id = "history", q = "Installing zip (transaction 13) broke something. Which command takes back only that transaction?",
            block = "$ dnf history\nID | Command line   | Date and time    | Action(s) | Altered\n14 | install wget   | 2026-12-16 10:49 | Install   | 1\n13 | install zip    | 2026-12-16 10:40 | Install   | 1\n12 | install unzip  | 2026-12-16 10:20 | Install   | 1",
            options = new[] { "sudo dnf history undo 13", "sudo dnf history rollback 13", "sudo dnf autoremove" },
            wrongWhy = new[] { "", "rollback 13 undoes everything after 13 (wget) and keeps 13.", "autoremove only removes dependencies nothing needs." }, why = "undo reverts one transaction; rollback reverts all the ones after it [F26]." },
    };

    // ---------- the end card: what you can now do, keyed by the command forms you used ----------
    public static readonly (string key, string line)[] CanNow =
    {
        ("perm-owner", "read a file's lock plate: owner, group, everyone; read, write, run"), ("perm-denied", "tell why you get Permission denied on a file that isn't yours"),
        ("perm-x", "make a script runnable for its owner (chmod u+x)"), ("perm-order", "tell which row counts for you: owner, else group, else everyone"),
        ("perm-group", "give your group the run lock and nothing more (chmod g+x)"), ("inc-a1", "fix a teammate's Permission denied on your own"),
        ("cat", "read a file with cat FILE"), ("ls -a", "show hidden files with ls -a"), ("kill", "stop a process by its PID with kill"),
        ("kill -9", "stop a process that ignores TERM with kill -9"), ("kill group", "stop a whole process group with kill -- -PGID"),
        ("chmod +x", "make a script executable with chmod +x"), ("./", "run a script by its path, ./SCRIPT"), ("grep", "search files for a word with grep WORD FILE"),
        ("systemctl status", "check a service with systemctl status"), ("systemctl change", "start, stop and restart a service with sudo systemctl"),
        ("journalctl -u", "read why a service failed with journalctl -u"), ("ss", "find what holds a port with sudo ss -ltnp"),
        ("rpm -q", "ask whether a package is installed with rpm -q"), ("rpm -qf", "find which package owns a file with rpm -qf"),
        ("dnf search", "find a package with dnf search"), ("dnf install", "install a package and its dependencies with sudo dnf install"),
        ("dnf history undo", "take back one change with sudo dnf history undo"), ("dnf provides", "find which package provides a file with dnf provides"),
        ("dnf autoremove", "remove unneeded dependencies with sudo dnf autoremove"), ("incident1", "fix a failed service on your own, from its log to a restart"),
    };
    public const string NextGame = "Next in the arcade: Command Quest, everyday Linux commands with the right flags in a real terminal.";
    public const string DocsUrl = "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-managing_system_services_with_systemctl";

    public static string Clean(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\s*\[[BFP]\d+(, ?[BFP]\d+)*\]", "");
}
