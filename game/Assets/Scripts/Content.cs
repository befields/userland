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
    public const string Version = "0.2.0";

    public static readonly Ability[] Abilities =
    {
        new Ability { id = "cat", name = "cat", syntax = "cat FILE", what = "Prints what is in a file. In Userland: read stones, signs and scrolls.", doc = "cat(1)", docUrl = "https://man7.org/linux/man-pages/man1/cat.1.html", facts = new[] { "F2" } },
        new Ability { id = "kill", name = "kill", syntax = "kill PID   ·   kill -9 PID", what = "Sends a signal to a process. With no signal named it sends TERM, which a process may catch. Nothing can catch KILL (-9).", doc = "kill(1), signal(7)", docUrl = "https://man7.org/linux/man-pages/man1/kill.1.html", facts = new[] { "F7", "F8" } },
        new Ability { id = "ls", name = "ls", syntax = "ls   ·   ls -a", what = "Lists what is in the directory you are in. -a also shows names that start with a dot, which ls hides.", doc = "ls(1)", docUrl = "https://man7.org/linux/man-pages/man1/ls.1.html", facts = new[] { "F1" } },
        new Ability { id = "chmod", name = "chmod", syntax = "chmod +x FILE", what = "Changes a file's mode bits. +x lets the file be executed.", doc = "chmod(1)", docUrl = "https://man7.org/linux/man-pages/man1/chmod.1.html", facts = new[] { "F5" } },
        new Ability { id = "cd", name = "cd", syntax = "cd DIR   ·   cd", what = "Changes your current directory. On its own it takes you home. In Userland: travel to any directory you have found.", doc = "bash(1)", docUrl = "https://man7.org/linux/man-pages/man1/bash.1.html", facts = new[] { "F3" } },
        new Ability { id = "grep", name = "grep", syntax = "grep WORD", what = "Prints the lines that match a pattern. In Userland: lights up every nearby stone with that word.", doc = "grep(1)", docUrl = "https://man7.org/linux/man-pages/man1/grep.1.html", facts = new[] { "F6" } },
        new Ability { id = "systemctl", name = "systemctl", syntax = "systemctl start|restart|stop|status UNIT", what = "Controls systemd units: start one, stop it, restart it, or show its status.", doc = "Manage system services with systemctl (RHEL 10)", docUrl = "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-managing_system_services_with_systemctl", facts = new[] { "F9", "F11", "F12" } },
        new Ability { id = "journalctl", name = "journalctl", syntax = "journalctl -u UNIT", what = "Shows the journal's log messages for one unit: the first place to look when a service fails.", doc = "journalctl(1)", docUrl = "https://man7.org/linux/man-pages/man1/journalctl.1.html", facts = new[] { "F10" } },
        new Ability { id = "rpm", name = "rpm", syntax = "rpm -q NAME   ·   rpm -qf FILE   ·   rpm -qa", what = "Asks the RPM database what is installed: -q a package by name, -qf the package that owns a file, -qa every package.", doc = "rpm(8)", docUrl = "https://man7.org/linux/man-pages/man8/rpm.8.html", facts = new[] { "F20", "F21" } },
        new Ability { id = "dnf", name = "dnf", syntax = "dnf search|install|provides|remove|history|autoremove", what = "Finds, installs and removes packages, and resolves their dependencies for you. dnf history lists what changed, and dnf history undo reverts one change.", doc = "Install, upgrade, and remove packages (RHEL 10)", docUrl = "https://docs.redhat.com/en/documentation/red_hat_enterprise_linux/10/administer-installing_rhel_content", facts = new[] { "F22", "F23", "F24", "F25", "F26", "F27", "F28" } },
    };
    public static Ability AbilityById(string id) { foreach (var a in Abilities) if (a.id == id) return a; return null; }

    // Commands every process has from the start (they need no item).
    public static readonly string[] Builtins = { "help", "pwd", "clear" };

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
    };

    // Files: what `cat NAME` prints near the object. Key = map:marker-or-name.
    public static readonly Dictionary<string, string> Files = new()
    {
        ["README"] = "Welcome, new process.\nYou were just started, and you live in /home/you.\nEverything here is a file, and you can read a file with cat [F2].\n\nRunaway processes roam the garden to the north. Find a way to stop them.",
        ["notes.txt"] = "Notes, found in the garden:\nSome paths here are hidden. Hidden files and directories have names that start with a dot, and a plain ls won't show them [F1].\nThere's an old path somewhere along the north wall.",
        ["bridge.sh"] = "#!/bin/sh\n# extends the bridge over the river\n\nMode: -rw-r--r--   (not executable)\nIt can't run until someone gives it +x [F5].",
        ["bridge.sh+x"] = "#!/bin/sh\n# extends the bridge over the river\n\nMode: -rwxr-xr-x   (executable)",
        ["vault.txt"] = "A brass plate by the hatch:\nAdmins keep their own unit files in /etc/systemd/system [F19].\nThe hatch opens only for a process that changes into that directory.",
        ["units.txt"] = "The Unit Vault.\nEvery gate in here is a systemd unit. Start a unit and its gate opens.\nsystemctl starts, stops and restarts units, and shows their status [F9].",
        ["lift.socket"] = "[Socket]\nListenStream=9090\n\nsystemd listens on this socket and starts lift.service only when traffic arrives [F11].\nThe RHEL web console starts the same way: cockpit.socket, on port 9090.\nStart the socket, then step onto the port.",
        ["bridge.service"] = "[Unit]\nDescription=Vault bridge\nRequires=power.service\n\nRequires= is a strong dependency: start bridge.service, and power.service starts with it [F12].",
        ["wall.txt"] = "Scratched into the wall:\n\"Some processes catch TERM and keep running.\nNothing can catch KILL. Signal 9: kill -9 PID\" [F8]",
        ["lamp.conf"] = "# /etc/lamp.conf\nbrightness=high\n",
        ["cron"] = "", // cron talks instead
        ["welcome.txt"] = "The Package Bazaar, /usr.\nEverything on this computer that you didn't write yourself came in a package: programs in /usr/bin, their files in /usr/share, their libraries in /usr/lib64.\nThe RPM database remembers every package that is installed, and which files belong to it.",
        ["gate.txt"] = "The market gate opens for a process that can ask the RPM database a question.\nIs bash installed? Ask with  rpm -q bash  [F20].",
        ["crate"] = "A crate lies in the street, stamped with a path: /usr/bin/lantern.\nWhich package does that file belong to?  rpm -qf /usr/bin/lantern  asks the database [F21].",
        ["ferry.txt"] = "The canal.\nThe old ferry was removed. Maybe a package still carries processes across.\ndnf search looks for a word in package names and summaries [F22].",
        ["fountain.txt"] = "The fountain square.\nThe fog came the day someone installed something here. dnf history lists every install and removal, with an ID for each [F25].\ndnf history undo ID takes one of them back [F26].",
        ["north-gate.txt"] = "The north gate.\nIt opens for any process that has the file /usr/bin/unlock.\nWhich package provides that file?  dnf provides /usr/bin/unlock  [F23].",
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
        "Take this spare memory. The rest of the system is out there: the Package Bazaar in /usr is open now. When you're ready, type  cd /usr",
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
        "Region done. Take this spare memory.",
    };
    // The packages the Bazaar knows: name, version, summary, the file it provides, and what it needs.
    public static readonly (string name, string ver, string summary, string file, string dep)[] Packages =
    {
        ("bash", "5.2.26-6.el10", "The GNU Bourne Again shell", "/usr/bin/bash", null),
        ("lantern", "2.1-1.el10", "Lights the market street", "/usr/bin/lantern", null),
        ("ferry", "1.0-3.el10", "Carries processes across the canal", "/usr/bin/ferry", "oars"),
        ("ferry-docs", "1.0-3.el10", "Documentation for the ferry", "/usr/share/doc/ferry", null),
        ("oars", "0.4-1.el10", "Rows the ferry", "/usr/lib64/liboars.so.0", null),
        ("keyring", "1.4-2.el10", "Keys for the north gate", "/usr/bin/unlock", null),
        ("fogmaker", "0.1-1.el10", "Makes fog. Lots of it", "/usr/bin/fogmaker", null),
        ("libmoss", "0.9-1.el10", "Moss library (old market)", "/usr/lib64/libmoss.so.0", null),
        ("libfern", "0.9-1.el10", "Fern library (old market)", "/usr/lib64/libfern.so.0", null),
        ("libreed", "0.9-1.el10", "Reed library (old market)", "/usr/lib64/libreed.so.0", null),
    };
    public static readonly string[] OrphanNames = { "libmoss", "libfern", "libreed" };

    // Page 1 of a lesson: what the command is, in everyday words, and what it does on a real Linux system.
    public static readonly Dictionary<string, string> Pickups = new()
    {
        ["cat"] = "cat shows what is inside a file [F2].\nOn a real Linux computer,  cat notes.txt  prints the file notes.txt on the screen.",
        ["kill"] = "kill stops a running program [F7].\nEvery running program is a process, and every process has a number, its PID. kill asks the process with that number to stop.",
        ["ls"] = "ls lists what is in the folder you are in [F1].\nNames that start with a dot are hidden. ls -a lists those too.",
        ["chmod"] = "chmod changes what may be done with a file [F5].\nA script only runs when it is marked executable. chmod +x adds that mark.",
        ["cd"] = "cd moves you to another folder [F3].\ncd ~ takes you home. Here you can cd to any place you have already been.",
        ["grep"] = "grep finds the lines that contain a word [F6].\nComputers write logs full of lines; grep finds the few you need.",
        ["systemctl"] = "systemctl starts, stops and checks services [F9].\nA service is a program that runs in the background, like a web server. In the vault every gate is one.",
        ["journalctl"] = "journalctl reads the logs services write [F10].\nWhen a service fails, its log says why. journalctl -u NAME shows one service's log.",
        ["rpm"] = "rpm asks the RPM database what is installed [F20].\nEvery package installed on Red Hat Enterprise Linux is recorded there, with each file it put on disk. rpm -q asks about a package; rpm -qf asks who owns a file [F21].",
        ["dnf"] = "dnf finds, installs and removes packages [F22].\nWhen a package needs others, dnf installs those too: it resolves the dependencies for you [F24]. It also remembers every change, so you can undo one [F26].",
        ["mem"] = "A spare memory page! Your memory grows by one.",
        ["lamp.conf"] = "You found lamp.conf and put it back where it belongs: /etc/lamp.conf.",
    };

    // Page 2 of a lesson: how to use the command right here.
    public static readonly Dictionary<string, string> Lessons = new()
    {
        ["cat"] = "Try it: stand next to the stone, press Enter, type  cat README  and press Enter again.\n(Pressing E next to something does the same.)",
        ["kill"] = "Try it: in the garden, each runaway shows its PID. Type  kill  and that number, like  kill 8034.\nOr click the runaway to put its command in the prompt, or face it and press Space.",
        ["ls"] = "Try it: here in the garden, type  ls -a  and watch for something new.",
        ["chmod"] = "Try it: go west to the river and, next to the stone bridge.sh, type  chmod +x bridge.sh",
        ["cd"] = "Try it:  cd ~  goes home and  cd /etc  comes back here. You'll need cd to reach the vault later.",
        ["grep"] = "Try it: in the marsh, /var/log, type  grep vault  to find the line about the vault.",
        ["systemctl"] = "Try it:  systemctl status hall  shows the first gate is stopped.  systemctl start hall  opens it.",
        ["rpm"] = "Try it: at the market gate, just north, type  rpm -q bash",
        ["dnf"] = "Try it: at the canal, east of the market street, type  dnf search ferry",
        ["journalctl"] = "Try it: the north gate is lamp.service and it won't start. Type  journalctl -u lamp  to see why.",
    };

    public static readonly string[] Hints =
    {
        // shown after a while without progress, keyed by the next goal
    };

    // The three facts on the end card, with their doc links (QR shows the first).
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

    public static string Clean(string s) => System.Text.RegularExpressions.Regex.Replace(s, @"\s*\[F\d+\]", "");
}
