// Userland for absolute beginners: levels of real commands, one at a time. Every new command is three beats in the
// coach card: Learn (one sentence and the exact command), Try (type it in the terminal, always open at the bottom),
// See (what happened, explained). Each level ends with challenges that give no command, then a teaching end card.
// See docs/beginner-ladder.md. Facts are tagged [B1]... and listed in docs/facts.md.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class Game
{
    public static readonly bool Beginner = true;

    const string HomeDir = "/home/you", GardenDir = "/home/you/garden", CacheDir = "/home/you/.cache";
    static readonly string[] LevelDirs = { HomeDir, GardenDir, CacheDir };

    sealed class LStep
    {
        public string title, learn, type, see, at, hint1, hint2, miss, zone;
        public bool walk; public int tx = -1, ty = -1; // a walking step: reach the zone (or the tile), with the marker on it
        public string[] accept;            // other ways to type the same command
        public System.Func<Game, string, bool> ok; // a challenge: done when this holds after a command
        public bool Challenge => ok != null;
    }
    sealed class Level { public int n; public string title, intro, check; public string[] canNow; public (string text, string url)[] facts; public LStep[] steps; }

    const string Mission = "Get into the owner's vault";
    static readonly Level[] Levels =
    {
        new Level
        {
            n = 1, title = "Wake up", check = "lv-pwd-what",
            intro = "The owner of this computer has vanished and locked their last file in a vault. Your mission: get into the vault.\nFirst, the house is dark. Walk to the glowing terminal and bring the computer to life: every command you run turns more lights on.\nWalk with the arrow keys or WASD. Press Enter to open the terminal and type a command; Esc goes back to walking.",
            steps = new[]
            {
                new LStep { title = "Walk to the terminal", walk = true, tx = 31, ty = 39,
                    learn = "Walk to the glowing terminal (the yellow marker) with the arrow keys or WASD, or click it.",
                    see = "The terminal woke up. Every command you run turns more lights on. This place is your home folder." },
                new LStep { title = "Who am I?", at = HomeDir, type = "whoami",
                    learn = "Talk to the computer: press Enter to open the terminal at the bottom, then type whoami and press Enter.",
                    see = "Linux answered: you. That's your user name on this computer. Everyone who uses a Linux computer has a user name [B1]." },
                new LStep { title = "Where am I?", at = HomeDir, type = "pwd",
                    learn = "You're always in a folder. pwd (print working directory) tells you which.",
                    see = "/home/you is your home folder. Each / goes one folder deeper: home is a folder, and you is a folder inside it [B2]." },
                new LStep { title = "A word Linux doesn't know", at = HomeDir, type = "hello",
                    learn = "Linux only knows its own commands. Type a word it doesn't know, and see what it says.",
                    see = "command not found means Linux doesn't know that word. You'll see it whenever a command is misspelled, so check the spelling first [B3]." },
                new LStep { title = "Tidy up", at = HomeDir, type = "clear",
                    learn = "The terminal fills up as you go. clear wipes the screen clean. Nothing is deleted.",
                    see = "Clean. Tip: in the terminal, the Up arrow brings back the command you typed last [B4]." },
                new LStep { title = "Challenge: where are you?", at = HomeDir, ok = (g, l) => l == "pwd",
                    learn = "No command shown this time. Ask the computer which folder you're in.",
                    hint1 = "The command's name is short for print working directory.", hint2 = "pwd", miss = "lv-pwd",
                    see = "Right: pwd. Whenever you're lost, pwd tells you where you are." },
                new LStep { title = "Challenge: who are you?", at = HomeDir, ok = (g, l) => l == "whoami",
                    learn = "Now ask the computer who you are.",
                    hint1 = "It's three words run together: who am i.", hint2 = "whoami", miss = "lv-whoami",
                    see = "Right: whoami. The lights are all on, and the gate to the garden is open. Level 1 done!" },
            },
            canNow = new[] { "open the terminal (Enter), type a command and run it", "find out who you are: whoami", "find out where you are: pwd", "read \"command not found\": a misspelled or unknown command", "tidy the screen: clear" },
            facts = new (string, string)[] { ("whoami prints your user name.", "https://man7.org/linux/man-pages/man1/whoami.1.html"), ("pwd prints the folder you're in.", "https://man7.org/linux/man-pages/man1/pwd.1.html"), ("clear clears the terminal screen.", "https://man7.org/linux/man-pages/man1/clear.1.html") },
        },
        new Level
        {
            n = 2, title = "Explore", check = "lv-dotdot",
            intro = "Mission, part 2: find the vault. Fog covers every place you haven't been. Every place is a folder: walk into one (or cd into it) to map it. One place is hidden, and that's where the vault is.",
            steps = new[]
            {
                new LStep { title = "What's here?", at = HomeDir, type = "ls",
                    learn = "ls lists what's in the folder you're in.",
                    see = "README and todo.txt are files. garden/ is a folder: here, a name ending in / is a folder. Their labels light up in the world [B5]." },
                new LStep { title = "Walk into a folder", walk = true, zone = GardenDir, tx = 38, ty = 30,
                    learn = "garden/ is the green area to the north. Walk through the gate into it (follow the marker).",
                    see = "You walked into the garden folder and the fog lifted: mapped. The top bar now shows /home/you/garden." },
                new LStep { title = "Check where you are", at = GardenDir, type = "pwd",
                    learn = "Ask the computer where you are now.",
                    see = "/home/you/garden: the garden folder is inside your home folder." },
                new LStep { title = "Look around", at = GardenDir, type = "ls",
                    learn = "Every folder has its own things. List what's in the garden.",
                    see = "notes.txt and plants.txt live in the garden." },
                new LStep { title = "Back up one folder", at = GardenDir, type = "cd ..", accept = new[] { "cd ../" },
                    learn = "You can move without walking: cd (change directory) moves you. Two dots, .., mean the folder above. Type cd, a space, and two dots.",
                    see = "Back home in /home/you, in one jump. The garden is inside your home, so the folder above the garden is home [B6, B7]." },
                new LStep { title = "Jump into a folder", at = HomeDir, type = "cd garden",
                    learn = "cd with a folder's name jumps straight into it. Type cd, a space, then garden.",
                    see = "In the garden again, without walking a step [B6]." },
                new LStep { title = "Straight home", at = GardenDir, type = "cd", accept = new[] { "cd ~" },
                    learn = "cd on its own, with no folder name, takes you home from anywhere.",
                    see = "Home again. cd alone always brings you back to /home/you [B6]." },
                new LStep { title = "Hidden things", at = HomeDir, type = "ls -a", accept = new[] { "ls --all", "ls -la", "ls -al" },
                    learn = "Names that start with a dot are hidden, and ls skips them. Add -a (all) to see everything. A dash and a letter is an option: it changes what a command does.",
                    see = ". means this folder and .. the one above. .cache/ is a hidden folder, and a path to it just opened in the east, toward the vault [B8]." },
                new LStep { title = "Walk into the hidden folder", walk = true, zone = CacheDir, tx = 51, ty = 38,
                    learn = "Walk east along the new path into .cache (follow the marker).",
                    see = "You're in /home/you/.cache, and there's the vault, in the back wall. It's locked. Programs keep their own things in hidden folders like this one." },
                new LStep { title = "Challenge: home", at = CacheDir, ok = (g, l) => g.Pwd == HomeDir && (l == "cd" || l == "cd ~"),
                    learn = "Go home with the shortest command there is.",
                    hint1 = "No folder name needed.", hint2 = "cd", miss = "lv-cdhome",
                    see = "Right: cd." },
                new LStep { title = "Challenge: the hidden file", at = HomeDir, ok = (g, l) => g.Pwd == CacheDir && l.StartsWith("ls"),
                    learn = "There's a file in the hidden folder. Get there by typing, not walking, and list what's inside.",
                    hint1 = "Hidden folders start with a dot. cd takes you in, and ls lists what's there.", hint2 = "cd .cache, then ls", miss = "lv-hidden",
                    see = "secret.txt is the owner's file, locked in the vault. Every place is mapped. Level 2 done!" },
            },
            canNow = new[] { "list a folder: ls", "show hidden names too: ls -a", "go into a folder: cd garden", "go up one folder: cd ..", "go home from anywhere: cd" },
            facts = new (string, string)[] { ("ls lists a folder; ls -a also shows names that start with a dot.", "https://man7.org/linux/man-pages/man1/ls.1.html"), ("cd changes folder; cd with no folder goes home.", "https://man7.org/linux/man-pages/man1/bash.1.html"), (".. is the folder above the one you're in.", "https://man7.org/linux/man-pages/man7/path_resolution.7.html") },
        },
        new Level
        {
            n = 3, title = "Read the notes", check = "lv-less-quit",
            intro = "Mission, part 3: open the vault. The owner left three notes; reading all three opens it. Then walk in and read their last file.",
            steps = new[]
            {
                new LStep { title = "Read a file", at = HomeDir, type = "cat README",
                    learn = "The owner's first note is README, here at home. cat shows everything in a file: type cat, a space, and the file's name.",
                    see = "Note 1 of 3. The other two are in the garden. cat is best for short files [B9]." },
                new LStep { title = "To the garden", walk = true, zone = GardenDir, tx = 44, ty = 28,
                    learn = "Walk to the garden, where the other notes are (or type cd garden).",
                    see = "In the garden. plants.txt is the sign by the marker." },
                new LStep { title = "A long file", at = GardenDir, type = "less plants.txt",
                    learn = "plants.txt is long; cat would scroll it past too fast. less shows a long file one screen at a time. Space goes down, b goes back, q quits. The owner's clue is on the last line.",
                    see = "Note 2 of 3. q is how you leave less. You'll meet less again: manual pages open in it [B10]." },
                new LStep { title = "Just the start", at = GardenDir, type = "head plants.txt",
                    learn = "head shows only the first 10 lines of a file.",
                    see = "The first 10 lines. head -n 3 plants.txt would show only 3 [B11]." },
                new LStep { title = "Challenge: the last note", at = GardenDir, ok = (g, l) => g.Flag("read:notes.txt"),
                    learn = "The clue said the last note is notes.txt, here in the garden. Read it. No command shown this time.",
                    hint1 = "Read it the same way you read README.", hint2 = "cat notes.txt", miss = "lv-read",
                    see = "Note 3 of 3: the vault is open! Its door glows green." },
                new LStep { title = "Into the vault", walk = true, tx = VaultDoor.x, ty = VaultDoor.y,
                    learn = "The vault is in the back wall of the hidden folder, .cache. Walk up to its door (follow the marker). cd .cache jumps you most of the way.",
                    see = "You're at the door of the owner's vault." },
                new LStep { title = "Challenge: the owner's file", at = CacheDir, ok = (g, l) => g.Flag("read:secret.txt"),
                    learn = "The owner's last file is secret.txt, here in the vault. Read it.",
                    hint1 = "It's a short file. Which command shows a whole short file?", hint2 = "cat secret.txt", miss = "lv-read",
                    see = "You got into the vault and read the owner's last file. Mission complete: the computer is yours!" },
            },
            canNow = new[] { "read a short file: cat FILE", "read a long file a page at a time: less FILE, and leave with q", "see the start of a file: head FILE", "follow the owner's notes into the vault on your own" },
            facts = new (string, string)[] { ("cat prints a file.", "https://man7.org/linux/man-pages/man1/cat.1.html"), ("less shows a file a screen at a time; q quits.", "https://man7.org/linux/man-pages/man1/less.1.html"), ("head prints the first 10 lines.", "https://man7.org/linux/man-pages/man1/head.1.html") },
        },
    };

    // The files of levels 1 to 3.
    static readonly string Plants = string.Join("\n", new[] { "basil", "tomato", "mint", "carrot", "lettuce", "sunflower", "pepper", "onion", "garlic", "potato", "bean", "pea", "spinach", "radish", "pumpkin", "squash", "kale", "beet", "leek", "parsley", "thyme", "sage", "rosemary", "lavender", "chive", "dill", "fennel", "celery", "cabbage", "broccoli", "corn", "melon", "strawberry", "raspberry", "blueberry", "rhubarb", "artichoke", "okra", "ginger", "Clue: my last note is notes.txt, here in the garden" }.Select((p, i) => (i + 1).ToString().PadLeft(2) + "  " + p));
    static readonly Dictionary<string, string> BFiles = new()
    {
        ["README"] = "Welcome home! This is note 1 of 3.\nThis is a file called README. Files hold text.\nThe other two notes are in the garden: plants.txt and notes.txt.\nRead all three and my vault opens. - the owner",
        ["todo.txt"] = "1. whoami and pwd\n2. look around with ls and cd\n3. read files with cat, less and head",
        ["notes.txt"] = "Note 3 of 3. To whoever takes over this computer:\nMy vault is in the back wall of the hidden folder at home.\n(Hidden names start with a dot.) With all three notes read, it opens.\nInside is my last file, secret.txt.",
        ["plants.txt"] = Plants,
        ["secret.txt"] = "If you're reading this, you got into my vault.\nYou can talk to this computer, find your way around it and read its files.\nIt's yours now. Look after it.",
    };
    static readonly Dictionary<(int, int), string> BSigns = new() { [(30, 38)] = "todo.txt", [(45, 28)] = "plants.txt", [(52, 37)] = "secret.txt" };
    // Things from other areas that a beginner level doesn't show.
    static bool BHides(char c, string signName) => Beginner && ("deKcrFILmqSJM".IndexOf(c) >= 0 || c == 's' && signName == null);

    int Lvl => int.TryParse(FlagValue("lvl", "1"), out var v) ? Mathf.Clamp(v, 1, Levels.Length + 1) : 1;
    int LvlStep => int.TryParse(FlagValue("lstep", "0"), out var v) ? v : 0;
    void SetValue(string key, string value) { S.flags.RemoveAll(f => f.StartsWith(key + "=")); S.flags.Add(key + "=" + value); }
    Level CurLevel => Lvl <= Levels.Length ? Levels[Lvl - 1] : null;
    LStep CurStep { get { var l = CurLevel; return l == null || LvlStep >= l.steps.Length ? null : l.steps[LvlStep]; } }
    bool coachSee; int coachHint; string coachNote = "";

    // ---------- the coach card ----------
    VisualElement coachBox, coachTypeRow, coachBtns; Label coachMission, coachObj, coachTag, coachTitle, coachCount, coachLearn, coachCmd, coachThen, coachSeeLbl, coachNoteLbl, coachHintLbl; Button coachFill, coachNext, coachHintBtn; Label coachPre;
    void BuildCoach(VisualElement parent)
    {
        coachBox = El("coach", parent);
        coachMission = Lbl("", "coachmission", coachBox); coachObj = Lbl("", "coachobj", coachBox);
        var head = El("coachhead", coachBox); coachTag = Lbl("LEVEL 1", "coachtag", head); coachTitle = Lbl("", "coachtitle", head); coachCount = Lbl("", "coachcount", head);
        coachLearn = Lbl("", "coachlearn", coachBox);
        coachTypeRow = El("coachtype", coachBox); coachPre = Lbl("Press Enter, then type:", "coachlbl", coachTypeRow); coachCmd = Lbl("", "coachcmd", coachTypeRow); coachThen = Lbl("then press Enter", "coachlbl", coachTypeRow);
        coachNoteLbl = Lbl("", "coachnote", coachBox);
        coachHintLbl = Lbl("", "coachhint", coachBox);
        coachSeeLbl = Lbl("", "coachsee", coachBox);
        coachBtns = El("coachbtns", coachBox);
        coachFill = Btn("Type it for me", CoachFill, "btn-small", coachBtns); coachFill.tooltip = "Puts the command in the terminal. You press Enter.";
        coachHintBtn = Btn("Hint", CoachHint, "btn-small", coachBtns);
        coachNext = Btn("Next  (Enter)", CoachNext, "btn-small btn-primary", coachBtns);
    }

    void CoachTick()
    {
        bool inPlay = screen is "play" or "dialog" or "ring";
        coachBox.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None;
        if (promptFocused && !PromptHasFocus()) promptFocused = false; // focus went elsewhere without telling us
        var l = CurLevel; var s = CurStep;
        // a walking step: done on arrival; the marker shows where
        bool walkNow = s != null && s.walk && !coachSee;
        if (walkNow && screen == "play" && (s.zone != null ? Pwd == s.zone : Vector2Int.Distance(TileOf(hero + new Vector2(0, .2f)), new Vector2Int(s.tx, s.ty)) <= 1.01f)) { coachSee = true; coachNote = ""; synth.Play("ok"); SaveGame(); walkNow = false; }
        BMarker(walkNow && s.tx >= 0 && inPlay ? new Vector2Int(s.tx, s.ty) : (Vector2Int?)null);
        coachMission.text = l == null ? "MISSION COMPLETE · " + Mission : "MISSION · " + Mission + " · level " + l.n + " of " + Levels.Length;
        coachObj.text = Objective();
        if (l == null) { coachTag.text = "DONE"; coachTitle.text = "Mission complete"; coachCount.text = ""; coachLearn.text = "The computer is yours. More levels are coming; until then, try any command you've learned."; Show(coachTypeRow, false); Show(coachBtns, false); coachSeeLbl.text = coachNoteLbl.text = coachHintLbl.text = ""; return; }
        if (s == null) return;
        coachTag.text = s.Challenge ? "CHALLENGE" : "LEVEL " + l.n; coachBox.EnableInClassList("challenge", s.Challenge);
        coachTitle.text = s.title; coachCount.text = $"{LvlStep + 1} of {l.steps.Length}";
        var where = !coachSee && !s.Challenge && s.at != null && Pwd != s.at ? $"You're in {Pwd}. This step happens in {s.at}: type  {WayTo(s.at)}  first. " : "";
        coachLearn.text = where + s.learn;
        Show(coachTypeRow, !coachSee && !s.Challenge && !s.walk); coachCmd.text = s.type ?? ""; coachPre.text = promptFocused ? "Type:" : "Press Enter, then type:";
        coachNoteLbl.text = coachSee ? "" : coachNote; Show(coachNoteLbl, coachNoteLbl.text != "");
        coachHintLbl.text = s.Challenge && !coachSee && coachHint > 0 ? (coachHint == 1 ? "Hint: " + s.hint1 : "Type: " + s.hint2) : ""; Show(coachHintLbl, coachHintLbl.text != "");
        coachSeeLbl.text = coachSee ? Content.Clean(s.see) : ""; Show(coachSeeLbl, coachSee);
        Show(coachFill, !coachSee && !s.Challenge && !s.walk); Show(coachHintBtn, !coachSee && s.Challenge && coachHint < 2); Show(coachNext, coachSee); Show(coachBtns, true);
    }
    static void Show(VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
    string WayTo(string dir) => dir == HomeDir ? "cd" : Pwd == HomeDir ? "cd " + dir.Substring(HomeDir.Length + 1) : "cd, then cd " + dir.Substring(HomeDir.Length + 1);

    void CoachFill() { var s = CurStep; if (s?.type == null || coachSee) return; FillPrompt(s.type); }
    public void CoachHint()
    {
        var s = CurStep; if (s == null || coachSee) return;
        if (s.walk) { coachNote = "Use the arrow keys or WASD, or click the yellow marker. If you're typing, press Esc first."; return; }
        if (!s.Challenge) { coachNote = "Press Enter, then type exactly what the card shows: " + s.type + "   (or tap Type it for me)"; return; }
        coachHint = Mathf.Min(2, coachHint + 1);
        if (coachHint == 2 && s.miss != null) PlateMiss(s.miss); // needing the answer counts: the idea comes back as a question
        SaveGame();
    }

    static string Norm(string line) => string.Join(" ", Words(line ?? ""));

    // After every command typed in the terminal.
    void CoachAfter(string raw, int errsBefore)
    {
        var s = CurStep; if (s == null || coachSee || s.walk) return;
        var line = Norm(raw); bool failed = errs > errsBefore;
        bool done = s.Challenge ? s.ok(this, line) : (line == s.type || s.accept != null && s.accept.Contains(line)) && (s.at == null || PwdBefore == s.at);
        if (done) { coachSee = true; coachNote = ""; synth.Play("ok"); SaveGame(); return; }
        if (s.Challenge) { coachNote = failed ? "Not that one. Read what the terminal said, and try again. Stuck? Tap Hint." : ""; return; }
        var first = line.Split(' ')[0];
        if (failed && line.Length > 0 && !Content.Builtins.Contains(first) && BCommands.Contains(first) == false) coachNote = "Linux doesn't know \"" + first + "\". Check the spelling: type exactly  " + s.type;
        else if (s.at != null && PwdBefore != s.at) coachNote = "That ran in " + PwdBefore + ". This step happens in " + s.at + ": first type  " + WayTo(s.at);
        else coachNote = "That ran \"" + line + "\". This step wants exactly:  " + s.type;
    }
    string PwdBefore = HomeDir;

    public void CoachNext()
    {
        if (!coachSee) return;
        var l = CurLevel; if (l == null) return;
        coachSee = false; coachHint = 0; coachNote = ""; goalsDone++;
        if (LvlStep + 1 >= l.steps.Length) { SaveGame(); ShowLevelDone(l); return; }
        SetValue("lstep", (LvlStep + 1).ToString()); SaveGame(); synth.Play("blip");
        if (CurStep != null && CurStep.walk && promptFocused) { prompt.Blur(); promptFocused = false; promptCloseFrame = Time.frameCount; } // a walking step: the keys go back to walking
        MaybeCheck(); // a missed idea comes back as a question after the next step
    }

    void StartLevel(int n)
    {
        SetValue("lvl", n.ToString()); SetValue("lstep", "0"); coachSee = false; coachHint = 0; coachNote = ""; SaveGame();
        Redraw(); // the garden gate opens after level 1
        if (n <= Levels.Length) { var l = Levels[n - 1]; Resume(); if (n > 1 && Pwd != HomeDir) Travel(HomeDir); // every level starts at home
            Dialog("Level " + n + ": " + l.title, l.intro); }
        else Resume();
    }

    void ShowLevelDone(Level l)
    {
        SetFlag("lvl-done:" + l.n);
        if (booth && l.n == Levels.Length) { BoothFinish(); return; }
        var c = Card("done");
        Lbl("Level " + l.n + " complete: " + l.title, "h2", c);
        if (l.n == Levels.Length) Lbl("Mission complete: you got into the owner's vault, and the computer is yours. You can talk to it, find your way around it and read its files.", "p learn", c);
        Lbl("You can now…", "h3", c); foreach (var x in l.canNow) Lbl("• " + x, "p", c);
        var check = Content.Checks[l.check];
        if (!Flag("asked:" + check.id)) { checkMissKey = null; ShowCheck(check, "One question", c); }
        var misses = S.flags.Where(f => f.StartsWith("miss:lv-")).Select(f => f.Substring(5)).Where(Content.Misses.ContainsKey).ToList();
        if (misses.Count > 0)
        {
            Lbl("Where you needed the answer", "h3", c);
            foreach (var k in misses) { var m = Content.Misses[k]; Lbl("• " + m.what, "p", c); Lbl("   " + m.right + ". " + Content.Clean(m.why), "p mono", c); }
        }
        Lbl("The real commands", "h3", c); foreach (var (t, url) in l.facts) Lbl("• " + t + "  " + url, "p small", c);
        var b = El("btns", c);
        if (l.n < Levels.Length) Btn("Level " + (l.n + 1) + ": " + Levels[l.n].title, () => StartLevel(l.n + 1), "btn-primary", b);
        else { Lbl("Next: levels 4 to 10 (help, making files, finding things, permissions, software, programs, services) are being built.", "p", c); Btn("Keep exploring", () => StartLevel(Levels.Length + 1), "btn-primary", b); }
        FocusFirst();
    }

    // ---------- the commands these levels add ----------
    static readonly string[] BCommands = { "whoami", "pwd", "clear", "ls", "cd", "cat", "less", "head", "help" };

    bool BExec(string[] a)
    {
        switch (a[0])
        {
            case "whoami": Say("you", "ok"); return true;
            case "head": Head(a); return true;
            case "less": Less(a); return true;
        }
        return false;
    }

    void Head(string[] a)
    {
        int n = 10; string file = null;
        for (int i = 1; i < a.Length; i++) { if (a[i] == "-n" && i + 1 < a.Length && int.TryParse(a[i + 1], out var k)) { n = k; i++; } else if (a[i].StartsWith("-") && int.TryParse(a[i].Substring(1), out var k2)) n = k2; else file = a[i]; }
        if (file == null) { Err("head: give it a file name, like: head plants.txt"); return; }
        var f = FindFile(file); if (f.name == null) { Err("head: cannot open '" + file + "' for reading: No such file or directory"); return; }
        if (BLocked(f.name)) { Err("head: cannot open '" + file + "' for reading: Permission denied"); return; }
        Say(string.Join("\n", f.text.Split('\n').Take(Mathf.Max(0, n))), "");
    }

    // less: a pager. Space or Page Down goes down a screen, b goes back, q (or Esc) quits.
    string lessName; string[] lessLines; int lessTop; Label lessBody, lessStatus;
    void Less(string[] a)
    {
        if (a.Length < 2) { Err("Missing filename (\"less --help\" for help)"); return; }
        var f = FindFile(a[1]); if (f.name == null) { Err(a[1] + ": No such file or directory"); return; }
        if (BLocked(f.name)) { Err(a[1] + ": Permission denied"); return; }
        lessName = f.name; lessLines = f.text.Split('\n'); lessTop = 0; lessFrame = Time.frameCount;
        var c = Card("less", false); c.AddToClassList("lesscard");
        lessBody = Lbl("", "mono lessbody", c); lessStatus = Lbl("", "lessstatus", c);
        var b = El("btns", c);
        Btn("Down (Space)", () => LessMove(LessPage), null, b); Btn("Back (b)", () => LessMove(-LessPage), null, b); Btn("Quit (q)", LessQuit, "btn-primary", b);
        DrawLess(); if (lessName != null) SetFlag("read:" + lessName);
    }
    int LessPage => root.ClassListContains("short") ? 6 : 12;
    void LessMove(int d) { lessTop = Mathf.Clamp(lessTop + d, 0, Mathf.Max(0, lessLines.Length - LessPage)); DrawLess(); }
    void DrawLess()
    {
        lessBody.text = string.Join("\n", lessLines.Skip(lessTop).Take(LessPage));
        bool end = lessTop + LessPage >= lessLines.Length;
        lessStatus.text = (end ? "(END)" : lessName + "  lines " + (lessTop + 1) + "-" + Mathf.Min(lessLines.Length, lessTop + LessPage) + " of " + lessLines.Length) + "   ·   Space: down   b: back   q: quit";
    }
    void LessQuit() { if (screen != "less") return; promptCloseFrame = Time.frameCount; HideScreens(); screen = "play"; RefreshHud(); var s = CurStep; if (s != null && !coachSee && s.type == "less plants.txt" && lessName == "plants.txt" && Pwd == s.at) { coachSee = true; coachNote = ""; synth.Play("ok"); SaveGame(); } }
    int lessFrame;
    void LessKeys(UnityEngine.InputSystem.Keyboard k)
    {
        if (Time.frameCount <= lessFrame + 1) return; // the Enter that ran less
        if (k.qKey.wasPressedThisFrame || k.escapeKey.wasPressedThisFrame) { LessQuit(); return; }
        if (k.spaceKey.wasPressedThisFrame || k.pageDownKey.wasPressedThisFrame || k.fKey.wasPressedThisFrame) LessMove(LessPage);
        if (k.bKey.wasPressedThisFrame || k.pageUpKey.wasPressedThisFrame) LessMove(-LessPage);
        if (k.downArrowKey.wasPressedThisFrame || k.jKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame) LessMove(1);
        if (k.upArrowKey.wasPressedThisFrame || k.kKey.wasPressedThisFrame) LessMove(-1);
    }

    // E or a tap on a file: say how to read it in the terminal (these levels are about typing).
    bool BInteract(Thing t)
    {
        if (!Beginner) return false;
        if (QInteract(t)) return true;
        if (t.kind is "stone" or "sign" or "log") { Say(t.name + " is a file. To read it, press Enter and type: cat " + t.name, "ok"); return true; }
        Say("Press Enter to open the terminal and type a command.", ""); return true;
    }

    (string q, string nudge, string answer) BHint()
    {
        var s = CurStep;
        if (s == null) return ("All three levels are done.", "Try any command you've learned: ls, cd, cat, less, head.", "ls");
        if (s.walk) return ("Where does the card send you?", "Follow the yellow marker. If the arrows type letters, press Esc first.", "Walk with the arrow keys or WASD, or click the marker.");
        if (!s.Challenge) return ("What does the card at the top say to type?", "Press Enter to open the terminal, then type it exactly, spaces too. Or tap Type it for me.", s.type);
        return (s.learn, s.hint1, s.hint2);
    }

    void ShowBBook()
    {
        var c = Card("book"); Lbl("Commands you've learned", "h2", c);
        int got = 0;
        foreach (var l in Levels)
        {
            bool open = Lvl > l.n || Lvl == l.n && LvlStep > 0;
            var e = El(open ? "book" : "book locked", c); Lbl("Level " + l.n + ": " + l.title, "name", e);
            if (open) { got++; foreach (var x in l.canNow) Lbl("• " + x, "p", e); } else Lbl("Not yet.", "small", e);
        }
        Lbl("Sources: the man pages at man7.org (whoami, pwd, clear, ls, bash, cat, less, head).", "small", c);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }

    void BRecap(VisualElement c)
    {
        Lbl("You can now…", "h3", c);
        var done = Levels.Where(l => Flag("lvl-done:" + l.n)).SelectMany(l => l.canNow).ToList();
        if (done.Count == 0) Lbl("• say what a terminal is: where you type commands for Linux. Next time: finish level " + Mathf.Min(Lvl, Levels.Length) + ".", "p", c);
        foreach (var x in done.Skip(Mathf.Max(0, done.Count - 4))) Lbl("• " + x, "p", c);
        var misses = S.flags.Where(f => f.StartsWith("miss:lv-")).Select(f => f.Substring(5)).Where(Content.Misses.ContainsKey).ToList();
        if (misses.Count > 0) { Lbl("Where you needed the answer", "h3", c); foreach (var k in misses) Lbl("• " + Content.Misses[k].right + ". " + Content.Clean(Content.Misses[k].why), "p", c); }
        Lbl("Go deeper", "h3", c); Lbl("man ls · man cd (in man bash) · man less · Linux Foundation's free LFS101 course", "p", c);
    }

    void BWelcome()
    {
        DialogLines("Welcome to Userland", new[]
        {
            "The owner of this computer has vanished and locked their last file in a vault. Your mission: get into the vault. On the way you'll learn Linux from the very first command; no experience needed.",
            "Walk around with the arrow keys or WASD (or click a spot). The world is the computer: every place is a folder.",
            "To talk to the computer, press Enter: the terminal at the bottom opens and you type a command. Esc goes back to walking.",
            "The card at the top always says what to do next, and explains what happened. Ready? Level 1: Wake up.",
        }, () => { var l = Levels[0]; Dialog("Level 1: " + l.title, l.intro); });
    }

    // The yellow marker over a walking step's spot (the same marker the Goal box uses), and an arrow at the screen's edge when it's off screen.
    void BMarker(Vector2Int? t)
    {
        marker.SetActive(t != null); edgeArrow.style.display = DisplayStyle.None;
        if (t == null) return;
        var ground = W3(TileCenter(t.Value)); var wp = ground + new Vector3(0, 1.55f + (Motion > 0 ? Mathf.Sin(Time.time * 4f) * .12f : 0f), 0);
        marker.transform.position = ground; markerVis.localPosition = new Vector3(0, wp.y, 0);
        if (Motion > 0) markerVis.localRotation = Quaternion.Euler(0, Time.time * 120f, 0);
        var vp = cam.WorldToViewportPoint(wp);
        if (vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f)
        {
            var c = new Vector2(.5f, .5f); var d = new Vector2(vp.x, vp.y) - c; if (d.sqrMagnitude < 1e-6f) return;
            float k = Mathf.Min(.42f / Mathf.Max(Mathf.Abs(d.x), 1e-4f), .40f / Mathf.Max(Mathf.Abs(d.y), 1e-4f)); var e = c + d * k;
            var rb = root.worldBound; edgeArrow.style.display = DisplayStyle.Flex;
            edgeArrow.style.left = rb.width * e.x - 22; edgeArrow.style.top = rb.height * (1 - e.y) - 22;
            edgeArrow.style.rotate = new Rotate(new Angle(Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, AngleUnit.Degree));
        }
    }
}
