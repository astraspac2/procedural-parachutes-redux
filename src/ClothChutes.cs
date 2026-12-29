using System; using System.Collections.Generic; using System.IO; using System.Threading; using UnityEngine; using KSP.UI.Screens;
// Realistic cloth for KSP's parachutes. Only the look: braking, crafts and saves stay exactly as they are. No part is changed, so it can be taken out at any time.
public static class ClothSet
{
    public static bool On = true, Auto = false; public static int Quality = 2, Target = 30, Level = 2; public static readonly string[] Names = { "Low", "Medium", "High" };
    public static readonly int[] Panels = { 12, 16, 24 }, Rings = { 9, 11, 15 }, Rate = { 240, 360, 480 }, Around = { 48, 64, 96 }, Per = { 2, 2, 2 };
    static string Where { get { return KSPUtil.ApplicationRootPath + "GameData/ProceduralParachutesRedux/PluginData/settings.cfg"; } }
    public static void Load() { try { var n = ConfigNode.Load(Where); if (n == null) return; n.TryGetValue("on", ref On); n.TryGetValue("auto", ref Auto); n.TryGetValue("quality", ref Quality); n.TryGetValue("target", ref Target); Quality = Mathf.Clamp(Quality, 0, 2); Target = Mathf.Clamp(Target, 15, 144); } catch (Exception e) { Debug.LogWarning("[ClothChutes] settings: " + e.Message); } Level = Quality; }
    public static void Save() { try { Directory.CreateDirectory(Path.GetDirectoryName(Where)); var n = new ConfigNode(); n.AddValue("on", On); n.AddValue("auto", Auto); n.AddValue("quality", Quality); n.AddValue("target", Target); n.Save(Where); } catch (Exception e) { Debug.LogWarning("[ClothChutes] settings: " + e.Message); } }
}
public class ClothView : MonoBehaviour
{
    static readonly Dictionary<string, float[]> Sizes = new Dictionary<string, float[]>(); static Material cloth, line;
    ModuleParachute mod; Transform canopy; Renderer[] stock; Vector3 anchor; ClothCore core; ClothSkin skin; GameObject go; Mesh mesh; Vector3[] vp, vn; int level = -1; float clock, lie, lieTime, seen; bool shown, failed, own; volatile bool busy, ready; volatile string error; int warm;
    public Vector3 Mid; public bool Active { get { return shown; } } public Vector3 AnchorWorld { get { return mod.part.partTransform.TransformPoint(anchor); } }
    public float[] Dim; public int Index, Count = 1; public static int Working; public static float Ms;
    public void Init(ModuleParachute m, int index) { mod = m; Index = index; canopy = m.part.FindModelTransform(m.canopyName); if (canopy == null) { failed = true; return; } stock = canopy.GetComponentsInChildren<Renderer>(true); anchor = m.part.partTransform.InverseTransformPoint(canopy.position); }
    /// how big the normal parachute is when fully open: its own animation is asked once
    float[] Measure()
    {
        string key = mod.part.partInfo.name + "/" + mod.canopyName; float[] d; if (Sizes.TryGetValue(key, out d)) return d; d = new[] { 1f, 15.5f }; Animation an = mod.Anim; Transform pt = mod.part.partTransform;
        if (an != null && an[mod.fullyDeployedAnimation] != null)
        {
            var keep = new List<object[]>(); foreach (AnimationState s in an) keep.Add(new object[] { s, s.enabled, s.weight, s.time, s.speed }); Quaternion rot = canopy.localRotation;
            foreach (object[] k in keep) ((AnimationState)k[0]).enabled = false; AnimationState f = an[mod.fullyDeployedAnimation]; f.enabled = true; f.weight = 1; f.normalizedTime = 1; an.Sample(); Vector3 o = canopy.position, axis = Vector3.zero; var P = new List<Vector3>(); var each = new List<float[]>();
            foreach (Renderer r in stock) { P.Clear(); Mesh me = null; Matrix4x4 to = r.transform.localToWorldMatrix; var sk = r as SkinnedMeshRenderer; if (sk != null) { me = new Mesh(); sk.BakeMesh(me); to = Matrix4x4.TRS(r.transform.position, r.transform.rotation, Vector3.one); } else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) me = mf.sharedMesh; } if (me == null || !me.isReadable) { if (me != null) { Bounds q = r.bounds; P.Add(q.max); P.Add(q.min); } continue; } foreach (Vector3 v in me.vertices) P.Add(to.MultiplyPoint3x4(v)); if (sk != null) Destroy(me); each.Add(Size(P, o)); }
            // every wide piece is a canopy of its own, thin ones are only ropes
            float most = 0; foreach (float[] e in each) most = Mathf.Max(most, e[1]); var all = new List<float>(); foreach (float[] e in each) if (e[0] > .5f && e[1] > .2f && e[1] > .5f * most && e[1] > .10f * e[0]) { float size = e[1] / 4.5f; all.Add(size); all.Add(Mathf.Max(e[0] - 3.7f * size, 1.5f * e[1])); } if (all.Count > 0 && all.Count <= 16) d = all.ToArray();
            foreach (object[] k in keep) { var s = (AnimationState)k[0]; s.enabled = (bool)k[1]; s.weight = (float)k[2]; s.time = (float)k[3]; s.speed = (float)k[4]; } an.Sample(); canopy.localRotation = rot;
        }
        Sizes[key] = d; Debug.Log("[ClothChutes] " + key + ": " + (d.Length / 2) + " canopies, " + (d[0] * 9).ToString("0.0") + " m wide, lines " + d[1].ToString("0.0") + " m"); return d;
    }
    /// height and half width of one piece, seen from the point where it hangs
    static float[] Size(List<Vector3> P, Vector3 o)
    {
        Vector3 axis = Vector3.zero; foreach (Vector3 v in P) axis += v - o; if (P.Count < 3 || axis.sqrMagnitude < 1e-4f) return new float[2]; axis.Normalize(); float h = 0, w = 0; for (int k = 0; k < 2; k++) { h = 0; w = 0; foreach (Vector3 v in P) h = Mathf.Max(h, Vector3.Dot(v - o, axis)); if (k == 0) { Vector3 top = Vector3.zero; int n = 0; foreach (Vector3 v in P) if (Vector3.Dot(v - o, axis) > .6f * h) { top += v - o; n++; } if (n > 0) axis = top.normalized; continue; } foreach (Vector3 v in P) w = Mathf.Max(w, (v - o - axis * Vector3.Dot(v - o, axis)).magnitude); } return new[] { h, w };
    }
    void Build(int lv)
    {
        var c = new ClothCore(ClothSet.Panels[lv], ClothSet.Rings[lv], Dim[0], Dim[1] * .88f, Dim[1] * .12f, 4 + Index + (int)(mod.part.flightID % 5)); if (core != null) c.From(core); else if (Count > 1) c.Lean(2 * Math.PI * Index / Count + .5, .16); core = c; skin = new ClothSkin(c, ClothSet.Around[lv], ClothSet.Per[lv]); level = lv;
        if (go == null) { go = new GameObject("ClothChute"); go.layer = mod.part.gameObject.layer; mesh = new Mesh(); mesh.MarkDynamic(); go.AddComponent<MeshFilter>().sharedMesh = mesh; Looks(); var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = new[] { cloth, line }; }
        mesh.Clear(); vp = new Vector3[skin.Count]; vn = new Vector3[skin.Count]; var uv = new Vector2[skin.Count]; for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(skin.Uv[2 * i], skin.Uv[2 * i + 1]); skin.Make(core); Copy(); mesh.vertices = vp; mesh.normals = vn; mesh.uv = uv; mesh.subMeshCount = 2; mesh.SetTriangles(skin.CanopyTris, 0); mesh.SetTriangles(skin.LineTris, 1); mesh.RecalculateBounds();
    }
    static void Looks()
    {
        if (cloth != null) return; Shader s = Shader.Find("KSP/Diffuse") ?? Shader.Find("Diffuse"); cloth = new Material(s); Texture2D t = GameDatabase.Instance.GetTexture("ProceduralParachutesRedux/Textures/fabric", false); if (t != null) { cloth.mainTexture = t; t.anisoLevel = 8; } line = new Material(s); line.mainTexture = Texture2D.whiteTexture; line.color = new Color(.62f, .60f, .55f);
    }
    void Copy() { float[] p = skin.Pos, n = skin.Nor; for (int i = 0, j = 0; i < vp.Length; i++, j += 3) { vp[i].x = p[j]; vp[i].y = p[j + 1]; vp[i].z = p[j + 2]; vn[i].x = n[j]; vn[i].y = n[j + 1]; vn[i].z = n[j + 2]; } }
    public void Stop() { if (go != null) go.SetActive(false); shown = false; if (stock != null && own) { foreach (Renderer r in stock) if (r != null) r.enabled = true; own = false; } }
    void Drop() { if (busy) return; Stop(); core = null; skin = null; level = -1; clock = lie = lieTime = 0; ready = lying = false; level_ = -99; }
    void OnDestroy() { Stop(); if (go != null) Destroy(go); if (mesh != null) Destroy(mesh); }
    void LateUpdate()
    {
        if (failed || mod == null || mod.part == null || mod.vessel == null) return; if (error != null) { Debug.LogError("[ClothChutes] " + error); error = null; failed = true; Stop(); return; }
        var st = mod.deploymentState; bool open = st == ModuleParachute.deploymentStates.SEMIDEPLOYED || st == ModuleParachute.deploymentStates.DEPLOYED, down = mod.vessel.LandedOrSplashed; if (down && core != null) lying = true; else if (lying && mod.vessel.srfSpeed > 12 && mod.vessel.heightFromTerrain > 30) lying = false; down = lying; bool rest = st == ModuleParachute.deploymentStates.CUT && core != null && lieTime < 180 && (lying || mod.vessel.altitude < 80 || mod.vessel.heightFromTerrain > 0 && mod.vessel.heightFromTerrain < 80);      // KSP often cuts it just before or after touchdown: the cloth stays
        if (!ClothSet.On || !(open || rest)) { if (core != null || shown) Drop(); return; }
        if (core == null)
        {
            float[] all = Measure(); Count = all.Length / 2; if (Index == 0 && !split) { split = true; for (int i = 1; i < Count; i++) ClothMain.More(mod, i); } Dim = new[] { all[2 * Index], all[2 * Index + 1] }; Build(ClothSet.Level); bool already = mod.lerpDone(st); clock = already ? 9 : (st == ModuleParachute.deploymentStates.DEPLOYED ? 3.4f : 0); warm = already ? 420 : 0;
        }
        if (busy) return;                                                                                     // the cloth is still being calculated: the last picture stays, the game never waits
        if (ready) { ready = false; Copy(); mesh.vertices = vp; mesh.normals = vn; mesh.RecalculateBounds(); Working++; }
        if (level != ClothSet.Level && warm == 0) Build(ClothSet.Level);
        Vector3 up = mod.vessel.upAxis, pos = AnchorWorld, fwd = Vector3.ProjectOnPlane(mod.vessel.mainBody.transform.up, up).normalized; if (fwd.sqrMagnitude < .5f) fwd = Vector3.ProjectOnPlane(Vector3.forward, up).normalized; Quaternion q = Quaternion.LookRotation(fwd, up), inv = Quaternion.Inverse(q); go.transform.position = pos; go.transform.rotation = q;
        bool vis = warm == 0; if (go.activeSelf != vis) go.SetActive(vis); shown = vis; if (vis) { own = true; foreach (Renderer r in stock) if (r != null && r.enabled) r.enabled = false; }
        float dt = Mathf.Min(Time.deltaTime, .1f); if (Time.timeScale == 0 || dt <= 0) return; clock += dt; if (st == ModuleParachute.deploymentStates.SEMIDEPLOYED && clock > 5.3f) clock = 3.7f; else if (st == ModuleParachute.deploymentStates.DEPLOYED && clock < 3.4f) clock = 3.4f;
        Vector3 v = mod.vessel.packed || down ? Vector3.zero : inv * (Vector3)mod.vessel.srf_velocity; float sp = v.magnitude, max = ClothCore.Air(ClothCore.Wide(clock)); if (sp > max) v *= max / sp; float w = down ? 99 : ClothCore.Wide(clock), fat = w > 9 ? 0 : Mathf.Clamp01((2.9f - w) / 1.9f), wx = .4f, wz = .1f; core.Sea = null;
        if (down)
        {
            lieTime += dt; lie = Mathf.SmoothStep(0, 1, Mathf.Clamp01((lieTime - 3.4f) / 4.6f)); fat = lie; wx = 2.4f * Mathf.Max(.12f, 1 - Mathf.Max(0, lieTime - 5) / 3.5f); wz = .7f; float h = (float)FlightGlobals.getAltitudeAtPos(pos); RaycastHit hit; if (!mod.vessel.Splashed && Physics.Raycast(pos + up * .5f, -up, out hit, 60, 1 << 15)) h = hit.distance - .5f;
            // the waves lift the capsule, and the sea around it with it: KSP knows the height of the water at every floating part
            if (mod.vessel.Splashed) { float sum = 0; int n = 0; foreach (Part q0 in mod.vessel.parts) if (q0.partBuoyancy != null && q0.partBuoyancy.splashed) { sum += (float)q0.partBuoyancy.waterLevel; n++; } float now = n > 0 ? sum / n : 0; if (float.IsNaN(now) || Mathf.Abs(now) > 12) now = 0; level_ = level_ < -90 ? now : Mathf.Lerp(level_, now, Mathf.Min(1, dt * 4)); h -= level_ + .22f; }
            if (sea == null) sea = new float[4]; sea[0] = sea[1] = sea[2] = sea[3] = -h; core.Sea = sea; core.SeaN = 2; core.SeaR = 60; core.SeaX = core.SeaY = 0;
        }
        core.Walls = ClothMain.Walls(this, pos, inv); int ticks = Mathf.Max(1, Mathf.CeilToInt(dt * 60 - .01f)), rate = ClothSet.Rate[level]; float each = dt / ticks; int steps = Mathf.Max(2, Mathf.CeilToInt(each * rate)); if (warm > 0) { ticks = 60; each = 1 / 60f; steps = Mathf.CeilToInt(rate / 60f); warm -= 60; if (warm < 0) warm = 0; v = new Vector3(0, -8, 0); }
        float reef = w > 9 ? 999 : w * Dim[0]; ClothCore c = core; ClothSkin k = skin; Camera eye = FlightCamera.fetch != null ? FlightCamera.fetch.mainCamera : null; float far = eye == null ? 0 : (eye.transform.position - pos).magnitude; k.LineR = Mathf.Max(.011f * Mathf.Sqrt(Dim[0]), eye == null ? 0 : .62f * far * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad) / Mathf.Max(400, Screen.height) * 1.6f); /* ropes never get thinner than the picture can show */ busy = true; float dx = v.x * each, dy = v.z * each, dz = v.y * each;
        ThreadPool.QueueUserWorkItem(o =>
        {
            try { long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); for (int i = 0; i < ticks; i++) c.Tick(each, steps, dx, dy, dz, wx, wz, 0, .28f, reef, fat); if (float.IsNaN(c.X[0]) || float.IsInfinity(c.X[0])) c.Pack(4); k.Make(c); Ms = Ms * .95f + .05f * (float)(1000.0 * (System.Diagnostics.Stopwatch.GetTimestamp() - t0) / System.Diagnostics.Stopwatch.Frequency); ready = true; } catch (Exception e) { error = e.ToString(); }
            busy = false;
        });
        int a_ = 3 * (core.K / 2) * core.M; Vector3 mid = Vector3.zero; for (int i = 0; i < core.M; i += 4) mid += vp[(skin.Down / 2) * (skin.Around + 1) + i * skin.Around / core.M]; Mid = pos + q * (mid * (4f / core.M));
    }
    float[] sea; bool split, lying; float level_ = -99;
}
public static class ChuteExt
{
    /// true when the parachute was already open while loading: then no opening is shown
    public static bool lerpDone(this ModuleParachute m, ModuleParachute.deploymentStates s) { return s == ModuleParachute.deploymentStates.DEPLOYED && Time.timeSinceLevelLoad < 8; }
}
[KSPAddon(KSPAddon.Startup.Flight, false)]
public class ClothMain : MonoBehaviour
{
    static readonly List<ClothView> All = new List<ClothView>(); ApplicationLauncherButton button; bool show; Rect win = new Rect(-1, 120, 270, 10); float scan, slow, fast, fps = 60; static Texture2D icon;
    void Awake() { All.Clear(); ClothSet.Load(); GameEvents.onGUIApplicationLauncherReady.Add(Ready); GameEvents.onGUIApplicationLauncherDestroyed.Add(Gone); if (ApplicationLauncher.Ready) Ready(); }
    void OnDestroy() { GameEvents.onGUIApplicationLauncherReady.Remove(Ready); GameEvents.onGUIApplicationLauncherDestroyed.Remove(Gone); Gone(); All.Clear(); }
    void Ready() { if (button != null || ApplicationLauncher.Instance == null) return; if (icon == null) icon = GameDatabase.Instance.GetTexture("ProceduralParachutesRedux/Textures/icon", false) ?? Texture2D.whiteTexture; button = ApplicationLauncher.Instance.AddModApplication(() => show = true, () => show = false, null, null, null, null, ApplicationLauncher.AppScenes.FLIGHT, icon); }
    void Gone() { if (button != null && ApplicationLauncher.Instance != null) ApplicationLauncher.Instance.RemoveModApplication(button); button = null; }
    void Update()
    {
        if ((scan -= Time.unscaledDeltaTime) < 0) { scan = .5f; All.RemoveAll(q => q == null); foreach (Vessel v in FlightGlobals.VesselsLoaded) foreach (Part p in v.parts) { if (p.GetComponent<ClothView>() != null) continue; foreach (PartModule m in p.Modules) { var c = m as ModuleParachute; if (c != null && c.Anim != null) { var w = p.gameObject.AddComponent<ClothView>(); w.Init(c, 0); All.Add(w); break; } } } }
        float d = Mathf.Clamp(Time.unscaledDeltaTime, .001f, 1); fps += (1 / d - fps) * Mathf.Min(1, d * .8f); if (!ClothSet.Auto) { ClothSet.Level = ClothSet.Quality; return; }
        bool any = false; foreach (ClothView w in All) any |= w != null && w.Active; if (!any) return; if (fps < ClothSet.Target) { slow += d; fast = 0; } else if (fps > ClothSet.Target * 1.3f) { fast += d; slow = 0; } else slow = fast = 0;
        if (slow > 3 && ClothSet.Level > 0) { ClothSet.Level--; slow = 0; } if (fast > 10 && ClothSet.Level < 2) { ClothSet.Level++; fast = 0; }
    }
    public static void More(ModuleParachute m, int i) { var w = m.part.gameObject.AddComponent<ClothView>(); w.Init(m, i); All.Add(w); }
    /// between two parachutes stands a wall that neither can cross
    public static float[] Walls(ClothView me, Vector3 pos, Quaternion inv)
    {
        List<float> o = null; foreach (ClothView w in All)
        {
            if (w == null || w == me || !w.Active) continue; Vector3 a = me.Mid, b = w.Mid; if ((a - b).sqrMagnitude > 900 * Mathf.Max(1, me.Dim[0] * me.Dim[0])) continue; Vector3 d = b - a + (w.AnchorWorld - me.AnchorWorld) * .5f; if (d.sqrMagnitude < 1e-4f) d = Quaternion.AngleAxis(120 * (w.Index - me.Index) + 40, Vector3.up) * Vector3.right * .1f * (me.Index < w.Index ? 1 : -1); Vector3 n = inv * d.normalized, m = inv * ((a + b) * .5f - pos); m -= n * .03f; if (o == null) o = new List<float>(); o.Add(m.x); o.Add(m.z); o.Add(m.y); o.Add(n.x); o.Add(n.z); o.Add(n.y);
        }
        return o == null ? null : o.ToArray();
    }
    void OnGUI() { if (!show) return; GUI.skin = HighLogic.Skin; if (win.x < 0) win.x = Screen.width - 330; win = GUILayout.Window(734215, win, Draw, "Procedural Parachutes Redux"); win.x = Mathf.Clamp(win.x, 0, Screen.width - win.width); win.y = Mathf.Clamp(win.y, 0, Screen.height - 60); }
    void Draw(int id)
    {
        bool on = GUILayout.Toggle(ClothSet.On, ClothSet.On ? " Realistic cloth: ON" : " Realistic cloth: OFF (normal KSP)"); if (on != ClothSet.On) { ClothSet.On = on; ClothSet.Save(); }
        GUI.enabled = ClothSet.On; GUILayout.Label("Quality"); GUILayout.BeginHorizontal(); for (int i = 0; i < 3; i++) if (GUILayout.Toggle(!ClothSet.Auto && ClothSet.Quality == i, ClothSet.Names[i], "Button") && (ClothSet.Auto || ClothSet.Quality != i)) { ClothSet.Auto = false; ClothSet.Quality = i; ClothSet.Save(); } if (GUILayout.Toggle(ClothSet.Auto, "Auto", "Button") && !ClothSet.Auto) { ClothSet.Auto = true; ClothSet.Save(); } GUILayout.EndHorizontal();
        if (ClothSet.Auto) { GUILayout.Label("Stay above " + ClothSet.Target + " FPS   (now " + fps.ToString("0") + ", " + ClothSet.Names[ClothSet.Level] + ")"); int t = Mathf.RoundToInt(GUILayout.HorizontalSlider(ClothSet.Target, 15, 120) / 5) * 5; if (t != ClothSet.Target) { ClothSet.Target = t; ClothSet.Save(); } }
        GUI.enabled = true; GUI.DragWindow();
    }
}
