// A small QR encoder (byte mode, error correction L, versions 1-10), ported from Benny Fields' Gatekeeper.
using System;
using System.Collections.Generic;
using System.Text;

public static class Qr
{
    static readonly int[][] EC = { null, new[] { 7, 1, 19, 0, 0 }, new[] { 10, 1, 34, 0, 0 }, new[] { 15, 1, 55, 0, 0 }, new[] { 20, 1, 80, 0, 0 }, new[] { 26, 1, 108, 0, 0 }, new[] { 18, 2, 68, 0, 0 }, new[] { 20, 2, 78, 0, 0 }, new[] { 24, 2, 97, 0, 0 }, new[] { 30, 2, 116, 0, 0 }, new[] { 18, 2, 68, 2, 69 } };
    static readonly int[][] ALIGN = { null, new int[0], new[] { 6, 18 }, new[] { 6, 22 }, new[] { 6, 26 }, new[] { 6, 30 }, new[] { 6, 34 }, new[] { 6, 22, 38 }, new[] { 6, 24, 42 }, new[] { 6, 26, 46 }, new[] { 6, 28, 50 } };
    static readonly int[] EXP = new int[512], LOG = new int[256];
    static Qr() { for (int i = 0, x = 1; i < 255; i++) { EXP[i] = x; LOG[x] = i; x <<= 1; if ((x & 256) != 0) x ^= 0x11d; } for (int i = 255; i < 512; i++) EXP[i] = EXP[i - 255]; }
    static int Mul(int a, int b) => a != 0 && b != 0 ? EXP[LOG[a] + LOG[b]] : 0;
    static int[] RsGen(int n) { var g = new List<int> { 1 }; for (int i = 0; i < n; i++) { var ng = new int[g.Count + 1]; for (int j = 0; j < g.Count; j++) { ng[j] ^= g[j]; ng[j + 1] ^= Mul(g[j], EXP[i]); } g = new List<int>(ng); } return g.ToArray(); }
    static int[] RsEc(List<int> data, int n) { var g = RsGen(n); var r = new List<int>(new int[n]); foreach (var d in data) { int k = d ^ r[0]; r.RemoveAt(0); r.Add(0); for (int j = 0; j < n; j++) r[j] ^= Mul(g[j + 1], k); } return r.ToArray(); }
    static bool MaskBit(int m, int r, int c) => m switch
    {
        0 => (r + c) % 2 == 0, 1 => r % 2 == 0, 2 => c % 3 == 0, 3 => (r + c) % 3 == 0, 4 => (r / 2 + c / 3) % 2 == 0,
        5 => (r * c) % 2 + (r * c) % 3 == 0, 6 => ((r * c) % 2 + (r * c) % 3) % 2 == 0, _ => ((r + c) % 2 + (r * c) % 3) % 2 == 0,
    };
    static int Fmt(int m) { int d = (1 << 3) | m, rem = d; for (int i = 0; i < 10; i++) rem = (rem << 1) ^ ((rem >> 9) * 0x537); return ((d << 10) | rem) ^ 0x5412; }

    /// Returns the module grid [row, col] (true = dark), or null if the text is too long.
    public static bool[,] Encode(string text, int force = -1)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        int v = 1; for (; v <= 10; v++) { var e = EC[v]; if (4 + (v < 10 ? 8 : 16) + bytes.Length * 8 <= (e[1] * e[2] + e[3] * e[4]) * 8) break; }
        if (v > 10) return null;
        int ecn = EC[v][0], b1 = EC[v][1], d1 = EC[v][2], b2 = EC[v][3], d2 = EC[v][4], cap = b1 * d1 + b2 * d2;
        var bits = new List<int>();
        void Put(int val, int n) { for (int i = n - 1; i >= 0; i--) bits.Add((val >> i) & 1); }
        Put(4, 4); Put(bytes.Length, v < 10 ? 8 : 16); foreach (var b in bytes) Put(b, 8);
        for (int i = 0; i < 4 && bits.Count < cap * 8; i++) bits.Add(0);
        while (bits.Count % 8 != 0) bits.Add(0);
        var data = new List<int>(); for (int i = 0; i < bits.Count; i += 8) { int x = 0; for (int j = 0; j < 8; j++) x = (x << 1) | bits[i + j]; data.Add(x); }
        for (int p = 0; data.Count < cap; p++) data.Add(p % 2 == 1 ? 0x11 : 0xec);
        var blocks = new List<(List<int> d, int[] e)>(); for (int i = 0, off = 0; i < b1 + b2; i++) { int n = i < b1 ? d1 : d2; var d = data.GetRange(off, n); off += n; blocks.Add((d, RsEc(d, ecn))); }
        var outp = new List<int>();
        for (int i = 0; i < Math.Max(d1, d2); i++) foreach (var b in blocks) if (i < b.d.Count) outp.Add(b.d[i]);
        for (int i = 0; i < ecn; i++) foreach (var b in blocks) outp.Add(b.e[i]);
        int N = 17 + 4 * v; var M = new bool[N, N]; var F = new bool[N, N];
        void Set(int r, int c, bool val) { M[r, c] = val; F[r, c] = true; }
        foreach (var (r0, c0) in new[] { (0, 0), (0, N - 7), (N - 7, 0) })
            for (int i = -1; i <= 7; i++) for (int j = -1; j <= 7; j++) { int r = r0 + i, c = c0 + j; if (r < 0 || c < 0 || r >= N || c >= N) continue; Set(r, c, i >= 0 && i <= 6 && j >= 0 && j <= 6 && (i == 0 || i == 6 || j == 0 || j == 6 || (i >= 2 && i <= 4 && j >= 2 && j <= 4))); }
        for (int i = 8; i < N - 8; i++) { Set(6, i, i % 2 == 0); Set(i, 6, i % 2 == 0); }
        var al = ALIGN[v]; int lastA = al.Length > 0 ? al[al.Length - 1] : 0;
        foreach (var r in al) foreach (var c in al) { if ((r == 6 && (c == 6 || c == lastA)) || (r == lastA && c == 6)) continue; for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) Set(r + i, c + j, Math.Max(Math.Abs(i), Math.Abs(j)) != 1); }
        for (int i = 0; i < 9; i++) { if (!F[8, i]) Set(8, i, false); if (!F[i, 8]) Set(i, 8, false); }
        for (int i = 0; i < 8; i++) { if (!F[8, N - 1 - i]) Set(8, N - 1 - i, false); if (!F[N - 1 - i, 8]) Set(N - 1 - i, 8, false); }
        Set(N - 8, 8, true);
        if (v >= 7) { int rem = v; for (int i = 0; i < 12; i++) rem = (rem << 1) ^ ((rem >> 11) * 0x1f25); int vb = (v << 12) | rem; for (int i = 0; i < 18; i++) { bool bit = ((vb >> i) & 1) == 1; int a = N - 11 + (i % 3), b = i / 3; Set(a, b, bit); Set(b, a, bit); } }
        for (int right = N - 1, k = 0; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;
            for (int vert = 0; vert < N; vert++) for (int j = 0; j < 2; j++) { int x = right - j, y = ((right + 1) & 2) == 0 ? N - 1 - vert : vert; if (!F[y, x]) { M[y, x] = k < outp.Count * 8 && ((outp[k >> 3] >> (7 - (k & 7))) & 1) == 1; k++; } }
        }
        bool[,] Build(int m)
        {
            var G = new bool[N, N];
            for (int r = 0; r < N; r++) for (int c = 0; c < N; c++) G[r, c] = F[r, c] ? M[r, c] : M[r, c] != MaskBit(m, r, c);
            int fb = Fmt(m); bool Bit(int i) => ((fb >> i) & 1) == 1;
            for (int i = 0; i <= 5; i++) G[i, 8] = Bit(i); G[7, 8] = Bit(6); G[8, 8] = Bit(7); G[8, 7] = Bit(8); for (int i = 9; i < 15; i++) G[8, 14 - i] = Bit(i);
            for (int i = 0; i < 8; i++) G[8, N - 1 - i] = Bit(i); for (int i = 8; i < 15; i++) G[N - 15 + i, 8] = Bit(i); G[N - 8, 8] = true; return G;
        }
        int Penalty(bool[,] G)
        {
            int p = 0;
            for (int pass = 0; pass < 2; pass++) for (int a = 0; a < N; a++)
            {
                int run = 1;
                for (int b = 1; b <= N; b++)
                {
                    bool same = b < N && (pass == 1 ? G[b, a] == G[b - 1, a] : G[a, b] == G[a, b - 1]);
                    if (same) run++; else { if (run >= 5) p += run - 2; run = 1; }
                }
            }
            for (int r = 0; r < N - 1; r++) for (int c = 0; c < N - 1; c++) { bool x = G[r, c]; if (x == G[r, c + 1] && x == G[r + 1, c] && x == G[r + 1, c + 1]) p += 3; }
            bool[] pat = { true, false, true, true, true, false, true };
            for (int a = 0; a < N; a++) for (int b = 0; b + 7 <= N; b++) for (int pass = 0; pass < 2; pass++)
            {
                bool At(int i) => pass == 1 ? G[i, a] : G[a, i];
                bool ok = true; for (int i = 0; i < 7 && ok; i++) ok = At(b + i) == pat[i]; if (!ok) continue;
                bool Light(int i0, int i1) { for (int i = i0; i < i1; i++) if (i >= 0 && i < N && At(i)) return false; return true; }
                if (Light(b - 4, b) || Light(b + 7, b + 11)) p += 40;
            }
            int dark = 0; foreach (var x in G) if (x) dark++;
            return p + Math.Abs(dark * 20 - N * N * 10) / (N * N) * 10;
        }
        bool[,] best = null; int bestPen = int.MaxValue;
        for (int m = 0; m < 8; m++) { if (force >= 0 && m != force) continue; var G = Build(m); int pen = force >= 0 ? 0 : Penalty(G); if (best == null || pen < bestPen) { best = G; bestPen = pen; } }
        return best;
    }
}
