#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class S060ZCouplersAudit
{
    private const BindingFlags Static = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
    private const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    private static readonly Vector3 PivotOffset = new Vector3(0, -.067f, -1);
    private static Assembly game, zc, core;
    private static Type compat, hooks, followerType;
    private static int checks;

    public static void Run()
    {
        string output = Environment.GetEnvironmentVariable("S060_ZC_REPORT");
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            game = Resolve(null, new ResolveEventArgs("Assembly-CSharp"));
            core = Assembly.LoadFrom(Environment.GetEnvironmentVariable("S060_ZC_CORE"));
            compat = core.GetType("RearrangedS060.S060ZCouplers", true);
            var radioRoot = new GameObject("Inactive S060 radio");
            radioRoot.SetActive(false);
            try
            {
                var radioType = core.GetType("RearrangedS060.S060Radio", true);
                var radio = radioRoot.AddComponent(radioType);
                Set(radio, "choice", 12);
                var selection = radioType.GetMethod("Selection", Instance).Invoke(radio, null);
                Check((string)selection.GetType().GetProperty("Name", Instance).GetValue(selection) == "0-6-0 Tender",
                    "Radio choice 12 offers 0-6-0 Tender");
            }
            finally { Object.DestroyImmediate(radioRoot); }
            string zipDll = Environment.GetEnvironmentVariable("S060_ZC_DLL");
            if (string.IsNullOrEmpty(zipDll))
            {
                Check(!(bool)compat.GetProperty("Available", Static).GetValue(null), "Optional contract stays inactive without ZCouplers");
            }
            else
            {
                zc = Assembly.LoadFrom(zipDll);
                hooks = zc.GetType("DvMod.ZCouplers.Visuals.HookManager", true);
                followerType = zc.GetType("DvMod.ZCouplers.Visuals.GadgetAnchorFollower", true);
                Check((bool)compat.GetProperty("Available", Static).GetValue(null), "Exact binary contract binds");
                using (var profile = new AARFixture())
                {
                    foreach (bool late in new[] { false, true })
                    foreach (bool front in new[] { false, true })
                    foreach (float yaw in new[] { 0f, 73f })
                        Verify(late, front, yaw);
                }
            }
            File.WriteAllText(output, checks + " coupling compatibility assertions passed.");
            EditorApplication.Exit(0);
        }
        catch (Exception ex)
        {
            File.WriteAllText(output, ex.ToString());
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }

    private sealed class AARFixture : IDisposable
    {
        private readonly GameObject socketModel = GameObject.CreatePrimitive(PrimitiveType.Cube);
        internal AARFixture()
        {
            var settings = Activator.CreateInstance(zc.GetType("DvMod.ZCouplers.Core.Settings", true));
            Set(settings, "selectedCoupler", "AAR");
            zc.GetType("DvMod.ZCouplers.Core.Main", true).GetField("settings", Static).SetValue(null, settings);
            var profile = Activator.CreateInstance(zc.GetType("DvMod.ZCouplers.Core.Profiles.AARKnuckleProfile", true));
            zc.GetType("DvMod.ZCouplers.Core.Profiles.CouplerProfiles", true).GetMethod("Register").Invoke(null, new[] { profile });
            var cache = (IDictionary)zc.GetType("DvMod.ZCouplers.Visuals.AssetManager", true)
                .GetField("profileAssetCache", Static).GetValue(null);
            cache["AAR"] = new Dictionary<string,GameObject> { ["socket"] = socketModel };
        }
        public void Dispose() => Object.DestroyImmediate(socketModel);
    }

    private static void Verify(bool late, bool front, float yaw)
    {
        var root = new GameObject("Inactive S060-ZCouplers fixture");
        root.SetActive(false);
        try
        {
            var interior = Group(root.transform, "interior");
            var buffers = Group(root.transform, "[buffers]");
            var datum = Group(root.transform, "fixed lamp datum");
            datum.localPosition = new Vector3(0, 0, -6.1f);
            string end = front ? "_F" : "_R";
            var plate = Group(buffers, "HookPlate" + end);
            plate.localPosition = new Vector3(.01f, 1, front ? 4.0f : -4.0f);
            var anchor = Group(root.transform, front ? "[coupler front]" : "[coupler rear]");
            anchor.localPosition = new Vector3(0, 1, front ? 4.57f : -4.57f);
            anchor.localRotation = Quaternion.Euler(0, front ? 0 : 180, 0);
            var rig = Group(buffers, "BuffersAndChainRig");
            rig.localPosition = new Vector3(0, 1, front ? 4.31f : -4.31f);
            Group(rig, "buffer anchor left");
            Group(rig, "buffer anchor right");
            var body = Group(root.transform, "body");
            var stems = Group(body, "s060_buffer_stems");
            var stemMesh = new Mesh();
            stemMesh.vertices = new[] { new Vector3(0, 0, 2), new Vector3(0, 1, 2), new Vector3(1, 1, 2),
                new Vector3(0, 0, -2), new Vector3(0, 1, -2), new Vector3(1, 1, -2) };
            stemMesh.triangles = new[] { 0, 1, 2, 3, 4, 5 };
            stems.gameObject.AddComponent<MeshFilter>().sharedMesh = stemMesh;
            stems.gameObject.AddComponent<MeshRenderer>();
            IDisposable lamps = null;
            var chain = Group(interior, "native chain");
            chain.position = anchor.position;
            var snap = Group(interior, "native gadget snap");
            snap.localPosition = chain.localPosition + new Vector3(.08f, .2f, .14f);
            var car = root.AddComponent(game.GetType("TrainCar", true));
            var coupler = anchor.gameObject.AddComponent(game.GetType("Coupler", true));
            var visual = rig.gameObject.AddComponent(game.GetType("VisualCouplerInit", true));
            var script = chain.gameObject.AddComponent(game.GetType("ChainCouplerInteraction", true));
            var adapter = chain.gameObject.AddComponent(game.GetType("ChainCouplerCouplerAdapter", true));
            var snapComponent = snap.gameObject.AddComponent(game.GetType("DV.Items.ItemSnapPointCoupler", true));
            Set(car, "interior", interior);
            Set(coupler, "train", car);
            Set(coupler, "isFrontCoupler", front);
            Set(coupler, "visualCoupler", visual);
            Set(visual, "chain", chain);
            Set(visual, "couplerSnapPoint", snapComponent);
            Set(script, "couplerAdapter", adapter);
            Set(adapter, "coupler", coupler);
            root.transform.SetPositionAndRotation(new Vector3(129, 6, -827), Quaternion.Euler(0, yaw, 0));

            var homeAnchor = anchor.localPosition;
            var homeChain = chain.localPosition;
            var homeSnap = snap.localPosition;
            var homePlate = plate.localPosition;
            var pivotTable = (IDictionary)hooks.GetField("pivots", Static).GetValue(null);
            Transform pivot = null, gadget = null, socket = null;
            Component follower = null;
            var expectedSocketOffset = new Vector3(0, -.01f, front ? .01f : -.01f);
            void Initialize()
            {
                hooks.GetMethod("EnsureSocketPlates", Static).Invoke(null, new object[] { car, true });
                socket = buffers.Find("ZC_Socket" + end);
                Check(socket != null && socket.parent == buffers, "Actual socket creation under buffers");
                Check(!plate.gameObject.activeSelf, "ZCouplers owns plate visibility");
                Near(socket.localPosition, plate.localPosition + expectedSocketOffset, "AAR profile socket offset");
                pivot = Group(interior, front ? "ZCouplers pivot front" : "ZCouplers pivot rear");
                pivot.position = anchor.TransformPoint(PivotOffset);
                pivot.rotation = anchor.rotation;
                pivotTable[script] = pivot;
                gadget = Group(Group(pivot, "AAR_closed"), "GadgetAnchor");
                gadget.localPosition = new Vector3(.06f, .14f, .33f);
                followerType.GetMethod("Attach", Static).Invoke(null, new object[] { script });
                follower = snap.GetComponent(followerType);
                Check(follower != null, "Actual gadget follower attached");
            }

            void Change(Vector3 anchorPosition, Vector3 chainPosition, Vector3 platePosition, bool separatePlate)
            {
                using ((IDisposable)compat.GetMethod("Follow", Static).Invoke(null, new object[] { coupler, !separatePlate }))
                {
                    anchor.localPosition = anchorPosition;
                    chain.localPosition = chainPosition;
                    if (!separatePlate) plate.localPosition = platePosition;
                }
                if (!separatePlate) return;
                if (lamps != null) { lamps.Dispose(); lamps = null; }
                else
                {
                    var bind = core.GetType("RearrangedS060.S060MeyerLights", true).GetMethod("BindFairlieDrawgear", Static);
                    lamps = (IDisposable)bind.Invoke(null, new object[] { root.transform, body, datum, platePosition - homePlate });
                    Check(plate.parent == buffers, "Actual S060 rear lamp binding retains ZCouplers lookup");
                }
            }

            if (!late) Initialize();
            float sign = front ? 1f : -1f;
            for (int cycle = 0; cycle < 2; cycle++)
            {
                // Existing-object and late-object paths. The extra chain shift
                // models the Meyer pocket correction independently of the anchor.
                var delta = Vector3.forward * sign * (front ? 4.27f : 3.70f);
                var chainDelta = delta + (!front ? Vector3.back * .295f : Vector3.zero);
                if (follower != null) followerType.GetMethod("LateUpdate", Instance).Invoke(follower, null);
                Change(homeAnchor + delta, homeChain + chainDelta, homePlate + delta, !front);
                if (follower == null)
                {
                    Near(snap.localPosition, homeSnap + chainDelta, "Late attach sees relocated vanilla snap");
                    Initialize();
                }
                var sameSocket = buffers.Find("ZC_Socket" + end);
                hooks.GetMethod("EnsureSocketPlates", Static).Invoke(null, new object[] { car, true });
                Check(buffers.Find("ZC_Socket" + end) == sameSocket, "Socket creation is idempotent");
                Near(socket.localPosition, plate.localPosition + expectedSocketOffset, "Converted socket follows plate");
                Near(pivot.position, anchor.TransformPoint(PivotOffset), "Converted hook follows physical anchor");
                Near((Vector3)followerType.GetField("vanillaLocalPosition", Instance).GetValue(follower), homeSnap + chainDelta,
                    "Converted fallback follows native chain");
                followerType.GetMethod("LateUpdate", Instance).Invoke(follower, null);
                Near(snap.position, gadget.position, "Native follower uses the converted hook's gadget anchor");
                Change(homeAnchor, homeChain, homePlate, !front);
                Near(pivot.position, anchor.TransformPoint(PivotOffset), "Stock hook restored in place");
                Near(socket.localPosition, homePlate + expectedSocketOffset, "Stock socket restored in place");
                Near(snap.position, gadget.position, "Attached snap moves back with stock hook");
                followerType.GetMethod("RestoreVanillaPose", Instance).Invoke(follower, null);
                Near(snap.localPosition, homeSnap, "Native fallback snaps back to stock");
                Check(!plate.gameObject.activeSelf, "Native plate held hidden on repeat/restore");
            }
            pivotTable.Remove(script);
        }
        finally { Object.DestroyImmediate(root); }
    }

    private static void Set(object holder, string name, object value) =>
        holder.GetType().GetField(name, Instance).SetValue(holder, value);

    private static Transform Group(Transform parent, string name)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        return child;
    }

    private static void Near(Vector3 a, Vector3 b, string label) =>
        Check(Vector3.Distance(a,b) < .0004f, label + ": " + a + " vs " + b);

    private static void Check(bool pass, string label)
    {
        if (!pass) throw new InvalidOperationException(label);
        checks++;
    }

    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);
        if (loaded != null) return loaded;
        string managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED");
        foreach (string dir in new[] { managed, Path.Combine(managed, "UnityModManager") })
        {
            string path = Path.Combine(dir, name + ".dll");
            if (File.Exists(path)) return Assembly.LoadFrom(path);
        }
        return null;
    }
}
#endif
