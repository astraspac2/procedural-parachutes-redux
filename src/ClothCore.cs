using System;
// The cloth itself: no Unity in here, so it can run on its own thread and be tested outside the game. z up, metres, seconds.
// The frame stands still over the ground; the anchor (the part) moves through it, and after every tick everything is moved back so the anchor is at zero.
public class ClothCore
{
    public readonly int G, M, K, LS = 6, NC, NL, CONF, CAP, N;                        // panels, points around, rings, pieces per line
    public readonly float A0, LL, RI, RV, Size;                                       // dome, line length, riser, hole on top; Size 1 = 8.5 m wide
    public readonly float[] X, V, Wet; readonly float[] P, F, W, L0, SP, SN, cm, sm, gu, ring; readonly int[] I, T; public int[] Tris { get { return T; } }
    public float Time, Mouth = .02f, Rad, Pull; static readonly double TH = 82 * Math.PI / 180;
    public float[] Walls; /* px,py,pz, nx,ny,nz: other parachutes are behind these */ public float[] Sea; public int SeaN; public float SeaR, SeaX, SeaY;                 // water heights around the anchor (null = no water)
    float S(int k) { double t0 = Math.Asin(RV / A0); return (float)(A0 * (t0 + (TH - t0) * k / (K - 1))); }
    float R(int k) { double t0 = Math.Asin(RV / A0); return (float)(A0 * Math.Sin(t0 + (TH - t0) * k / (K - 1))); }
    int Id(int k, int m) { return k * M + (m % M); }
    public ClothCore(int panels, int rings, float size, float lineLength, float riser, int seed)
    {
        G = panels; M = 2 * G; K = rings; Size = size; A0 = 4.7f * size; RV = .42f * size; LL = lineLength; RI = riser; NC = K * M; NL = G * (LS - 1); CONF = NC + NL; CAP = CONF + 1; N = CAP + 1;
        X = new float[N * 3]; V = new float[N * 3]; P = new float[N * 3]; F = new float[N * 3]; W = new float[N]; Wet = new float[N]; cm = new float[M]; sm = new float[M]; for (int m = 0; m < M; m++) { cm[m] = (float)Math.Cos(2 * Math.PI * m / M); sm[m] = (float)Math.Sin(2 * Math.PI * m / M); }
        var a = new System.Collections.Generic.List<int>(); var c = new System.Collections.Generic.List<float[]>(); var t = new System.Collections.Generic.List<int>(); const float st = 2e-7f, so = 3e-4f; float z = size;                    // bigger parachute, softer numbers fit
        Action<int, int, float, float, float> add = (p1, q1, l1, s1, n1) => { a.Add(p1); a.Add(q1); c.Add(new[] { l1, s1, n1 }); };
        for (int k = 0; k < K; k++)
        {
            float s0 = S(k), r = R(k), w = (float)(2 * Math.PI * r / M * 1.045);
            for (int m = 0; m < M; m++)
            {
                bool hem = k == 0 || k == K - 1; add(Id(k, m), Id(k, m + 1), w * (hem ? .965f : 1), st, so); add(Id(k, m), Id(k, m + 2), 2 * w * .97f, 1e-3f, 2e-3f);
                if (k + 1 < K)
                {
                    float ds = S(k + 1) - s0, w1 = (float)(2 * Math.PI * R(k + 1) / M * 1.045), dg = (float)Math.Sqrt(ds * ds + Math.Pow((w + w1) / 2 * .98, 2)); bool seam = m % 2 == 0;
                    add(Id(k, m), Id(k + 1, m), ds * (seam ? .985f : 1.045f), seam ? st : 6e-7f, so); add(Id(k, m), Id(k + 1, m + 1), dg * 1.01f, 4e-6f, 2e-3f); add(Id(k, m + 1), Id(k + 1, m), dg * 1.01f, 4e-6f, 2e-3f);
                    t.AddRange(new[] { Id(k, m), Id(k + 1, m), Id(k, m + 1), Id(k, m + 1), Id(k + 1, m), Id(k + 1, m + 1) });
                }
                if (k + 2 < K) add(Id(k, m), Id(k + 2, m), (S(k + 2) - s0) * .97f, 1e-2f, 1.5e-3f);
            }
        }
        for (int m = 0; m < M / 2; m += 2) add(Id(0, m), Id(0, m + M / 2), 2 * RV, st, 1);
        for (int g = 0; g < G; g++) { int p = Id(K - 1, 2 * g); for (int i = 0; i < LS; i++) { int q = i == LS - 1 ? CONF : NC + g * (LS - 1) + i; add(p, q, LL / LS, 1.5e-7f, 1); p = q; } }
        add(CONF, CAP, RI, 2e-8f, 1);
        // order without neighbours next to each other, so the result does not lean to one side
        int n = c.Count; var col = new int[n]; var used = new System.Collections.Generic.HashSet<int>[N]; for (int i = 0; i < N; i++) used[i] = new System.Collections.Generic.HashSet<int>(); var ord = new int[n];
        for (int i = 0; i < n; i++) { int q = 0; while (used[a[2 * i]].Contains(q) || used[a[2 * i + 1]].Contains(q)) q++; col[i] = q; used[a[2 * i]].Add(q); used[a[2 * i + 1]].Add(q); ord[i] = i; }
        Array.Sort(ord, (p, q) => col[p] != col[q] ? col[p].CompareTo(col[q]) : p.CompareTo(q)); I = new int[2 * n]; L0 = new float[n]; SP = new float[n]; SN = new float[n];
        for (int i = 0; i < n; i++) { int q = ord[i]; I[2 * i] = 3 * a[2 * q]; I[2 * i + 1] = 3 * a[2 * q + 1]; L0[i] = c[q][0]; SP[i] = c[q][1]; SN[i] = c[q][2]; }
        T = t.ToArray(); ring = new float[K]; for (int k = 0; k + 1 < K; k++) ring[k] = S(k + 1) - S(k); gu = new float[T.Length];
        float hh = S(1) - S(0); for (int k = 0; k < K; k++) for (int m = 0; m < M; m++) W[Id(k, m)] = 1 / (float)(2 * Math.PI * Math.Max(R(k), .3f * z) / M * hh * .55);
        for (int i = NC; i < CONF; i++) W[i] = 1 / .06f; W[CONF] = 1 / 3f; W[CAP] = 0; Pack(seed);
    }
    /// folded bundle above the anchor
    public void Pack(int seed)
    {
        var q = new Random(seed); Array.Clear(V, 0, V.Length); Array.Clear(Wet, 0, Wet.Length); Mouth = .02f; Time = seed * 7.3f; X[3 * CAP] = X[3 * CAP + 1] = X[3 * CAP + 2] = 0; X[3 * CONF] = X[3 * CONF + 1] = 0; X[3 * CONF + 2] = RI * .98f;
        for (int g = 0; g < G; g++) for (int i = 0; i < LS - 1; i++) { int j = 3 * (NC + g * (LS - 1) + i); X[j] = .05f * (float)Math.Cos(g); X[j + 1] = .05f * (float)Math.Sin(g); X[j + 2] = RI + LL * .9f * (1 - (i + 1f) / LS); }
        for (int k = 0; k < K; k++) for (int m = 0; m < M; m++) { float r = (m % 2 == 0 ? .26f : .13f) * (float)(1 + .08 * (q.NextDouble() - .5)) * (.45f + .55f * k / (K - 1)) * Size; int j = 3 * Id(k, m); X[j] = r * cm[m]; X[j + 1] = r * sm[m]; X[j + 2] = RI + LL * .9f + (S(K - 1) - S(k)) * .93f; }
    }
    /// several parachutes on one point: each starts a bit to its own side
    public void Lean(double way, double angle)
    {
        double ax = -Math.Sin(way), ay = Math.Cos(way), c = Math.Cos(angle), s = Math.Sin(angle); for (int i = 0; i < CAP; i++) { double x = X[3 * i], y = X[3 * i + 1], z = X[3 * i + 2], d = (ax * x + ay * y) * (1 - c); X[3 * i] = (float)(x * c + ay * z * s + ax * d); X[3 * i + 1] = (float)(y * c - ax * z * s + ay * d); X[3 * i + 2] = (float)(z * c + (ax * y - ay * x) * s); }
    }
    /// same cloth in another quality: the shape is carried over, so nobody sees the change
    public void From(ClothCore o)
    {
        for (int k = 0; k < K; k++) for (int m = 0; m < M; m++)
        {
            float a = (float)k * (o.K - 1) / (K - 1), b = (float)m * o.M / M; int i = Math.Min((int)a, o.K - 2), j = (int)b; float f = a - i, g = b - j; int p = 3 * Id(k, m), q0 = 3 * (i * o.M + j % o.M), q1 = 3 * (i * o.M + (j + 1) % o.M), q2 = q0 + 3 * o.M, q3 = q1 + 3 * o.M;
            for (int c = 0; c < 3; c++) { X[p + c] = (o.X[q0 + c] * (1 - g) + o.X[q1 + c] * g) * (1 - f) + (o.X[q2 + c] * (1 - g) + o.X[q3 + c] * g) * f; V[p + c] = (o.V[q0 + c] * (1 - g) + o.V[q1 + c] * g) * (1 - f) + (o.V[q2 + c] * (1 - g) + o.V[q3 + c] * g) * f; }
            Wet[p / 3] = o.Wet[q0 / 3];
        }
        for (int g = 0; g < G; g++) for (int i = 0; i < LS - 1; i++) { int p = 3 * (NC + g * (LS - 1) + i), q = 3 * (o.NC + (g * o.G / G) * (LS - 1) + i); for (int c = 0; c < 3; c++) { X[p + c] = o.X[q + c]; V[p + c] = o.V[q + c]; } Wet[p / 3] = o.Wet[q / 3]; }
        for (int i = 0; i < 2; i++) for (int c = 0; c < 3; c++) { X[3 * (CONF + i) + c] = o.X[3 * (o.CONF + i) + c]; V[3 * (CONF + i) + c] = o.V[3 * (o.CONF + i) + c]; }
        Mouth = o.Mouth; Time = o.Time; Rad = o.Rad;
    }
    public bool Limit = true;
    /// opening in steps, in metres for size 1; the last one is quick but not a jump
    static readonly float[] TA = { 0, 2.6f, 2.9f, 3.2f, 3.55f, 5.4f, 5.75f, 6.1f, 6.5f, 6.85f, 7.3f, 7.6f, 8.0f, 8.9f }, TB = { .80f, .84f, 1.40f, 1.08f, 1.45f, 1.40f, 2.25f, 1.65f, 2.85f, 2.15f, 3.4f, 2.95f, 3.9f, 6.0f };
    public static float Wide(float t) { if (t >= 8.9f) return 99; int i = 0; while (t > TA[i + 1]) i++; return TB[i] + (TB[i + 1] - TB[i]) * (t - TA[i]) / (TA[i + 1] - TA[i]); }
    /// the wider it is, the less wind the picture may feel: a real one has slowed down by then
    public static float Air(float wide) { float u = Math.Max(0, Math.Min(1, (wide - 1.4f) / 2.6f)); return 40 - 26 * u; }
    /// longest rope compared to how long it should be
    public float Stretch() { float s = 0; for (int g = 0; g < G; g++) { int a = 3 * Id(K - 1, 2 * g), b = 3 * CONF; float x = X[a] - X[b], y = X[a + 1] - X[b + 1], z = X[a + 2] - X[b + 2]; s = Math.Max(s, (float)Math.Sqrt(x * x + y * y + z * z) / LL); } return s; }
    float Water(float x, float y)
    {
        float u = (x - SeaX + SeaR) / (2 * SeaR) * (SeaN - 1), v = (y - SeaY + SeaR) / (2 * SeaR) * (SeaN - 1); u = Math.Min(Math.Max(u, 0), SeaN - 1.001f); v = Math.Min(Math.Max(v, 0), SeaN - 1.001f); int i = (int)u, j = (int)v; float f = u - i, g = v - j; int a = i * SeaN + j;
        return (Sea[a] * (1 - g) + Sea[a + 1] * g) * (1 - f) + (Sea[a + SeaN] * (1 - g) + Sea[a + SeaN + 1] * g) * f;
    }
    /// One tick of dt seconds in n small steps. The anchor moves by (dx,dy,dz) in that time. reef = how wide the skirt may open (metres), fat = 1: closed long and slim, or on water: how much air is gone.
    public unsafe void Tick(float dt, int n, float dx, float dy, float dz, float wx, float wy, float wz, float turb, float reef, float fat)
    {
        bool water = Sea != null; float h = dt / n, ih = 1 / h, ih2 = ih * ih, sz = Size, full = 3.4f * sz; Gusts(turb);
        fixed (float* x = X, v = V, p = P, f = F, wt = Wet, w = W, l0 = L0, spp = SP, snn = SN, g_ = gu) fixed (int* id = I, tr = T)
        for (int it = 0; it < n; it++)
        {
            Time += h; for (int i = 0; i < 3 * N; i++) f[i] = 0; int sk = (K - 1) * M; float cx = 0, cy = 0, cz = 0, tx = 0, ty = 0, tz = 0;
            for (int m = 0; m < M; m++) { int j = 3 * (sk + m); cx += x[j]; cy += x[j + 1]; cz += x[j + 2]; tx += x[3 * m]; ty += x[3 * m + 1]; tz += x[3 * m + 2]; }
            float im = 1f / M; cx *= im; cy *= im; cz *= im; tx = tx * im - cx; ty = ty * im - cy; tz = tz * im - cz; float tl = Sq(tx * tx + ty * ty + tz * tz) + 1e-6f; tx /= tl; ty /= tl; tz /= tl; float rad = 0, wf = 0;
            for (int m = 0; m < M; m++) { int j = 3 * (sk + m); float a = x[j] - cx, b = x[j + 1] - cy, c = x[j + 2] - cz; rad += Sq(a * a + b * b + c * c); wf += wt[sk + m]; }
            rad *= im; float rn = rad / sz, want = rn > .12f ? Math.Min(1, .55f + .45f * rn / 3.4f) : .2f; want *= 1 - (water ? fat : .84f * fat); want *= Math.Max(.04f, 1 - 1.25f * wf * im); Mouth += (want - Mouth) * Math.Min(1, h * (1.1f + 4 * Math.Min(1, rn / 2))); float mouth = Mouth;
            for (int q = 0; q < T.Length; q += 3)
            {
                int ia = tr[q], a = 3 * ia, b = 3 * tr[q + 1], c = 3 * tr[q + 2]; float e0 = x[b] - x[a], e1 = x[b + 1] - x[a + 1], e2 = x[b + 2] - x[a + 2], f0 = x[c] - x[a], f1 = x[c + 1] - x[a + 1], f2 = x[c + 2] - x[a + 2], nx = e1 * f2 - e2 * f1, ny = e2 * f0 - e0 * f2, nz = e0 * f1 - e1 * f0, l = Sq(nx * nx + ny * ny + nz * nz) + 1e-9f, A = .5f * l; l = 1 / l; nx *= l; ny *= l; nz *= l;
                const float t3 = 1 / 3f; float u0 = wx + g_[q] - (v[a] + v[b] + v[c]) * t3, u1 = wy + g_[q + 1] - (v[a + 1] + v[b + 1] + v[c + 1]) * t3, u2 = wz + g_[q + 2] - (v[a + 2] + v[b + 2] + v[c + 2]) * t3, sp = Sq(u0 * u0 + u1 * u1 + u2 * u2) + 1e-6f, un = u0 * nx + u1 * ny + u2 * nz, ua = u0 * tx + u1 * ty + u2 * tz;
                float q_ = .6125f * sp * sp, ca = Math.Max(0, ua / sp), kr = (float)(ia / M) / (K - 1), inner = 1.18f * mouth * ca * (1 + 1.7f * kr * kr * Math.Max(0, 1 - rn / 3.4f)), side = 1 - Math.Abs(un) / sp, pr = q_ * (inner + .52f * side * side * mouth * ca) + .6125f * un * sp * (.55f + .75f * (1 - mouth)), s = .020f * .6125f * sp * A * (1 + 3 * (1 - mouth)) * t3; pr *= A * t3;
                float fx = pr * nx + s * (u0 - un * nx), fy = pr * ny + s * (u1 - un * ny), fz = pr * nz + s * (u2 - un * nz); f[a] += fx; f[a + 1] += fy; f[a + 2] += fz; f[b] += fx; f[b + 1] += fy; f[b + 2] += fz; f[c] += fx; f[c + 1] += fy; f[c + 2] += fz;
            }
            if (water) mouth = Mouth = Math.Min(mouth, 1 - .97f * fat);
            float vx = 0, vy = 0, vz = 0;
            if (fat > 0 && !water) { for (int i = 0; i < 2 * M; i++) { vx += wx - v[3 * i]; vy += wy - v[3 * i + 1]; vz += wz - v[3 * i + 2]; } float o = 1f / (2 * M); vx *= o; vy *= o; vz *= o; float pl = .6125f * fat * 26 * sz * sz * Sq(vx * vx + vy * vy + vz * vz) * o; for (int i = 0; i < 2 * M; i++) { f[3 * i] += pl * vx; f[3 * i + 1] += pl * vy; f[3 * i + 2] += pl * vz; } vx = vy = vz = 0; }
            for (int i = 0; i < NC; i++) { vx += v[3 * i]; vy += v[3 * i + 1]; vz += v[3 * i + 2]; }
            {
                float o = 1f / NC; vx = wx - vx * o; vy = wy - vy * o; vz = wz - vz * o; float sp = Sq(vx * vx + vy * vy + vz * vz) + 1e-6f, ux = vx / sp, uy = vy / sp, uz = vz / sp, d = ux * tx + uy * ty + uz * tz, rs = Math.Max(rad, 3 * sz), kk = .6125f * sp * sp * mouth * rs * rs * 3.14f * .62f * o, ox = (ux - d * tx) * kk, oy = (uy - d * ty) * kk, oz = (uz - d * tz) * kk, ld = .6125f * sp * mouth * rs * rs * 3.14f * .75f * o, lat = vx * tx + vy * ty + vz * tz, a0 = ld * (vx - lat * tx), a1 = ld * (vy - lat * ty), a2 = ld * (vz - lat * tz);
                for (int k = 0, i = 0; k < K; k++) { float c = 1.6f - 3.2f * k / (K - 1), b0 = ox * c + a0, b1 = oy * c + a1, b2 = oz * c + a2; for (int m = 0; m < M; m++, i += 3) { f[i] += b0; f[i + 1] += b1; f[i + 2] += b2; } }
            }
            for (int i = 0; i < CAP; i++)
            {
                int j = 3 * i; float gg = i >= NC ? 9.81f : 9.81f * (.16f + (water ? wt[i] + 1.3f * fat : 0)), wi = w[i];
                if (i >= NC && i < CONF) { float u0 = wx - v[j], u1 = wy - v[j + 1], u2 = wz - v[j + 2], sp = .010f * Sq(u0 * u0 + u1 * u1 + u2 * u2); f[j] += sp * u0; f[j + 1] += sp * u1; f[j + 2] += sp * u2; }
                v[j] += h * f[j] * wi; v[j + 1] += h * f[j + 1] * wi; v[j + 2] += h * (f[j + 2] * wi - gg); p[j] = x[j] + h * v[j]; p[j + 1] = x[j + 1] + h * v[j + 1]; p[j + 2] = x[j + 2] + h * v[j + 2];
            }
            float part = (it + 1f) / n; p[3 * CAP] = dx * part; p[3 * CAP + 1] = dy * part; p[3 * CAP + 2] = dz * part; float push = water ? 1 + 60 * fat : 1;
            for (int q = 0, e = L0.Length; q < e; q++)
            {
                int a = id[2 * q], b = id[2 * q + 1]; float d0 = p[b] - p[a], d1 = p[b + 1] - p[a + 1], d2 = p[b + 2] - p[a + 2], l = Sq(d0 * d0 + d1 * d1 + d2 * d2) + 1e-9f, c = l - l0[q]; if (c <= 0 && snn[q] >= 1) continue;
                float al = (c > 0 ? spp[q] : snn[q] * push) * ih2, wa = w[a / 3], wb = w[b / 3], lam = c / (wa + wb + al), s = lam / l; if (q == e - 1) Pull = lam * ih2; wa *= s; wb *= s; p[a] += wa * d0; p[a + 1] += wa * d1; p[a + 2] += wa * d2; p[b] -= wb * d0; p[b + 1] -= wb * d1; p[b + 2] -= wb * d2;
            }
            if (reef < 2.2f * full) for (int m = 0; m < M; m++)
            {
                int j = 3 * (sk + m); float d0 = p[j] - cx, d1 = p[j + 1] - cy, l = Sq(d0 * d0 + d1 * d1) + 1e-9f; double o = 2 * Math.PI * m / M; float lim = reef * (float)(1 + .20 * Math.Sin(2 * o + 2.1 * Time) + .13 * Math.Sin(3 * o - 3.7 * Time) + .06 * Math.Sin(5 * o + 9 * Time)); if (l > lim) { float s = (l - lim) / l * .35f; p[j] -= d0 * s; p[j + 1] -= d1 * s; }
            }
            if (Limit)
            {
                // ropes are ropes: never longer than they are
                int cf = 3 * CONF, cp = 3 * CAP; float d0 = p[cf] - p[cp], d1 = p[cf + 1] - p[cp + 1], d2 = p[cf + 2] - p[cp + 2], l = Sq(d0 * d0 + d1 * d1 + d2 * d2); if (l > RI * 1.01f) { float s = RI * 1.01f / l; p[cf] = p[cp] + d0 * s; p[cf + 1] = p[cp + 1] + d1 * s; p[cf + 2] = p[cp + 2] + d2 * s; }
                for (int g = 0; g < G; g++)
                {
                    int a = 3 * (sk + 2 * g); d0 = p[a] - p[cf]; d1 = p[a + 1] - p[cf + 1]; d2 = p[a + 2] - p[cf + 2]; l = Sq(d0 * d0 + d1 * d1 + d2 * d2); float lm = LL * 1.012f; if (l > lm) { float s = lm / l - 1; p[a] += d0 * s; p[a + 1] += d1 * s; p[a + 2] += d2 * s; }
                    // and the cloth between top and edge cannot grow either
                    for (int k = K - 2; k >= 0; k--) { int e = 3 * (k * M + 2 * g), q = e + 3 * M; d0 = p[e] - p[q]; d1 = p[e + 1] - p[q + 1]; d2 = p[e + 2] - p[q + 2]; l = Sq(d0 * d0 + d1 * d1 + d2 * d2); lm = ring[k] * 1.03f; if (l > lm) { float s = (lm / l - 1) * .5f; p[e] += d0 * s; p[e + 1] += d1 * s; p[e + 2] += d2 * s; } }
                }
            }
            Order(p, tx, ty, tz, water ? .6f * Math.Max(0, 1 - 1.5f * fat) : 1); if (!water && rn < 2.5f) Order(p, tx, ty, tz, 1);
            float[] wl = Walls; if (wl != null) for (int o = 0; o + 5 < wl.Length; o += 6)
            {
                float qx = wl[o], qy = wl[o + 1], qz = wl[o + 2], nx = wl[o + 3], ny = wl[o + 4], nz = wl[o + 5]; for (int i = 0; i < 3 * NC; i += 3) { float d = (p[i] - qx) * nx + (p[i + 1] - qy) * ny + (p[i + 2] - qz) * nz; if (d > 0) { d *= .25f; p[i] -= d * nx; p[i + 1] -= d * ny; p[i + 2] -= d * nz; } }
            }
            if (water) for (int i = 0; i <= CONF; i++)
            {
                int j = 3 * i; float w0 = Water(p[j], p[j + 1]), hs = (float)((i * 2654435761L) % 1000) / 1000f, lo = i < NC ? (i / M < K - 2 ? w0 + .075f + .09f * hs * hs : w0 - .02f + .06f * hs) : w0 + .02f - .45f * wt[i] * (.35f + .65f * hs);
                if (p[j + 2] < w0 + .20f) wt[i] = Math.Min(1, wt[i] + h * (i < NC ? 1.6f : .55f)); else if (wt[i] > 0 && i < NC) wt[i] = Math.Max(0, wt[i] - h * .05f);
                if (p[j + 2] < lo) { p[j + 2] += (lo - p[j + 2]) * .30f; p[j] = p[j] * .97f + x[j] * .03f; p[j + 1] = p[j + 1] * .97f + x[j + 1] * .03f; } else if (wt[i] > .5f && p[j + 2] < w0 + .35f) p[j + 2] -= (p[j + 2] - lo) * .020f;
            }
            Rad = rad; float vm = .9998f * ih; for (int i = 0; i < 3 * N; i++) { v[i] = (p[i] - x[i]) * vm; x[i] = p[i]; }
        }
        for (int i = 0; i < N; i++) { X[3 * i] -= dx; X[3 * i + 1] -= dy; X[3 * i + 2] -= dz; }
        SeaX -= dx; SeaY -= dy;
    }
    static float Sq(float a) { return (float)Math.Sqrt(a); }
    /// moving air, once per tick and triangle
    void Gusts(float w)
    {
        double t = Time; for (int q = 0; q < T.Length; q += 3)
        {
            double x = X[3 * T[q]] / Size, y = X[3 * T[q] + 1] / Size, z = X[3 * T[q] + 2] / Size;
            gu[q] = w * (float)(.9 * Math.Sin(.61 * x + 1.3 * t + .4 * z) + .7 * Math.Sin(.83 * y - 1.7 * t + 1.1) + .5 * Math.Sin(1.9 * x + 1.4 * y - 3.9 * t)); gu[q + 1] = w * (float)(.9 * Math.Sin(.57 * y + 1.1 * t + 2) + .7 * Math.Sin(.79 * x + 1.9 * t + .3 * z) + .5 * Math.Sin(2.1 * y - 1.2 * x + 4.3 * t)); gu[q + 2] = w * (float)(.8 * Math.Sin(.7 * x + .6 * y + 2.3 * t) + .5 * Math.Sin(2.3 * x - 1.7 * y - 5.1 * t));
        }
    }
    /// fabric cannot pass through itself: every point keeps its place between its neighbours
    unsafe void Order(float* p, float tx, float ty, float tz, float soft)
    {
        if (soft <= 0) return; float ax = Math.Abs(tx) < .7f ? 1 : 0, ay = 1 - ax, e0 = ay * tz, e1 = -ax * tz, e2 = ax * ty - ay * tx, l = 1 / Sq(e0 * e0 + e1 * e1 + e2 * e2); e0 *= l; e1 *= l; e2 *= l; float f0 = ty * e2 - tz * e1, f1 = tz * e0 - tx * e2, f2 = tx * e1 - ty * e0, tl = (float)Math.Tan(.46 * 2 * Math.PI / M), mn = .05f * Size;
        for (int i = 0; i < (K - 1) * M; i++) { int a = 3 * i, b = a + 3 * M; float d = (p[a] - p[b]) * tx + (p[a + 1] - p[b + 1]) * ty + (p[a + 2] - p[b + 2]) * tz; if (d < .004f) { float c = (.004f - d) * .5f * soft; p[a] += c * tx; p[a + 1] += c * ty; p[a + 2] += c * tz; p[b] -= c * tx; p[b + 1] -= c * ty; p[b + 2] -= c * tz; } }
        for (int k = 0; k < K; k++)
        {
            int o = 3 * k * M; float cx = 0, cy = 0, cz = 0, sc = 0, ss = 0; for (int m = 0; m < M; m++) { int j = o + 3 * m; cx += p[j]; cy += p[j + 1]; cz += p[j + 2]; }
            cx /= M; cy /= M; cz /= M;
            for (int m = 0; m < M; m++) { int j = o + 3 * m; float x = p[j] - cx, y = p[j + 1] - cy, z = p[j + 2] - cz, u = x * e0 + y * e1 + z * e2, v = x * f0 + y * f1 + z * f2; sc += u * cm[m] + v * sm[m]; ss += v * cm[m] - u * sm[m]; }
            float n = 1 / (Sq(sc * sc + ss * ss) + 1e-12f); sc *= n; ss *= n;
            for (int m = 0; m < M; m++)
            {
                int j = o + 3 * m; float x = p[j] - cx, y = p[j + 1] - cy, z = p[j + 2] - cz, u = x * e0 + y * e1 + z * e2, v = x * f0 + y * f1 + z * f2, c = sc * cm[m] - ss * sm[m], s = ss * cm[m] + sc * sm[m], rr = u * c + v * s, tt = v * c - u * s, r2 = Math.Max(rr, mn), lim = tl * r2, t2 = Math.Max(-lim, Math.Min(lim, tt)); if (r2 == rr && t2 == tt) continue;
                float du = ((r2 - rr) * c - (t2 - tt) * s) * soft, dv = ((r2 - rr) * s + (t2 - tt) * c) * soft; p[j] += du * e0 + dv * f0; p[j + 1] += du * e1 + dv * f1; p[j + 2] += du * e2 + dv * f2;
            }
        }
    }
}
