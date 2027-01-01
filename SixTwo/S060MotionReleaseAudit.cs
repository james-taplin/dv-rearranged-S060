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
public static class S060MotionReleaseAudit
{
    [Serializable] public class Shape { public string type; public bool isTrigger; public Vector3 center, size; public float radius, height; public int direction; }
    [Serializable] public class Node { public string name, mesh, meshCollider; public int parent; public bool active; public Vector3 position, scale; public Quaternion rotation; public Shape[] colliders; }
    [Serializable] public class Entry { public string name; public bool readable; public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles; }
    [Serializable] public class Data { public float coalCapacity, waterCapacity; public Node[] car, interior, explodedInterior, external; public Entry[] meshes; public string sha256; }
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private const float Front = -3.499817f, NativeRear = -4.211569f, Factor = 1.4f, Extension = (Front - NativeRear) * (Factor - 1);
    private static int checks;
    private static readonly List<string> failures = new List<string>();
    private static readonly List<Object> owned = new List<Object>();
    private static readonly Dictionary<string, float> measured = new Dictionary<string, float>();
    private static string managed, mods;
    private static void Check(bool value, string message) { checks++; if (!value) failures.Add(message); }
    private static void Measure(string name, float value) { measured[name] = value; }
    private static float Z(float z) => z >= Front ? z : z >= NativeRear ? Front + (z - Front) * Factor : z - Extension;


    private static string validationOutput;
    public static void RunBatch()
    {
        validationOutput = Environment.GetEnvironmentVariable("S060_STRETCH_FIXTURE_OUTPUT");
        Directory.CreateDirectory(validationOutput);
        string runtime = Environment.GetEnvironmentVariable("S060_EXHAUST_AUDIT_RUNTIME");
        string fixture = Environment.GetEnvironmentVariable("S060_STRETCH_FIXTURE");
        managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED");
        mods = Environment.GetEnvironmentVariable("S060_AUDIT_MODS");
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll"));
            var mod = Assembly.LoadFrom(runtime);
            var logger = Assembly.LoadFrom(Path.Combine(managed, "UnityModManager", "UnityModManager.dll")).GetType("UnityModManagerNet.UnityModManager+ModEntry+ModLogger", true);
            mod.GetType("RearrangedS060.Main", true).GetField("<Logger>k__BackingField", All).SetValue(null, Activator.CreateInstance(logger, "S060 stretch audit"));
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(fixture));
            foreach (float factor in new[] { 1.4f, 1.5f, 1.9f }) Validate(game, mod, logger, data, factor); ValidateCoal(mod, data); ValidateDockside(mod);
            File.WriteAllText(Path.Combine(validationOutput, "stretch-validation.json"), "{\"passed\":true,\"checks\":" + checks +
                ",\"runtimeSha256\":\"" + Hash(runtime) + "\",\"fixtureSha256\":\"" + Hash(fixture) + "\"}");
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(validationOutput, "error.txt"), ex.ToString()); Debug.LogException(ex); EditorApplication.Exit(1); }
        finally { AppDomain.CurrentDomain.AssemblyResolve -= Resolve; foreach (var o in owned) if (o != null) Object.DestroyImmediate(o); }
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
                if (!built.TryGetValue(name, out var mesh)) { var e = meshes[name]; if (forceReadable && !name.StartsWith("LocoS060_coal", StringComparison.Ordinal)) e.readable = true; built[name] = mesh = Build(e); }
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


    private static void Validate(Assembly game, Assembly mod, Type logger, Data data, float factor)
    {
        var host = new GameObject("Inactive S060 stretch fixture");
        host.SetActive(false);
        owned.Add(host);
        host.transform.SetPositionAndRotation(new Vector3(27, 1, -40), Quaternion.Euler(0, 73, 0));
        var built = new Dictionary<string, Mesh>();
        var meshes = data.meshes.ToDictionary(m => m.name);
        var carType = game.GetType("TrainCar", true);
        var car = (Component)host.AddComponent(carType);
        Tree(data.car, host.transform, meshes, built);
        var body = host.transform.Find("LocoS060_Body");
        LoadSplitParts(body, logger);
        if(factor == 1.4f) ValidatePonyMount(mod, car, body);
        var interiorRoot = Group(host.transform, "LocoS060_Interior(Clone)");
        Tree(data.interior, interiorRoot, meshes, built);
        Set(car, "<loadedInterior>k__BackingField", interiorRoot.gameObject);
        Set(car, "interior", interiorRoot);
        var externalRoot = Group(host.transform, "LocoS060_ExternalInteractables(Clone)");
        Tree(data.external, externalRoot, meshes, built, true);
        Set(car, "loadedExternalInteractables", externalRoot.gameObject);

        var buffers = host.transform.Find("[buffers]");
        var rig = buffers.Cast<Transform>().Single(t => t.name == "BuffersAndChainRig" && t.localPosition.z < 0);
        var rearAnchor = host.transform.Find("[coupler rear]");
        var frontAnchor = host.transform.Find("[coupler front]");
        var couplerType = game.GetType("Coupler", true);
        var rear = rearAnchor.gameObject.AddComponent(couplerType);
        var couplers = Array.CreateInstance(couplerType, 2);
        couplers.SetValue(frontAnchor.gameObject.AddComponent(couplerType), 0);
        couplers.SetValue(rear, 1);
        Set(car, "couplers", couplers);
        var visual = rig.gameObject.AddComponent(game.GetType("VisualCouplerInit", true));
        var chain = rig.Find("ChainCoupler");
        var hoses = rig.Find("hoses");
        chain.SetParent(interiorRoot, true); hoses.SetParent(interiorRoot, true);
        Set(visual, "chain", chain); Set(visual, "hoses", hoses); Set(rear, "visualCoupler", visual);
        Set(car, "_bounds", new Bounds(new Vector3(0, 2, 0), new Vector3(3.3f, 4f, 9.31f)));
        Set(car, "_interCouplerDistance", Vector3.Distance(frontAnchor.localPosition, rearAnchor.localPosition));

        float bodyShift = 0f;
        float rearShift = (factor - 1f) * (4.211569f - 3.499817f);
        float hatchShift = 0f;
        Vector3 Local(Transform part) => host.transform.InverseTransformPoint(part.position);
        Vector3[] Points(MeshFilter f) => f.sharedMesh.vertices
            .Select(v => host.transform.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray();
        var hatchDoors = externalRoot.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.sharedMesh != null && f.sharedMesh.name.StartsWith("s060_hatch_water_tank", StringComparison.OrdinalIgnoreCase)).ToArray();
        Check(hatchDoors.Length >= 2, "Both native water hatch doors are in the fixture.");
        var doorHomes = hatchDoors.Select(Points).ToArray();
        var doorMeshes = hatchDoors.Select(f => f.sharedMesh).ToArray();
        var tanks = body.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.sharedMesh != null && f.sharedMesh.isReadable &&
                (f.name == "s060_tank_l" || f.name == "s060_tank_r")).ToArray();
        Check(tanks.Length >= 2, "Both native split tanks required.");
        var tankHomes = tanks.Select(Points).ToArray();
        var tankIndices = tanks.Select(t => t.sharedMesh.triangles.Distinct().ToArray()).ToArray();
        var bunkers = body.GetComponentsInChildren<MeshFilter>(true)
            .Where(f => f.name == "s060_bunker" && f.sharedMesh.isReadable).ToArray();
        var bunkerHomes = bunkers.Select(Points).ToArray();
        var bunkerIndices = bunkers.Select(t => t.sharedMesh.triangles.Distinct().ToArray()).ToArray();
        var cylinder = body.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "s060_cylinder_left");
        var cylinderMesh = cylinder.sharedMesh;
        var rearHome = Local(rearAnchor); var rigHome = Local(rig); var chainHome = Local(chain);
        var coal = externalRoot.Find("Interactables/Coal/CoalRefillTarget").GetComponent<BoxCollider>();
        var refillCentre = coal.center; var refillSize = coal.size; var refillPosition = Local(coal.transform); var pickup = externalRoot.Find("Interactables/Coal/coal pile trigger"); var pickupPosition = Local(pickup);
        var transition = mod.GetType("RearrangedS060.S060ConventionalStretch", true);
        var owner = (IDisposable)Activator.CreateInstance(transition, All, null, new object[] { car, factor }, null);
        var shell = body.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "s060_body" && f.sharedMesh.isReadable);
        var shellHome = shell.sharedMesh;
        var livery = ScriptableObject.CreateInstance(carType.GetField("carLivery", All).FieldType); owned.Add(livery);
        var prefab = Group(host.transform, "Interior prefab"); Tree(data.interior, prefab, meshes, built);
        Set(livery, "interiorPrefab", prefab.gameObject); Set(car, "carLivery", livery);
        var ends = new RearEnd(host.transform, body, externalRoot);
        try
        {
            transition.GetMethod("Apply", All).Invoke(owner, new object[] { body, body.Find("DrivingMechanism_L"), body.Find("DrivingMechanism_R") });
            ends.Verify(rearShift, factor);
            Check(cylinder.sharedMesh == cylinderMesh, "The stretch owner keeps native cylinder casting dimensions and placement.");
            Check(shell.sharedMesh != shellHome, "Native shell was fitted on an owned mesh.");
            Check(Mathf.Abs(Local(rearAnchor).z - rearHome.z + rearShift) < .00005f, "Native rear coupling anchor moves by exact total extension.");
            Check(Mathf.Abs(Local(rig).z - rigHome.z + rearShift) < .00005f, "Native rear buffer rig and anchor have the same translation.");
            Check(Mathf.Abs(Local(chain).z - chainHome.z + rearShift) < .00005f, "Reparented native chain follows the rear beam once.");
            for (int i = 0; i < hatchDoors.Length; i++)
            {
                Check(hatchDoors[i].sharedMesh == doorMeshes[i], "Hatch door retains its native mesh and size.");
                var points = Points(hatchDoors[i]);
                Check(points.Zip(doorHomes[i], (p, q) => Vector3.Distance(p, q + Vector3.forward * hatchShift)).Max() < .00005f,
                    "All stock hatch-door vertices move by the common rigid hatch-bay offset.");
            }
            for (int i = 0; i < tanks.Length; i++)
            {
                var old = tankHomes[i]; var now = Points(tanks[i]);
                var filler = tankIndices[i].Where(k => old[k].y > 2.72f && old[k].z > -.28f && old[k].z < .33f).ToArray();
                Check(filler.Length > 4, "Actual filler-bay roof triangles are present.");
                Check(filler.All(k => Vector3.Distance(now[k], old[k] + Vector3.forward * hatchShift) < .00005f),
                    "Filler-bay opening vertices translate by exactly the door offset.");
                Check(now.Length == old.Length, "Tank native topology is retained.");
            }
            foreach (int i in Enumerable.Range(0, bunkers.Length))
            {
                var old = bunkerHomes[i]; var now = Points(bunkers[i]);
                foreach (float z in new[] { -3.499817f, -4.211569f })
                {
                    var plate = bunkerIndices[i].Where(k => Math.Abs(old[k].z - z) < .02f).ToArray();
                    Check(plate.Length > 0, "Cab-back and rear plate are represented on both bunker LODs.");
                    float shift = z > -4 ? bodyShift : rearShift;
                    Check(plate.Count(k => Math.Abs(now[k].z - old[k].z + shift) < .025f) > 0, "Native bunker plate follows the fitted end datum.");
                }
            }
            ValidateBuffers(game, mod, car);
            if (factor == 1.4f)
            {
                float Z(float z) => -3.499817f + (z + 3.499817f) * factor;
                Check(Math.Abs(Local(coal.transform).z - Z(refillPosition.z)) < .0001f &&
                      Math.Abs(coal.size.z * coal.transform.lossyScale.z - .924f) < .0001f &&
                      Math.Abs(Local(pickup).z - Z(pickupPosition.z)) < .0001f,
                    "0-6-2 native pickup and refill transforms fit the lengthened bunker.");
            }
            else Check(coal.center != refillCentre && coal.size != refillSize, "Long-coupled refill zone keeps its previous fit.");
        }
        finally { owner.Dispose(); }

        ends.VerifyRestored();
        Check(shell.sharedMesh == shellHome, "Stock shell restores exactly.");
        Check(Vector3.Distance(Local(rearAnchor), rearHome) < .00005f && Vector3.Distance(Local(chain), chainHome) < .00005f,
            "Rear anchor and chain restore exactly.");
        Check(coal.center == refillCentre && coal.size == refillSize && Vector3.Distance(Local(coal.transform), refillPosition) < .00005f && Vector3.Distance(Local(pickup), pickupPosition) < .00005f, "Coal pickup and refill restore to stock.");
        for (int i = 0; i < hatchDoors.Length; i++)
            Check(Points(hatchDoors[i]).Zip(doorHomes[i], (p, q) => Vector3.Distance(p, q)).Max() < .00005f, "Stock hatch pose restores.");
        if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures));
        File.AppendAllText(Path.Combine(validationOutput, "measurements.txt"),
            "Body ratio " + factor + " body extension " + bodyShift + " rear extension " + rearShift + " hatch translation " + hatchShift + "\n");
    }


    // Everything on the rear face (James, 31 Dec 2026): buffers on the red beam,
    // lamps, brackets and bolts on the bunker. Drawn vertices are measured, so a
    // part that moves less or more than its mounting fails.
    private sealed class RearEnd
    {
        private readonly Transform host, pile;
        private readonly List<(string name, MeshFilter filter, Mesh mesh, Vector3[] home, int[] drawn)> parts = new List<(string, MeshFilter, Mesh, Vector3[], int[])>();
        private readonly List<(string name, Transform part, Transform home, float z)> rigid = new List<(string, Transform, Transform, float)>();
        private readonly MeshFilter lod; private readonly Mesh lodHome;
        private readonly (Transform t, Vector3 scale, Vector3 position)[] stages;
        internal RearEnd(Transform host, Transform body, Transform external)
        {
            this.host = host;
            foreach (var f in body.GetComponentsInChildren<MeshFilter>(true).Concat(host.Find("LocoS060_Headlights/RearSide").GetComponentsInChildren<MeshFilter>(true)))
            {
                if (f.sharedMesh == null || !f.sharedMesh.isReadable || f.name == "Glare") continue;
                var home = Points(f); var drawn = f.sharedMesh.triangles.Distinct().ToArray();
                if (drawn.Any(i => home[i].z < -3.558f)) parts.Add((f.sharedMesh.name, f, f.sharedMesh, home, drawn));
            }
            foreach (Transform t in host.Find("[buffers]")) if (Z(t) < 0) rigid.Add((t.name, t, t.parent, Z(t)));
            Check(parts.Any(p => p.name == "s060_buffer_stems") && parts.Any(p => p.name.StartsWith("s060_headlight_glass_R")) && rigid.Any(p => p.name == "HookPlate_R") &&
                rigid.Count(p => p.name.StartsWith("Buffer_R")) == 2 && parts.Count >= 7, "Native rear-end parts are present: " + string.Join(", ", parts.Select(p => p.name)));
            lod = host.Find("[interior LOD]").GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_cab_LOD1"); lodHome = lod.sharedMesh;
            Check(!lodHome.isReadable, "The native cab LOD1 is unreadable, as in B99.");
            pile = external.Find("Indicators/I_CoalStorage"); stages = pile.GetComponentsInChildren<Transform>(true).Select(t => (t, t.localScale, t.localPosition)).ToArray();
            Check(pile.GetComponentsInChildren<MeshFilter>(true).All(f => !f.sharedMesh.isReadable), "The native coal stages are unreadable, as in B99.");
        }
        private float Z(Transform t) => host.InverseTransformPoint(t.position).z;
        private Vector3[] Points(MeshFilter f) => f.sharedMesh.vertices.Select(v => host.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray();
        private static bool Rung(Vector3 p) => Mathf.Abs(p.x) > 1.281f && p.z > -3.94f && p.z < -3.558f && (p.y > 1.49f && p.y < 1.63f || p.y > 2.02f && p.y < 2.15f);
        private static bool Rail(Vector3 p) => Mathf.Abs(p.x) > .70f && Mathf.Abs(p.x) < .78f && p.y > 2.60f && p.y < 3.33f && p.z > -3.65f && p.z < -3.61f;
        internal void Verify(float shift, float factor)
        {
            float worst = 0; int count = 0;
            foreach (var part in parts)
            {
                var now = Points(part.filter);
                var rear = part.drawn.Where(i => part.home[i].z < -3.558f && !Rung(part.home[i]) && !Rail(part.home[i])).ToArray();
                float error = rear.Length == 0 ? 0 : rear.Max(i => Vector3.Distance(now[i], part.home[i] + Vector3.back * shift));
                worst = Mathf.Max(worst, error); count += rear.Length;
                Check(error < .0002f, factor + ": " + part.name + " rear end moves as one piece; worst part is " + (error * 1000).ToString("F0") + " mm out.");
                float front = part.drawn.Where(i => part.home[i].z >= -3.555f).Select(i => Vector3.Distance(now[i], part.home[i])).DefaultIfEmpty(0).Max();
                Check(front < .0002f, factor + ": " + part.name + " keeps its cab and chassis in place; " + (front * 1000).ToString("F0") + " mm out.");
                foreach (bool lower in new[] { false, true }) foreach (int side in new[] { -1, 1 })
                {
                    var moves = part.drawn.Where(i => Rung(part.home[i]) && part.home[i].x * side > 0 && part.home[i].y < 1.8f == lower).Select(i => part.home[i].z - now[i].z).ToArray();
                    if (moves.Length == 0) continue;
                    float expected = shift * (lower ? (3.6965f - 3.4998f) / (3.96f - 3.4998f) : (3.7985f - 3.4998f) / (4.16f - 3.4998f));
                    Check(moves.Max() - moves.Min() < .0002f && Mathf.Abs(moves[0] - expected) < .001f, factor + ": " + part.name + " side rung and its bolts stay together on the side sheet; spread " + ((moves.Max() - moves.Min()) * 1000).ToString("F0") + " mm.");
                }
            }
            Check(count > 1500, "Rear-end check covers the native geometry: " + count);
            // The later buffer check hands the heads to the native rig, which then owns their pose.
            foreach (var part in rigid) Check(Mathf.Abs(part.z - Z(part.part) - shift) < .0001f, factor + ": " + part.name + " moves with the beam.");
            Measure("rear worst " + factor, worst);
            Check(lod.sharedMesh != lodHome && lod.sharedMesh.isReadable, factor + ": the distant cab gets a fitted copy.");
            if (lod.sharedMesh.isReadable) Check(Mathf.Abs(Points(lod).Min(p => p.z) + 4.138f + shift) < .001f, factor + ": the distant cab's bunker lining reaches the moved rear sheet.");
            foreach (var stage in pile.GetComponentsInChildren<MeshFilter>(true))
            {
                var b = stage.sharedMesh.bounds;
                float rear = host.InverseTransformPoint(stage.transform.TransformPoint(b.min)).z, front = host.InverseTransformPoint(stage.transform.TransformPoint(b.max)).z;
                bool top = stage.sharedMesh.name == "LocoS060_coal1";
                float stock = (top ? -4.188f : -4.138f);
                // Allow for the gap the stock stage already has at the stock sheet.
                float gap = rear - (stock - shift) - Mathf.Max(0, b.min.z - stock);
                Check(gap < (stage.transform.parent == pile ? .001f : .05f) && rear > (top ? -4.2115f : -4.172f) - shift && front < -3.50f,
                    factor + ": " + stage.sharedMesh.name + " fills the bunker without passing through it; gap " + (gap * 1000).ToString("F0") + " mm.");
            }
        }
        internal void VerifyRestored()
        {
            Check(parts.All(p => p.filter.sharedMesh == p.mesh) && lod.sharedMesh == lodHome && rigid.All(p => p.part.parent != p.home || Mathf.Abs(Z(p.part) - p.z) < .0001f) &&
                stages.All(p => p.t.localScale == p.scale && Vector3.Distance(p.t.localPosition, p.position) < .00001f), "The whole rear end, distant cab and coal pile return to stock.");
        }
    }

    private static void ValidatePonyMount(Assembly mod, Component car, Transform body)
    {
        var root = car.transform;
        var ownerType = mod.GetType("RearrangedS060.S060SixTwo", true);
        var baseType = mod.GetType("RearrangedS060.S060Conversion", true);
        var partsType = mod.GetType("RearrangedS060.S060Parts", true);
        var parts = Activator.CreateInstance(partsType, true);
        Set(parts, "Car", car); Set(parts, "Body", body);
        var owner = Activator.CreateInstance(ownerType, true);
        baseType.GetProperty("Parts", All).SetValue(owner, parts);
        var shell = body.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "s060_body" && f.sharedMesh.isReadable);
        var renderer = shell.GetComponent<MeshRenderer>();
        var native = shell.sharedMesh;
        var paint = new Material(Shader.Find("Standard"));
        renderer.sharedMaterial = paint; owned.Add(paint);
        var axle = new Vector3(0, .360f, -3.09f);
        ownerType.GetMethod("AddFrameMount", All).Invoke(owner, new object[] { axle });
        var mount = body.Find("[Rearranged S060 pony frame mount]").GetComponent<MeshFilter>();
        var mesh = mount.sharedMesh;
        var points = mesh.vertices.Select(p => root.InverseTransformPoint(mount.transform.TransformPoint(p))).ToArray();
        Check(Mathf.Abs(points.Min(p => p.y) - .851f) < .0001f &&
              Mathf.Abs(points.Max(p => p.y) - 1.005f) < .0001f, "Native 0-6-2 mount spans the measured interface.");
        Check(Mathf.Abs((points.Min(p => p.z) + points.Max(p => p.z)) * .5f + 3.094f) < .0001f,
            "Mount aligns with the repositioned native donor support.");
        var layout = mod.GetType("RearrangedS060.S060TrailingLayout", true);
        Check((float)layout.GetField("CentreZ", All).GetRawConstantValue() == -3.09f,
            "Production 0-6-2 pony station is 290 mm farther aft.");
        ownerType.GetMethod("ReleasePresentationMeshes", All).Invoke(owner, null);
        Check(mesh == null, "0-6-2 pony mount mesh is released on cleanup.");
        Object.DestroyImmediate(mount.gameObject);
        var fixedGear = mod.GetType("RearrangedS060.S060FixedValveGear", true);
        using ((IDisposable)fixedGear.GetMethod("Apply", All).Invoke(null, new object[] { body }))
            Check(shell.sharedMesh.triangles.Length < native.triangles.Length, "The existing fixed casting filter removes stale native gear faces.");
        Check(shell.sharedMesh == native, "Fixed casting cleanup restores the original native mesh.");
    }

    private static void ValidateDockside(Assembly mod)
    {
        var bundle = AssetBundle.LoadFromFile(Path.Combine(mods, "RearrangedS060", "assets", "Dockside", "ccl_bundle"));
        Check(bundle != null, "Exact installed Dockside bundle opens.");
        var pack = bundle.LoadAllAssets<CCL.Types.CustomCarPack>().Single();
        var car = Object.Instantiate(pack.Cars[0].liveries[0].prefab);
        var renderers = car.GetComponentsInChildren<MeshRenderer>(true);
        var steel = renderers.Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "DocksidePlaceholder" &&
            !r.name.EndsWith("(native alias)", StringComparison.Ordinal)).ToArray();
        var brass = renderers.Where(r => r.sharedMaterial != null && r.sharedMaterial.name == "CockBrass").ToArray();
        Check(steel.Length > 50 && brass.Length == 8, "Actual Dockside placeholder geometry and eight brass outlets found.");
        var brassMaterial = brass[0].sharedMaterial;
        var stock = new Material(Shader.Find("Standard")) { name = "LocoS060Green_Body" };
        var helper = mod.GetType("RearrangedS060.S060NativeSteel", true);
        helper.GetField("material", All).SetValue(null, stock);
        helper.GetMethod("ApplyToDockside", All).Invoke(null, new object[] { car });
        Check(steel.All(r => r.sharedMaterial == stock), "All visible non-alias Dockside placeholders get native valve-gear steel.");
        Check(brass.All(r => r.sharedMaterial != brassMaterial && r.sharedMaterial.shader == stock.shader &&
            r.sharedMaterial.color == brassMaterial.color && r.sharedMaterial.GetFloat("_Metallic") == brassMaterial.GetFloat("_Metallic")),
            "Brass uses an owned material with native shader and the original finish.");
        Object.DestroyImmediate(car); Object.DestroyImmediate(stock); bundle.Unload(true);
    }

    private static void ValidateBuffers(Assembly game, Assembly mod, Component car)
    {
        var host = car.transform;
        var filter = host.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_buffer_stems");
        var original = filter.sharedMesh;
        var buffers = host.Find("[buffers]");
        var controllers = new List<(Transform rig, Component native, Transform[] anchors, Transform[] models)>();
        var nativeType = game.GetType("TrainBufferController", true);
        foreach (var rig in buffers.Cast<Transform>().Where(t => t.name == "BuffersAndChainRig").ToArray())
        {
            var anchors = new[] { rig.Find("buffer anchor left"), rig.Find("buffer anchor right") };
            string suffix = host.InverseTransformPoint(rig.position).z > 0 ? "F" : "R";
            var models = new[] { buffers.Find("Buffer_" + suffix + (suffix == "F" ? "L" : "R")),
                buffers.Find("Buffer_" + suffix + (suffix == "F" ? "R" : "L")) };
            var native = rig.gameObject.AddComponent(nativeType);
            Set(native, "couplingScanner", rig.gameObject.AddComponent(game.GetType("CouplingScanner", true)));
            Set(native, "bufferAnchorLeft", anchors[0]); Set(native, "bufferAnchorRight", anchors[1]);
            Set(native, "bufferModelLeft", models[0]); Set(native, "bufferModelRight", models[1]);
            nativeType.GetMethod("Awake", All).Invoke(native, null);
            controllers.Add((rig, native, anchors, models));
        }
        Check(controllers.Count == 2, "Both native buffer rigs are present.");
        float Tip(Transform rig, Transform anchor, Mesh mesh)
        {
            var toRig = rig.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            var vertices = mesh.vertices; return mesh.triangles.Distinct().Select(i => toRig.MultiplyPoint3x4(vertices[i]))
                .Where(p => Mathf.Abs(p.x - anchor.localPosition.x) < .145f && Mathf.Abs(p.y) < .16f && p.z > -.5f)
                .Max(p => p.z);
        }
        float Face(Transform rig, Transform model) =>
            rig.InverseTransformPoint(model.TransformPoint(Vector3.forward * .03951f)).z;
        var compress = nativeType.GetMethod("UpdateBufferCompression", All);
        foreach (var set in controllers) compress.Invoke(set.native, new object[] { 1f, 1f });
        foreach (var set in controllers)
            for (int i = 0; i < set.anchors.Length; i++)
                Check(Tip(set.rig, set.anchors[i], original) - Face(set.rig, set.models[i]) > .19f,
                    "Baseline native fixed piston extends through the compressed buffer head.");
        var type = mod.GetType("RearrangedS060.S060BufferStems", true);
        var owner = (IDisposable)type.GetMethod("Bind", All).Invoke(null, new object[] { car });
        var update = type.GetMethod("LateUpdate", All);
        try
        {
            foreach (float fraction in new[] { 0f, .25f, .333f, .5f, .75f, 1f, .5f, 0f })
            {
                foreach (var set in controllers) compress.Invoke(set.native, new object[] { fraction, fraction });
                update.Invoke(owner, null);
                foreach (var set in controllers)
                    for (int i = 0; i < set.anchors.Length; i++)
                    {
                        Check(Mathf.Abs(set.anchors[i].localPosition.z - .3f * (1f - fraction)) < .00001f, "Native 300 mm travel is retained.");
                        float oldTip = Tip(set.rig, set.anchors[i], original);
                        float tip = Tip(set.rig, set.anchors[i], filter.sharedMesh);
                        float face = Face(set.rig, set.models[i]);
                        Check(Mathf.Abs(tip - Mathf.Min(oldTip, face + .001f)) < .00012f,
                            "Piston stays inside the head by at most the 1 mm join allowance.");
                    }
            }
        }
        finally { owner.Dispose(); }
        Check(filter.sharedMesh == original, "Disposal restores the exact native stem mesh.");
    }


    private static void ValidateCoal(Assembly mod, Data data)
    {
        var sim = Assembly.LoadFrom(Path.Combine(managed, "DV.Simulation.dll"));
        var type = mod.GetType("RearrangedS060.S060MeyerCapacity", true);
        var scaleCoal = type.GetMethod("ScaleCoal", All);
        foreach (bool restoring in new[] { false, true })
        {
            var flow = Flow(sim, data, out var water, out var coal);
            using ((IDisposable)scaleCoal.Invoke(null, new object[] { flow, restoring, null, 1.4f }))
            {
                Check(Math.Abs(Value(coal, "capacity") - 1680f) < .01f, "0-6-2 coal uses 1.4x the native capacity.");
                Check(Math.Abs(PortValue(coal, "capacityReadOutPort") - 1680f) < .01f, "Native capacity port reports 1680 kg.");
                Check(Math.Abs(PortValue(coal, "amountReadOut") - (restoring ? 840f : 600f)) < .01f,
                    "Saved fraction and live switching preserve their respective fuel quantities.");
                Check(Value(water, "capacity") == data.waterCapacity && PortValue(water, "amountReadOut") == .75f * data.waterCapacity,
                    "Coal resizing preserves the native water capacity and quantity.");
            }
            Check(Value(coal, "capacity") == data.coalCapacity && PortValue(coal, "capacityReadOutPort") == data.coalCapacity,
                "Removing the 0-6-2 returns coal capacity to stock.");
            Check(Math.Abs(PortValue(coal, "amountReadOut") - (restoring ? 840f : 600f)) < .01f,
                "Returning to stock preserves coal that fits in the stock bunker.");
        }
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






