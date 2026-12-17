using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The ten areas of the quest, in the order beginner courses teach Linux (docs/beginner-ladder.md). Each area: shrines
// teach its commands; things in the way ask questions answered with them (each breaks a seal); a gate opens once every
// seal is broken; a boss asks three questions in a row; an area card sums it up. Every place is the real folder where
// that part of Linux lives. Fact IDs in [brackets] point to docs/facts.md and aren't shown on screen.
public partial class Game
{
    sealed class QArea
    {
        public int n; public string title, place, map, start, gateName, bossName, color, goal; public string[] keys, intro, canNow; public (string t, string url)[] facts; public Content.Check check; public string next;
    }
    sealed class QRound { public string ask, need, answer; public Func<string, bool> ok; }

    QArea[] qAreas; List<QSpot> qSpotList; Dictionary<int, QRound[]> qRounds;
    QArea[] QAreas { get { if (qAreas == null) BuildQuest(); return qAreas; } }
    List<QSpot> QSpots { get { if (qSpotList == null) BuildQuest(); return qSpotList; } }
    Dictionary<int, QRound[]> QRounds { get { if (qRounds == null) BuildQuest(); return qRounds; } }
    QArea QAreaOf(int n) => QAreas[Mathf.Clamp(n, 1, QAreas.Length) - 1];

    // what each command does, in a few words (the nudge after a wrong answer, and the Command Book)
    static readonly Dictionary<string, string> QDoes = new()
    {
        ["whoami"] = "prints your user name", ["pwd"] = "prints the folder you're in", ["ls"] = "lists what's in a folder", ["cd"] = "moves you into another folder",
        ["ls -a"] = "lists everything, hidden names too", ["cd .."] = "goes up one folder", ["cd ~"] = "goes home from anywhere", ["clear"] = "clears the screen",
        ["cat"] = "prints a whole file", ["less"] = "shows a file a screen at a time", ["head"] = "prints the first lines of a file",
        ["man"] = "opens a command's manual", ["--help"] = "prints a command's short help",
        ["mkdir"] = "makes a folder", ["touch"] = "makes an empty file", ["echo >"] = "writes text into a file", ["cp"] = "copies a file", ["mv"] = "moves or renames", ["rm"] = "removes files, with no undo",
        ["grep"] = "prints the lines that match a word", ["wc -l"] = "counts lines", ["sort"] = "puts lines in order", ["|"] = "sends one command's output into another", ["*"] = "matches any names",
        ["ls -l"] = "lists owners and permissions", ["chmod"] = "changes who may read, write or run a file", ["./"] = "runs a program in this folder",
        ["sudo"] = "runs one command as root", ["dnf search"] = "searches for packages", ["dnf install"] = "installs a package", ["dnf remove"] = "removes a package",
        ["ps"] = "lists processes", ["top"] = "shows the busiest processes live", ["kill"] = "asks a process to stop", ["kill -9"] = "forces a process to stop",
        ["systemctl status"] = "shows a service's state", ["systemctl start"] = "starts a service", ["systemctl stop"] = "stops a service", ["systemctl enable"] = "starts a service at every boot", ["journalctl -u"] = "shows a service's log",
        ["help"] = "lists the commands you know", ["echo"] = "prints text",
    };
    static readonly string[] QCommands = { "whoami", "pwd", "ls", "cd" }; // area 1

    List<string> qOutNow = new(); // what the last command printed (the answers check it)
    bool OutHas(string s) => qOutNow.Any(l => l.Contains(s));
    static bool Ws(string line, params string[] words) { var w = line.Split(' '); return words.All(x => w.Contains(x)); }
    static bool Cmd(string line, string c) => line == c || line.StartsWith(c + " ");
    static bool HasFlag(string line, string cmd, char f) => Cmd(line, cmd) && line.Split(' ').Skip(1).Any(x => x.StartsWith("-") && !x.StartsWith("--") && x.Contains(f));

    void BuildQuest()
    {
        var s = new List<QSpot>(); var r = new Dictionary<int, QRound[]>();
        QSpot Shrine(int a, string map, string key, int x, int y, string where, string learn, string practice, string see) { var q = new QSpot { id = a == 1 ? "shrine-" + key : "a" + a + "-shrine-" + key.Replace(" ", "").Replace(">", "gt").Replace("|", "pipe").Replace("*", "star").Replace("~", "home").Replace(".", "dot").Replace("/", "slash").Replace("-", ""), kind = "shrine", area = a, map = map, cmd = key, at = new(x, y), where = where, learn = learn, practice = practice, see = see, name = "Shrine of " + key }; s.Add(q); return q; }
        QSpot Ob(int a, string map, string id, string kind, string name, string key, int x, int y, string where, string ask, string need, string answer, Func<string, bool> ok, string see) { var q = new QSpot { id = id, kind = kind, area = a, map = map, name = name, cmd = key, seal = a == 1 ? "seal-" + id : "seal-" + id, at = new(x, y), where = where, ask = ask, need = need, answer = answer, ok = ok, see = see }; s.Add(q); return q; }
        QSpot Gate(int a, string map, char tile, int x, int y, string name, string where, string key, string ask, string need, string answer, Func<string, bool> ok, string see, string travel = null, Vector2Int[] tiles = null) { var q = new QSpot { id = a == 1 ? "gate" : "a" + a + "-gate", kind = "gate", area = a, map = map, tile = tile, tiles = tiles, at = new(x, y), name = name, where = where, cmd = key, ask = ask, need = need, answer = answer, ok = ok, see = see, travel = travel }; s.Add(q); return q; }
        void Boss(int a, string map, string id, string name, int x, int y, string where, params QRound[] rounds) { s.Add(new QSpot { id = id, kind = a == 1 ? "glitch" : "boss", area = a, map = map, name = name, at = new(x, y), where = where }); r[a] = rounds; }
        void File(int a, string map, string path, int x, int y) { s.Add(new QSpot { id = "file:" + path, kind = "qfile", area = a, map = map, name = path.Substring(path.LastIndexOf('/') + 1), path = path, at = new(x, y) }); }
        QRound R(string ask, string need, string answer, Func<string, bool> ok) => new QRound { ask = ask, need = need, answer = answer, ok = ok };
        const string O = "overworld";

        // ---------- 1. Home ----------
        Shrine(1, O, "whoami", 31, 36, "in the north-west corner of the house", "Every Linux user has a user name. whoami prints yours: who the computer thinks you are.", "whoami", "That's you: your user name is you [B1].");
        Shrine(1, O, "pwd", 45, 40, "in the south-east corner of the house", "You're always in a folder. pwd (print working directory) prints which one, as a path: each / goes one folder deeper.", "pwd", "/home/you: the folder you is inside the folder home. That's your home folder [B2].");
        Shrine(1, O, "ls", 40, 41, "by the south wall of the house", "ls lists what's in the folder you're in. A name ending in / is a folder.", "ls", "README and todo.txt are files; bin/ and garden/ are folders [B5].");
        Shrine(1, O, "cd", 45, 35, "in the north-east corner of the house", "cd (change directory) moves you into a folder: cd, a space, then the folder's name, like cd garden. cd on its own takes you home.", "cd", "cd on its own goes home. You're already home, so you stayed put. Remember cd FOLDER for later [B6].");
        Ob(1, O, "guard", "guard", "gatekeeper", "whoami", 44, 38, "on the east side of the house", "\"Halt! Nobody passes without a name. Who are you, according to this computer?\"", "The gatekeeper wants your user name.", "whoami", l => l == "whoami", "\"Ah, you. Pass, friend.\" The first seal breaks.");
        Ob(1, O, "ghost", "ghost", "lost ghost", "pwd", 32, 39, "on the west side of the house", "\"I'm lost... Which folder are we in? Tell me the whole path.\"", "The ghost wants the path of the folder you're in.", "pwd", l => l == "pwd", "\"/home/you... home at last!\" The ghost fades away, smiling. The second seal breaks.");
        Ob(1, O, "crate", "crate", "sealed crate", "ls", 34, 35, "near the north wall, west of the gate", "The label says: \"I open for whoever lists everything in this folder.\"", "The crate wants a list of what's in this folder.", "ls", l => l == "ls" || l.StartsWith("ls "), "The crate pops open. The third seal breaks.");
        Gate(1, O, 'U', 37, 33, "garden gate", "in the middle of the north wall", "cd", "The seals are broken. \"I open for whoever changes directory into the garden.\"", "Move into the garden folder with cd and the folder's name.", "cd garden", l => l == "cd garden" || l == "cd garden/", "The gate swings open and you step through into the garden.", "/home/you/garden");
        Boss(1, O, "glitch", "the Glitch", 38, 26, "in the middle of the garden",
            R("\"WHO... ARE... YOU?\"", "The Glitch wants your user name.", "whoami", l => l == "whoami"),
            R("\"WHERE... ARE... WE?\"", "The Glitch wants the path of the folder you're in.", "pwd", l => l == "pwd"),
            R("\"WHAT'S... HERE?\"", "The Glitch wants a list of what's in this folder.", "ls", l => l == "ls" || l.StartsWith("ls ")));

        // ---------- 2. Hidden things ----------
        Shrine(2, O, "ls -a", 29, 23, "in the north-west of the garden", "Names that start with a dot are hidden: ls skips them. ls -a (all) shows them too, plus ./ (this folder) and ../ (the one above).", "ls -a", ".secret-seeds was here all along. Hidden just means its name starts with a dot [B8, B7].");
        Shrine(2, O, "cd ..", 47, 23, "in the north-east of the garden", "Every folder sits inside another. .. always means the folder above, so cd .. moves you up one folder.", "cd ..", "You went up from /home/you/garden to /home/you [B7].");
        Shrine(2, O, "cd ~", 50, 30, "in the south-east of the garden", "~ is short for your home folder, /home/you. cd ~ takes you home from anywhere. So does cd on its own.", "cd ~", "Home, in one step, from wherever you are [B6].");
        Shrine(2, O, "clear", 28, 29, "in the south-west of the garden", "When the screen fills up, clear wipes it. Nothing is lost: your files stay where they are.", "clear", "A clean screen [B4].");
        Ob(2, O, "mole", "imp", "curious mole", "ls -a", 31, 27, "in the west of the garden", "\"Psst. Something's hidden in this folder, and plain ls won't show it. Show me everything, hidden names too.\"", "The mole wants every name here, even the ones that start with a dot.", "ls -a", l => HasFlag(l, "ls", 'a') && OutHas(".secret-seeds"), "\".secret-seeds! I knew it.\" The mole digs in, happy. A seal breaks.");
        Ob(2, O, "climber", "golem", "stuck climber", "cd ..", 44, 25, "in the middle of the garden", "\"We're down in the garden folder and I can't climb out. Take us up one folder.\"", "The climber wants to go up to the folder above this one.", "cd ..", l => (l == "cd .." || l == "cd ../") && qCwd == QHome, "\"Up we go!\" From garden, one folder up is /home/you. A seal breaks.");
        Ob(2, O, "pigeon", "bird", "homing pigeon", "cd ~", 49, 28, "in the east of the garden", "\"Take me home. Not just up a folder: the one way home that works from anywhere.\"", "The pigeon wants the one command that goes home from any folder.", "cd ~", l => (l == "cd" || l == "cd ~" || l == "cd ~/" || l == "cd $HOME") && qCwd == QHome, "\"Home!\" The pigeon flaps off. A seal breaks.");
        Gate(2, O, 'h', 46, 38, "hedge", "by the hedge on the east side of the house", "ls -a", "A thick hedge. Behind it is a folder whose name starts with a dot. Find its name from here, then go into it.", "Find the hidden folder's name with ls -a, then move into it with cd.", "ls -a, then cd .cache", l => qCwd == QHome + "/.cache", "The hedge parts. You step into the hidden folder .cache.", "/home/you/.cache", new[] { new Vector2Int(47, 38), new Vector2Int(48, 38), new Vector2Int(49, 38) });
        Boss(2, O, "a2-boss", "the Shade", 52, 40, "in the hidden folder .cache",
            R("\"WHAT... HIDES... HERE?\"", "The Shade wants every name in this folder, ./ and ../ too.", "ls -a", l => HasFlag(l, "ls", 'a')),
            R("\"TAKE... US... UP!\"", "The Shade wants to go up one folder.", "cd ..", l => l == "cd .." || l == "cd ../"),
            R("\"TOO... MUCH... TEXT!\"", "The Shade wants a clean screen.", "clear", l => l == "clear"));

        // ---------- 3. The owner's notes ----------
        const string T = "/home/you/.trash";
        Shrine(3, O, "cat", 40, 4, "in the north-west of .trash", "cat prints a whole file: cat, a space, the file's name. Good for short files.", "cat orders.txt", "The whole file at once. Long files scroll past: that's what less is for [B9].");
        Shrine(3, O, "less", 51, 4, "in the north-east of .trash", "less shows a long file one screen at a time. Space goes down a screen, b goes back, and q quits.", "less orders.txt", "q is how you leave less. Manual pages open the same way [B10].");
        Shrine(3, O, "head", 40, 11, "in the south-west of .trash", "head prints the first 10 lines of a file. head -n 3 FILE prints just the first 3.", "head journal.txt", "The first 10 lines. Try head -n 3 for fewer [B11].");
        Ob(3, O, "bird", "bird", "paper bird", "cat", 44, 6, "in the middle of .trash", "\"The owner left a short note called note.txt. Print all of it, all at once.\"", "The bird wants the whole of note.txt printed at once.", "cat note.txt", l => Cmd(l, "cat") && Ws(l, "note.txt"), "\"Gone into the system to fix it...\" The bird folds itself up. A seal breaks.");
        Ob(3, O, "archivist", "sage", "archivist", "less", 50, 9, "in the east of .trash", "\"journal.txt is 80 lines long. Page through it a screen at a time, and quit when you're done.\"", "The archivist wants journal.txt one screen at a time.", "less journal.txt", l => Cmd(l, "less") && Ws(l, "journal.txt"), "\"Day 80... the vault.\" The archivist nods. A seal breaks.");
        Ob(3, O, "courier", "imp", "hurried courier", "head", 47, 3, "in the north of .trash", "\"No time! Just the first 3 lines of orders.txt. Not 10, not 12. Three.\"", "The courier wants only the first 3 lines of orders.txt.", "head -n 3 orders.txt", l => Cmd(l, "head") && Ws(l, "orders.txt") && qOutNow.Count == 3, "\"Manuals, workshop, logs. Got it!\" The courier runs off. A seal breaks.");
        File(3, O, T + "/note.txt", 43, 9); File(3, O, T + "/journal.txt", 48, 6); File(3, O, T + "/orders.txt", 46, 11); File(3, O, T + "/key.txt", 40, 8);
        Gate(3, O, 'G', 37, 7, "west gate", "on the west wall of .trash", "head", "The lock wants one word: the first line of key.txt, and nothing else.", "Show only the first line of key.txt.", "head -n 1 key.txt", l => Cmd(l, "head") && qOutNow.Count == 1 && qOutNow[0] == "lantern", "\"Lantern.\" The gate swings open to the west.");
        Boss(3, O, "a3-boss", "the Shredder", 31, 7, "just west of the gate",
            R("\"READ... MY... NOTE!\"", "You're outside .trash now, so name the file by its path: ~/.trash/note.txt. The Shredder wants all of it at once.", "cat ~/.trash/note.txt", l => Cmd(l, "cat") && l.Contains("note.txt") && !qFail && qOutNow.Count > 0),
            R("\"PAGE... THROUGH... MY... JOURNAL!\"", "The Shredder wants ~/.trash/journal.txt one screen at a time.", "less ~/.trash/journal.txt", l => Cmd(l, "less") && l.Contains("journal.txt") && !qFail),
            R("\"FIRST... FIVE... ORDERS!\"", "The Shredder wants the first 5 lines of ~/.trash/orders.txt.", "head -n 5 ~/.trash/orders.txt", l => Cmd(l, "head") && l.Contains("orders.txt") && !qFail && qOutNow.Count == 5));

        // ---------- 4. The library of manuals ----------
        const string Lb = "library";
        Shrine(4, Lb, "man", 5, 21, "in the south-west of the library", "Every command comes with a manual. man, a space, a command's name opens its manual page. It opens like less: Space goes down, q quits.", "man whoami", "NAME says what it does, SYNOPSIS how to type it, DESCRIPTION the details [B12].");
        Shrine(4, Lb, "--help", 24, 21, "in the south-east of the library", "Most commands also print a short summary of how to use them: the command, a space, then --help.", "pwd --help", "Shorter than the manual: just the usage and the options [B13].");
        Ob(4, Lb, "riddler", "sage", "riddler", "man", 7, 15, "in the west of the library", "\"Which option makes ls show hidden names? Don't guess. Open the manual page for ls.\"", "The riddler wants you to open ls's manual page.", "man ls", l => l == "man ls", "\"-a, --all: do not ignore entries starting with a dot. Correct!\" A seal breaks.");
        Ob(4, Lb, "clerk", "guard", "busy clerk", "--help", 22, 15, "in the east of the library", "\"No time for whole manuals. Show me head's short help.\"", "The clerk wants head's short help, not its manual.", "head --help", l => l == "head --help", "\"-n NUM: the first NUM lines. Thank you!\" A seal breaks.");
        Ob(4, Lb, "wizard", "sage", "forgetful wizard", "man", 15, 16, "in the middle of the library", "\"I've forgotten what mkdir does. Look it up for me, either way you like.\"", "The wizard wants mkdir looked up: its manual or its short help.", "man mkdir", l => l == "man mkdir" || l == "mkdir --help", "\"Make directories! Of course.\" A seal breaks.");
        Gate(4, Lb, '4', 14, 9, "library door", "on the north wall of the library", "man", "\"I open for whoever reads the manual of the manual.\"", "Open the manual page of the command that opens manual pages.", "man man", l => l == "man man", "The door swings open.");
        Boss(4, Lb, "a4-boss", "the Babel", 15, 4, "in the reading room, north of the door",
            R("\"WHAT... DOES... CAT... DO?\"", "The Babel wants cat looked up: its manual or its help.", "man cat", l => l == "man cat" || l == "cat --help"),
            R("\"SHORT... HELP... FOR... LS!\"", "The Babel wants ls's short help.", "ls --help", l => l == "ls --help"),
            R("\"THE... MANUAL... OF... GREP!\"", "The Babel wants grep's manual page.", "man grep", l => l == "man grep"));

        // ---------- 5. The workshop ----------
        const string Wk = "workshop";
        Shrine(5, Wk, "mkdir", 4, 11, "in the north-west of the workshop", "mkdir (make directory) makes a new folder: mkdir, a space, the new folder's name.", "mkdir test", "ls would show test/ now [B14].");
        Shrine(5, Wk, "touch", 11, 11, "on the north wall of the workshop", "touch FILE makes an empty file if there isn't one by that name yet.", "touch empty.txt", "An empty file called empty.txt [B15].");
        Shrine(5, Wk, "echo >", 22, 11, "on the north wall of the workshop", "echo prints text. Add > and a file name, and the text goes into the file instead. Careful: > replaces what was in it. >> adds to the end.", "echo hi > hi.txt", "hi.txt now holds the word hi. Check with cat hi.txt [B16, B17].");
        Shrine(5, Wk, "cp", 29, 11, "in the north-east of the workshop", "cp (copy) copies a file: cp, the file, then the new copy's name.", "cp scrap.txt scrap2.txt", "Two files now, with the same words in them [B18].");
        Shrine(5, Wk, "mv", 4, 24, "in the south-west of the workshop", "mv (move) moves a file, or renames it: mv, the old name, the new name.", "mv scrap2.txt kept.txt", "scrap2.txt is now called kept.txt [B19].");
        Shrine(5, Wk, "rm", 29, 24, "in the south-east of the workshop", "rm (remove) deletes files. There's no trash and no undo command, so read it twice before Enter. Folders need rm -r.", "rm scrap.txt", "scrap.txt is gone [B20, B21].");
        Ob(5, Wk, "camper", "guard", "camper", "mkdir", 10, 17, "in the west of the workshop", "\"I need somewhere to keep my things. Make me a folder called camp.\"", "The camper wants a new folder named camp.", "mkdir camp", l => Cmd(l, "mkdir") && QGet("/tmp/camp")?.dir == true, "\"A camp! Perfect.\" A seal breaks.");
        Ob(5, Wk, "scribe", "sage", "scribe", "echo >", 23, 17, "in the east of the workshop", "\"Write the word hello into a new file called greeting.txt.\"", "The scribe wants a file greeting.txt with hello in it.", "echo hello > greeting.txt", l => Cmd(l, "echo") && QText("/tmp/greeting.txt")?.Trim() == "hello", "\"Hello to you too.\" A seal breaks.");
        Ob(5, Wk, "twin", "golem", "twin-maker", "cp", 13, 22, "in the south of the workshop", "\"I want a copy of recipe.txt called backup.txt. Keep the original!\"", "The twin-maker wants recipe.txt copied to backup.txt.", "cp recipe.txt backup.txt", l => Cmd(l, "cp") && QText("/tmp/backup.txt") != null && QText("/tmp/backup.txt") == QText("/tmp/recipe.txt"), "\"Twins!\" A seal breaks.");
        Ob(5, Wk, "sorter", "imp", "label sorter", "mv", 20, 22, "in the south of the workshop", "\"draft.txt is the final version now. Rename it to final.txt.\"", "The sorter wants draft.txt renamed to final.txt.", "mv draft.txt final.txt", l => Cmd(l, "mv") && QExists("/tmp/final.txt") && !QExists("/tmp/draft.txt"), "\"Much better.\" A seal breaks.");
        File(5, Wk, "/tmp/recipe.txt", 14, 12); File(5, Wk, "/tmp/draft.txt", 19, 12); File(5, Wk, "/tmp/junk.log", 17, 19); File(5, Wk, "/tmp/scrap.txt", 12, 25); File(5, Wk, "/tmp/old-notes.txt", 22, 25);
        Gate(5, Wk, '5', 16, 9, "workshop door", "on the north wall of the workshop", "touch", "\"Leave your mark: make an empty file called ready inside your camp folder.\"", "Make an empty file named ready in the camp folder.", "touch camp/ready", l => Cmd(l, "touch") && QExists("/tmp/camp/ready"), "The door swings open.");
        Boss(5, Wk, "a5-boss", "the Clutter", 17, 4, "in the back room, north of the door",
            R("\"DELETE... JUNK.LOG!\"", "The Clutter wants junk.log gone.", "rm junk.log", l => Cmd(l, "rm") && !QExists("/tmp/junk.log")),
            R("\"MOVE... OLD-NOTES.TXT... INTO... CAMP!\"", "The Clutter wants old-notes.txt moved into the camp folder.", "mv old-notes.txt camp", l => Cmd(l, "mv") && QExists("/tmp/camp/old-notes.txt")),
            R("\"REMOVE... CAMP... AND... EVERYTHING... IN... IT!\"", "The Clutter wants the camp folder and what's inside it removed.", "rm -r camp", l => Cmd(l, "rm") && !QExists("/tmp/camp")));

        // ---------- 6. The marsh of logs ----------
        const string Lg = "/var/log";
        Shrine(6, O, "grep", 4, 24, "in the north-west of the marsh", "grep prints only the lines that contain a word: grep WORD FILE. Add -i to ignore upper and lower case.", "grep error messages", "Only the lines with error in them [B24].");
        Shrine(6, O, "wc -l", 16, 22, "in the north-east of the marsh", "wc -l FILE counts the lines in a file.", "wc -l cron", "7 lines, then the file's name [B25].");
        Shrine(6, O, "sort", 3, 33, "on the west edge of the marsh", "sort prints a file's lines in order, A to Z. sort -r goes Z to A.", "sort visitors.log", "In order. The file itself didn't change [B26].");
        Shrine(6, O, "|", 19, 30, "on the east edge of the marsh", "A pipe, |, sends one command's output into the next command: cat cron | wc -l counts cron's lines.", "cat cron | wc -l", "Just a number: no file name, because wc read from the pipe [B27].");
        Shrine(6, O, "*", 9, 29, "in the middle of the marsh", "* matches any names: *.log means every name that ends in .log. The shell fills the names in before the command runs.", "ls *.log", "Every name ending in .log [B23].");
        Ob(6, O, "frog", "frog", "frog sentry", "grep", 10, 26, "in the north of the marsh", "\"messages is full of noise. Show me only the lines that mention error.\"", "The frog wants the lines of messages that contain error.", "grep error messages", l => Cmd(l, "grep") && Ws(l, "error") && OutHas("error") && qOutNow.All(x => x.Contains("error")) && l.Contains("messages"), "\"Ribbit. Three errors.\" A seal breaks.");
        Ob(6, O, "counter", "golem", "counter", "wc -l", 15, 27, "in the middle of the marsh", "\"How many lines are in cron? Count them for me.\"", "The counter wants the number of lines in cron.", "wc -l cron", l => l.Contains("wc") && l.Contains("cron") && qOutNow.Count == 1 && qOutNow[0].StartsWith("7"), "\"Seven! I'd have said eight.\" A seal breaks.");
        Ob(6, O, "librarian", "sage", "marsh librarian", "sort", 8, 33, "in the south-west of the marsh", "\"visitors.log is in the order they came. Show it to me sorted, A to Z.\"", "The librarian wants visitors.log's lines in order.", "sort visitors.log", l => l.Contains("sort") && !l.Contains("-r") && l.Contains("visitors.log") && qOutNow.Count == 6 && qOutNow[0] == "ant", "\"Ant, badger, frog... lovely.\" A seal breaks.");
        Ob(6, O, "sieve", "imp", "sieve", "*", 12, 38, "in the south of the marsh", "\"Find fail in every .log file at once, in upper or lower case.\"", "The sieve wants fail found in all the .log files, ignoring case.", "grep -i fail *.log", l => Cmd(l, "grep") && OutHas("boot.log:") && OutHas("garden.log:"), "\"Failed doors, failed fences. Got them all.\" A seal breaks.");
        File(6, O, Lg + "/messages", 13, 24); File(6, O, Lg + "/cron", 18, 25); File(6, O, Lg + "/boot.log", 5, 30); File(6, O, Lg + "/garden.log", 16, 34); File(6, O, Lg + "/visitors.log", 5, 40);
        Gate(6, O, '6', 11, 20, "marsh gate", "at the path north out of the marsh", "|", "\"How many lines of messages mention error? Pipe grep into wc -l.\"", "Find the error lines in messages, and send them through a pipe into wc -l.", "grep error messages | wc -l", l => l.Contains("error") && qOutNow.Count == 1 && qOutNow[0].Trim() == "3", "\"Three.\" The gate rises.");
        Boss(6, O, "a6-boss", "the Bog Hydra", 12, 13, "on the path into /etc, north of the gate",
            R("\"FIND... FAILED... IN... BOOT.LOG... ANY... CASE!\"", "You're in /etc now, so give the path: /var/log/boot.log. The hydra wants its lines with failed in them, upper or lower case.", "grep -i failed /var/log/boot.log", l => Cmd(l, "grep") && l.Contains("boot.log") && qOutNow.Count == 2),
            R("\"COUNT... MY... VISITORS!\"", "The hydra wants the number of lines in /var/log/visitors.log.", "wc -l /var/log/visitors.log", l => l.Contains("wc") && l.Contains("visitors.log") && qOutNow.Count == 1 && qOutNow[0].StartsWith("6")),
            R("\"VISITORS... BACKWARDS... Z... TO... A!\"", "The hydra wants /var/log/visitors.log sorted from Z to A.", "sort -r /var/log/visitors.log", l => l.Contains("sort") && qOutNow.Count == 6 && qOutNow[0] == "owl"));

        // ---------- 7. Who can use a file ----------
        const string Bn = "/home/you/bin";
        Shrine(7, O, "ls -l", 26, 4, "on the north side of ~/bin", "ls -l lists files the long way. The first column, like -rwxr-xr-x: - means a file (d a folder), then what the owner, the group and everyone else may do. r read, w write, x run.", "ls -l", "lamp.sh has an x for its owner: it can run. bridge.sh doesn't [B28].");
        Shrine(7, O, "chmod", 31, 4, "on the north side of ~/bin", "chmod changes those permissions. u means the owner, + adds, x is run: chmod u+x FILE lets the owner run it.", "chmod u+x notes.txt", "notes.txt can run now. It's only text, so running it wouldn't do much [B29].");
        Shrine(7, O, "./", 35, 11, "in the south-east corner of ~/bin", "To run a program in the folder you're in, type ./ before its name: ./lamp.sh. A plain name only finds programs in the system's folders.", "./lamp.sh", "It ran. Without the ./ bash wouldn't have found it [B30].");
        Ob(7, O, "inspector", "guard", "inspector", "ls -l", 29, 9, "on the south side of ~/bin", "\"Who owns these scripts, and which ones may run? Show me the long listing.\"", "The inspector wants owners and permissions: the long listing.", "ls -l", l => HasFlag(l, "ls", 'l'), "\"rwx for you on lamp.sh. Noted.\" A seal breaks.");
        Ob(7, O, "lampkeeper", "sage", "lamp keeper", "./", 34, 6, "on the north side of ~/bin, by lamp.sh", "\"lamp.sh lights the path. It may already run. Run it.\"", "The lamp keeper wants lamp.sh run from this folder.", "./lamp.sh", l => l == "./lamp.sh" || l == Bn + "/lamp.sh" || l == "~/bin/lamp.sh", "The lamps along the path light up. A seal breaks.");
        Ob(7, O, "locksmith", "golem", "locksmith", "chmod", 28, 11, "on the south side of ~/bin", "\"plank.sh says Permission denied when you run it. Give its owner permission to run it.\"", "The locksmith wants plank.sh made runnable for its owner.", "chmod u+x plank.sh", l => Cmd(l, "chmod") && QGet(Bn + "/plank.sh")?.mode[3] == 'x', "\"Click.\" plank.sh can run now. A seal breaks.");
        File(7, O, Bn + "/bridge.sh", 25, 6); File(7, O, Bn + "/lamp.sh", 34, 9); File(7, O, Bn + "/plank.sh", 29, 6); File(7, O, Bn + "/notes.txt", 24, 10);
        Gate(7, O, '=', 24, 7, "broken bridge", "at the west end of ~/bin, by the river", "./", "\"bridge.sh rebuilds me. Make it runnable, then run it.\"", "Give bridge.sh's owner permission to run it, then run it with ./", "chmod u+x bridge.sh, then ./bridge.sh", l => (l == "./bridge.sh" || l == Bn + "/bridge.sh") && Flag("q:ran:bridge.sh"), "Rebuilding the bridge... done. You can cross the river.");
        Boss(7, O, "a7-boss", "the Gatecrasher", 19, 8, "across the bridge, at the edge of /etc",
            R("\"WHO... MAY... RUN... WHAT?\"", "The Gatecrasher wants the long listing of ~/bin.", "ls -l ~/bin", l => HasFlag(l, "ls", 'l') && (l.Contains("bin") || qCwd == Bn)),
            R("\"LET... EVERYONE... RUN... PLANK.SH!\"", "The Gatecrasher wants plank.sh runnable by everyone: owner, group and others. a means all.", "chmod a+x ~/bin/plank.sh", l => { var m = QGet(Bn + "/plank.sh")?.mode; return Cmd(l, "chmod") && m != null && m[3] == 'x' && m[6] == 'x' && m[9] == 'x'; }),
            R("\"RUN... THE... LAMP!\"", "The Gatecrasher wants lamp.sh run.", "~/bin/lamp.sh", l => l.EndsWith("lamp.sh") && OutHas("lamps")));

        // ---------- 8. Software ----------
        const string Bz = "bazaar";
        Shrine(8, Bz, "sudo", 16, 41, "in the north-west of the plaza", "Changing the system needs the superuser, root. sudo runs one command as root. A real sudo asks for your own password first.", "sudo whoami", "root: for that one command, you were root [B31].");
        Shrine(8, Bz, "dnf search", 27, 41, "in the north-east of the plaza", "Software comes in packages. dnf search WORD looks for packages about WORD. Searching changes nothing, so it doesn't need sudo.", "dnf search tree", "One match: tree [B32].");
        Shrine(8, Bz, "dnf install", 16, 46, "in the south-west of the plaza", "sudo dnf install PACKAGE installs a package. It changes the system, so it needs sudo.", "sudo dnf install nano", "Complete! nano is installed [B32].");
        Shrine(8, Bz, "dnf remove", 27, 46, "in the south-east of the plaza", "sudo dnf remove PACKAGE removes a package.", "sudo dnf remove nano", "nano is gone again [B32].");
        Ob(8, Bz, "merchant", "guard", "merchant", "dnf search", 18, 43, "in the west of the plaza", "\"Got anything that prints random sayings? Search the market for saying.\"", "The merchant wants a package search for saying.", "dnf search saying", l => Cmd(l, "dnf search") && OutHas("fortune-mod"), "\"fortune-mod! I'll take two.\" A seal breaks.");
        Ob(8, Bz, "warden", "golem", "warden of /usr", "dnf install", 25, 43, "in the east of the plaza", "\"Only root may change /usr. Install the tree package.\"", "The warden wants the tree package installed, as root.", "sudo dnf install tree", l => Cmd(l, "sudo") && l.Contains("install") && QInstalled("tree"), "\"tree is installed. Try running tree.\" A seal breaks.");
        Ob(8, Bz, "hoarder", "imp", "hoarder", "dnf remove", 24, 46, "in the south of the plaza", "\"Nobody here uses telnet any more, and it clutters my stall. Remove the telnet package.\"", "The hoarder wants the telnet package removed, as root.", "sudo dnf remove telnet", l => Cmd(l, "sudo") && l.Contains("remove") && !QInstalled("telnet"), "\"Good riddance.\" A seal breaks.");
        Gate(8, Bz, 'Q', 21, 39, "market gate", "on the north side of the plaza", "dnf install", "\"I open for a cow that says moo. Install cowsay, then run it.\"", "Install the cowsay package with sudo dnf install, then run cowsay moo.", "sudo dnf install cowsay, then cowsay moo", l => Cmd(l, "cowsay") && QInstalled("cowsay"), "The cow says moo. The gate swings open.");
        Boss(8, Bz, "a8-boss", "the Package Hydra", 17, 33, "in the market street, north of the gate",
            R("\"FIND... FIGLET!\"", "The hydra wants a package search for figlet.", "dnf search figlet", l => Cmd(l, "dnf search") && OutHas("figlet")),
            R("\"INSTALL... FIGLET!\"", "The hydra wants figlet installed.", "sudo dnf install figlet", l => l.Contains("install") && QInstalled("figlet")),
            R("\"NOW... REMOVE... IT!\"", "The hydra wants figlet removed again.", "sudo dnf remove figlet", l => !QInstalled("figlet") && l.Contains("remove")));

        // ---------- 9. Running programs ----------
        const string Pr = "proc";
        Shrine(9, Pr, "ps", 5, 11, "in the north-west of /proc", "Every running program is a process with a number, its PID. ps lists your terminal's processes; ps aux lists every process on the machine.", "ps aux", "Each line is one process: its user, PID, CPU and command [B33].");
        Shrine(9, Pr, "top", 24, 11, "in the north-east of /proc", "top shows the processes live, the busiest first. q quits.", "top", "hog is using almost all the CPU [B34].");
        Shrine(9, Pr, "kill", 5, 22, "in the south-west of /proc", "kill PID asks a process to stop. It sends TERM, which a program can catch and clean up after.", "kill 2001", "Your old bash got the message and stopped [B35].");
        Shrine(9, Pr, "kill -9", 24, 22, "in the south-east of /proc", "Some processes catch TERM and keep going. kill -9 PID sends KILL, which can't be caught. Use it last.", "kill -9 5151", "sleep is gone at once, with no clean-up [B35].");
        Ob(9, Pr, "census", "guard", "census taker", "ps", 9, 16, "in the west of /proc", "\"List every process on this machine, from every user. All of them!\"", "The census taker wants every process listed.", "ps aux", l => Cmd(l, "ps") && OutHas("sshd"), "\"Nine, ten... done.\" A seal breaks.");
        Ob(9, Pr, "watchman", "sage", "watchman", "top", 20, 16, "in the east of /proc", "\"Show me, live, which process is eating the most CPU.\"", "The watchman wants the live view of the busiest processes.", "top", l => l == "top", "\"hog. I knew it.\" A seal breaks.");
        Ob(9, Pr, "hog", "imp", "hog, PID 4242", "kill", 12, 20, "in the south of /proc", "A process called hog, PID 4242, is eating the CPU. It looks polite enough to stop if asked.", "Ask process 4242 to stop.", "kill 4242", l => Cmd(l, "kill") && !QAlive(4242), "hog stops. The CPU cools down. A seal breaks.");
        Ob(9, Pr, "stubborn", "golem", "stubborn, PID 666", "kill -9", 18, 20, "in the south of /proc", "A process called stubborn, PID 666. It catches polite requests and keeps going.", "Stop process 666 with a signal it can't catch.", "kill -9 666", l => Cmd(l, "kill") && !QAlive(666), "stubborn stops at last. A seal breaks.");
        Gate(9, Pr, '9', 14, 9, "process gate", "on the north wall of /proc", "kill", "\"A process called thief is stealing memory. Find its PID, then stop it.\"", "Find thief's PID with ps aux, then kill it.", "ps aux, then kill 3141", l => Cmd(l, "kill") && !QAlive(3141), "thief stops. The gate opens.");
        Boss(9, Pr, "a9-boss", "the Forkstorm", 15, 4, "north of the gate",
            R("\"HOW... MANY... OF... ME?\"", "The Forkstorm wants every process listed.", "ps aux", l => Cmd(l, "ps") && OutHas("forkstorm")),
            R("\"STOP... 7001... IF... YOU... CAN!\"", "The Forkstorm wants process 7001 stopped.", "kill 7001", l => Cmd(l, "kill") && !QAlive(7001)),
            R("\"7002... CATCHES... TERM!\"", "The Forkstorm wants 7002 stopped with a signal it can't catch.", "kill -9 7002", l => Cmd(l, "kill") && !QAlive(7002)));

        // ---------- 10. Services ----------
        const string Vt = "vault";
        Shrine(10, Vt, "systemctl status", 16, 34, "in the entry hall, west", "A service is a program systemd keeps running in the background. systemctl status NAME shows if it's running, and its latest log lines.", "systemctl status alarm.service", "active (running): the alarm is on [B36].");
        Shrine(10, Vt, "systemctl start", 23, 34, "in the entry hall, east", "sudo systemctl start NAME starts a service. Changing services needs root, so sudo.", "sudo systemctl start vault.service", "Started. It's running now [B36].");
        Shrine(10, Vt, "systemctl stop", 16, 36, "in the entry hall, west", "sudo systemctl stop NAME stops a service.", "sudo systemctl stop vault.service", "Stopped again [B36].");
        Shrine(10, Vt, "systemctl enable", 23, 36, "in the entry hall, east", "sudo systemctl enable NAME makes a service start at every boot. It doesn't start it now: that's start.", "sudo systemctl enable lamp.service", "Created symlink: lamp.service will start at boot [B36].");
        Shrine(10, Vt, "journalctl -u", 21, 35, "in the middle of the entry hall", "Every service writes log messages. journalctl -u NAME shows one service's messages: the first place to look when it fails.", "journalctl -u alarm.service", "Every line has a time, the machine, the program and its message [B37].");
        Ob(10, Vt, "lamplighter", "guard", "lamplighter", "systemctl status", 14, 24, "in the north-west of the socket room", "\"Is lamp.service running? Ask systemd for its status.\"", "The lamplighter wants lamp.service's status.", "systemctl status lamp.service", l => Cmd(l, "systemctl status") && l.Contains("lamp"), "\"Inactive. Somebody should start it.\" A seal breaks.");
        Ob(10, Vt, "nightwatch", "sage", "night watch", "systemctl start", 26, 24, "in the north-east of the socket room", "\"The vault lamp is off and I can't see a thing. Start lamp.service.\"", "The night watch wants lamp.service started, as root.", "sudo systemctl start lamp.service", l => l.Contains("start") && QUnitActive("lamp.service"), "Light! A seal breaks.");
        Ob(10, Vt, "bellringer", "golem", "bell ringer", "systemctl stop", 14, 29, "in the south-west of the socket room", "\"alarm.service won't stop ringing. Stop it!\"", "The bell ringer wants alarm.service stopped, as root.", "sudo systemctl stop alarm.service", l => l.Contains("stop") && !QUnitActive("alarm.service"), "Silence. A seal breaks.");
        Ob(10, Vt, "doctor", "imp", "doctor", "journalctl -u", 26, 29, "in the south-east of the socket room", "\"door.service failed. Read its log messages to find out why.\"", "The doctor wants door.service's log messages.", "journalctl -u door.service", l => Cmd(l, "journalctl") && l.Contains("door"), "\"/etc/door.conf is missing. That explains it.\" A seal breaks.");
        Gate(10, Vt, 'D', 19, 13, "vault door", "on the north wall of the long room", "systemctl enable", "\"I am vault.service. Make me start at every boot.\"", "Make vault.service start at every boot, as root.", "sudo systemctl enable vault.service", l => l.Contains("enable") && QUnitEnabled("vault.service"), "Created symlink. The vault door unlocks.");
        Boss(10, Vt, "a10-boss", "the Hung Daemon", 19, 3, "in the vault, beyond the door",
            R("\"AM... I... RUNNING?\"", "The daemon wants hungd.service's status.", "systemctl status hungd.service", l => Cmd(l, "systemctl status") && l.Contains("hungd")),
            R("\"WHY... AM... I... ANGRY?\"", "The daemon wants its own log messages read.", "journalctl -u hungd.service", l => Cmd(l, "journalctl") && l.Contains("hungd")),
            R("\"STOP... ME... IF... YOU... CAN!\"", "The daemon wants hungd.service stopped, as root.", "sudo systemctl stop hungd.service", l => (l.Contains("stop") || Cmd(l, "kill") || l.Contains("kill ")) && !QUnitActive("hungd.service")));

        qSpotList = s; qRounds = r;
        Content.Check C(string id, string q, string[] o, string[] w, string why) => new Content.Check { id = id, q = q, options = o, wrongWhy = w, why = why };
        qAreas = new[]
        {
            new QArea { n = 1, title = "Home", place = "/home/you", map = O, start = "/home/you", gateName = "garden gate", bossName = "the Glitch", color = "#ff3df2", keys = QCommands,
                goal = "Break the 3 seals on the garden gate", canNow = new[] { "find out who you are: whoami", "find out which folder you're in: pwd", "list a folder: ls", "move into a folder: cd FOLDER, and go home: cd" },
                facts = new[] { ("whoami prints your user name.", "https://man7.org/linux/man-pages/man1/whoami.1.html"), ("pwd prints the folder you're in.", "https://man7.org/linux/man-pages/man1/pwd.1.html"), ("ls lists a folder.", "https://man7.org/linux/man-pages/man1/ls.1.html"), ("cd changes folder; cd alone goes home.", "https://man7.org/linux/man-pages/man1/bash.1.html") },
                check = Content.Checks["lv-pwd-what"], next = "hidden things, in the garden" },
            new QArea { n = 2, title = "Hidden things", place = "/home/you/garden", map = O, start = null, gateName = "hedge", bossName = "the Shade", color = "#8a6cff", keys = new[] { "ls -a", "cd ..", "cd ~", "clear" },
                goal = "Break the 3 seals, then find the folder behind the hedge", intro = new[] { "Area 2: hidden things. Not everything in a folder shows up in a plain ls.", "New shrines glow in the garden. The mole, the climber and the pigeon each hold a seal. Then find the hidden folder behind the hedge by the house." },
                canNow = new[] { "see hidden names: ls -a", "go up one folder: cd ..", "go home from anywhere: cd ~ (or just cd)", "clear the screen: clear" },
                facts = new[] { ("ls -a shows names that start with a dot.", "https://man7.org/linux/man-pages/man1/ls.1.html"), (".. is the folder above.", "https://man7.org/linux/man-pages/man7/path_resolution.7.html"), ("clear clears the screen.", "https://man7.org/linux/man-pages/man1/clear.1.html") },
                check = Content.Checks["lv-dotdot"], next = "the owner's notes, in ~/.trash" },
            new QArea { n = 3, title = "The owner's notes", place = T, map = O, start = T, gateName = "west gate", bossName = "the Shredder", color = "#ffb13d", keys = new[] { "cat", "less", "head" },
                goal = "Read the owner's notes and break the 3 seals", intro = new[] { "Area 3: the owner's notes. They threw their notes in the hidden .trash folder. Each glowing stone is a file.", "Shrines teach cat, less and head. Use them to read what the owner left behind." },
                canNow = new[] { "print a short file: cat FILE", "page through a long file: less FILE, and leave with q", "print the start of a file: head FILE, or head -n 3 FILE" },
                facts = new[] { ("cat prints a file.", "https://man7.org/linux/man-pages/man1/cat.1.html"), ("less shows a file a screen at a time; q quits.", "https://man7.org/linux/man-pages/man1/less.1.html"), ("head prints the first 10 lines; -n sets how many.", "https://man7.org/linux/man-pages/man1/head.1.html") },
                check = C("q3", "You want only the first 3 lines of a long file. Which command?", new[] { "head -n 3 FILE", "cat FILE", "less FILE" }, new[] { "", "cat prints the whole file.", "less shows the whole file, a screen at a time." }, "head -n 3 prints the first 3 lines [B11]."), next = "the library of manuals, in /usr/share/man" },
            new QArea { n = 4, title = "The library of manuals", place = "/usr/share/man", map = Lb, start = "/usr/share/man", gateName = "library door", bossName = "the Babel", color = "#3dd6ff", keys = new[] { "man", "--help" },
                goal = "Look things up and break the 3 seals", intro = new[] { "Area 4: the library of manuals. /usr/share/man is where a real Linux system keeps its manual pages.", "Nobody remembers every option. Here you learn to look things up instead of guessing." },
                canNow = new[] { "open any command's manual: man COMMAND, and leave with q", "print a command's short help: COMMAND --help" },
                facts = new[] { ("man shows a command's manual page.", "https://man7.org/linux/man-pages/man1/man.1.html"), ("--help prints a short usage summary.", "https://man7.org/linux/man-pages/man1/ls.1.html") },
                check = C("q4", "You can't remember which option of a command you need. What's the best first step?", new[] { "man COMMAND, or COMMAND --help", "Try options until one works", "Delete the command" }, new[] { "", "Guessing can do damage: rm with the wrong option removes things, and there's no undo command.", "That fixes nothing." }, "The manual and --help say exactly what each option does [B12, B13]."), next = "the workshop, in /tmp" },
            new QArea { n = 5, title = "The workshop", place = "/tmp", map = Wk, start = "/tmp", gateName = "workshop door", bossName = "the Clutter", color = "#ff7a3d", keys = new[] { "mkdir", "touch", "echo >", "cp", "mv", "rm" },
                goal = "Make and tidy things to break the 4 seals", intro = new[] { "Area 5: the workshop. /tmp is the folder for temporary files: what's here may be deleted with no notice, so it's a safe place to practise.", "Make folders and files, copy, move, rename and delete them. Careful with rm: there's no undo." },
                canNow = new[] { "make a folder: mkdir NAME", "make an empty file: touch FILE", "write text into a file: echo TEXT > FILE", "copy, move and rename: cp, mv", "delete: rm FILE, and rm -r FOLDER (no undo)" },
                facts = new[] { ("mkdir makes directories.", "https://man7.org/linux/man-pages/man1/mkdir.1.html"), ("cp copies; mv moves or renames.", "https://man7.org/linux/man-pages/man1/mv.1.html"), ("rm removes files; -r removes folders.", "https://man7.org/linux/man-pages/man1/rm.1.html"), ("> writes a command's output to a file.", "https://man7.org/linux/man-pages/man1/bash.1.html") },
                check = C("q5", "What does echo hi > notes.txt do to what was already in notes.txt?", new[] { "Replaces it with hi", "Adds hi to the end", "Nothing: it only prints hi" }, new[] { "", "That's >>. A single > replaces.", "With > the text goes into the file, not to the screen." }, "> replaces the file's contents; >> appends [B17]."), next = "the marsh of logs, in /var/log" },
            new QArea { n = 6, title = "The marsh of logs", place = Lg, map = O, start = Lg, gateName = "marsh gate", bossName = "the Bog Hydra", color = "#5dff9e", keys = new[] { "grep", "wc -l", "sort", "|", "*" },
                goal = "Search the logs to break the 4 seals", intro = new[] { "Area 6: the marsh of logs. /var/log is where Linux keeps its log files: thousands of lines.", "Nobody reads them all. You'll search them, count them, sort them, and chain commands together with pipes." },
                canNow = new[] { "find lines with a word: grep WORD FILE (-i ignores case)", "count lines: wc -l FILE", "sort lines: sort FILE", "chain commands: COMMAND | COMMAND", "name many files at once: *.log" },
                facts = new[] { ("grep prints lines that match.", "https://man7.org/linux/man-pages/man1/grep.1.html"), ("wc -l counts lines.", "https://man7.org/linux/man-pages/man1/wc.1.html"), ("sort sorts lines.", "https://man7.org/linux/man-pages/man1/sort.1.html"), ("* matches any names.", "https://man7.org/linux/man-pages/man7/glob.7.html") },
                check = C("q6", "What does grep error messages | wc -l print?", new[] { "How many lines of messages contain error", "Every line of messages", "The word error" }, new[] { "", "grep keeps only the lines with error, and wc -l counts them.", "grep prints whole lines; wc -l turns them into a count." }, "The pipe sends grep's lines into wc -l, which counts them [B24, B25, B27]."), next = "the bridge, in ~/bin" },
            new QArea { n = 7, title = "Who can use a file", place = Bn, map = O, start = Bn, gateName = "broken bridge", bossName = "the Gatecrasher", color = "#ff5a5a", keys = new[] { "ls -l", "chmod", "./" },
                goal = "Learn permissions and rebuild the bridge", intro = new[] { "Area 7: who can use a file. Every file says who may read it, write it and run it.", "~/bin holds the owner's scripts. One of them rebuilds the bridge, if you're allowed to run it." },
                canNow = new[] { "see owners and permissions: ls -l", "let the owner run a file: chmod u+x FILE", "run a program in this folder: ./NAME" },
                facts = new[] { ("ls -l shows permissions and owners.", "https://man7.org/linux/man-pages/man1/ls.1.html"), ("chmod changes permissions.", "https://man7.org/linux/man-pages/man1/chmod.1.html"), ("bash looks for bare names only in PATH.", "https://man7.org/linux/man-pages/man1/bash.1.html") },
                check = C("q7", "ls -l shows -rw-r--r-- for run.sh. Why does ./run.sh say Permission denied?", new[] { "Nobody has x, permission to run it", "It's in the wrong folder", "It needs sudo" }, new[] { "", "./ already says: this folder.", "sudo can't run a file that has no x at all." }, "There's no x in -rw-r--r--: chmod u+x run.sh fixes it [B28, B29]."), next = "the bazaar of software, in /usr" },
            new QArea { n = 8, title = "Software", place = "/usr", map = Bz, start = "/usr", gateName = "market gate", bossName = "the Package Hydra", color = "#ffd34d", keys = new[] { "sudo", "dnf search", "dnf install", "dnf remove" },
                goal = "Install and remove software to break the 3 seals", intro = new[] { "Area 8: software. Programs live in /usr; dnf installs and removes them as packages.", "Changing the system needs root. sudo lets you run one command as root." },
                canNow = new[] { "run one command as root: sudo COMMAND", "find software: dnf search WORD", "install and remove it: sudo dnf install PACKAGE, sudo dnf remove PACKAGE" },
                facts = new[] { ("sudo runs a command as another user, root by default.", "https://man7.org/linux/man-pages/man8/sudo.8.html"), ("dnf installs and removes packages.", "https://man7.org/linux/man-pages/man8/dnf.8.html") },
                check = C("q8", "Why does dnf install tree fail without sudo?", new[] { "Installing changes the system, so it needs root", "tree doesn't exist", "dnf is broken" }, new[] { "", "dnf search would find it. The error is about privileges.", "dnf works: it just needs root to change the system." }, "Installing and removing need root; searching doesn't [B32]."), next = "running programs, in /proc" },
            new QArea { n = 9, title = "Running programs", place = "/proc", map = Pr, start = "/proc", gateName = "process gate", bossName = "the Forkstorm", color = "#ff4d8d", keys = new[] { "ps", "top", "kill", "kill -9" },
                goal = "Calm the processes to break the 4 seals", intro = new[] { "Area 9: running programs. /proc is a window into every running process, each with its own number, its PID.", "Some are misbehaving. Find them, then stop them: politely first." },
                canNow = new[] { "list processes: ps, and every process: ps aux", "see the busiest, live: top", "ask a process to stop: kill PID", "force it: kill -9 PID" },
                facts = new[] { ("ps reports processes.", "https://man7.org/linux/man-pages/man1/ps.1.html"), ("top shows processes live.", "https://man7.org/linux/man-pages/man1/top.1.html"), ("kill sends TERM; -9 sends KILL.", "https://man7.org/linux/man-pages/man1/kill.1.html") },
                check = C("q9", "A process ignores kill 512. What's the next step?", new[] { "kill -9 512", "rm 512", "reboot the machine" }, new[] { "", "rm removes files, not processes.", "Overkill: KILL stops just that one process." }, "kill sends TERM, which a process can catch; -9 sends KILL, which it can't [B35]."), next = "the Unit Vault, in /etc/systemd/system" },
            new QArea { n = 10, title = "Services", place = "/etc/systemd/system", map = Vt, start = "/etc/systemd/system", gateName = "vault door", bossName = "the Hung Daemon", color = "#2ee6c8", keys = new[] { "systemctl status", "systemctl start", "systemctl stop", "systemctl enable", "journalctl -u" },
                goal = "Tame the services to break the 4 seals", intro = new[] { "Area 10: services. /etc/systemd/system holds the services the machine runs in the background.", "The owner's vault is here. Wake it, and calm the daemon that's been shouting at it." },
                canNow = new[] { "check a service: systemctl status NAME", "start and stop it: sudo systemctl start NAME, sudo systemctl stop NAME", "start it at every boot: sudo systemctl enable NAME", "read its log: journalctl -u NAME" },
                facts = new[] { ("systemctl controls systemd units.", "https://man7.org/linux/man-pages/man1/systemctl.1.html"), ("journalctl -u shows one unit's messages.", "https://man7.org/linux/man-pages/man1/journalctl.1.html") },
                check = C("q10", "What's the difference between systemctl start and systemctl enable?", new[] { "start runs it now; enable runs it at every boot", "They're the same", "enable runs it now; start at boot" }, new[] { "", "They're different: one is now, one is every boot.", "It's the other way round." }, "start starts a unit now; enable makes it start at boot [B36]."), next = null },
        };
    }
}
