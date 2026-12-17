using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

// Test hook: a legibility check of everything on screen. For each visible piece of text (labels, buttons, the inside of
// text fields, drop-down menus) it works out the colour behind the text by blending every background under it, from
// the element itself up to the panel. Where nothing opaque is underneath, the text sits over the 3D world, so it is
// measured against both a very dark and a very light scene and must pass on both. WCAG 2 contrast: 4.5:1 for normal
// text, 3:1 for large text (24 px, or 18.66 px bold).
public partial class Game
{
    static float Lum(Color c)
    {
        float F(float v) => v <= 0.03928f ? v / 12.92f : Mathf.Pow((v + 0.055f) / 1.055f, 2.4f);
        return 0.2126f * F(c.r) + 0.7152f * F(c.g) + 0.0722f * F(c.b);
    }
    static float Ratio(Color a, Color b) { float x = Lum(a), y = Lum(b); return (Mathf.Max(x, y) + 0.05f) / (Mathf.Min(x, y) + 0.05f); }
    static Color Over(Color top, Color under) => new Color(Mathf.Lerp(under.r, top.r, top.a), Mathf.Lerp(under.g, top.g, top.a), Mathf.Lerp(under.b, top.b, top.a), 1);

    static bool Shown(VisualElement e)
    {
        for (var p = e; p != null; p = p.parent)
        {
            var r = p.resolvedStyle;
            if (r.display == DisplayStyle.None || r.visibility == Visibility.Hidden || r.opacity < 0.05f) return false;
        }
        var b = TextVisible(e); return b.width > 1 && b.height > 1 && !float.IsNaN(b.x);
    }

    // the layers under an element, top first (its own background, then each parent's)
    static float Opacity(VisualElement e) { float o = 1; for (var p = e; p != null; p = p.parent) o *= p.resolvedStyle.opacity; return o; }
    static List<Color> Under(VisualElement e)
    {
        var list = new List<Color>();
        for (var p = e; p != null; p = p.parent) { var c = p.resolvedStyle.backgroundColor; c.a *= Opacity(p); if (c.a > 0.01f) list.Add(c); }
        return list;
    }
    // what's really visible of an element: its box cut by every scroll view around it
    static Rect TextVisible(VisualElement e)
    {
        var r = e.worldBound;
        for (var p = e.parent; p != null; p = p.parent)
            if (p.ClassListContains("unity-scroll-view__content-viewport")) { var v = p.worldBound; r = Rect.MinMaxRect(Mathf.Max(r.xMin, v.xMin), Mathf.Max(r.yMin, v.yMin), Mathf.Min(r.xMax, v.xMax), Mathf.Min(r.yMax, v.yMax)); }
        return r;
    }
    static Color Behind(List<Color> layers, Color scene)
    {
        var c = scene;
        for (int i = layers.Count - 1; i >= 0; i--) c = Over(layers[i], c);
        return c;
    }

    public string LegibilityReport()
    {
        var root = doc.rootVisualElement.panel.visualTree;
        var bad = new List<string>(); int n = 0;
        foreach (var te in root.Query<TextElement>().ToList())
        {
            if (string.IsNullOrWhiteSpace(te.text) || !Shown(te)) continue;
            n++;
            var fg = te.resolvedStyle.color; fg.a *= Opacity(te); var layers = Under(te);
            float size = te.resolvedStyle.fontSize; bool boldish = te.resolvedStyle.unityFontStyleAndWeight is FontStyle.Bold or FontStyle.BoldAndItalic;
            float need = size >= 24f || boldish && size >= 18.66f ? 3f : 4.5f;
            bool opaque = layers.Any(c => c.a > 0.97f);
            var scenes = opaque ? new[] { Color.black } : new[] { new Color(0.02f, 0.03f, 0.06f), new Color(0.93f, 0.92f, 0.88f) };
            float worst = 99f; Color worstBg = Color.black;
            foreach (var sc in scenes)
            {
                var bg = Behind(layers, sc); var f = fg.a < 1 ? Over(fg, bg) : fg; float r = Ratio(f, bg);
                if (r < worst) { worst = r; worstBg = bg; }
            }
            // text that doesn't fit its box: a line cut off at the side, or lines spilling out of the bottom
            {
                var cr = te.contentRect; var ws = te.resolvedStyle.whiteSpace; float vis = Mathf.Min(cr.width, TextVisible(te).width);
                if (ws is WhiteSpace.NoWrap or WhiteSpace.Pre)
                {
                    float needW = te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                    if (needW > vis + 3) bad.Add($"cut off \"{Short(te.text)}\" needs {needW:0}px, has {vis:0}px");
                }
                else if (cr.width > 4 && te.MeasureTextSize(te.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x > cr.width + 2)
                {
                    float needH = te.MeasureTextSize(te.text, cr.width, VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined).y;
                    if (needH > cr.height + 3) bad.Add($"cut off \"{Short(te.text)}\" needs {needH:0}px high, has {cr.height:0}px");
                }
            }
            if (worst < need)
            {
                var path = string.Join(">", Ancestors(te).Select(p => p.GetClasses().FirstOrDefault() ?? p.GetType().Name).Reverse().TakeLast(4));
                bad.Add($"{worst:0.0}<{need:0.#} \"{Short(te.text)}\" fg #{ColorUtility.ToHtmlStringRGB(fg)} bg #{ColorUtility.ToHtmlStringRGB(worstBg)}{(opaque ? "" : " (over the world)")} [{path}]");
            }
        }
        // a box to type in must be wide enough to see what you type
        foreach (var tf in root.Query<TextField>().ToList())
            if (Shown(tf) && tf.worldBound.width < 150) bad.Add($"input too narrow: {tf.worldBound.width:0}px");
        // nothing should need a sideways scroll: that hides buttons and text off to the side
        foreach (var sc in root.Query<Scroller>().ToList())
            if (sc.direction == SliderDirection.Horizontal && Shown(sc) && sc.highValue > sc.lowValue + 1) bad.Add($"sideways scroll in {(sc.parent?.GetClasses().FirstOrDefault() ?? "a screen")} ({sc.highValue - sc.lowValue:0}px hidden)");
        // text on top of other text: two texts in the same layer (the world's labels, or the screens and HUD) that cover each other
        var shown = root.Query<TextElement>().ToList().Where(t => !string.IsNullOrWhiteSpace(t.text) && Shown(t)).ToList();
        for (int i = 0; i < shown.Count; i++) for (int j = i + 1; j < shown.Count; j++)
        {
            var a = shown[i]; var b = shown[j];
            if (Ancestors(a).Contains(b) || Ancestors(b).Contains(a)) continue;
            bool aw = Ancestors(a).Contains(labelsLayer), bw = Ancestors(b).Contains(labelsLayer);
            // within one layer (screens cover the HUD and the world's labels on purpose), and a world label under the HUD
            if (Layer(a) != Layer(b) && !(aw && Layer(b) == hudLayer || bw && Layer(a) == hudLayer)) continue;
            var ra = TextVisible(a); var rb = TextVisible(b);
            float w = Mathf.Min(ra.xMax, rb.xMax) - Mathf.Max(ra.xMin, rb.xMin), h = Mathf.Min(ra.yMax, rb.yMax) - Mathf.Max(ra.yMin, rb.yMin);
            if (w <= 2 || h <= 2) continue;
            float small = Mathf.Min(ra.width * ra.height, rb.width * rb.height);
            if (w * h > (aw || bw ? 0.02f : 0.15f) * small) bad.Add($"overlap \"{Short(a.text)}\" and \"{Short(b.text)}\"{(aw && bw ? " (world labels)" : aw || bw ? " (world label under the HUD)" : "")}");
        }
        return n + " texts checked" + (bad.Count == 0 ? "" : "\n" + string.Join("\n", bad.Distinct()));
    }
    VisualElement Layer(VisualElement e) { foreach (var p in Ancestors(e)) if (p.parent == root) return p; return null; }
    static IEnumerable<VisualElement> Ancestors(VisualElement e) { for (var p = e; p != null; p = p.parent) yield return p; }
    static string Short(string s) { s = s.Replace("\n", " "); return s.Length > 50 ? s.Substring(0, 50) + "…" : s; }
}
