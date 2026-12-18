// The interface, built with UI Toolkit: top bar, console and prompt, dialogs, the touch pad, the command list,
// menus, the ability book, hints, and the booth screens. Text is always set as plain text.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

public sealed partial class Game
{
    UIDocument doc; PanelSettings ps; VisualElement root, hudLayer, memRow, labelsLayer, consoleEl, consoleBody, dialogWrap, padEl, ringWrap, ringGrid, screenWrap, toastWrap;
    Label pathLabel, toastLabel, dialogTitle, dialogBody, promptHint, timerLabel; TextField prompt; Button dialogNext;
    public float panelScale = 1; public bool padVisible; public List<string> ringItems = new(), labelTexts = new(), lastOverflow = new();
    readonly List<(string text, string cls)> consoleLines = new(); readonly List<Label> labelPool = new();
    public bool promptFocused; public Vector2 padMove; readonly Dictionary<int, Vector2> padTouches = new();
    readonly List<string> history = new(); int histPos;
    readonly Queue<(string title, string body, bool mono)> dialogQueue = new(); Action dialogDone; public string dialogTitleText = "", dialogBodyText = "";
    float toastUntil; Vector2Int lastScreen; string screenBefore = "title";

    static VisualElement El(string cls = null, VisualElement parent = null) { var e = new VisualElement(); if (cls != null) foreach (var c in cls.Split(' ')) e.AddToClassList(c); parent?.Add(e); return e; }
    static Label Lbl(string text, string cls = null, VisualElement parent = null) { var l = new Label(text ?? ""); l.enableRichText = false; if (cls != null) foreach (var c in cls.Split(' ')) l.AddToClassList(c); parent?.Add(l); return l; }
    static Button Btn(string text, Action onClick, string cls = null, VisualElement parent = null) { var b = new Button(onClick) { text = text }; b.enableRichText = false; if (cls != null) foreach (var c in cls.Split(' ')) b.AddToClassList(c); parent?.Add(b); return b; }

    void BuildHud()
    {
        ps = ScriptableObject.CreateInstance<PanelSettings>();
        ps.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Theme");
        ps.scaleMode = PanelScaleMode.ConstantPixelSize; ps.scale = 1; ps.sortingOrder = 100;
        var go = new GameObject("UI"); go.SetActive(false); go.transform.SetParent(transform);
        doc = go.AddComponent<UIDocument>(); doc.panelSettings = ps; go.SetActive(true);
        var top = doc.rootVisualElement; top.styleSheets.Add(Resources.Load<StyleSheet>("UI/userland"));
        root = El("fill root", top); root.pickingMode = PickingMode.Ignore;

        labelsLayer = El("fill", root); labelsLayer.pickingMode = PickingMode.Ignore;
        hudLayer = El("fill", root); hudLayer.pickingMode = PickingMode.Ignore;

        // top bar: memory, where you are, menu buttons
        var bar = El("topbar", hudLayer); bar.pickingMode = PickingMode.Ignore;
        var leftCol = hudLeftCol = El("leftcol", bar); leftCol.pickingMode = PickingMode.Ignore;
        var chips = El("chips", leftCol); chips.pickingMode = PickingMode.Ignore;
        var memChip = El("chip", chips); Lbl("MEM", "bold", memChip).style.marginRight = 6; memRow = El(null, memChip); memRow.style.flexDirection = FlexDirection.Row;
        var pathChip = El("chip", chips); pathLabel = Lbl("/home/you", "mono", pathChip);
        var timerChip = El("chip", chips); timerLabel = Lbl("0:00", "mono", timerChip); timerChip.name = "timerchip";
        var btns = El("topbtns", bar);
        Btn("?", ShowHint, "btn-small", btns).tooltip = "Hint (H)";
        Btn("Book", ShowBook, "btn-small", btns).tooltip = (Quest ? "Command Book" : "Ability book") + " (B)";
        Btn("Menu", () => { if (screen == "play") ShowPause(); }, "btn-small", btns).tooltip = "Menu (Esc)";

        BuildGuide(leftCol);
        if (Quest) { qHud = Lbl("", "qhud", leftCol); qHud.pickingMode = PickingMode.Ignore; } // the goal line, in the flow under the chips so nothing slides under it
        toastWrap = El("toast", hudLayer); toastWrap.pickingMode = PickingMode.Ignore; toastLabel = Lbl("", null, toastWrap); toastWrap.AddToClassList("hidden");

        // console and prompt
        consoleEl = El("console", hudLayer);
        consoleBody = El(null, consoleEl);
        var row = El("promptrow", consoleEl); Lbl("you@userland $", "ps", row);
        prompt = new TextField { maxLength = 120 }; prompt.isDelayed = false; row.Add(prompt);
        PromptFocusable(false); // only Enter, /, the Type button or a click opens it: never the arrow keys moving focus
        prompt.RegisterCallback<PointerDownEvent>(_ => FocusPrompt(), TrickleDown.TrickleDown);
        promptHint = Lbl("E next to something builds a command · Enter types one", "prompthint", consoleEl);
        prompt.RegisterCallback<FocusInEvent>(_ => { if (Quest) { prompt.schedule.Execute(() => prompt.Blur()); promptFocused = false; return; } promptFocused = true; if (!Beginner) padMove = Vector2.zero; });
        prompt.RegisterCallback<FocusOutEvent>(_ => { promptFocused = false; PromptFocusable(false); });
        prompt.RegisterValueChangedCallback(e => { if (e.newValue == "/" && Time.frameCount <= promptFocusFrame + 4) prompt.SetValueWithoutNotify(""); }); // the / that opened the prompt
        prompt.RegisterCallback<KeyDownEvent>(OnPromptKey, TrickleDown.TrickleDown);
        if (InsideLinux && !Beginner || Quest) { row.style.display = DisplayStyle.None; promptHint.style.display = DisplayStyle.None; } // nothing to type in Inside Linux

        // touch pad
        padEl = El("pad", hudLayer); padEl.pickingMode = PickingMode.Ignore;
        var dpad = El("dpad", padEl);
        PadKey(dpad, "up", 0, Vector2.up); PadKey(dpad, "down", 1, Vector2.down); PadKey(dpad, "left", 2, Vector2.left); PadKey(dpad, "right", 3, Vector2.right);
        var ab = El("abtns", padEl); var abRow = El("row", ab);
        if (!InsideLinux) { Btn("Cmds", OpenRing, null, abRow).tooltip = "Command list"; Btn("Type", () => FocusPrompt(), null, abRow).tooltip = "Type a command"; }
        Btn("Use", Act, "act", ab).tooltip = "Use, or send TERM";

        // dialog
        dialogWrap = El("dialogwrap hidden", root);
        var d = El("dialog", dialogWrap); dialogTitle = Lbl("", "title", d); dialogBody = Lbl("", "body", d);
        var drow = El("row", d); dialogNext = Btn("Next", DialogNext, "btn-primary", drow);

        // command list (the ring)
        ringWrap = El("ringwrap hidden", root);
        var ring = El("ring", ringWrap); ringTitle = Lbl("Commands", "title", ring); ringLine = Lbl("$ ", "mono ringline", ring);
        ringSudo = Btn("sudo: off", () => { bSudo = !bSudo; DrawBuilder(); }, "btn-small", ring); ringSudo.tooltip = "Run the command as root (sudo). Some commands need it; most don't.";
        ringSub = Lbl("", "muted", ring);
        var sv = new ScrollView(); ring.Add(sv); ringGrid = El("grid", sv.contentContainer);
        Btn("Close", CloseRing, null, ring);
        ringWrap.RegisterCallback<PointerDownEvent>(e => { if (e.target == ringWrap) CloseRing(); });

        screenWrap = El("screen hidden", root);
        ApplyHudTheme(); ResizeHud(); RefreshHud();
    }

    // The fonts have no arrow triangles, so the pad's arrows are tiny drawn images.
    static Texture2D Arrow(int dir)
    {
        const int N = 32; var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float u = (x + .5f) / N, v = (y + .5f) / N; // v = 0 at the bottom
            float a = dir == 0 ? v : dir == 1 ? 1 - v : dir == 2 ? 1 - u : u, b = dir <= 1 ? u : v;
            bool on = a > .25f && a < .78f && Mathf.Abs(b - .5f) < (.78f - a) * .75f;
            t.SetPixel(x, y, on ? Color.white : new Color(1, 1, 1, 0));
        }
        t.Apply(); return t;
    }
    void PadKey(VisualElement parent, string cls, int arrow, Vector2 dir)
    {
        var b = new Button(); b.AddToClassList(cls); parent.Add(b); b.tooltip = cls; b.name = "pad-" + cls;
        var img = new VisualElement(); img.pickingMode = PickingMode.Ignore; img.style.width = 22; img.style.height = 22; img.style.backgroundImage = new StyleBackground(Arrow(arrow)); img.AddToClassList("arrow"); b.Add(img);
        b.style.alignItems = Align.Center; b.style.justifyContent = Justify.Center;
        b.RegisterCallback<PointerDownEvent>(e => { padTouches[e.pointerId] = dir; b.CapturePointer(e.pointerId); UpdatePad(); }, TrickleDown.TrickleDown);
        b.RegisterCallback<PointerUpEvent>(e => { padTouches.Remove(e.pointerId); b.ReleasePointer(e.pointerId); UpdatePad(); }, TrickleDown.TrickleDown);
        b.RegisterCallback<PointerCancelEvent>(e => { padTouches.Remove(e.pointerId); UpdatePad(); }, TrickleDown.TrickleDown);
    }
    void UpdatePad() { padMove = Vector2.zero; foreach (var v in padTouches.Values) padMove += v; padMove = Vector2.ClampMagnitude(padMove, 1); idleT = 0; }

    void OnPromptKey(KeyDownEvent e)
    {
        if (e.character == '\n' || e.character == '\r') { e.StopImmediatePropagation(); return; } // one-line prompt: a newline must never reach the field (it swallows the next key)
        if ((e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) && Time.frameCount == promptFocusFrame) { e.StopImmediatePropagation(); return; } // the Enter that opened the prompt (it opens on release, so only that frame; on a slow machine a quick typist's next Enter must still run)
        if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)
        {
            if (Beginner) { var bt = prompt.value; prompt.SetValueWithoutNotify(""); if (bt.Trim() == "") { if (coachSee) CoachNext(); else { prompt.Blur(); promptFocused = false; promptCloseFrame = Time.frameCount; } } else { PwdBefore = Pwd; int e0 = errs; RunCommand(bt, false); CoachAfter(bt, e0); } e.StopImmediatePropagation(); return; }
            var text = prompt.value; prompt.SetValueWithoutNotify(""); prompt.Blur(); promptFocused = false; promptCloseFrame = Time.frameCount; promptArmed = false;
            RunCommand(text, false); e.StopImmediatePropagation(); return;
        }
        if (e.keyCode == KeyCode.Tab) { prompt.SetValueWithoutNotify(Complete(prompt.value)); prompt.schedule.Execute(() => { PromptFocusable(true); prompt.Focus(); promptFocused = true; prompt.SelectRange(prompt.value.Length, prompt.value.Length); }); e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.Escape) { prompt.Blur(); promptFocused = false; promptCloseFrame = Time.frameCount; promptArmed = false; e.StopImmediatePropagation(); return; }
        if (e.keyCode == KeyCode.UpArrow && history.Count > 0) { histPos = Mathf.Max(0, histPos - 1); prompt.SetValueWithoutNotify(history[histPos]); e.StopImmediatePropagation(); }
        if (e.keyCode == KeyCode.DownArrow && history.Count > 0) { histPos = Mathf.Min(history.Count, histPos + 1); prompt.SetValueWithoutNotify(histPos < history.Count ? history[histPos] : ""); e.StopImmediatePropagation(); }
        idleT = 0;
    }

    int promptFocusFrame = -10; int promptCloseFrame = -10; bool promptArmed;
    // a TextField hands focus to its inner text input, so both must be switched
    void PromptFocusable(bool on) { prompt.focusable = on; foreach (var e in prompt.Query<VisualElement>().ToList()) if (e != prompt && e.focusable != on && (e is TextElement || e.GetType().Name.Contains("TextInput"))) e.focusable = on; }
    public void FocusPrompt() { if (screen != "play") return; promptFocusFrame = Time.frameCount; PromptFocusable(true); prompt.Focus(); promptFocused = !Beginner || PromptHasFocus(); }
    // where the keyboard really goes: the prompt or its inner text input
    bool PromptHasFocus() { var f = root?.panel?.focusController?.focusedElement as VisualElement; return f != null && (f == prompt || prompt.Contains(f)); }

    // ---------- every frame ----------
    void UpdateHud(float dt)
    {
        if (lastScreen.x != Screen.width || lastScreen.y != Screen.height) { lastScreen = new Vector2Int(Screen.width, Screen.height); ResizeHud(); }
        if (Time.time > toastUntil) toastWrap.AddToClassList("hidden");
        var tc = timerLabel.parent; tc.style.display = booth && screen != "booth-attract" ? DisplayStyle.Flex : DisplayStyle.None;
        if (booth) { int s = (int)boothT; timerLabel.text = (s / 60) + ":" + (s % 60).ToString("00"); }
        pathLabel.text = Pwd;
        UpdateLabels(); UpdateGuide();
        { bool un = false; foreach (var t in things) if (t.lit && Time.time > t.litUntil) { t.lit = false; un = true; } if (un) RefreshThings(); }
        if (shake > 0) { shake -= dt; var p = cam.transform.position; cam.transform.position = p + (Vector3)(UnityEngine.Random.insideUnitCircle * .08f); }
    }

    void ResizeHud()
    {
        float dpr = Platform.Dpr; var css = Platform.CssSize; if (css.x <= 0) css = new Vector2(Screen.width / dpr, Screen.height / dpr);
        float cssMin = Mathf.Min(css.x, css.y);
        panelScale = dpr * Mathf.Clamp(cssMin / 720f, 1f, 2f);
        ps.scale = panelScale;
        float pw = Screen.width / panelScale, ph = Screen.height / panelScale;
        root.EnableInClassList("phone", pw < 640);
        root.EnableInClassList("portrait", ph > pw);
        root.EnableInClassList("landscape", pw >= ph);
        root.EnableInClassList("short", ph < 520);
        RefreshHud();
    }

    public void ApplyHudTheme() { root.EnableInClassList("light", cfg.theme == "light"); }

    public void RefreshHud()
    {
        if (root == null) return;
        memRow.Clear(); for (int i = 0; i < S.maxMem; i++) El(i < S.mem ? "pip" : "pip empty", memRow);
        bool inPlay = screen is "play" or "dialog" or "ring";
        hudLayer.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None;
        labelsLayer.style.display = inPlay ? DisplayStyle.Flex : DisplayStyle.None;
        padVisible = inPlay && (cfg.pad == "on" || cfg.pad == "auto" && Platform.HasTouch);
        padEl.style.display = padVisible ? DisplayStyle.Flex : DisplayStyle.None;
        root.EnableInClassList("withpad", padVisible);
        promptHint.text = padVisible ? "Tap something, or Cmds, to build a command" : promptFocused ? "Type a command · Tab completes · Esc to walk again" : "E next to something builds a command · Enter types one";
        promptHint.style.display = S.learned.Count < 3 || padVisible ? DisplayStyle.Flex : DisplayStyle.None;
        if (Beginner) { promptHint.text = Quest ? "Arrows walk  ·  walk into things (or E) to use them  ·  B: Command Book  ·  ?: where next" : "Enter: open the terminal and run a command  ·  Esc: back to walking  ·  Up arrow: your last command"; promptHint.style.display = DisplayStyle.Flex; }
        RedrawConsole();
    }

    // ---------- console ----------
    public void Say(string text, string cls)
    {
        qCap?.AddRange(Content.Clean(text).Split('\n')); // what a command printed, for the pop-up terminal
        if (capture != null && cls != "err" && cls != "cmd") { foreach (var l in Content.Clean(text).Split('\n')) capture.Add(l); return; }
        foreach (var l in Content.Clean(text).Split('\n')) consoleLines.Add((l, cls));
        while (consoleLines.Count > 40) consoleLines.RemoveAt(0);
        RedrawConsole();
    }
    void RedrawConsole()
    {
        if (consoleBody == null) return;
        consoleBody.Clear(); int show = Beginner ? (root.ClassListContains("short") ? 4 : root.ClassListContains("phone") ? 6 : 9) : root.ClassListContains("short") ? 3 : root.ClassListContains("phone") ? 4 : 5;
        var last = consoleLines.Skip(Mathf.Max(0, consoleLines.Count - show)).ToList();
        for (int i = 0; i < last.Count; i++) { var l = Lbl(last[i].text, "line " + last[i].cls, consoleBody); if (i < last.Count - 2) l.AddToClassList("old"); }
        if (last.Count == 0 && Beginner && !Quest) Lbl("This is the terminal. Press Enter to type here.", "line", consoleBody);
        else if (last.Count == 0) Lbl("Welcome. Walk with the arrows, WASD, the pad or a gamepad.", "line", consoleBody);
    }

    public void Toast(string s) { toastLabel.text = s; toastWrap.RemoveFromClassList("hidden"); toastUntil = Time.time + 2.6f; }

    // ---------- world labels: PIDs over processes, names after ls or when close ----------
    void UpdateLabels()
    {
        labelTexts.Clear(); int n = 0; var panel = root.panel; if (panel == null || screen == "title") { foreach (var l in labelPool) l.style.display = DisplayStyle.None; return; }
        // labels never sit on each other or under the HUD: each one moves up or down a line to a free spot, or hides
        var taken = new List<Rect>(); var full = root.worldBound;
        foreach (var e in hudLayer.Query<VisualElement>().ToList())
        {
            if (e == hudLayer) continue; var wb = e.worldBound; if (float.IsNaN(wb.x) || wb.width < 2 || wb.height < 2 || wb.width * wb.height > 0.5f * full.width * full.height) continue;
            bool shown = true; for (var p = e; p != null && shown; p = p.parent) shown = p.resolvedStyle.display != DisplayStyle.None && p.resolvedStyle.visibility != Visibility.Hidden && p.resolvedStyle.opacity > 0.05f;
            if (shown && (e.resolvedStyle.backgroundColor.a > 0.3f || e is Button)) taken.Add(wb);
        }
        void Place(Vector3 world, string text, string cls)
        {
            var sp = cam.WorldToScreenPoint(world); if (sp.z < 0) return;
            var pp = RuntimePanelUtils.ScreenToPanel(panel, new Vector2(sp.x, Screen.height - sp.y));
            var size = root.worldBound;
            if (pp.x < -40 || pp.y < -20 || pp.x > size.width + 40 || pp.y > size.height + 20) return;
            if (n >= labelPool.Count) { var nl = Lbl("", "wlabel", labelsLayer); nl.pickingMode = PickingMode.Ignore; labelPool.Add(nl); }
            var lb = labelPool[n++]; lb.text = text; lb.style.display = DisplayStyle.Flex;
            lb.EnableInClassList("pid", cls == "pid"); lb.EnableInClassList("lit", cls == "lit"); lb.EnableInClassList("use", cls == "use");
            float w = Mathf.Max(lb.resolvedStyle.width, text.Length * 8f + 14), h = Mathf.Max(lb.resolvedStyle.height, 20f);
            float x = Mathf.Clamp(pp.x - w / 2, 2, size.width - w - 2), y0 = Mathf.Clamp(pp.y - 22, 2, size.height - 24);
            Rect spot = default; bool found = false;
            foreach (var dy in new[] { 0f, -h - 2, h + 2, -2 * h - 4 })
            {
                var r = new Rect(full.x + x, full.y + y0 + dy, w, h); if (r.yMin < full.yMin || r.yMax > full.yMax) continue;
                if (!taken.Any(t => t.Overlaps(r))) { spot = r; found = true; break; }
            }
            if (!found) { lb.style.display = DisplayStyle.None; n--; return; }
            taken.Add(spot); lb.style.left = spot.x - full.x; lb.style.top = spot.y - full.y;
            labelTexts.Add(text);
        }
        foreach (var m in mobs) if (!m.hidden && Vector2.Distance(m.pos, hero) < 12) Place(W3(m.pos + new Vector2(0, .25f), m.kind == "fork" && m.parent ? 1.45f : 1.1f), m.label != null ? m.label + " · " + m.pid : m.kind == "fork" ? "PID " + m.pid + " · PPID " + m.ppid : m.pid, "pid");
        bool showAll = Time.time < labelsUntil;
        var near = screen == "play" ? NearUsable() : null; // what E would use now: labelled "E · name"
        foreach (var t in near != null ? things.OrderBy(x => x == near ? 0 : 1) : things.AsEnumerable())
        {
            if (t.hidden || t.kind is "item" or "mem" or "scroll" or "exit") continue;
            if (!(showAll && InZone(t.t, zone) || t == near || t.lit)) continue;
            string text = QKinds.Contains(t.kind) ? QLabel(t) : t.kind == "chest" ? (Has(t.name) ? "(empty)" : "package") : t.kind == "npc" ? (t.name == "manifest" ? "Manifest" : "cron") : t.kind == "hydra" ? (Flag("hydra-gone") ? "" : "orphaned libraries") : t.kind == "hatch" ? "hatch" : t.kind == "plate" ? "port 9090" : t.name;
            if (t == near) text = "E · " + (text == "" ? "use" : text);
            Place(W3(TileCenter(t.t), t.kind == "hydra" ? 1.9f : t.kind is "plate" or "hatch" ? .55f : 1.2f), text, t == near ? "use" : t.lit ? "lit" : "");
        }
        if (mapName == "vault" && bossGo && Vector2.Distance(bossPos, hero) < 12) Place(W3(bossPos + new Vector2(0, 1.1f), 3.0f), "hungd.service · " + UnitState("hungd.service"), Flag("boss") ? "" : "pid");
        if (mapName == "vault" && !Quest) foreach (var (ch, unit, x, y) in new[] { ('A', "hall.service", 20, 32), ('C', "bridge.service", 30, 18), ('D', "lamp.service", 20, 13) })
                if (Vector2.Distance(new Vector2(x, -y), hero) < 3.2f) Place(W3(new Vector2(x, -y - .5f), 1.5f), unit + " · " + UnitState(unit), "");
        if (mapName == "vault" && Flag("inc1") && Vector2.Distance(new Vector2(10, -2), hero) < 8) Place(W3(new Vector2(10.5f, -2.5f), 1.2f), "exit.service · " + UnitState("exit.service"), Flag("inc1-fixed") ? "" : "pid");
        if (mapName == "bazaar" && Flag("inc2") && Vector2.Distance(new Vector2(8, -31), hero) < 8) Place(W3(new Vector2(8.5f, -31.5f), 1.6f), "lantern.service · " + UnitState("lantern.service"), Flag("inc2-fixed") ? "" : "pid");
        for (int i = n; i < labelPool.Count; i++) labelPool[i].style.display = DisplayStyle.None;
    }

    // ---------- dialog ----------
    public void Dialog(string title, string body, bool mono = false, Action done = null)
    {
        dialogQueue.Enqueue((title, Content.Clean(body), mono)); if (done != null) dialogDone += done;
        if (screen != "dialog") ShowNextDialog();
    }
    public void DialogLines(string title, string[] lines, Action done = null)
    {
        for (int i = 0; i < lines.Length; i++) dialogQueue.Enqueue((title, Content.Clean(lines[i]), false));
        if (done != null) dialogDone += done;
        if (screen != "dialog") ShowNextDialog();
    }
    void ShowNextDialog()
    {
        if (dialogQueue.Count == 0) return;
        var (t, b, mono) = dialogQueue.Dequeue();
        if (screen == "play" || screen == "ring") { CloseRingQuiet(); screen = "dialog"; }
        prompt.Blur(); promptFocused = false; walkPath = null; walking = false;
        dialogTitle.text = t; dialogBody.text = b; dialogBody.EnableInClassList("mono", mono); dialogTitleText = t; dialogBodyText = b;
        dialogNext.text = dialogQueue.Count > 0 ? "Next" : "OK";
        dialogWrap.RemoveFromClassList("hidden"); RefreshHud();
        dialogNext.schedule.Execute(() => dialogNext.Focus()).ExecuteLater(50);
    }
    public void DialogNext()
    {
        if (screen != "dialog") return;
        if (dialogQueue.Count > 0) { ShowNextDialog(); return; }
        DropFocus(); dialogWrap.AddToClassList("hidden"); dialogTitleText = dialogBodyText = ""; screen = "play"; RefreshHud();
        var d = dialogDone; dialogDone = null; d?.Invoke();
    }

    // ---------- command list ----------
    // The command builder: you never have to type. E next to something (or tapping it), Q, Space or the Cmds button opens
    // it. Pick the command, then its form, then what it acts on; sudo is a switch, so running as root is your call too.
    // The command line builds up at the top as you choose, and runs when the last piece is picked. Typing still works.
    Label ringTitle, ringSub, ringLine; Button ringSudo;
    string bVerb, bForm, bTarget; bool bSudo, bReady;
    public void OpenRing() => OpenBuilder(null, null, null);
    public void OpenRing(string form) => OpenBuilder(form?.Split(' ')[0], form, null); // "kill PID": X on a gamepad
    public void OpenBuilder(string verb, string form, string target)
    {
        if (screen != "play" && screen != "ring") return;
        if (screen == "play") { bSudo = false; bReady = false; bTarget = target; synth.Play("blip"); }
        bVerb = verb; bForm = form; DrawBuilder();
        screen = "ring"; ringWrap.RemoveFromClassList("hidden"); RefreshHud();
    }
    // "Show me" in the Goal box (first time only): the builder with the whole command already chosen, and a Run button.
    public void ShowMeBuilder(string cmd)
    {
        if (screen != "play") return;
        bool sudo = cmd.StartsWith("sudo "); var bare = sudo ? cmd.Substring(5) : cmd;
        foreach (var (verb, forms) in Content.Builder)
            foreach (var f in forms)
            {
                var ph = PlaceholderIn(f); string value = null;
                if (ph == null) { if (f != bare) continue; }
                else
                {
                    int k = f.IndexOf(ph); string pre = f.Substring(0, k), suf = f.Substring(k + ph.Length);
                    if (!bare.StartsWith(pre) || !bare.EndsWith(suf) || bare.Length <= pre.Length + suf.Length) continue;
                    value = bare.Substring(k, bare.Length - pre.Length - suf.Length); if (value.Contains(' ')) continue;
                }
                bSudo = sudo; bVerb = verb; bForm = f; bTarget = value; bReady = true;
                DrawBuilder(); screen = "ring"; ringWrap.RemoveFromClassList("hidden"); RefreshHud(); return;
            }
        FillPrompt(cmd); // a command the builder has no form for: put it in the prompt
    }
    string Assemble()
    {
        var line = bForm ?? (bVerb ?? "");
        if (bForm != null && PlaceholderIn(bForm) != null && bTarget != null && (bReady || Candidates(bForm).Contains(bTarget))) line = Fill(bForm, bTarget);
        return (bSudo ? "sudo " : "") + line;
    }
    void DrawBuilder()
    {
        ringGrid.Clear(); var items = new List<string>();
        ringLine.text = "$ " + Assemble() + (bReady ? "" : " ▌");
        ringSudo.text = bSudo ? "sudo: on (run as root)" : "sudo: off";
        ringSudo.EnableInClassList("btn-primary", bSudo);
        if (bReady)
        {
            ringTitle.text = "Run this command?"; ringSub.text = "Each part was chosen for you this once. Next time you choose.";
            Btn("Run", () => RunCommand(Assemble(), false), "btn-primary", ringGrid); items.Add("Run");
        }
        else if (bVerb == null)
        {
            ringTitle.text = bTarget != null ? "Run a command on " + bTarget : "Build a command";
            ringSub.text = "1. Which command?";
            foreach (var (verb, forms) in Content.Builder)
                if (Has(Content.BuilderAbility(verb)) || verb == "pwd") { var v = verb; items.Add(v); Btn(v, () => { bVerb = v; var fs = Forms(v); bForm = fs.Length == 1 ? fs[0] : null; Step(); }, "mono", ringGrid); }
        }
        else if (bForm == null)
        {
            ringTitle.text = bVerb; ringSub.text = "2. Which form?";
            foreach (var f in Forms(bVerb)) { var ff = f; items.Add(ff); Btn(ff, () => { bForm = ff; Step(); }, "mono", ringGrid); }
        }
        else
        {
            var ph = PlaceholderIn(bForm); var cands = Candidates(bForm);
            if (bTarget != null && cands.Contains(bTarget)) { cands.Remove(bTarget); cands.Insert(0, bTarget); }
            ringTitle.text = bForm; ringSub.text = cands.Count == 0 ? "Nothing here fits " + ph + ". Go back and pick another form." : "3. Which " + ph + "?";
            foreach (var v in cands) { var vv = v; items.Add(vv); Btn(vv, () => { var nf = Fill(bForm, vv); if (PlaceholderIn(nf) != null) { bForm = nf; DrawBuilder(); } else RunCommand((bSudo ? "sudo " : "") + nf, false); }, vv == bTarget ? "mono btn-primary" : "mono", ringGrid); }
        }
        if (bVerb != null || bReady) Btn("Back", () => { if (bReady) { bReady = false; bForm = null; bVerb = null; } else if (bForm != null && Forms(bVerb).Length > 1) bForm = null; else { bForm = null; bVerb = null; } DrawBuilder(); }, null, ringGrid);
        ringItems = items;
        ringGrid.schedule.Execute(() => { if (ringGrid.childCount > 0) ringGrid[0].Focus(); }).ExecuteLater(30);
    }
    static string[] Forms(string verb) => Content.Builder.FirstOrDefault(b => b.verb == verb).forms ?? new[] { verb };
    // a form with nothing left to choose runs at once
    void Step() { if (bForm != null && PlaceholderIn(bForm) == null) { RunCommand((bSudo ? "sudo " : "") + bForm, false); return; } DrawBuilder(); }
    public void CloseRing() { CloseRingQuiet(); if (screen == "ring") screen = "play"; RefreshHud(); }
    void CloseRingQuiet() { ringWrap.AddToClassList("hidden"); if (screen == "ring") screen = "play"; }

    // ---------- full screens ----------
    VisualElement Card(string screenName, bool scroll = true)
    {
        screenBefore = screen is "play" or "dialog" or "ring" or "title" or "menu" or "booth-attract" ? (screen == "dialog" || screen == "ring" ? "play" : screen) : screenBefore;
        screen = screenName; prompt.Blur(); promptFocused = false;
        screenWrap.Clear(); screenWrap.RemoveFromClassList("hidden");
        var card = El("card", screenWrap);
        RefreshHud(); // music keeps playing on menus, so turning it on in Settings is heard at once
        if (!scroll) return card;
        var sv = new ScrollView(ScrollViewMode.Vertical); card.Add(sv);
        // Keep the card's last row of buttons (Back, OK, Resume...) out of the scroll area, pinned at the bottom, so it
        // is on screen however short the window and however long the card.
        card.schedule.Execute(() => { var c = sv.contentContainer; if (c.childCount > 0 && c[c.childCount - 1].ClassListContains("btns")) { var row = c[c.childCount - 1]; row.AddToClassList("foot"); card.Add(row); } });
        return sv.contentContainer;
    }
    public void ResetOverlays() { dialogQueue.Clear(); dialogDone = null; dialogWrap.AddToClassList("hidden"); ringWrap.AddToClassList("hidden"); dialogTitleText = dialogBodyText = ""; prompt.Blur(); promptFocused = false; padTouches.Clear(); padMove = Vector2.zero; }
    // A card that closes while one of its buttons holds keyboard focus leaves focus on a button that is gone, and the
    // keys typed next go nowhere: let go of it first.
    void DropFocus() { var f = root?.panel?.focusController?.focusedElement as VisualElement; if (f != null && f != prompt && !prompt.Contains(f)) f.Blur(); }
    public void HideScreens() { DropFocus(); screenWrap.AddToClassList("hidden"); screenWrap.Clear(); synth.Pause(false); RefreshHud(); }
    void FocusFirst() { screenWrap.schedule.Execute(() => { var b = screenWrap.Q<Button>(); b?.Focus(); }).ExecuteLater(40); }

    public void Back()
    {
        switch (screen)
        {
            case "ring": CloseRing(); break;
            case "dialog": DialogNext(); break;
            case "play": ShowPause(); break;
            case "menu": Resume(); break;
            case "book": case "hint": case "settings": case "help":
                if (screenBefore == "menu") ShowPause(); else if (screenBefore == "title") ShowTitle(); else if (screenBefore == "booth-attract") ShowBoothAttract(); else Resume(); break;
            case "staff": case "pin": if (booth) ShowBoothAttract(); else ShowTitle(); break;
            case "done": Resume(); break;
            case "check": checkNow = null; checkMissKey = null; Resume(); break;
            case "recap": if (S.mem > 0 && screenBefore != "menu") Resume(); else ShowTitle(); break;
            case "confirm": ShowTitle(); break;
            case "booth-end": case "booth-thanks": ShowBoothAttract(); break;
        }
    }
    void Resume() { screen = "play"; HideScreens(); }

    public void ShowTitle()
    {
        ResetOverlays(); screen = "title"; titleQuiet = 0; var c = Card("title");
        Lbl("Userland", "h1", c);
        Lbl(Content.LearnTitle[0], "p learn", c); Lbl((InsideLinux ? "An adventure inside a Linux system. " : "An adventure inside a Linux system, where real commands are your tools. ") + Content.LearnTitle[1], "small", c);
        Lbl("Save slots", "h3", c);
        for (int i = 1; i <= 3; i++)
        {
            int n = i; var d = ReadSlot(n); var row = El("kv", c); row.AddToClassList("slotrow");
            if (d == null) { Lbl($"Slot {n} · empty", null, row); Btn("New game", () => NewGame(n), "btn-primary", row); }
            else
            {
                Lbl($"Slot {n} · {d.learned.Count} commands · {(int)(d.seconds / 60)} min · {d.saved}", null, row);
                var bb = El("slotbtns", row); bb.style.flexDirection = FlexDirection.Row;
                Btn("Continue", () => Continue(n), "btn-primary", bb);
                Btn("Start over", () => ConfirmStartOver(n), null, bb);
            }
        }
        var btns = El("btns", c);
        Btn("How to play", ShowHelp, null, btns); Btn(Quest ? "Command Book" : "Ability book", ShowBook, null, btns); Btn("Settings", ShowSettings, null, btns);
        Lbl($"v{Content.Version} · works offline · L light or dark · M pause motion · Built with Unity · every fact checked against the man pages and the RHEL 10 docs", "small", c);
        synth.Music("home"); FocusFirst();
    }
    void ConfirmStartOver(int n)
    {
        var c = Card("confirm"); Lbl("Start over?", "h2", c); Lbl($"Slot {n} will be cleared. This can't be undone.", "p", c);
        var b = El("btns", c); Btn("Yes, start over", () => { Platform.Del(SlotKey(n)); NewGame(n); }, "btn-primary", b); Btn("Keep it", ShowTitle, null, b); FocusFirst();
    }

    public void ShowPause()
    {
        // From play, or coming back from a screen the menu opened (settings, book, hint, how to play).
        if (screen == "play") SaveGame(); else if (screen is not ("settings" or "book" or "hint" or "help" or "menu")) return;
        var c = Card("menu"); Lbl("Paused", "h2", c); Lbl("You are in " + Pwd + ".", "p", c);
        var b = El("btns stack", c); b.style.flexDirection = FlexDirection.Column;
        Btn("Resume", Resume, "btn-primary", b); Btn("Hint: where next?", ShowHint, null, b); Btn(Quest ? "Command Book" : "Ability book", ShowBook, null, b);
        Btn("Settings", ShowSettings, null, b); Btn("How to play", ShowHelp, null, b);
        if (!booth) Btn("Save and go to the title screen", () => { SaveGame(); ShowRecap("quit"); }, null, b);
        FocusFirst();
    }

    public void ShowSettings()
    {
        var c = Card("settings"); Lbl("Settings", "h2", c);
        void Row(string label, string value, Action next) { var r = El("kv", c); Lbl(label, null, r); Btn(value, () => { next(); ShowSettings(); }, null, r); }
        if (!Quest) Row("Difficulty", cfg.difficulty == "expert" ? "Expert" : "Easy", () => { cfg.difficulty = cfg.difficulty == "expert" ? "easy" : "expert"; });
        Row("Theme (L)", cfg.theme == "light" ? "Light" : "Dark", () => { cfg.theme = cfg.theme == "light" ? "dark" : "light"; ApplyTheme(); });
        Row("Motion (M)", cfg.motion ? "On" : "Paused", () => { cfg.motion = !cfg.motion; cfg.motionSet = true; });
        Row("Music", cfg.music ? "On" : "Off", () => { cfg.music = !cfg.music; synth.SetMusic(cfg.music); });
        Row("Sound effects", cfg.sfx ? "On" : "Off", () => { cfg.sfx = !cfg.sfx; synth.sfxOn = cfg.sfx; });
        Row("On-screen pad", cfg.pad == "auto" ? "Auto (touch screens)" : cfg.pad == "on" ? "Always" : "Off", () => { cfg.pad = cfg.pad == "auto" ? "on" : cfg.pad == "on" ? "off" : "auto"; });
        SaveSettings();
        if (!Quest) Lbl(InsideLinux ? "Easy: the Goal box says what to do and a yellow marker points the way. Expert: only the goal, no marker." : "Easy: the Goal box shows a command the first time you need it, then only its form; a yellow arrow points the way; runaways can't hurt you. Expert: only the goal, and runaways cost memory.", "small", c);
        Lbl("Pause motion stops the water, the bobbing and the camera glide. The game respects your system's reduced-motion setting.", "small", c);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }

    public void ShowHelp()
    {
        var c = Card("help"); Lbl("How to play", "h2", c);
        if (Quest)
        {
            Lbl("Your mission: the owner of this computer has vanished and locked their last file in a vault. Get into the vault. On the way you'll learn Linux from the very first command.", "p", c);
            Lbl("Walk", "h3", c); Lbl("Arrow keys or WASD, the on-screen pad, a gamepad, or click a spot. Walk into things, or press E or Enter next to them, to use them.", "p", c);
            Lbl("Learn at shrines", "h3", c); Lbl("Glowing shrines teach one command each. Type it once and it goes into your Command Book (B). Shrines are the only place the game shows a command.", "p", c);
            Lbl("Answer what's in your way", "h3", c); Lbl("Things in your way ask a question, not a command: a lost ghost asks where you are. A small terminal opens; type the command that answers and press Enter. A wrong command explains what it does instead. Esc leaves.", "p", c);
            Lbl("Ten areas", "h3", c); Lbl("Each area has its shrines, the things in its way, a gate that opens to a command once every seal is broken, and a boss that asks three questions. The area card's button takes you on to the next area; so does Go in the Command Book. The top line always says what to do next, and the ? button says where.", "p", c);
            Lbl("Long pages", "h3", c); Lbl("less, man and top show a page at a time inside the box: Space for the next page, b to go back, q to quit (or the buttons).", "p", c);
            Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst(); return;
        }
        if (Beginner)
        {
            Lbl("Your mission: the owner of this computer has vanished, and you're taking it over. On the way you'll learn Linux from the very first command.", "p", c);
            Lbl("Walk and type", "h3", c); Lbl("Walk with the arrow keys or WASD, the on-screen pad, a gamepad, or by clicking a spot. Press Enter to open the terminal at the bottom and type a command; press Esc to go back to walking.", "p", c);
            Lbl("How each lesson works", "h3", c); Lbl("The card at the top says what to do: walk to the yellow marker, or press Enter and type the command it shows (or tap Type it for me). The card then explains what happened. Press Enter, or Next, to go on.", "p", c);
            Lbl("Challenges", "h3", c); Lbl("After a few commands, a challenge asks for a result without showing the command. Stuck? Tap Hint once for a clue, twice for the answer. An answer you needed comes back later as a question.", "p", c);
            Lbl("Folders are places", "h3", c); Lbl("Every place in the world is a folder. Walking into one is the same as cd: the top bar shows where you are. cd moves you without walking.", "p", c);
            Lbl("Keys", "h3", c); Lbl("Arrows or WASD walk · Enter opens the terminal, then runs a command · in the terminal, Up arrow brings back your last command and Tab completes a name · Esc goes back to walking, and Esc while walking opens the menu. The ? and Book buttons give a hint and the commands you've learned.", "p", c);
            Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst(); return;
        }
        if (InsideLinux)
        {
            Lbl("You are a new process: a program that just started on a Linux computer. The computer is drawn as a map, and every folder is a place.", "p", c);
            Lbl("What you'll learn", "h3", c); foreach (var l in Content.LearnTitle) Lbl(l, "p", c);
            Lbl("Move", "h3", c); Lbl("Arrow keys or WASD: one press, one step (hold to keep walking) · tap where you want to go · the on-screen pad · a gamepad's stick or d-pad.", "p", c);
            Lbl("Use things", "h3", c); Lbl("Walk up to something: its label shows E. Press E, A or Space, or tap it. A file shows its lock plate: pick a lock or an answer.", "p", c);
            Lbl("Mistakes", "h3", c); Lbl("A wrong lock says why, right on the plate. Later, the same idea comes back as a question.", "p", c);
            Lbl("Stuck?", "h3", c); Lbl("H gives a hint: a question, then a nudge, then the answer. B lists what you've learned.", "p", c);
            Lbl("Other keys", "h3", c); Lbl("L light or dark · M pause motion · Esc menu.", "p", c);
            Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst(); return;
        }
        Lbl("You are a new process: a program that just started on a Linux computer. The computer is drawn as a map, and every folder is a place. Every command you find is a tool that opens a new part of the map.", "p", c);
        Lbl("What you'll learn", "h3", c); foreach (var l in Content.LearnTitle) Lbl(l, "p", c);
        Lbl("Your goal", "h3", c); Lbl("Find nine commands, reach the Unit Vault and get the stuck service hungd running again, then fix the next failure on your own. The Goal box at the top says what to do next. On Easy it shows the whole command the first time you need it, then only its form, and a yellow arrow points the way. At the end of each region an incident gives no steps at all.", "p", c);
        Lbl("Move", "h3", c); Lbl("Arrow keys or WASD: one press, one step (hold to keep walking) · click or tap where you want to go · the on-screen pad · a gamepad's stick or d-pad.", "p", c);
        Lbl("Use things and run commands", "h3", c); Lbl("Stand next to something: its label shows E. Press E (or A, or tap it). A package opens; for a file, a card asks which command to run on it. You build every command from choices: first the command, then its form, then what it acts on. The command line builds up at the top of the card. sudo is a switch on the card: some commands need root, most don't.", "p", c);
        Lbl("Anywhere", "h3", c); Lbl("E with nothing next to you, Q, or the Cmds button opens the same card. Space (or X on a gamepad) starts it with kill. Clicking a process starts a kill with its PID offered first.", "p", c);
        Lbl("Typing (optional)", "h3", c); Lbl("If you like a keyboard: Enter opens a prompt. Tab completes, Up repeats, Esc goes back to walking. One pipe into grep works: ls | grep lamp.", "p", c);
        Lbl("Mistakes", "h3", c); Lbl("A mistake stops the game and says why. Later, the same idea comes back as a question. Every end card lists what you missed and the right way.", "p", c);
        Lbl("Stuck?", "h3", c); Lbl("On Easy, the first time you need a command, \"Show me\" opens the card with it chosen for you. H gives a hint: a question, then a nudge, then the answer, or only the form once you've used it.", "p", c);
        Lbl("Other keys", "h3", c); Lbl("B ability book · L light or dark · M pause motion · Esc menu.", "p", c);
        Lbl("Gamepad", "h3", c); Lbl("Stick or d-pad moves · A uses · X builds a kill · Y opens the command card · Start opens the menu.", "p", c);
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }

    public void ShowBook()
    {
        if (screen == "dialog") return;
        if (Beginner) { if (Quest) ShowQBook(); else ShowBBook(); return; }
        if (InsideLinux) { ShowA1Book(); return; }
        var c = Card("book"); Lbl("Ability book", "h2", c); Lbl($"{S.learned.Count} of {Content.Abilities.Length} commands found.", "small", c);
        foreach (var a in Content.Abilities)
        {
            bool got = Has(a.id); var e = El(got ? "book" : "book locked", c);
            Lbl(got ? a.name : "???", "name", e);
            if (got) { Lbl(a.syntax, "syn", e); Lbl(a.what, "p", e); Lbl("Source: " + a.doc + " · " + a.docUrl, "small", e); }
            else Lbl("Not found yet. Keep exploring.", "small", e);
        }
        Btn("Back", Back, "btn-primary", El("btns", c)); FocusFirst();
    }

    int hintStep;
    public void ShowHint()
    {
        if (screen == "dialog" || screen == "title") return;
        if (screen != "hint") hintStep = 0;
        var h = NextHint(); var g = CurrentGoal(); var c = Card("hint"); Lbl("Where next?", "h2", c);
        string answer = h.answer;
        if (Beginner && answer == null) answer = "Type what the card says.";
        if (answer == null && InsideLinux) answer = "No answer in an incident. Your book (B) has everything you've learned.";
        if (answer == null) answer = "No answer in an incident. Your ability book (B) has every form you know.";
        else if (g.cmd != null && !ShowsCmd(g) && Content.Patterns.TryGetValue(g.use ?? "", out var pat)) answer = "You've done this before. The form is  " + pat + "  (B, your ability book, has every form).";
        Lbl(h.q, "p", c);
        if (hintStep >= 1) Lbl("Nudge: " + h.nudge, "p", c);
        if (hintStep >= 2) Lbl("Answer: " + answer, "p mono", c);
        var b = El("btns", c);
        if (hintStep < 2) Btn(hintStep == 0 ? "Give me a nudge" : "Show the answer", () => { hintStep++; ShowHint(); }, null, b);
        Btn("Back", Back, "btn-primary", b); FocusFirst();
    }

    VisualElement QrImage(string url, float size)
    {
        var m = Qr.Encode(url); var box = El("qrbox"); if (m == null) return box;
        int n = m.GetLength(0); var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int r = 0; r < n; r++) for (int c = 0; c < n; c++) tex.SetPixel(c, n - 1 - r, m[r, c] ? Color.black : Color.white);
        tex.Apply(); var img = new VisualElement(); img.style.width = size; img.style.height = size; img.style.backgroundImage = new StyleBackground(tex); box.Add(img);
        return box;
    }

    void Facts(VisualElement c, (string text, string url)[] list = null)
    {
        list ??= Content.Debrief; bool bazaar = list == Content.Debrief2, a1 = list == Content.DebriefA1;
        Lbl("What you used", "h3", c);
        foreach (var (t, url) in list) { var f = El("fact", c); Lbl("• " + t, "p", f); }
        var link = bazaar ? list[1].url : a1 ? list[0].url : list[2].url;
        var qr = El("qrrow", c); qr.Add(QrImage(link, 132));
        var tx = El("qrtext", qr); Lbl(a1 ? "Scan for how Linux decides which row of the plate counts (path_resolution), or look up man chmod." : bazaar ? "Scan for the RHEL 10 guide to undoing DNF transactions, or look up the man pages: man rpm, man dnf." : "Scan for the RHEL 10 guide to systemctl, or look up the man pages: man ls, man kill.", "small", tx); Lbl(link, "small", tx);
    }

    void ShowRegionDone()
    {
        if (Beginner) { if (Quest) ShowAreaDone(); else if (CurLevel != null) ShowLevelDone(CurLevel); return; }
        if (InsideLinux) { A1Done(); return; }
        bool bazaar = Flag("hydra-gone") && mapName == "bazaar" || Flag("inc2-fixed");
        var c = Card("done"); int m = (int)(S.seconds / 60);
        if (bazaar)
        {
            Lbl("The Bazaar is clean", "h2", c);
            Lbl($"You found {S.learned.Count} commands in {m} min. You asked the RPM database, installed what you needed, undid what you didn't, autoremoved the orphans and fixed lantern.service on your own.", "p", c);
        }
        else
        {
            Lbl("The Unit Vault runs again", "h2", c);
            Lbl($"You found {S.learned.Count} commands in {m} min. hungd is active (running), and you fixed exit.service with no steps to follow.", "p", c);
        }
        var check = Content.Checks[bazaar ? "history" : "status"];
        if (!Flag("asked:" + check.id)) { checkMissKey = null; ShowCheck(check, "One last question", c); }
        Recap(c, bazaar ? 2 : 1);
        Facts(c, bazaar ? Content.Debrief2 : null);
        Lbl(bazaar ? "Next region: coming soon. Next game: Command Quest." : "Next region: the Package Bazaar, /usr. When you're ready: cd /usr", "p", c);
        Btn("Keep exploring", Resume, "btn-primary", El("btns", c)); FocusFirst();
    }

    public void ShowNamed(string name)
    {
        var c0 = name.StartsWith("check:") ? name.Substring(6) : "term"; if (name.StartsWith("check:")) name = "check";
        switch (name) { case "title": ShowTitle(); break; case "settings": ShowSettings(); break; case "help": ShowHelp(); break; case "book": ShowBook(); break; case "hint": ShowHint(); break; case "pause": ShowPause(); break; case "done": ShowRegionDone(); break; case "recap": ShowRecap("quit"); break; case "loss": ShowRecap("loss"); break; case "check": ShowCheck(Content.Checks[c0], "A second try", null); break; case "booth-end": ShowBoothEnd(150); break; case "booth-attract": ShowBoothAttract(); break; case "staff": OpenStaff(); break; case "ring": OpenRing(); break; }
    }

    // ---------- booth ----------
    [Serializable] class BoothRow { public string i; public float t; }
    [Serializable] class BoothStore { public string day = ""; public List<BoothRow> rows = new(); public string pinSalt = "", pinHash = ""; public long lockUntil; }
    BoothStore LoadBooth() { var j = Platform.Get("userland-booth"); BoothStore b = null; if (!string.IsNullOrEmpty(j)) try { b = JsonUtility.FromJson<BoothStore>(j); } catch { } b ??= new BoothStore(); var today = DateTime.Now.ToString("yyyy-MM-dd"); if (b.day != today) { b.day = today; b.rows.Clear(); } return b; }
    void SaveBooth(BoothStore b) => Platform.Set("userland-booth", JsonUtility.ToJson(b));

    void Board(VisualElement c)
    {
        var b = LoadBooth(); var box = El("board", c); Lbl("Today's top 10", "h3", box);
        if (b.rows.Count == 0) Lbl("No times yet today. Be the first!", "small", box);
        int k = 1; foreach (var r in b.rows.OrderBy(x => x.t).Take(10)) { var row = El("rowb", box); Lbl($"{k++,2}. {r.i}", null, row); Lbl(Fmt(r.t), null, row); }
    }
    static string Fmt(float t) => $"{(int)t / 60}:{(int)t % 60:00}";

    public void ShowBoothAttract()
    {
        ClearWorld(); LoadMap("overworld"); hero = spawn; PlaceHero(true);
        ResetOverlays(); screen = "booth-attract"; var c = Card("booth-attract");
        Lbl("Userland", "h1", c);
        Lbl(Beginner ? "Learn Linux from your very first command. No experience needed." : InsideLinux ? "Walk inside a Linux system and learn who can use a file. Nothing to type." : "Explore a Linux system. Real commands are your items.", "p", c);
        Lbl("Press any key, tap Play, or press A. About 3 minutes.", "p bold", c);
        Btn("Play", BoothStart, "btn-primary", El("btns", c));
        Board(c);
        Lbl("Staff: Ctrl+Alt+S", "small", c);
        synth.Music("home"); FocusFirst();
    }

    string initials = "";
    public void ShowBoothEnd(float t)
    {
        initials = ""; var c = Card("booth-end");
        Lbl("Route complete!", "h2", c); Lbl("Your time: " + Fmt(t), "p bold", c);
        Lbl(Beginner ? "You ran your first Linux commands: whoami, pwd, ls, cd, cat, less and head." : InsideLinux ? "You read lock plates, opened the smallest lock that works and fixed a teammate's script." : "You read a file, stopped runaway processes, found a hidden path with ls -a and stopped every forkling.", "p", c);
        var bq = S.flags.Where(f => f.StartsWith("due:")).Select(f => f.Substring(4).Split('=')[0]).Select(k => Content.Misses.TryGetValue(k, out var mm) ? mm.check : null).FirstOrDefault(x => x != null) ?? (Beginner ? (Quest ? "lv-pwd-what" : "lv-less-quit") : InsideLinux ? "plate" : "fork");
        Lbl("Your initials for today's top 10:", "p", c);
        var slots = El("initials", c); for (int i = 0; i < 3; i++) Lbl("_", "slot", slots).name = "slot" + i;
        var keys = El("btns", c);
        foreach (var ch in "ABCDEFGHIJKLMNOPQRSTUVWXYZ") { var cc = ch; Btn(cc.ToString(), () => AddInitial(cc), "btn-small", keys).style.minWidth = 44; }
        var act = El("btns", c); Btn("Delete", () => { if (initials.Length > 0) initials = initials[..^1]; DrawInitials(); }, null, act); Btn("Save my time", () => SubmitInitials(initials), "btn-primary", act); Btn("Skip", ShowBoothAttract, null, act);
        checkMissKey = S.flags.Where(f => f.StartsWith("due:")).Select(f => f.Substring(4).Split('=')[0]).FirstOrDefault(); ShowCheck(Content.Checks[bq], "One question", c);
        Recap(c, 1);
        if (!Beginner) Facts(c, InsideLinux ? Content.DebriefA1 : null);
        endTime = t; screenWrap.focusable = true;
        screenWrap.RegisterCallback<KeyDownEvent>(OnInitialKey);
        FocusFirst();
    }
    float endTime;
    void OnInitialKey(KeyDownEvent e) { if (screen != "booth-end") return; if (e.character >= 'a' && e.character <= 'z' || e.character >= 'A' && e.character <= 'Z') AddInitial(char.ToUpperInvariant(e.character)); else if (e.keyCode == KeyCode.Backspace && initials.Length > 0) { initials = initials[..^1]; DrawInitials(); } else if (e.keyCode == KeyCode.Return && initials.Length > 0) SubmitInitials(initials); }
    void AddInitial(char c) { if (initials.Length < 3) initials += c; DrawInitials(); idleT = 0; }
    void DrawInitials() { for (int i = 0; i < 3; i++) { var l = screenWrap.Q<Label>("slot" + i); if (l != null) l.text = i < initials.Length ? initials[i].ToString() : "_"; } }
    public void SubmitInitials(string ini)
    {
        ini = new string((ini ?? "").ToUpperInvariant().Where(char.IsLetter).Take(3).ToArray()); if (ini.Length == 0) ini = "???";
        var b = LoadBooth(); b.rows.Add(new BoothRow { i = ini, t = endTime > 0 ? endTime : boothT }); b.rows = b.rows.OrderBy(r => r.t).Take(50).ToList(); SaveBooth(b);
        var c = Card("booth-thanks"); Lbl("Thanks for playing!", "h2", c); Board(c); Btn("Play again", ShowBoothAttract, "btn-primary", El("btns", c)); FocusFirst();
    }

    // Staff PIN: an optional 4-digit PIN in front of the booth settings, stored as a salted hash. It keeps curious visitors out; it isn't real security.
    static string PinHash(string pin, string salt) { uint h = 2166136261; for (int r = 0; r < 2000; r++) foreach (var ch in salt + pin + r) { h ^= ch; h *= 16777619; } return h.ToString("x8"); }
    string pinEntry = "";
    public void OpenStaff()
    {
        if (!booth) { booth = true; }
        var b = LoadBooth();
        if (!string.IsNullOrEmpty(b.pinHash) && screen != "staff") { PinPad("Staff PIN", "Enter the staff PIN.", pin => { var bb = LoadBooth(); if (DateTimeOffset.Now.ToUnixTimeSeconds() < bb.lockUntil) return false; if (PinHash(pin, bb.pinSalt) == bb.pinHash) { pinFails = 0; StaffMenu(); return true; } if (++pinFails >= 3) { bb.lockUntil = DateTimeOffset.Now.ToUnixTimeSeconds() + 60; SaveBooth(bb); pinFails = 0; } return false; }); return; }
        StaffMenu();
    }
    int pinFails;
    void PinPad(string title, string text, Func<string, bool> done)
    {
        pinEntry = ""; var c = Card("pin"); Lbl(title, "h2", c); Lbl(text, "p", c); var dots = Lbl("····", "h2", c); dots.style.unityTextAlign = TextAnchor.MiddleCenter;
        var pad = El("pinrow", c);
        foreach (var d in "123456789<0>")
        {
            var dd = d; Btn(dd == '<' ? "Del" : dd == '>' ? "OK" : dd.ToString(), () =>
            {
                if (dd == '<') { if (pinEntry.Length > 0) pinEntry = pinEntry[..^1]; }
                else if (dd == '>') { if (pinEntry.Length == 4 && !done(pinEntry)) { pinEntry = ""; dots.text = "Wrong PIN"; return; } }
                else if (pinEntry.Length < 4) pinEntry += dd;
                dots.text = new string('•', pinEntry.Length).PadRight(4, '·');
            }, null, pad);
        }
        Btn("Cancel", Back, null, El("btns", c)); FocusFirst();
    }
    void StaffMenu()
    {
        var b = LoadBooth(); var c = Card("staff"); Lbl("Booth staff", "h2", c);
        Lbl("Booth mode: a 3-minute route, a local top 10 for today (initials only), and a reset after a minute without input.", "p", c);
        var k = El("btns stack", c); k.style.flexDirection = FlexDirection.Column;
        Btn("Back to the booth", ShowBoothAttract, "btn-primary", k);
        Btn(string.IsNullOrEmpty(b.pinHash) ? "Set a staff PIN" : "Change the staff PIN", () => PinPad("New PIN", "Type 4 digits.", p1 => { var p = p1; PinPad("Again", "Type the same 4 digits again.", p2 => { if (p2 != p) return false; var bb = LoadBooth(); bb.pinSalt = UnityEngine.Random.Range(100000, 999999).ToString(); bb.pinHash = PinHash(p2, bb.pinSalt); SaveBooth(bb); StaffMenu(); return true; }); return true; }), null, k);
        if (!string.IsNullOrEmpty(b.pinHash)) Btn("Remove the PIN", () => { var bb = LoadBooth(); bb.pinHash = bb.pinSalt = ""; SaveBooth(bb); StaffMenu(); }, null, k);
        Btn("Clear today's top 10", () => { var bb = LoadBooth(); bb.rows.Clear(); SaveBooth(bb); StaffMenu(); }, null, k);
        Btn("Sound: " + (cfg.sfx || cfg.music ? "on" : "off"), () => { bool on = !(cfg.sfx || cfg.music); cfg.sfx = cfg.music = on; synth.sfxOn = on; synth.SetMusic(on); SaveSettings(); StaffMenu(); }, null, k);
        Btn("Leave booth mode", () => { booth = false; ShowTitle(); }, null, k);
        FocusFirst();
    }

    // How far to nudge the camera so the hero stays above the console and the pad.
    float BottomShift() => padVisible ? (root.ClassListContains("portrait") ? .42f : .18f) : .2f;

    void TestKey(string k) { if (k == "staff") OpenStaff(); }

    // ---------- the overflow check the tests use ----------
    Font glyphFont;
    string DumpOverflow()
    {
        glyphFont ??= Resources.Load<Font>("Fonts/RedHatText-Medium");
        lastOverflow.Clear(); var rb = root.worldBound;
        foreach (var te in root.Query<TextElement>().ToList())
        {
            if (!Visible(te) || string.IsNullOrEmpty(te.text) || te.ClassListContains("wlabel")) continue;
            var b = te.worldBound; if (b.width < 1 || b.height < 1) continue;
            bool inScroll = false; for (var p = te.parent; p != null; p = p.parent) if (p is ScrollView) { inScroll = true; break; }
            if (!inScroll && (b.xMin < rb.xMin - 1 || b.yMin < rb.yMin - 1 || b.xMax > rb.xMax + 1 || b.yMax > rb.yMax + 1)) lastOverflow.Add("off-screen: " + Snip(te.text));
            var need = te.MeasureTextSize(te.text, te.contentRect.width + 1.5f, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);
            if (need.y > te.contentRect.height + 2.5f) lastOverflow.Add($"clipped ({need.y:0}>{te.contentRect.height:0}): " + Snip(te.text));
            if (te.resolvedStyle.whiteSpace == WhiteSpace.NoWrap) { var w = te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); if (w.x > te.contentRect.width + 2.5f) lastOverflow.Add("too wide: " + Snip(te.text)); }
            foreach (var ch in te.text) if (ch > 31 && !glyphFont.HasCharacter(ch)) { lastOverflow.Add($"missing glyph U+{(int)ch:X4}: " + Snip(te.text)); break; }
            if (te.resolvedStyle.fontSize * panelScale / Platform.Dpr < 11.9f) lastOverflow.Add($"tiny text ({te.resolvedStyle.fontSize * panelScale / Platform.Dpr:0.0}px): " + Snip(te.text));
        }
        return string.Join("|", lastOverflow);
    }
    // For tests: every visible, enabled button with its center in CSS pixels, so a test can click it with the mouse.
    string DumpButtons()
    {
        var rb = root.worldBound; float k = panelScale / Platform.Dpr; var parts = new List<string>();
        foreach (var bt in root.Query<Button>().ToList())
        {
            if (!Visible(bt) || !bt.enabledInHierarchy) continue; var b = bt.worldBound; if (b.width < 1 || b.height < 1) continue;
            var name = string.IsNullOrEmpty(bt.text) ? "#" + bt.name : bt.text;
            parts.Add($"{name.Replace("|", "/").Replace("\t", " ")}\t{(b.center.x - rb.xMin) * k:0}\t{(b.center.y - rb.yMin) * k:0}");
        }
        return string.Join("|", parts);
    }
    static bool Visible(VisualElement e) { for (var p = e; p != null; p = p.parent) { if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.ClassListContains("hidden")) return false; } return true; }
    static string Snip(string s) => s.Length > 40 ? s.Substring(0, 40) : s;
}
