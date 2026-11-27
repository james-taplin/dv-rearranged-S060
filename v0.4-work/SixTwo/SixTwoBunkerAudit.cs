#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Offline 0-6-2 bunker audit on exact installed S060 geometry: LMS split
// LOD0/LOD1 parts, whole LOD2/LOD3 shells, cab interior (normal/exploded),
// native colliders, rear beam equipment, native buffer compression and
// coupled spacing, native coal stages/refill and resource capacity, and
// exact restoration. No rail physics, gameplay or rendering in game is run.
public static class SixTwoBunkerAudit
{
    [Serializable] public class Shape { public string type; public bool isTrigger; public Vector3 center, size; public float radius, height; public int direction; }
    [Serializable] public class Node { public string name, mesh, meshCollider; public int parent; public bool active; public Vector3 position, scale; public Quaternion rotation; public Shape[] colliders; }
    [Serializable] public class Entry { public string name; public bool readable; public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles; }
    [Serializable] public class Data { public float coalCapacity, waterCapacity; public Node[] car, interior, explodedInterior, external; public Entry[] meshes; public string sha256; }
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private const float Front = -3.499817f, NativeRear = -4.211569f, Factor = 1.2f, Extension = (Front - NativeRear) * (Factor - 1);
    private static int checks;
    private static readonly List<string> failures = new List<string>();
    private static readonly List<Object> owned = new List<Object>();
    private static readonly Dictionary<string, float> measured = new Dictionary<string, float>();
    private static string managed, mods;
    private static void Check(bool value, string message) { checks++; if (!value) failures.Add(message); }
    private static void Measure(string name, float value) { measured[name] = value; }
    private static float Z(float z) => z >= Front ? z : z >= NativeRear ? Front + (z - Front) * Factor : z - Extension;

    public static void RunBatch()
    {
        string output = Environment.GetEnvironmentVariable("S060_SIXTWO_OUTPUT"); Directory.CreateDirectory(output);
        string runtime = Environment.GetEnvironmentVariable("S060_SIXTWO_RUNTIME");
        string fixturePath = Environment.GetEnvironmentVariable("S060_SIXTWO_FIXTURE");
        bool baseline = Environment.GetEnvironmentVariable("S060_SIXTWO_BASELINE") == "1";
        managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED"); mods = Environment.GetEnvironmentVariable("S060_AUDIT_MODS");
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            var sim = Assembly.LoadFrom(Path.Combine(managed, "DV.Simulation.dll"));
            var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
            Assembly.LoadFrom(Path.Combine(mods, "DVCarChanger", "CarChanger.Game.dll"));
            var mod = Assembly.LoadFrom(runtime);
            var logger = Assembly.LoadFrom(Path.Combine(managed, "UnityModManager", "UnityModManager.dll")).GetType("UnityModManagerNet.UnityModManager+ModEntry+ModLogger", true);
            mod.GetType("RearrangedS060.Main", true).GetField("<Logger>k__BackingField", All).SetValue(null, Activator.CreateInstance(logger, "0-6-2 bunker offline audit"));
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(fixturePath));
            Check(data.coalCapacity == 1200f && data.waterCapacity == 4500f, "Fixture reads the installed native S060 coal/water container capacities");
            Measure("nativeCoalCapacityKg", data.coalCapacity); Measure("nativeWaterCapacityKg", data.waterCapacity);
            var meshes = data.meshes.ToDictionary(m => m.name, m => m);
            foreach (bool reparented in new[] { true, false }) foreach (float yaw in new[] { 0f, 73f })
                Validate(game, sim, mod, logger, data, meshes, reparented, yaw, output, baseline);
            File.WriteAllText(Path.Combine(output, "sixtwo-bunker-validation.json"),
                "{\"passed\":" + (failures.Count == 0 ? "true" : "false") + ",\"checks\":" + checks +
                ",\"runtimeSha256\":\"" + Hash(runtime) + "\",\"fixtureSha256\":\"" + Hash(fixturePath) + "\",\"nativeAssetsSha256\":\"" + data.sha256 +
                "\",\"measurements\":{" + string.Join(",", measured.Select(m => "\"" + m.Key + "\":" + m.Value.ToString("R", CultureInfo.InvariantCulture))) +
                "},\"nativeGeometry\":true,\"gameplayValidated\":false,\"failures\":[" + string.Join(",", failures.Distinct().Select(s => "\"" + s.Replace("\"", "'") + "\"")) + "]}");
            // A baseline core has no bunker owner: it must fail the bunker checks.
            EditorApplication.Exit(baseline ? (failures.Contains("0-6-2 bunker owner exists in the runtime") && failures.Contains("Bunker shell is 1.2x native about the fixed cab back plate") ? 0 : 1) : (failures.Count == 0 ? 0 : 1));
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(output, "error.txt"), ex.ToString()); Debug.LogException(ex); EditorApplication.Exit(1); }
        finally { AppDomain.CurrentDomain.AssemblyResolve -= Resolve; foreach (var o in owned) if (o != null) Object.DestroyImmediate(o); owned.Clear(); }
    }

    private static Transform Group(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
    private static Mesh Build(Entry e)
    {
        var m = new Mesh { name = e.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        m.vertices = e.vertices; if (e.normals.Length == e.vertices.Length) m.normals = e.normals; if (e.uv.Length == e.vertices.Length) m.uv = e.uv;
        m.triangles = e.triangles; m.RecalculateBounds(); owned.Add(m);
        if (!e.readable) m.UploadMeshData(true); // native non-readable meshes stay non-readable
        return m;
    }
    private static Transform[] Tree(Node[] nodes, Transform parent, Dictionary<string, Entry> meshes, Dictionary<string, Mesh> built, bool forceReadable = false)
    {
        var made = new Transform[nodes.Length];
        for (int i = 0; i < nodes.Length; i++)
        {
            var n = nodes[i]; var t = Group(n.parent < 0 ? parent : made[n.parent], n.name); made[i] = t;
            t.localPosition = n.position; t.localRotation = n.rotation; t.localScale = n.scale; t.gameObject.SetActive(n.active);
            Mesh Get(string name)
            {
                if (!built.TryGetValue(name, out var mesh)) { var e = meshes[name]; if (forceReadable) e.readable = true; built[name] = mesh = Build(e); }
                return mesh;
            }
            if (!string.IsNullOrEmpty(n.mesh)) { t.gameObject.AddComponent<MeshFilter>().sharedMesh = Get(n.mesh); t.gameObject.AddComponent<MeshRenderer>(); }
            if (!string.IsNullOrEmpty(n.meshCollider)) t.gameObject.AddComponent<MeshCollider>().sharedMesh = Get(n.meshCollider);
            foreach (var s in n.colliders ?? new Shape[0])
            {
                Collider c;
                switch (s.type)
                {
                    case "BoxCollider": var b = t.gameObject.AddComponent<BoxCollider>(); b.center = s.center; b.size = s.size; c = b; break;
                    case "CapsuleCollider": var k = t.gameObject.AddComponent<CapsuleCollider>(); k.center = s.center; k.radius = s.radius; k.height = s.height; k.direction = s.direction; c = k; break;
                    default: var sp = t.gameObject.AddComponent<SphereCollider>(); sp.center = s.center; sp.radius = s.radius; c = sp; break;
                }
                c.isTrigger = s.isTrigger;
            }
        }
        return made;
    }

    private static void Validate(Assembly game, Assembly sim, Assembly mod, Type logger, Data data, Dictionary<string, Entry> meshes, bool reparented, float yaw, string output, bool baseline)
    {
        var host = new GameObject("Inactive native S060 0-6-2 bunker audit"); host.SetActive(false); owned.Add(host);
        var built = new Dictionary<string, Mesh>();
        var carType = game.GetType("TrainCar", true); var car = (Component)host.AddComponent(carType);
        var nodes = Tree(data.car, host.transform, meshes, built);
        var body = host.transform.Find("LocoS060_Body");
        LoadSplitParts(body, logger);
        var interiorRoot = Group(host.transform, "LocoS060_Interior(Clone)"); Tree(data.interior, interiorRoot, meshes, built);
        var explodedRoot = Group(host.transform, "LocoS060Exploded_Interior(Clone)"); Tree(data.explodedInterior, explodedRoot, meshes, built);
        carType.GetField("<loadedInterior>k__BackingField", All).SetValue(car, interiorRoot.gameObject);
        carType.GetField("interior", All).SetValue(car, interiorRoot);
        var external = Group(host.transform, "LocoS060_ExternalInteractables(Clone)"); Tree(data.external, external, meshes, built, true);
        Set(car, "loadedExternalInteractables", external.gameObject);
        // Native couplers and rear rig as in MeyerRearCouplingNativeAudit.
        var buffers = host.transform.Find("[buffers]");
        var rig = buffers.Cast<Transform>().Single(t => t.name == "BuffersAndChainRig" && t.localPosition.z < 0);
        var frontRig = buffers.Cast<Transform>().Single(t => t.name == "BuffersAndChainRig" && t.localPosition.z > 0);
        var rearAnchor = host.transform.Find("[coupler rear]"); var frontAnchor = host.transform.Find("[coupler front]");
        var couplerType = game.GetType("Coupler", true);
        var rearCoupler = (Component)rearAnchor.gameObject.AddComponent(couplerType);
        var couplers = Array.CreateInstance(couplerType, 2); couplers.SetValue(frontAnchor.gameObject.AddComponent(couplerType), 0); couplers.SetValue(rearCoupler, 1);
        carType.GetField("couplers").SetValue(car, couplers);
        var visual = rig.gameObject.AddComponent(game.GetType("VisualCouplerInit", true));
        var chain = rig.Find("ChainCoupler"); var hoses = rig.Find("hoses"); chain.gameObject.SetActive(true); hoses.gameObject.SetActive(true);
        visual.GetType().GetField("chain").SetValue(visual, chain); visual.GetType().GetField("hoses").SetValue(visual, hoses);
        couplerType.GetField("visualCoupler").SetValue(rearCoupler, visual);
        if (reparented) { chain.SetParent(interiorRoot, true); hoses.SetParent(interiorRoot, true); }
        var interactionType = game.GetType("ChainCouplerInteraction", true);
        var interaction = chain.gameObject.AddComponent(interactionType); interactionType.GetMethod("Awake", All).Invoke(interaction, null);
        var cachedPose = interactionType.GetField("originalLocalPosition", All); var originalCachedPose = (Vector3)cachedPose.GetValue(interaction);
        PrepareEnableEntry(game, interaction, chain, host.transform);
        foreach (string side in new[] { "L", "R" }) buffers.Find("Buffer_R" + side).SetParent(rig.Find(side == "R" ? "buffer anchor left" : "buffer anchor right"), true);
        var bufferController = NativeBuffer(game, rig, rig.Find("buffer anchor left"), rig.Find("buffer anchor right"));
        carType.GetField("_bounds", All).SetValue(car, new Bounds(new Vector3(0, 2, -.1f), new Vector3(3.3f, 4.2f, 9.313495f)));
        carType.GetField("_interCouplerDistance", All).SetValue(car, Vector3.Distance(frontAnchor.localPosition, rearAnchor.localPosition));
        // Native resource containers and controller, as in the XV audit.
        var flow = Flow(sim, data, out var water, out var coal);
        var controller = host.AddComponent(game.GetType("DV.Simulation.Cars.SimController", true));
        controller.GetType().GetField("simFlow", All).SetValue(controller, flow); { var cache = carType.GetField("_simController", All); cache.SetValue(car, Activator.CreateInstance(cache.FieldType, controller, true)); }
        var coalProbe = XvHtvExternalAudit.PrepareCoal(game, sim, host.transform, external);
        var nativeSwitches = ((float[])Get(coalProbe.Indicator, "switchPercentage")).ToArray();
        var refill = external.Find("Interactables/Coal/CoalRefillTarget").GetComponent<BoxCollider>();
        var coalRoot = external.Find("Interactables/Coal");

        Vector3 Local(Transform t) => host.transform.InverseTransformPoint(t.position);
        // Lamps and coupling/buffer fittings move as transforms, never fitted.
        var rigidRoots = new[] { external, host.transform.Find("LocoS060_Headlights"), buffers, chain, hoses };
        var filters = host.GetComponentsInChildren<MeshFilter>(true).Where(f => !rigidRoots.Any(f.transform.IsChildOf) && f.sharedMesh != null && f.sharedMesh.isReadable).ToArray();
        var meshHomes = filters.ToDictionary(f => f, f => (mesh: f.sharedMesh, points: f.sharedMesh.vertices.Select(v => host.transform.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray()));
        var colliderHomes = host.GetComponentsInChildren<Collider>(true).Where(c => !c.transform.IsChildOf(external)).ToDictionary(c => c, c => Snapshot(c));
        var transformHomes = host.GetComponentsInChildren<Transform>(true).Where(t => t != host.transform).Select(t => (t, parent: t.parent, p: t.localPosition, r: t.localRotation, s: t.localScale)).ToArray();
        var originalRigToAnchor = Local(rig) - Local(rearAnchor);
        var couplingMeshes = chain.GetComponentsInChildren<MeshFilter>(true).Concat(hoses.GetComponentsInChildren<MeshFilter>(true)).ToDictionary(f => f, f => f.sharedMesh);
        var hook = chain.Find("drawgear pivot/CarHook"); var plate = buffers.Find("HookPlate_R");
        var originalHookToPlate = Local(hook) - Local(plate);
        var lamps = host.transform.Find("LocoS060_Headlights/RearSide"); var lampsHome = Local(lamps);
        var bufferHeads = new[] { buffers.Find("Buffer_FR"), buffers.Find("Buffer_FL"), rig.Find("buffer anchor left").GetChild(0), rig.Find("buffer anchor right").GetChild(0) };
        var bufferPositions = bufferHeads.Select(Local).ToArray();
        float interCoupler = (float)carType.GetField("_interCouplerDistance", All).GetValue(car);
        var bounds = (Bounds)carType.GetField("_bounds", All).GetValue(car);
        var stages = (GameObject[])Get(coalProbe.Indicator, "indicatorModels");
        var coalPoints = stages.Select(s => s.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh.vertices.Select(v => host.transform.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray()).ToArray()).ToArray();
        var refillHome = (centre: host.transform.InverseTransformPoint(refill.transform.TransformPoint(refill.center)), size: Vector3.Scale(refill.size, refill.transform.lossyScale));
        host.transform.SetPositionAndRotation(new Vector3(120, 15, -83), Quaternion.Euler(0, yaw, 0));

        var ownerType = mod.GetType("RearrangedS060.S060SixTwoBunker");
        Check(ownerType != null, "0-6-2 bunker owner exists in the runtime");
        for (int cycle = 0; cycle < 2; cycle++)
        {
            Component owner = null;
            if (ownerType != null)
            {
                var plan = mod.GetType("RearrangedS060.S060SixTwoBunkerPlan", true);
                Check(Mathf.Abs((float)plan.GetField("Extension", All).GetRawConstantValue() - Extension) < 1e-6f && Mathf.Abs(Extension - .1423504f) < 1e-5f, "Runtime extension is 20% of the measured native bunker (0.142 m)");
                owner = (Component)ownerType.GetMethod("Attach", All).Invoke(null, new object[] { car, true });
                // Late-loaded exploded interior and an interior unload cycle.
                ownerType.GetMethod("BeforeInteriorUnload", All).Invoke(owner, new object[] { interiorRoot.gameObject });
                Check(interiorRoot.GetComponentsInChildren<MeshFilter>(true).All(f => !f.sharedMesh.name.EndsWith("(0-6-2 bunker)")), "Interior unload returns the native cab shell");
                ownerType.GetMethod("ApplyInterior", All).Invoke(owner, new object[] { explodedRoot.gameObject });
                ValidateMeshes(meshHomes.Where(h => h.Key.transform.IsChildOf(explodedRoot)), host.transform, "exploded interior");
                ownerType.GetMethod("ApplyInterior", All).Invoke(owner, new object[] { interiorRoot.gameObject });
                Check(explodedRoot.GetComponentsInChildren<MeshFilter>(true).All(f => !f.sharedMesh.name.EndsWith("(0-6-2 bunker)")), "Replaced interior is returned to native");
                Check((int)ownerType.GetProperty("UnreadableColliders", All).GetValue(owner) == 2, "Both unreadable native body collider meshes are reported (player/item)");
            }
            ValidateMeshes(meshHomes.Where(h => !h.Key.transform.IsChildOf(explodedRoot)), host.transform, "car");
            // Shell and bunker extents.
            float Min(string path) { var f = body.GetComponentsInChildren<MeshFilter>(true).Where(x => x.name == path).ToArray(); return f.Min(x => x.sharedMesh.vertices.Min(v => host.transform.InverseTransformPoint(x.transform.TransformPoint(v)).z)); }
            float shellRear = Min("s060_body_LOD2");
            // Upper bunker shell (above the beam and lamps): its rear plate.
            var bunkerPart = body.GetComponentsInChildren<MeshFilter>(true).First(x => x.name == "s060_bunker" && x.transform.parent.name == "s060_split_body");
            var drawn = new HashSet<int>(meshHomes[bunkerPart].mesh.triangles);
            float UpperRear(Vector3[] points) => drawn.Where(i => points[i].y > 2.6f).Min(i => points[i].z);
            float nativeBunker = UpperRear(meshHomes[bunkerPart].points), bunkerRear = UpperRear(bunkerPart.sharedMesh.vertices.Select(v => host.transform.InverseTransformPoint(bunkerPart.transform.TransformPoint(v))).ToArray());
            Measure("nativeBunkerRearPlateZ", nativeBunker); Measure("bunkerRearPlateZ", bunkerRear); Measure("bunkerLengthRatio", (Front - bunkerRear) / (Front - nativeBunker));
            Check(Mathf.Abs(nativeBunker - NativeRear) < .005f, "Measured native bunker rear plate matches the shared datum");
            Check(Mathf.Abs((Front - bunkerRear) - Factor * (Front - nativeBunker)) < .001f, "Bunker shell is 1.2x native about the fixed cab back plate");
            Check(Mathf.Abs(shellRear - (meshHomes.First(h => h.Key.name == "s060_body_LOD2").Value.points.Min(p => p.z) - Extension)) < .0001f, "Far-LOD shell rear beam moves aft by the extension");
            // Rear lamp housings move with the native rear lamp group.
            foreach (string lamp in new[] { "s060_taillight_upper", "s060_taillight_lower_left", "s060_taillight_lower_right" })
                foreach (var f in body.GetComponentsInChildren<MeshFilter>(true).Where(x => x.name == lamp))
                {
                    var before = meshHomes[f].points; var after = f.sharedMesh.vertices.Select(v => host.transform.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray();
                    var used = new HashSet<int>(meshHomes[f].mesh.triangles).Where(i => before[i].z < NativeRear).ToArray();
                    float worst = used.Length == 0 ? float.NaN : used.Max(i => Mathf.Abs(after[i].z - before[i].z + Extension));
                    Measure("lampHeadOffset_" + lamp + "_" + f.transform.parent.name, worst);
                    // Lamp heads behind the rear plate follow the moved glass;
                    // their brackets on the bunker side follow the stretch.
                    Check(used.Length > 0 && worst < .003f, "Rear lamp head moves with the native lamp glass: " + lamp);
                }
            Check(Vector3.Distance(Local(lamps), lampsHome + Vector3.back * Extension) < .0001f, "Native rear lamp glass/lights group moves with the beam");
            // Rear coupling, buffers and stems.
            Check(Vector3.Distance(Local(rearAnchor), new Vector3(0, 1.05f, -4.57f - Extension)) < .0001f, "Physical rear coupler anchor moves aft by the extension");
            Check(Vector3.Distance(Local(rig) - Local(rearAnchor), originalRigToAnchor) < .0001f, "Rear buffer rig keeps its stock offset from the anchor");
            Check(Vector3.Distance(Local(hook) - Local(plate), originalHookToPlate) < .0001f, "Hook stays in its native hook-plate pocket");
            Check(Vector3.Distance(Local(bufferHeads[2]), bufferPositions[2] + Vector3.back * Extension) < .0001f && Vector3.Distance(Local(bufferHeads[3]), bufferPositions[3] + Vector3.back * Extension) < .0001f, "Rear buffer heads move with the beam");
            Check(Vector3.Distance(Local(bufferHeads[0]), bufferPositions[0]) < .0001f && Vector3.Distance(Local(bufferHeads[1]), bufferPositions[1]) < .0001f, "Front buffers unchanged");
            Check(frontRig.localPosition == transformHomes.Single(x => x.t == frontRig).p && frontAnchor.localPosition == transformHomes.Single(x => x.t == frontAnchor).p, "Front coupling unchanged");
            Check(Mathf.Abs((float)carType.GetField("_interCouplerDistance", All).GetValue(car) - (interCoupler + Extension)) < .0001f, "Inter-coupler distance grows by the extension");
            Check(((Bounds)carType.GetField("_bounds", All).GetValue(car)).min.z <= bounds.min.z - Extension + .0001f, "Car bounds include the longer rear end");
            Check(Vector3.Distance((Vector3)cachedPose.GetValue(interaction), chain.localPosition) < .0001f, "Native cached chain pose follows the moved hook");
            ValidateCompression(game, host.transform, bufferController);
            ValidateCoupledSpacing(game, car, rearCoupler, bufferController, originalRigToAnchor);
            for (int v = 0; v < 2; v++)
            {
                interactionType.GetMethod("Entry_Enabled", All).Invoke(interaction, null);
                Check(Vector3.Distance(Local(hook) - Local(plate), originalHookToPlate) < .0001f, "Native visibility enable retains relocated hook");
                foreach (string name in new[] { "knob", "knobFollower" })
                {
                    var item = (Object)interactionType.GetField(name, All).GetValue(interaction);
                    if (item is Component component) Object.DestroyImmediate(component.gameObject); else if (item != null) Object.DestroyImmediate(item);
                }
            }
            ValidateColliders(colliderHomes, host.transform);
            // Native coal stages and the shovel/refill area.
            var models = (GameObject[])Get(coalProbe.Indicator, "indicatorModels");
            Check(models.Length == 7 && !ReferenceEquals(models, stages), "Native coal helper owns all seven fitted stages");
            for (int s = 0; s < models.Length && s < coalPoints.Length; s++)
            {
                var fs = models[s].GetComponentsInChildren<MeshFilter>(true);
                Check(fs.Length == coalPoints[s].Length, "Every native coal layer retained in its stage");
                for (int f = 0; f < fs.Length && f < coalPoints[s].Length; f++)
                {
                    var actual = fs[f].sharedMesh.vertices.Select(v => host.transform.InverseTransformPoint(fs[f].transform.TransformPoint(v))).ToArray();
                    Check(actual.Zip(coalPoints[s][f], (a, b) => (a - new Vector3(b.x, b.y, Z(b.z))).sqrMagnitude).All(e => e < 4e-8f), "Native coal stage fills the longer bunker");
                }
            }
            Check(((float[])Get(coalProbe.Indicator, "switchPercentage")).SequenceEqual(nativeSwitches), "Coal stages keep the native indicator thresholds");
            var refillCentre = host.transform.InverseTransformPoint(refill.transform.TransformPoint(refill.center));
            var refillSize = Vector3.Scale(refill.size, refill.transform.lossyScale);
            Check(Mathf.Abs(refillCentre.z - Z(refillHome.centre.z)) < .0001f && Mathf.Abs(refillSize.z - refillHome.size.z * Factor) < .0001f && Mathf.Abs(refillSize.x - refillHome.size.x) < .0001f, "Coal refill area fits the longer bunker");
            Check(Mathf.Abs(coalRoot.lossyScale.z - Factor) < .0001f, "Shovel pickup trigger follows the longer coal pile");
            Measure("refillLengthM", refillSize.z);
            // Capacity: 1.2 x the native container, water unchanged.
            Check(Mathf.Abs(Value(coal, "capacity") - data.coalCapacity * Factor) < .001f && Value(water, "capacity") == data.waterCapacity, "Coal capacity is 1.2x the native container; water unchanged");
            Check(Mathf.Abs(PortValue(coal, "normalizedReadOutPort") - .5f) < .0001f && Mathf.Abs(PortValue(coal, "amountReadOut") - .5f * data.coalCapacity * Factor) < .01f, "Saved coal fraction restores onto the larger bunker");
            Check(Mathf.Abs(PortValue(water, "amountReadOut") - .75f * data.waterCapacity) < .01f, "Saved water amount unchanged");
            Measure("coalCapacityKg", Value(coal, "capacity"));
            // Restore.
            if (owner != null) { ownerType.GetMethod("Dispose", All).Invoke(owner, null); Object.DestroyImmediate(owner); }
            Check(filters.All(f => f.sharedMesh == meshHomes[f].mesh), "Every native mesh reference restores exactly");
            Check(colliderHomes.All(h => Snapshot(h.Key) == h.Value), "Every native collider shape restores exactly");
            Check(transformHomes.All(x => x.t.parent == x.parent && Vector3.Distance(x.t.localPosition, x.p) < .00001f && Quaternion.Angle(x.t.localRotation, x.r) < .01f && x.t.localScale == x.s), "Exact native transform restoration");
            Check(Vector3.Distance((Vector3)cachedPose.GetValue(interaction), originalCachedPose) < .00001f, "Native cached chain pose restored");
            Check(chain.GetComponentsInChildren<MeshFilter>(true).Concat(hoses.GetComponentsInChildren<MeshFilter>(true)).All(f => f.sharedMesh == couplingMeshes[f]), "Coupling visuals in the interior are moved, never mesh-fitted");
            Check(Mathf.Abs((float)carType.GetField("_interCouplerDistance", All).GetValue(car) - interCoupler) < 1e-6f && ((Bounds)carType.GetField("_bounds", All).GetValue(car)) == bounds, "Native coupler distance and bounds restored");
            Check(Value(coal, "capacity") == data.coalCapacity && Value(water, "capacity") == data.waterCapacity, "Native coal/water capacities restored");
            Check(ReferenceEquals(Get(coalProbe.Indicator, "indicatorModels"), stages), "Native coal stage array restored exactly");
            Check(Mathf.Abs(refill.transform.lossyScale.z - 1) < .0001f && Vector3.Distance(host.transform.InverseTransformPoint(refill.transform.TransformPoint(refill.center)), refillHome.centre) < .0001f, "Native refill area restored");
            // Next cycle starts from the same saved fractions.
            Set(Read(coal, "normalizedReadOutPort"), "Value", .5f); Set(Read(water, "normalizedReadOutPort"), "Value", .75f);
            Set(Read(water, "amountReadOut"), "Value", .75f * data.waterCapacity);
        }
        File.WriteAllLines(Path.Combine(output, "native-lms-parts-" + (reparented ? "r" : "d") + yaw + ".txt"), body.GetComponentsInChildren<MeshFilter>(true).Select(f => f.name + " " + f.sharedMesh.vertexCount));
        Object.DestroyImmediate(host); foreach (var m in built.Values) Object.DestroyImmediate(m);
    }

    private static void ValidateMeshes(IEnumerable<KeyValuePair<MeshFilter, (Mesh mesh, Vector3[] points)>> homes, Transform car, string label)
    {
        int stretched = 0;
        foreach (var h in homes)
        {
            var f = h.Key; var before = h.Value.points; var drawn = new HashSet<int>(h.Value.mesh.triangles).ToArray();
            bool reaches = drawn.Any(i => before[i].z < Front - .00001f);
            if (!reaches) { Check(f.sharedMesh == h.Value.mesh, "Native mesh ahead of the bunker untouched (" + label + "): " + f.name); continue; }
            if (!(f.sharedMesh != h.Value.mesh)) { Check(false, "Native bunker mesh is re-pointed to a fitted copy (" + label + "): " + f.name); continue; }
            stretched++;
            var copy = f.sharedMesh; var after = copy.vertices.Select(v => car.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray();
            Check(after.Length == before.Length && copy.subMeshCount == h.Value.mesh.subMeshCount && copy.triangles.SequenceEqual(h.Value.mesh.triangles) && copy.uv.SequenceEqual(h.Value.mesh.uv), "Fitted copy keeps native topology, material slots and UVs: " + f.name);
            bool ahead = true, lateral = true, beam = true, mapped = true; float worst = 0;
            Check(Enumerable.Range(0, before.Length).Except(drawn).All(i => (after[i] - before[i]).sqrMagnitude < 1e-10f), "Undrawn retained vertices are left native: " + f.name);
            foreach (int i in drawn)
            {
                var p = before[i]; var q = after[i];
                if (p.z >= Front && (q - p).sqrMagnitude > 1e-9f) ahead = false;
                if (Mathf.Abs(q.x - p.x) > 1e-5f || Mathf.Abs(q.y - p.y) > 1e-5f) lateral = false;
                if (p.z < NativeRear - .30f && Mathf.Abs(q.z - (p.z - Extension)) > 1e-5f) beam = false;
                float e = Mathf.Abs(q.z - Z(p.z)); worst = Mathf.Max(worst, e);
                if (e > .30f * (Factor - 1) + 1e-4f) mapped = false;
            }
            Check(ahead, "Geometry ahead of the cab back plate is unchanged: " + f.name);
            Check(lateral, "Bunker stretch is purely longitudinal: " + f.name);
            Check(beam, "Rear beam geometry moves rigidly by the extension: " + f.name);
            Check(mapped, "Bunker geometry follows the 1.2x map (short islands rigid): " + f.name);
            var fitted = copy.normals; var native = h.Value.mesh.normals;
            Check(fitted.Length == 0 || drawn.All(i => Mathf.Abs(fitted[i].magnitude - native[i].magnitude) < .001f), "Fitted normals keep native length: " + f.name);
            Measure("worstRigidOffset_" + f.name, worst);
        }
        Check(stretched > 0, "At least one native " + label + " bunker mesh is fitted");
        Measure("fittedMeshes_" + label, stretched);
    }

    private static (Vector3 c, Vector3 s, float h) Snapshot(Collider c) =>
        c is BoxCollider b ? (b.center, b.size, 0f) : c is CapsuleCollider k ? (k.center, Vector3.zero, k.height) : c is SphereCollider s ? (s.center, Vector3.zero, s.radius) : (Vector3.zero, Vector3.zero, 0f);
    private static Bounds CarBounds(Collider c, Transform car)
    {
        Vector3 centre, extent;
        switch (c)
        {
            case BoxCollider b: centre = b.center; extent = b.size / 2; break;
            case SphereCollider s: centre = s.center; extent = Vector3.one * s.radius; break;
            case CapsuleCollider k: centre = k.center; extent = Vector3.one * k.radius; extent[k.direction] = Mathf.Max(k.radius, k.height / 2); break;
            default: return new Bounds(car.InverseTransformPoint(c.transform.position), Vector3.zero);
        }
        var m = car.worldToLocalMatrix * c.transform.localToWorldMatrix; var r = new Bounds(m.MultiplyPoint3x4(centre), Vector3.zero);
        for (int i = 0; i < 8; i++) r.Encapsulate(m.MultiplyPoint3x4(centre + Vector3.Scale(extent, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
        return r;
    }
    private static void ValidateColliders(Dictionary<Collider, (Vector3 c, Vector3 s, float h)> homes, Transform car)
    {
        var body = car.Find("[colliders]/[collision]/body").GetComponent<BoxCollider>();
        var b = CarBounds(body, car);
        Check(Mathf.Abs(b.max.z - 4.0f) < .0001f && Mathf.Abs(b.min.z - Z(-4.2f)) < .0001f, "Rigid-body collision box reaches the longer bunker; front unchanged");
        Measure("collisionRearZ", b.min.z);
        var ladder = car.Find("[colliders]/[walkable]/Ladders/Ladder (2)/Collision").GetComponent<BoxCollider>();
        var lb = CarBounds(ladder, car);
        Check(Mathf.Abs(lb.center.z - Z(-3.730f)) < .001f && Mathf.Abs(lb.size.z - .40f * Factor) < .001f, "Bunker-side handhold collider follows the fitted bunker side");
        var cab = car.Find("[colliders]/[walkable]/Ladders/Ladder (6)/Collision").GetComponent<BoxCollider>();
        Check(Snapshot(cab) == homes[cab], "Cab-roof ladder collider ahead of the bunker unchanged");
        var blocker = car.Find("LocoLicenseBlocker/WALK_blocker").GetComponent<BoxCollider>();
        Check(Mathf.Abs(CarBounds(blocker, car).min.z - Z(-4.5f)) < .001f, "Licence blocker covers the longer rear end");
        var rearBuffer = car.Find("[colliders]/[items]/[old]/Exterior/buffer (10)").GetComponent<CapsuleCollider>();
        Check(Mathf.Abs(CarBounds(rearBuffer, car).center.z - (-4.224f - Extension)) < .001f, "Rear buffer item colliders move with the beam");
        var damping = car.Find("[colliders]/[camera dampening]/Exterior").GetComponent<MeshCollider>();
        Check(damping.sharedMesh.name.EndsWith("(0-6-2 bunker)"), "Readable camera-dampening shell is fitted");
        foreach (var h in homes.Where(h => !(h.Key is MeshCollider)))
            if (CarBounds(h.Key, car).min.z >= Front && Snapshot(h.Key) != h.Value) { Check(false, "Collider ahead of the bunker unchanged: " + h.Key.name); break; }
    }

    private static object Flow(Assembly sim, Data data, out object water, out object coal)
    {
        var componentType = sim.GetType("LocoSim.Implementations.SimComponent", true);
        var list = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(componentType));
        var pd = sim.GetType("LocoSim.Definitions.PortDefinition", true); var pt = sim.GetType("LocoSim.Definitions.PortType", true); var pv = sim.GetType("LocoSim.Definitions.PortValueType", true);
        object PortDef(string name, bool input) => Activator.CreateInstance(pd, Enum.Parse(pt, input ? "EXTERNAL_IN" : "READONLY_OUT"), Enum.Parse(pv, "GENERIC"), name);
        var resource = sim.GetType("LocoSim.Resources.ResourceContainerType", true); var containerType = sim.GetType("LocoSim.Implementations.ResourceContainer", true);
        object Container(string id, string type, float cap, float same) => Activator.CreateInstance(containerType, id, Enum.Parse(resource, type), cap, same, PortDef("REFILL", true), PortDef("CONSUME", true), PortDef("AMOUNT", false), PortDef("NORMALIZED", false), PortDef("CAPACITY", false));
        water = Container("water", "WATER", data.waterCapacity, data.waterCapacity); coal = Container("coal", "COAL", data.coalCapacity, data.coalCapacity);
        list.Add(water); list.Add(coal);
        Set(Read(water, "normalizedReadOutPort"), "Value", .75f); Set(Read(coal, "normalizedReadOutPort"), "Value", .5f);
        Set(Read(water, "amountReadOut"), "Value", .75f * data.waterCapacity); Set(Read(coal, "amountReadOut"), "Value", .5f * data.coalCapacity);
        var flow = FormatterServices.GetUninitializedObject(sim.GetType("LocoSim.Implementations.SimulationFlow", true)); Set(flow, "OrderedSimComps", list);
        return flow;
    }

    private static void LoadSplitParts(Transform body, Type logger)
    {
        string path = Path.Combine(mods, "LocoMeshSplitter");
        var assembly = Assembly.LoadFrom(Path.Combine(path, "LocoMeshSplitter.dll")); var main = assembly.GetType("LocoMeshSplitter.Main", true);
        main.GetField("<ModPath>k__BackingField", All).SetValue(null, path);
        main.GetField("<Logger>k__BackingField", All).SetValue(null, Activator.CreateInstance(logger, "0-6-2 bunker native LMS fixture"));
        // Read-only use of the already-exported native OBJ (as the XV audit).
        assembly.GetType("LocoMeshSplitter.MeshFinder", true).GetField("isMeshFindingNecessary", All).SetValue(null, (bool?)false);
        var stat = body.Find("Static");
        foreach (int lod in new[] { 0, 1 })
        {
            var type = assembly.GetType("LocoMeshSplitter.MeshSplitters.S060.S060LOD" + lod + "MeshSplitter", true);
            var split = (GameObject)type.GetMethod("SplitMesh", All).Invoke(null, null); owned.Add(split);
            split.transform.SetParent(stat, false); split.SetActive(true);
            foreach (var f in split.GetComponentsInChildren<MeshFilter>(true)) owned.Add(f.sharedMesh);
        }
        Check(body.GetComponentsInChildren<MeshFilter>(true).Count(f => f.name == "s060_bunker") == 2, "Native LMS split LOD0/LOD1 bunker parts are present");
    }

    // Copied from MeyerRearCouplingNativeAudit: native buffer controller.
    private static Component NativeBuffer(Assembly game, Transform rig, Transform left, Transform right)
    {
        var scanner = rig.gameObject.AddComponent(game.GetType("CouplingScanner", true));
        var controller = rig.gameObject.AddComponent(game.GetType("TrainBufferController", true)); var type = controller.GetType();
        type.GetField("couplingScanner").SetValue(controller, scanner); type.GetField("bufferAnchorLeft").SetValue(controller, left); type.GetField("bufferAnchorRight").SetValue(controller, right);
        type.GetField("bufferModelLeft").SetValue(controller, left.childCount > 0 ? left.GetChild(0) : Group(left, "buffer model"));
        type.GetField("bufferModelRight").SetValue(controller, right.childCount > 0 ? right.GetChild(0) : Group(right, "buffer model"));
        type.GetMethod("Awake", All).Invoke(controller, null); return controller;
    }
    private static void ValidateCompression(Assembly game, Transform root, Component actual)
    {
        var type = actual.GetType(); var left = (Transform)type.GetField("bufferAnchorLeft").GetValue(actual); var right = (Transform)type.GetField("bufferAnchorRight").GetValue(actual); var basis = left.parent;
        var reference = Group(root, "Native buffer reference"); reference.SetPositionAndRotation(basis.position, basis.rotation); var opponent = Group(root, "Native opposing buffers");
        Component Make(Transform rig) { var l = Group(rig, "left"); l.localPosition = new Vector3(-.864f, 0, .3f); var r = Group(rig, "right"); r.localPosition = new Vector3(.864f, 0, .3f); return NativeBuffer(game, rig, l, r); }
        var expected = Make(reference); var other = Make(opponent);
        try
        {
            foreach (float yaw in new[] { -5f, 0f, 5f }) foreach (float distance in new[] { .8f, .6f, .45f, .3f, .1f, 0f })
            {
                opponent.SetPositionAndRotation(basis.TransformPoint(new Vector3(0, 0, distance)), basis.rotation * Quaternion.Euler(0, 180 + yaw, 0));
                type.GetMethod("SetOtherBuffer").Invoke(actual, new object[] { other }); type.GetMethod("SetOtherBuffer").Invoke(expected, new object[] { other });
                type.GetMethod("UpdateBuffers").Invoke(actual, null); type.GetMethod("UpdateBuffers").Invoke(expected, null);
                var el = (Transform)type.GetField("bufferAnchorLeft").GetValue(expected); var er = (Transform)type.GetField("bufferAnchorRight").GetValue(expected);
                Check(Mathf.Abs(left.localPosition.z - el.localPosition.z) < .0001f && Mathf.Abs(right.localPosition.z - er.localPosition.z) < .0001f, "Native rear buffer compression matches its visible datum");
            }
            type.GetMethod("SetOtherBuffer").Invoke(actual, new object[] { null });
            Check(Mathf.Abs(left.localPosition.z - .3f) < .0001f && Mathf.Abs(right.localPosition.z - .3f) < .0001f, "Uncoupling restores both native rear buffers");
        }
        finally { Object.DestroyImmediate(reference.gameObject); Object.DestroyImmediate(opponent.gameObject); }
    }
    private static void ValidateCoupledSpacing(Assembly game, Component car, Component rearCoupler, Component actual, Vector3 stockRigToAnchor)
    {
        var carType = car.GetType(); var couplerType = rearCoupler.GetType(); var type = actual.GetType();
        var left = (Transform)type.GetField("bufferAnchorLeft").GetValue(actual); var right = (Transform)type.GetField("bufferAnchorRight").GetValue(actual);
        var reference = Group(car.transform, "Stock rear buffer datum at coupled anchor");
        reference.SetPositionAndRotation(rearCoupler.transform.position + car.transform.TransformVector(stockRigToAnchor), actual.transform.rotation);
        var opponent = Group(car.transform, "Stock opposing coupled car");
        var rb = car.gameObject.GetComponent<Rigidbody>(); if (rb == null) rb = car.gameObject.AddComponent<Rigidbody>(); rb.isKinematic = true;
        var otherCar = opponent.gameObject.AddComponent(carType); opponent.gameObject.AddComponent<Rigidbody>().isKinematic = true;
        var otherCoupler = Group(opponent, "front coupler").gameObject.AddComponent(couplerType);
        couplerType.GetField("train").SetValue(rearCoupler, car); couplerType.GetField("train").SetValue(otherCoupler, otherCar);
        couplerType.GetField("coupledTo").SetValue(rearCoupler, otherCoupler); couplerType.GetField("coupledTo").SetValue(otherCoupler, rearCoupler);
        Component Make(Transform rig) { var l = Group(rig, "left"); l.localPosition = new Vector3(-.864f, 0, .3f); var r = Group(rig, "right"); r.localPosition = new Vector3(.864f, 0, .3f); return NativeBuffer(game, rig, l, r); }
        var expected = Make(reference); var otherRig = Group(opponent, "front buffer rig"); otherRig.localPosition = -stockRigToAnchor; var other = Make(otherRig);
        try
        {
            foreach (float limit in new[] { .2f, .3f })
            {
                opponent.SetPositionAndRotation(rearCoupler.transform.position + rearCoupler.transform.forward * (limit - .2f), rearCoupler.transform.rotation * Quaternion.Euler(0, 180, 0));
                couplerType.GetMethod("CreateRigidJoint", All).Invoke(rearCoupler, null);
                var joint = (ConfigurableJoint)couplerType.GetField("rigidCJ").GetValue(rearCoupler);
                Check(Mathf.Abs(Vector3.Distance(car.transform.TransformPoint(joint.anchor), opponent.TransformPoint(joint.connectedAnchor)) - limit) < .0001f, "Native coupled anchors exercise tight and loose spacing");
                type.GetMethod("SetOtherBuffer").Invoke(actual, new object[] { other }); type.GetMethod("SetOtherBuffer").Invoke(expected, new object[] { other });
                type.GetMethod("UpdateBuffers").Invoke(actual, null); type.GetMethod("UpdateBuffers").Invoke(expected, null);
                float error = Mathf.Max(Vector3.Distance(left.position, ((Transform)type.GetField("bufferAnchorLeft").GetValue(expected)).position), Vector3.Distance(right.position, ((Transform)type.GetField("bufferAnchorRight").GetValue(expected)).position));
                Measure("maximumCoupledBufferErrorM", Mathf.Max(measured.TryGetValue("maximumCoupledBufferErrorM", out var e0) ? e0 : 0, error));
                Check(error < .0001f, "Coupled rear buffer spacing matches stock native geometry");
                Object.DestroyImmediate(joint);
                couplerType.GetField("rigidCJ").SetValue(rearCoupler, null);
            }
        }
        finally
        {
            type.GetMethod("SetOtherBuffer").Invoke(actual, new object[] { null });
            couplerType.GetField("coupledTo").SetValue(rearCoupler, null);
            Object.DestroyImmediate(reference.gameObject); Object.DestroyImmediate(opponent.gameObject); Object.DestroyImmediate(rb);
        }
    }
    private static void PrepareEnableEntry(Assembly game, Component interaction, Transform chain, Transform root)
    {
        var type = interaction.GetType();
        Type Native(string name)
        {
            var found = game.GetType(name) ?? AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(name)).FirstOrDefault(t => t != null);
            if (found != null) return found;
            foreach (var reference in game.GetReferencedAssemblies()) { found = Assembly.Load(reference).GetType(name); if (found != null) return found; }
            throw new TypeLoadException(name);
        }
        var prefab = Group(root, "Inactive native knob fixture").gameObject; prefab.SetActive(false);
        var highlight = prefab.AddComponent(Native("HighlightTag")); var list = highlight.GetType().GetField("renderers");
        if (list.GetValue(highlight) == null) list.SetValue(highlight, Activator.CreateInstance(list.FieldType));
        prefab.AddComponent(Native("DV.CabControls.NonVR.GizmoNonVR"));
        type.GetField("knobPrefab").SetValue(interaction, prefab); type.GetField("parkedAnchor").SetValue(interaction, Group(chain, "Native parked anchor fixture"));
        foreach (string name in new[] { "draggingIK", "attachedIK", "otherAttachedIK", "ownAttachPoint" }) { var field = type.GetField(name); field.SetValue(interaction, Group(root, "Inactive " + name).gameObject.AddComponent(field.FieldType)); }
    }
    private static object Read(object o, string name) => o.GetType().GetField(name, All)?.GetValue(o) ?? o.GetType().GetProperty(name, All).GetValue(o);
    private static object Get(object o, string name) => Read(o, name);
    private static float Value(object o, string name) => (float)Read(o, name);
    private static float PortValue(object o, string name) => (float)Read(Read(o, name), "Value");
    private static void Set(object o, string name, object value) { var f = o.GetType().GetField(name, All); if (f != null) f.SetValue(o, value); else o.GetType().GetProperty(name, All).SetValue(o, value); }
    private static string Hash(string path) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", ""); }
    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name; var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name); if (loaded != null) return loaded;
        foreach (string directory in new[] { managed, Path.Combine(managed, "UnityModManager"), Path.Combine(mods, "LocoMeshSplitter"), Path.Combine(mods, "DVCarChanger"), Path.Combine(mods, "DVLangHelper") })
        { string path = Path.Combine(directory, name + ".dll"); if (File.Exists(path)) return Assembly.LoadFrom(path); }
        return null;
    }
}
#endif
