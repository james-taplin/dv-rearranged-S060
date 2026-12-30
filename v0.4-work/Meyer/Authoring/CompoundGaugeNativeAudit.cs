#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

// The LP chest gauge built by the production owner from the installed S060 cab's
// own meshes, readers and gauges. No game scene, cab streaming or driving runs.
public static class CompoundGaugeNativeAudit
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private const string High = "steamEngine.STEAM_CHEST_PRESSURE", Low = "rs060FrontEngine.STEAM_CHEST_PRESSURE", GaugeName = "[S060 LP chest gauge]";
    [Serializable] private class Node { public string path, mesh, material, gauge, port; public int layer; public float[] position, rotation, scale, range, vertices, normals, tangents, uv; public int[] triangles; }
    [Serializable] private class Data { public Node[] nodes; public string[] textures; }
    private static int checks;
    private static Assembly game, sim, mod;

    public static void RunBatch()
    {
        string output = Environment.GetEnvironmentVariable("S060_COMPOUND_GAUGE_OUTPUT"), dll = Environment.GetEnvironmentVariable("S060_EXHAUST_AUDIT_RUNTIME"), managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED");
        Directory.CreateDirectory(output); typeof(ExhaustNativeAudit).GetField("managed", All).SetValue(null, managed);
        ResolveEventHandler resolve = (sender, args) => (Assembly)typeof(ExhaustNativeAudit).GetMethod("Resolve", All).Invoke(null, new object[] { sender, args });
        AppDomain.CurrentDomain.AssemblyResolve += resolve;
        var host = new GameObject("Compound gauge locomotive"); host.SetActive(false);
        try
        {
            sim = Assembly.LoadFrom(Path.Combine(managed, "DV.Simulation.dll")); game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll")); mod = Assembly.LoadFrom(dll);
            Run(host, output);
            string hash; using (var sha = SHA256.Create()) using (var file = File.OpenRead(dll)) hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
            File.WriteAllText(Path.Combine(output, "compound-gauge-validation.json"), "{\"passed\":true,\"runtimeSha256\":\"" + hash + "\",\"checks\":" + checks + ",\"gameScene\":false}");
            EditorApplication.Exit(0);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(output, "failure.txt"), error.ToString()); Debug.LogException(error); EditorApplication.Exit(1); }
        finally { UnityEngine.Object.DestroyImmediate(host); AppDomain.CurrentDomain.AssemblyResolve -= resolve; }
    }

    private static void Run(GameObject host, string output)
    {
        string fixture = Environment.GetEnvironmentVariable("S060_COMPOUND_GAUGE_NATIVE");
        var data = JsonUtility.FromJson<Data>(File.ReadAllText(fixture));
        var materials = data.textures.ToDictionary(n => n, n =>
        {
            var texture = new Texture2D(2, 2); texture.LoadImage(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(fixture), "compound-gauge-" + n + ".png")));
            return new Material(Shader.Find("Standard")) { name = n, mainTexture = texture };
        });
        var glassMaterial = new Material(Shader.Find("Legacy Shaders/Transparent/Diffuse")) { name = "glass", color = new Color(.7f, .9f, 1f, .12f) };
        Material For(string name) => !name.StartsWith("Glass", StringComparison.Ordinal) && materials.TryGetValue(name, out var m) ? m : glassMaterial;

        // The car stands turned and off the origin, as it would on track.
        host.transform.SetPositionAndRotation(new Vector3(31, 4, -17), Quaternion.Euler(2, 143, -1));
        Build(data.nodes.Where(n => n.path.StartsWith("LocoS060/", StringComparison.Ordinal) || n.path == "LocoS060"), host.transform, For);
        var portType = sim.GetType("LocoSim.Implementations.Port", true); var definition = sim.GetType("LocoSim.Definitions.PortDefinition", true);
        object Port(string engine, float value) => Activator.CreateInstance(portType, engine, Activator.CreateInstance(definition, Enum.Parse(sim.GetType("LocoSim.Definitions.PortType", true), "READONLY_OUT"),
            Enum.Parse(sim.GetType("LocoSim.Definitions.PortValueType", true), "PRESSURE"), "STEAM_CHEST_PRESSURE"), value);
        var high = Port("steamEngine", 13f); var low = Port("rs060FrontEngine", 5f);
        var flowType = sim.GetType("LocoSim.Implementations.SimulationFlow", true); var flow = FormatterServices.GetUninitializedObject(flowType);
        var table = Field(flowType, "fullPortIdToPort"); var ports = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(typeof(string), portType)); ports.Add(High, high); ports.Add(Low, low);
        table.SetValue(flow, table.FieldType.IsInstanceOfType(ports) ? ports : Activator.CreateInstance(table.FieldType, ports));
        var car = host.AddComponent(game.GetType("TrainCar", true));
        var ownerType = mod.GetType("RearrangedS060.S060CompoundGauges", true);

        GameObject Cab()
        {
            var cab = new GameObject("Native cab"); cab.SetActive(false); cab.transform.SetParent(host.transform, false);
            Build(data.nodes.Where(n => n.path.StartsWith("LocoS060_Interior", StringComparison.Ordinal)), cab.transform, For);
            var controller = cab.AddComponent(game.GetType("DV.Simulation.Controllers.IndicatorPortReadersController", true));
            var readerType = game.GetType("DV.Simulation.Ports.IndicatorPortReader", true); var chest = Chest(cab).GetComponent(readerType);
            var entries = Array.CreateInstance(readerType, 1); entries.SetValue(chest, 0); Field(controller.GetType(), "entries").SetValue(controller, entries);
            readerType.GetMethod("Init").Invoke(chest, new[] { high, null, null }); // the native controller's Start
            return cab;
        }
        Component owner = null; GameObject interior = null, second = null;
        void Frames(int count) { for (int i = 0; i < count; i++) ownerType.GetMethod("LateUpdate", All).Invoke(owner, null); }
        Array Entries(GameObject cab) { var c = cab.GetComponent(game.GetType("DV.Simulation.Controllers.IndicatorPortReadersController", true)); return (Array)Field(c.GetType(), "entries").GetValue(c); }
        Transform Lp(GameObject cab) => cab.GetComponentsInChildren<Transform>(true).SingleOrDefault(t => t.name == GaugeName);
        int Listeners(object port) => ((Delegate)Field(portType, "ValueUpdatedInternally").GetValue(port))?.GetInvocationList().Length ?? 0;
        try
        {
            interior = Cab(); Set(car, "loadedInterior", interior);
            int nativeObjects = interior.GetComponentsInChildren<Transform>(true).Length, nativeMeshes = Resources.FindObjectsOfTypeAll<Mesh>().Length;
            Render(interior, Path.Combine(output, "cab-before.png"), .45f);
            owner = (Component)ownerType.GetMethod("Attach", All).Invoke(null, new object[] { car, flow });
            Frames(2); Check(Lp(interior) == null && Listeners(low) == 0, "The gauge waits for the native cab readers to start");
            Frames(1); var lp = Lp(interior); Check(lp != null, "The LP gauge joins the loaded cab");
            var chest = Chest(interior);

            // Placement and native parts.
            Check(Mathf.Abs(chest.InverseTransformPoint(lp.position).y - .106f) < 1e-4f && Mathf.Abs(chest.InverseTransformPoint(lp.position).x) < 1e-4f && Quaternion.Angle(chest.rotation, lp.rotation) < .05f, "LP gauge sits squarely above CHEST");
            Mesh Part(string name) => lp.Find(GaugeName + " " + name).GetComponent<MeshFilter>().sharedMesh;
            Bounds Local(string name) => Part(name).bounds;
            Check(Part("face").triangles.Length / 3 == 80, "Native dial print and hub copied");
            Check(Part("brass body").triangles.Length / 3 == 670, "Complete native brass body copied without neighbouring pipes; triangles " + Part("brass body").triangles.Length / 3);
            Check(Part("glass").triangles.Length / 3 == 160, "Complete native glass copied");
            foreach (var name in new[] { "face", "brass body", "glass" })
                Check(new Vector2(Local(name).center.x, Local(name).center.y).magnitude < .002f, name + " is centred on the LP needle");
            Check(Local("face").min.z > Local("glass").min.z && Local("brass body").size.x > Local("face").size.x && Local("brass body").max.z > Local("face").max.z, "The face lies inside the brass body and behind its glass");
            Check(new[] { "face", "brass body", "glass", "steam pipe" }.All(n => Part(n).tangents.Length == Part(n).vertexCount && Part(n).normals.Length == Part(n).vertexCount), "Copied parts keep native normal-map data");
            Check(new[] { ("face", "LocoS060_Gauges"), ("brass body", "LocoS060_Interior"), ("steam pipe", "LocoS060_Interior") }.All(p => lp.Find(GaugeName + " " + p.Item1).GetComponent<MeshRenderer>().sharedMaterial == For(p.Item2)), "LP parts share the native cab materials");
            // Nothing else of the native cab may pass through the new body.
            foreach (var filter in interior.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && !f.transform.IsChildOf(lp)))
            {
                var mesh = filter.sharedMesh; var points = mesh.vertices.Select(v => lp.InverseTransformPoint(filter.transform.TransformPoint(v))).ToArray(); var t = mesh.triangles;
                for (int i = 0; i < t.Length; i += 3) for (int a = 0; a <= 8; a++) for (int b = 0; a + b <= 8; b++)
                {
                    var p = points[t[i]] * (1 - (a + b) / 8f) + points[t[i + 1]] * (a / 8f) + points[t[i + 2]] * (b / 8f);
                    if (new Vector2(p.x, p.y).magnitude < .048f && p.z > -.026f && p.z < .014f) throw new InvalidOperationException(filter.name + " passes through the LP gauge at " + p.ToString("F3"));
                }
            }
            checks++;

            // Readings: HP stays on CHEST; LP has its own reader and print.
            var chestGauge = Gauge(chest); var lpGauge = Gauge(lp.Find(GaugeName + " needle"));
            Check(Listeners(high) == 1 && Listeners(low) == 1, "One reader each for HP and LP");
            Check(Value(chestGauge) == 13f && Value(lpGauge) == 5f, "CHEST reads HP and the new gauge reads LP");
            Check((float)Get(lpGauge, "minValue") == 1f && (float)Get(lpGauge, "maxValue") == 9f && (float)Get(lpGauge, "minAngle") == -120f && (float)Get(lpGauge, "maxAngle") == 120f, "LP needle uses its 0-8 bar print's own range and sweep");
            var needle = (Transform)Get(lpGauge, "needle"); var chestNeedle = (Transform)Get(chestGauge, "needle");
            // 5 bar absolute is 4 bar on the print, straight up.
            Check(Quaternion.Angle(needle.localRotation, Quaternion.identity) < .05f, "4 bar points to the top of the LP print");
            Check(Quaternion.Angle(chestNeedle.localRotation, Quaternion.AngleAxis(-135f + 270f * 12f / 18f, (Vector3)Get(chestGauge, "rotationAxis"))) < .05f, "CHEST needle keeps its native 0-18 bar scale");
            Send(low, 3f); Check(Target(lpGauge) == 3f && Target(chestGauge) == 13f, "LP pressure moves only the LP gauge");
            Send(high, 9f); Check(Target(chestGauge) == 9f && Target(lpGauge) == 3f, "HP pressure moves only the CHEST gauge");
            Set(lpGauge, "needInitialValue", true); Send(low, 3.5f); Set(chestGauge, "needInitialValue", true); Send(high, 13.5f); // settle both needles for the pictures
            Check(Entries(interior).Length == 2, "The native cab controller owns the LP reader");
            Render(interior, Path.Combine(output, "cab-after.png"), .45f); Render(interior, Path.Combine(output, "cab-after-close.png"), .16f); Render(interior, Path.Combine(output, "cab-after-side.png"), .3f, 55f);

            // Interior repaint reaches the copied parts.
            var repaint = new Material(materials["LocoS060_Interior"]) { name = "repaint" }; interior.transform.Find("Static/s060_cab").GetComponent<MeshRenderer>().sharedMaterial = repaint; Frames(1);
            Check(lp.Find(GaugeName + " brass body").GetComponent<MeshRenderer>().sharedMaterial == repaint && lp.Find(GaugeName + " steam pipe").GetComponent<MeshRenderer>().sharedMaterial == repaint, "Interior paint changes reach the LP gauge");

            // Leaving and re-entering the cab.
            ownerType.GetMethod("OnInteriorUnloading", All).Invoke(owner, new object[] { interior });
            Check(Lp(interior) == null && Listeners(low) == 0 && Listeners(high) == 1 && Entries(interior).Length == 1, "Cab unload releases the LP gauge and keeps CHEST");
            Frames(5); Check(Lp(interior) == null, "An unloading cab is not fitted again");
            second = Cab(); Set(car, "loadedInterior", second); ownerType.GetMethod("OnInteriorLoaded", All).Invoke(owner, new object[] { second }); Frames(3);
            Check(Lp(second) != null && Listeners(low) == 1, "A reloaded cab gets one LP gauge"); Frames(5); Check(Entries(second).Length == 2, "Later frames add nothing");

            // Choosing another layout.
            ownerType.GetMethod("Release", All).Invoke(owner, null); Check(owner == null, "The gauge owner removes itself"); owner = null;
            Check(Lp(second) == null && Listeners(low) == 0 && Entries(second).Length == 1 && (string)Get(Entries(second).GetValue(0), "portId") == High, "Leaving the compound removes the LP gauge and its reader");
            Send(low, 2f); Check(second.GetComponentsInChildren<Transform>(true).Length == nativeObjects, "The native cab is left as it was");
            UnityEngine.Object.DestroyImmediate(second); second = null; UnityEngine.Object.DestroyImmediate(interior); interior = null;

            // Missing glass or a cab without gauges must not break the arrangement.
            interior = Cab(); Set(car, "loadedInterior", interior); var glass = host.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_gauge_glass"); glass.name = "removed";
            owner = (Component)ownerType.GetMethod("Attach", All).Invoke(null, new object[] { car, flow }); Frames(3); lp = Lp(interior);
            Check(lp != null && lp.Find(GaugeName + " glass") == null && lp.Find(GaugeName + " brass body") != null && Listeners(low) == 1, "Missing glass leaves a working gauge"); glass.name = "s060_gauge_glass";
            ownerType.GetMethod("OnInteriorUnloading", All).Invoke(owner, new object[] { interior });
            var bare = new GameObject("Wrecked cab"); bare.transform.SetParent(host.transform, false); ownerType.GetMethod("OnInteriorLoaded", All).Invoke(owner, new object[] { bare }); Frames(3);
            Check(bare.transform.childCount == 0 && Listeners(low) == 0, "A cab without gauges is left alone");
        }
        finally { if (owner != null) { ownerType.GetMethod("Dispose").Invoke(owner, null); UnityEngine.Object.DestroyImmediate(owner); } }
    }

    private static void Build(IEnumerable<Node> nodes, Transform root, Func<string, Material> material)
    {
        foreach (var n in nodes)
        {
            var names = n.path.Split('/'); var at = root;
            for (int i = 1; i < names.Length; i++) { var next = i == names.Length - 1 ? null : at.Find(names[i]); if (next == null) { next = new GameObject(names[i]).transform; next.SetParent(at, false); } at = next; }
            if (names.Length > 1) { at.localPosition = V(n.position, 0); at.localRotation = new Quaternion(n.rotation[0], n.rotation[1], n.rotation[2], n.rotation[3]); at.localScale = V(n.scale, 0); at.gameObject.layer = n.layer; }
            if (n.mesh.Length > 0)
            {
                int count = n.vertices.Length / 3; var mesh = new Mesh { name = n.mesh, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.vertices = Enumerable.Range(0, count).Select(i => V(n.vertices, i)).ToArray(); mesh.normals = Enumerable.Range(0, count).Select(i => V(n.normals, i)).ToArray();
                mesh.tangents = Enumerable.Range(0, count).Select(i => new Vector4(n.tangents[i * 4], n.tangents[i * 4 + 1], n.tangents[i * 4 + 2], n.tangents[i * 4 + 3])).ToArray();
                mesh.uv = Enumerable.Range(0, count).Select(i => new Vector2(n.uv[i * 2], n.uv[i * 2 + 1])).ToArray(); mesh.triangles = n.triangles; mesh.RecalculateBounds();
                at.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh; at.gameObject.AddComponent<MeshRenderer>().sharedMaterial = material(n.material);
            }
        }
        foreach (var n in nodes.Where(n => n.gauge.Length > 0))
        {
            var at = root.Find(n.path.Substring(n.path.IndexOf('/') + 1)); var gauge = at.gameObject.AddComponent(game.GetType(n.gauge, true));
            Set(gauge, "minValue", n.range[0]); Set(gauge, "maxValue", n.range[1]); Set(gauge, "minAngle", n.range[2]); Set(gauge, "maxAngle", n.range[3]); Set(gauge, "rotationAxis", Vector3.back);
            var pivot = at.Find("pivot"); if (pivot == null) { pivot = new GameObject("pivot").transform; pivot.SetParent(at, false); } Set(gauge, "needle", pivot);
            if (n.port.Length > 0) Set(at.gameObject.AddComponent(game.GetType("DV.Simulation.Ports.IndicatorPortReader", true)), "portId", n.port);
        }
    }
    // Pictures of the cab from the driver's side of the gauge.
    private static void Render(GameObject cab, string path, float half, float turn = 0f)
    {
        var parent = cab.transform.parent; var chest = Chest(cab); var focus = chest.TransformPoint(new Vector3(0, .05f, 0));
        var copy = UnityEngine.Object.Instantiate(cab); copy.transform.SetPositionAndRotation(cab.transform.position, cab.transform.rotation);
        foreach (var b in copy.GetComponentsInChildren<MonoBehaviour>(true)) UnityEngine.Object.DestroyImmediate(b);
        var glass = UnityEngine.Object.Instantiate(parent.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_gauge_glass").gameObject); glass.transform.SetPositionAndRotation(parent.position, parent.rotation);
        foreach (var t in copy.GetComponentsInChildren<Transform>(true).Concat(glass.GetComponentsInChildren<Transform>(true))) t.gameObject.layer = 0;
        copy.SetActive(true); glass.SetActive(true);
        var rig = new GameObject("camera"); var camera = rig.AddComponent<Camera>(); var direction = chest.rotation * Quaternion.Euler(8, turn, 0) * Vector3.forward;
        camera.transform.SetPositionAndRotation(focus - direction * .75f, Quaternion.LookRotation(direction, parent.up)); camera.nearClipPlane = .05f; camera.farClipPlane = 5; camera.fieldOfView = 2 * Mathf.Atan(half / .75f) * Mathf.Rad2Deg;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.35f, .4f, .45f); RenderSettings.ambientLight = new Color(.55f, .55f, .55f);
        var lamp = new GameObject("lamp"); var light = lamp.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = .9f; lamp.transform.rotation = Quaternion.LookRotation(direction, parent.up) * Quaternion.Euler(35, 25, 0);
        var target = new RenderTexture(1000, 1000, 24) { antiAliasing = 4 }; camera.targetTexture = target; camera.Render(); RenderTexture.active = target;
        var image = new Texture2D(1000, 1000, TextureFormat.RGB24, false); image.ReadPixels(new Rect(0, 0, 1000, 1000), 0, 0); image.Apply(); File.WriteAllBytes(path, image.EncodeToPNG());
        RenderTexture.active = null; camera.targetTexture = null;
        foreach (var o in new UnityEngine.Object[] { target, image, rig, lamp, copy, glass }) UnityEngine.Object.DestroyImmediate(o);
    }

    private static Transform Chest(GameObject cab) => cab.transform.Find("Indicators/I_ChestPressure");
    private static Component Gauge(Transform at) => at.GetComponent(game.GetType("IndicatorGaugeLagging", true));
    private static float Value(object gauge) => (float)game.GetType("Indicator", true).GetProperty("Value").GetValue(gauge);
    private static float Target(object gauge) => (float)Get(gauge, "targetValue");
    private static void Send(object port, float value) => port.GetType().GetProperty("Value").SetValue(port, value);
    private static Vector3 V(float[] a, int i) => new Vector3(a[i * 3], a[i * 3 + 1], a[i * 3 + 2]);
    private static FieldInfo Field(Type type, string name)
    { for (var t = type; t != null; t = t.BaseType) { var f = t.GetField(name, All | BindingFlags.DeclaredOnly) ?? t.GetField("<" + name + ">k__BackingField", All | BindingFlags.DeclaredOnly); if (f != null) return f; } throw new MissingFieldException(type.FullName, name); }
    private static object Get(object o, string name) => Field(o.GetType(), name).GetValue(o);
    private static void Set(object o, string name, object value) => Field(o.GetType(), name).SetValue(o, value);
    private static void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); checks++; }
}
#endif
