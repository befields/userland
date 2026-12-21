// Where the web build and the desktop build differ: storage, page flags, pixel ratio, reduced motion, touch.
using System;
using System.Runtime.InteropServices;
using UnityEngine;

public static class Platform
{
    /// <summary>On while the attract demo plays (and on a ?demo=1 page): nothing is written.</summary>
    public static bool Locked;
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern IntPtr UL_StoreGet(string k);
    [DllImport("__Internal")] static extern int UL_StoreSet(string k, string v);
    [DllImport("__Internal")] static extern void UL_StoreDel(string k);
    [DllImport("__Internal")] static extern IntPtr UL_Query();
    [DllImport("__Internal")] static extern float UL_Dpr();
    [DllImport("__Internal")] static extern int UL_CssW();
    [DllImport("__Internal")] static extern int UL_CssH();
    [DllImport("__Internal")] static extern int UL_ReducedMotion();
    [DllImport("__Internal")] static extern int UL_HasTouch();
    [DllImport("__Internal")] static extern void UL_Publish(string s);
    [DllImport("__Internal")] static extern void UL_SetTheme(int light);
    [DllImport("__Internal")] static extern int UL_Webdriver();
    [DllImport("__Internal")] static extern void UL_Free(IntPtr p);
    static string Take(IntPtr p) { if (p == IntPtr.Zero) return null; var s = Marshal.PtrToStringUTF8(p); UL_Free(p); return s; }
    public static string Get(string k) => Take(UL_StoreGet(k));
    /// <summary>False when the browser refused the write (storage full, blocked or private mode).</summary>
    public static bool Set(string k, string v) => Locked || UL_StoreSet(k, v) == 1;
    public static void Del(string k) { if (!Locked) UL_StoreDel(k); }
    public static string Query => Take(UL_Query()) ?? "";
    public static float Dpr => Mathf.Max(1f, UL_Dpr());
    public static Vector2 CssSize => new Vector2(UL_CssW(), UL_CssH());
    public static bool ReducedMotion => UL_ReducedMotion() == 1;
    public static bool HasTouch => UL_HasTouch() == 1;
    public static void Publish(string json) => UL_Publish(json);
    public static void Theme(bool light) => UL_SetTheme(light ? 1 : 0);
    /// <summary>True only in a browser driven by test automation (navigator.webdriver), so ?test does nothing for players.</summary>
    public static bool Automated => UL_Webdriver() == 1;
    public const bool Web = true;
#else
    public static string Get(string k) => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null;
    public static bool Set(string k, string v) { if (Locked) return true; try { PlayerPrefs.SetString(k, v); PlayerPrefs.Save(); return true; } catch (Exception) { return false; } }
    public static void Del(string k) { if (Locked) return; PlayerPrefs.DeleteKey(k); PlayerPrefs.Save(); }
    public static string Query
    {
        get
        {
            var q = "";
            foreach (var a in Environment.GetCommandLineArgs()) if (a == "--booth") q += "?booth";
            return q;
        }
    }
    public static float Dpr => Mathf.Max(1f, Screen.dpi > 0 ? Mathf.Round(Screen.dpi / 96f * 4f) / 4f : 1f);
    public static Vector2 CssSize => new Vector2(Screen.width / Dpr, Screen.height / Dpr);
    public static bool ReducedMotion => false;
    public static bool HasTouch => UnityEngine.InputSystem.Touchscreen.current != null;
    public static void Publish(string json) { }
    public static void Theme(bool light) { }
    public static bool Automated => Application.isBatchMode;
    public const bool Web = false;
#endif
}
