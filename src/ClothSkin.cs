using System;
// Makes the smooth surface that is drawn: finer than the calculated cloth, both sides, and the lines as thin tubes. Runs on the cloth's thread. Output axes: x right, y up (KSP), z.
public class ClothSkin
{
    public readonly int Around, Down, CanopyVerts, Count; readonly int G, M, K, NC, LS; public readonly float[] Pos, Nor, Uv; public readonly int[] CanopyTris, LineTris; readonly float[] a, b, n; public float LineR;
    const int SIDES = 3;
    public ClothSkin(ClothCore c, int around, int per)
    {
        G = c.G; M = c.M; K = c.K; NC = c.NC; LS = c.LS; Around = around; Down = (K - 1) * per + 1; int s = (Around + 1) * Down; CanopyVerts = 2 * s; int lv = G * (LS + 1) * SIDES + 2 * SIDES; Count = CanopyVerts + lv; Pos = new float[3 * Count]; Nor = new float[3 * Count]; Uv = new float[2 * Count]; a = new float[3 * (Around + 1) * K]; b = new float[3 * s]; n = new float[3 * s]; LineR = .011f * (float)Math.Sqrt(c.Size); this.per = per;
        for (int d = 0; d < Down; d++) for (int i = 0; i <= Around; i++) for (int q = 0; q < 2; q++) { int v = 2 * (q * s + d * (Around + 1) + i); Uv[v] = (float)i / Around; Uv[v + 1] = 1 - (float)d / (Down - 1); }
        var t = new System.Collections.Generic.List<int>(); for (int d = 0; d < Down - 1; d++) for (int i = 0; i < Around; i++) { int p = d * (Around + 1) + i, r = p + Around + 1; t.AddRange(new[] { p, p + 1, r, p + 1, r + 1, r }); int p2 = p + s, r2 = r + s; t.AddRange(new[] { p2, r2, p2 + 1, p2 + 1, r2, r2 + 1 }); }
        CanopyTris = t.ToArray(); t.Clear(); for (int g = 0; g <= G; g++) { int o = CanopyVerts + g * (LS + 1) * SIDES, m = g == G ? 1 : LS; for (int i = 0; i < m; i++) for (int j = 0; j < SIDES; j++) { int p = o + i * SIDES + j, q = o + i * SIDES + (j + 1) % SIDES; t.AddRange(new[] { p, q, p + SIDES, q, q + SIDES, p + SIDES }); } }
        LineTris = t.ToArray();
    }
    readonly int per;
    static float Cr(float p, float q, float r, float s, float u) { return .5f * (2 * q + (r - p) * u + (2 * p - 5 * q + 4 * r - s) * u * u + (3 * q - p - 3 * r + s) * u * u * u); }
    public void Make(ClothCore c)
    {
        float[] x = c.X; int w = Around + 1, s = w * Down;
        for (int k = 0; k < K; k++) for (int i = 0; i < w; i++) { float f = (float)(i % Around) * M / Around; int m = (int)f; f -= m; int o = 3 * k * M, p0 = o + 3 * ((m + M - 1) % M), p1 = o + 3 * m, p2 = o + 3 * ((m + 1) % M), p3 = o + 3 * ((m + 2) % M), q = 3 * (k * w + i); for (int e = 0; e < 3; e++) a[q + e] = Cr(x[p0 + e], x[p1 + e], x[p2 + e], x[p3 + e], f); }
        for (int d = 0; d < Down; d++) { int k = Math.Min(d / per, K - 2); float f = (float)d / per - k; int k0 = 3 * w * Math.Max(0, k - 1), k1 = 3 * w * k, k2 = 3 * w * (k + 1), k3 = 3 * w * Math.Min(K - 1, k + 2), q = 3 * w * d; for (int i = 0; i < 3 * w; i++) b[q + i] = Cr(a[k0 + i], a[k1 + i], a[k2 + i], a[k3 + i], f); }
        for (int d = 0; d < Down; d++) for (int i = 0; i < w; i++)
        {
            int q = 3 * (d * w + i), l = 3 * (d * w + (i == 0 ? Around - 1 : i - 1)), r = 3 * (d * w + (i == Around ? 1 : i + 1)), u = 3 * (Math.Max(0, d - 1) * w + i), o = 3 * (Math.Min(Down - 1, d + 1) * w + i);
            float e0 = b[o] - b[u], e1 = b[o + 1] - b[u + 1], e2 = b[o + 2] - b[u + 2], f0 = b[r] - b[l], f1 = b[r + 1] - b[l + 1], f2 = b[r + 2] - b[l + 2], n0 = e1 * f2 - e2 * f1, n1 = e2 * f0 - e0 * f2, n2 = e0 * f1 - e1 * f0, g = 1 / ((float)Math.Sqrt(n0 * n0 + n1 * n1 + n2 * n2) + 1e-9f); n0 *= g; n1 *= g; n2 *= g;
            Pos[q] = Pos[q + 3 * s] = b[q]; Pos[q + 1] = Pos[q + 1 + 3 * s] = b[q + 2]; Pos[q + 2] = Pos[q + 2 + 3 * s] = b[q + 1]; Nor[q] = n0; Nor[q + 1] = n2; Nor[q + 2] = n1; Nor[q + 3 * s] = -n0; Nor[q + 1 + 3 * s] = -n2; Nor[q + 2 + 3 * s] = -n1;
        }
        for (int g = 0; g <= G; g++)
        {
            int o = CanopyVerts + g * (LS + 1) * SIDES, m = g == G ? 1 : LS;
            for (int i = 0; i <= m; i++)
            {
                int p = Pt(g, i), q0 = 3 * Pt(g, Math.Max(0, i - 1)), q1 = 3 * Pt(g, Math.Min(m, i + 1)); float d0 = x[q1] - x[q0], d1 = x[q1 + 1] - x[q0 + 1], d2 = x[q1 + 2] - x[q0 + 2], l = 1 / ((float)Math.Sqrt(d0 * d0 + d1 * d1 + d2 * d2) + 1e-9f); d0 *= l; d1 *= l; d2 *= l; float a0 = d1 * .2f - d2 * .9f, a1 = d2 * .3f - d0 * .2f, a2 = d0 * .9f - d1 * .3f; l = 1 / ((float)Math.Sqrt(a0 * a0 + a1 * a1 + a2 * a2) + 1e-9f); a0 *= l; a1 *= l; a2 *= l; float c0 = d1 * a2 - d2 * a1, c1 = d2 * a0 - d0 * a2, c2 = d0 * a1 - d1 * a0, rr = g == G ? LineR * 2.6f : LineR;
                for (int j = 0; j < SIDES; j++) { double w_ = 2 * Math.PI * j / SIDES; float cs = (float)Math.Cos(w_), sn = (float)Math.Sin(w_), v0 = cs * a0 + sn * c0, v1 = cs * a1 + sn * c1, v2 = cs * a2 + sn * c2; int q = 3 * (o + i * SIDES + j); Pos[q] = x[3 * p] + rr * v0; Pos[q + 1] = x[3 * p + 2] + rr * v2; Pos[q + 2] = x[3 * p + 1] + rr * v1; Nor[q] = v0; Nor[q + 1] = v2; Nor[q + 2] = v1; }
            }
        }
    }
    int Pt(int g, int i) { if (g == G) return i == 0 ? NC + G * (LS - 1) : NC + G * (LS - 1) + 1; return i == 0 ? (K - 1) * M + 2 * g : i == LS ? NC + G * (LS - 1) : NC + g * (LS - 1) + i - 1; }
}
