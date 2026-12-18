// Attract (demo) mode. Left on the title for 20 s with no input, the game plays itself: a new game on Easy where
// the hero learns pwd at its shrine, answers the lost ghost with it, learns whoami and answers the gatekeeper, typing
// each command at a person's pace, the same moves a good player makes, through the real game. Then the title
// comes back and the idle clock starts again. Nothing is saved (Platform.Locked) and it is silent.
// Any key, click, tap or gamepad button ends it at once and goes back to the title; that input does nothing else.
// With reduced motion or Pause motion (M) it never starts by itself. ?demo=1 starts it after 2 s on the title and
// loops it until the first input; &label=0 hides the DEMO label (for recording clips).
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

public sealed partial class Game
{
    public bool demo;
    bool demoUrl, demoLoop, demoLabelOn = true;
    float titleQuiet;
    VisualElement demoWrap;
    Coroutine demoRun;
    string demoCfg;
    readonly System.Collections.Generic.List<VisualElement> demoPickable = new();

    static bool QueryHas(string q, string kv) => q.TrimStart('?').Split('&').Contains(kv);

    void InitDemo()
    {
        var q = Platform.Query;
        demoUrl = QueryHas(q, "demo=1"); demoLoop = demoUrl; demoLabelOn = !QueryHas(q, "label=0");
        if (demoUrl) Platform.Locked = true; // a page opened to show the demo never saves anything
        demoWrap = El("demowrap hidden", root); demoWrap.pickingMode = PickingMode.Ignore;
        Lbl("DEMO · press any key", "demotag", demoWrap).pickingMode = PickingMode.Ignore;
    }

    // A real press this frame: any key, mouse button, touch, or gamepad button.
    static bool AnyPress()
    {
        var k = Keyboard.current; if (k != null && k.anyKey.wasPressedThisFrame) return true;
        var m = Mouse.current; if (m != null && (m.leftButton.wasPressedThisFrame || m.rightButton.wasPressedThisFrame || m.middleButton.wasPressedThisFrame)) return true;
        var t = Touchscreen.current; if (t != null && t.touches.Any(x => x.press.wasPressedThisFrame)) return true;
        var g = Gamepad.current; if (g != null && g.allControls.Any(c => c is ButtonControl b && b.wasPressedThisFrame)) return true;
        return false;
    }
    static bool StickMoved() { var g = Gamepad.current; return g != null && (g.leftStick.ReadValue().sqrMagnitude > .25f || g.dpad.ReadValue().sqrMagnitude > .25f); }
    // Moving the mouse or the wheel only restarts the idle clock on the title.
    static bool MouseMoved() { var m = Mouse.current; return m != null && (m.delta.ReadValue().sqrMagnitude > 0 || m.scroll.ReadValue().sqrMagnitude > 0); }

    // Called every frame before the game reads its keys. True while the demo has the controls (or on the frame an
    // input ended it), so the game ignores that frame's input.
    bool DemoTick()
    {
        if (demo)
        {
            if (AnyPress() || StickMoved()) { demoLoop = false; StopDemo(true); }
            return true;
        }
        if (screen != "title" || booth) { titleQuiet = 0; return false; }
        if (AnyPress() || StickMoved()) { titleQuiet = 0; demoLoop = false; return false; }
        if (MouseMoved()) titleQuiet = 0; else titleQuiet += Time.unscaledDeltaTime;
        if (demoLoop ? titleQuiet >= 2f : titleQuiet >= 20f && cfg.motion) StartDemo();
        return false;
    }

    void StartDemo()
    {
        demo = true; titleQuiet = 0;
        demoCfg = JsonUtility.ToJson(cfg);
        Platform.Locked = true;
        synth.SetMusic(false); synth.sfxOn = false;
        cfg.difficulty = "easy";
        skipWelcome = true; NewGame(0); // slot 0 is never written
        // a click during the demo only ends it: no HUD button, pad or card under the pointer takes it
        demoPickable.Clear(); root.Query<VisualElement>().Where(e => e.pickingMode == PickingMode.Position && e != screenWrap && !screenWrap.Contains(e)).ForEach(e => { demoPickable.Add(e); e.pickingMode = PickingMode.Ignore; });
        if (demoLabelOn) { demoWrap.RemoveFromClassList("hidden"); demoWrap.BringToFront(); }
        demoRun = StartCoroutine(DemoScript());
    }

    void StopDemo(bool byInput)
    {
        if (demoRun != null) StopCoroutine(demoRun);
        demoRun = null; demo = false;
        demoWrap.AddToClassList("hidden");
        (root.panel?.focusController?.focusedElement as VisualElement)?.Blur(); // a key must not press the plate button the demo focused
        foreach (var e in demoPickable) e.pickingMode = PickingMode.Position; demoPickable.Clear();
        cfg = JsonUtility.FromJson<Settings>(demoCfg) ?? cfg;
        synth.SetMusic(cfg.music); synth.sfxOn = cfg.sfx;
        ClearWorld(); S = new SaveData(); LoadMap("overworld"); hero = spawn; facing = 1; PlaceHero(true);
        Platform.Locked = demoUrl;
        ShowTitle();
        if (byInput) // the press that ended the demo must not also press a title button
        {
            screenWrap.SetEnabled(false);
            screenWrap.schedule.Execute(() => { screenWrap.SetEnabled(true); FocusFirst(); }).ExecuteLater(350);
        }
    }

    IEnumerator DemoWait(float s) { float t = 0; while (t < s) { t += Time.unscaledDeltaTime; yield return null; } }

    IEnumerator DemoWalk(int x, int y)
    {
        if (!WalkTo(x, y)) yield break;
        float t = 0; while ((walking || walkPath != null && walkPath.Count > 0) && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return DemoWait(.45f);
    }

    // Read each page of a dialog at a reading pace, then close it, as a player does.
    IEnumerator DemoDialogs(float perPage)
    {
        for (int i = 0; i < 12 && screen == "dialog"; i++) { yield return DemoWait(perPage); DialogNext(); yield return DemoWait(.3f); }
    }

    // Walk up to a quest spot, open its terminal (E), read the question, type the answer at a person's pace, read
    // what it prints, and close it. Gives up quietly if the spot isn't there.
    IEnumerator DemoSpot(string id, string answer)
    {
        var sp = QSpots.FirstOrDefault(x => x.id == id);
        if (sp == null || sp.map != mapName) yield break;
        if (!WalkTo(sp.at.x, sp.at.y) && !WalkTo(sp.at.x, sp.at.y + 1)) yield break;
        float t = 0; while ((walking || walkPath != null && walkPath.Count > 0) && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
        yield return DemoWait(.4f);
        Act();
        for (t = 0; screen != "talk" && t < 2f; t += Time.unscaledDeltaTime) yield return null;
        if (screen != "talk" || qField == null) yield break;
        yield return DemoWait(1.9f); // reading the question
        foreach (var ch in answer)
        {
            qField.SetValueWithoutNotify(qField.value + ch);
            yield return DemoWait(.07f + Random.value * .09f + (ch == ' ' ? .08f : 0f));
        }
        yield return DemoWait(.35f);
        var v = qField.value; qField.SetValueWithoutNotify(""); QSubmit(v); // Enter, as QKey does it
        yield return DemoWait(2.8f); // reading what it printed
        QClose();
        yield return DemoWait(.4f);
        yield return DemoDialogs(2.2f);
    }

    IEnumerator DemoScript()
    {
        float t0 = Time.unscaledTime;
        yield return DemoWait(1.6f);
        // Area 1 the way a new player starts: learn pwd at its shrine, answer the lost ghost with it (a seal breaks),
        // learn whoami, answer the gatekeeper with it (another seal).
        foreach (var (id, answer) in new[] { ("shrine-pwd", "pwd"), ("ghost", "pwd"), ("shrine-whoami", "whoami"), ("guard", "whoami") })
        {
            if (Time.unscaledTime - t0 > 36f) break;
            yield return DemoSpot(id, answer);
        }
        yield return DemoWait(1.2f);
        StopDemo(false);
    }
}
