#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

// James reported (17 Nov 2026) the installed Fairlie's rear buffer heads far
// behind the loco and detached. Drives the production Fairlie rear-coupling
// move and drawgear binding over the exact native coupling transforms/meshes.
// No rail physics, live coupling or gameplay is run.
public static class FairlieRearCouplingAudit
{
    [Serializable] class Data { public Node[] nodes; public Entry[] meshes; }
    [Serializable] class Node { public string name, mesh; public Vector3 position, scale; public Quaternion rotation; public Node[] children; }
    [Serializable] class Entry { public string name; public Vector3[] vertices; public int[] triangles; }
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    public static readonly List<string> Failures = new List<string>();
    public static float MaximumHeadError;
    static int checks;
    static void Check(bool value, string message) { checks++; if (!value) Failures.Add(message); }
    public static int Run(Assembly game, Assembly mod, string fixturePath, string lampsPath)
    {
        checks = 0; Failures.Clear(); MaximumHeadError = 0;
        var fixture = JsonUtility.FromJson<Data>(File.ReadAllText(fixturePath));
        var lamps = JsonUtility.FromJson<Data>(File.ReadAllText(lampsPath));
        foreach (bool reparented in new[] { false, true }) foreach (float yaw in new[] { 0f, 73f })
            Validate(game, mod, fixture, lamps, reparented, yaw);
        return checks;
    }
    static void Validate(Assembly game, Assembly mod, Data fixture, Data lamps, bool reparented, float yaw)
    {
        var owned = new List<Object>();
        var root = new GameObject("Inactive native Fairlie coupling audit"); root.SetActive(false);
        try
        {
            var carType = game.GetType("TrainCar", true);
            var car = root.AddComponent(carType);
            var meshes = fixture.meshes.Concat(lamps.meshes).GroupBy(m => m.name).ToDictionary(g => g.Key, g => Mesh(g.First(), owned));
            foreach (var node in fixture.nodes) Tree(node, root.transform, meshes);
            var buffers = root.transform.Find("[buffers]");
            var rig = buffers.Cast<Transform>().Single(t => t.name == "BuffersAndChainRig" && t.localPosition.z < 0);
            var rearAnchor = root.transform.Find("[coupler rear]"); var frontAnchor = root.transform.Find("[coupler front]");
            var couplerType = game.GetType("Coupler", true);
            var rearCoupler = rearAnchor.gameObject.AddComponent(couplerType);
            var couplers = Array.CreateInstance(couplerType, 2);
            couplers.SetValue(frontAnchor.gameObject.AddComponent(couplerType), 0); couplers.SetValue(rearCoupler, 1);
            carType.GetField("couplers").SetValue(car, couplers);
            // Native rear VisualCouplerInit lives on the rear BuffersAndChainRig.
            var visual = rig.gameObject.AddComponent(game.GetType("VisualCouplerInit", true));
            var chain = rig.Find("ChainCoupler"); var hoses = rig.Find("hoses");
            visual.GetType().GetField("chain").SetValue(visual, chain); visual.GetType().GetField("hoses").SetValue(visual, hoses);
            couplerType.GetField("visualCoupler").SetValue(rearCoupler, visual);
            var interior = Group(root.transform, "Native interior");
            if (reparented) { chain.SetParent(interior, true); hoses.SetParent(interior, true); }
            var interactionType = game.GetType("ChainCouplerInteraction", true);
            var interaction = chain.gameObject.AddComponent(interactionType);
            interactionType.GetMethod("Awake", All).Invoke(interaction, null);
            // DV seats each head on its rig anchor at runtime.
            foreach (string side in new[] { "L", "R" }) buffers.Find("Buffer_R" + side).SetParent(rig.Find(side == "R" ? "buffer anchor left" : "buffer anchor right"), true);
            var body = Group(root.transform, "Body");
            var stem = Group(body, "s060_buffer_stems"); stem.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes["s060_buffer_stems"]; stem.gameObject.AddComponent<MeshRenderer>();
            Vector3 Local(Transform part) => root.transform.InverseTransformPoint(part.position);
            var frontHeads = new[] { buffers.Find("Buffer_FL"), buffers.Find("Buffer_FR") };
            var rearHeads = new[] { rig.Find("buffer anchor left").GetChild(0), rig.Find("buffer anchor right").GetChild(0) };
            var plate = buffers.Find("HookPlate_R"); var frontPlate = buffers.Find("HookPlate_F");
            var nativeRearHeads = rearHeads.Select(Local).ToArray(); var nativeRearPlate = Local(plate);
            var frontHeadPositions = frontHeads.Select(Local).ToArray(); var frontPlatePosition = Local(frontPlate);
            root.transform.SetPositionAndRotation(new Vector3(120, 15, -83), Quaternion.Euler(0, yaw, 0));
            var supportType = mod.GetType("RearrangedS060.S060FairlieSupport", true);
            var support = root.AddComponent(supportType);
            supportType.GetField("car", All).SetValue(support, car);
            supportType.GetField("rearAnchor", All).SetValue(support, rearAnchor.localPosition);
            supportType.GetMethod("MoveRearCoupling", All).Invoke(support, null);
            var plan = mod.GetType("RearrangedS060.S060FairliePlan", true);
            float cab = (float)plan.GetField("CabCentre", All).GetRawConstantValue();
            Check(Mathf.Abs(Local(rearAnchor).z - (float)plan.GetField("RearCouplerZ", All).GetRawConstantValue()) < .0001f, "Fairlie physical rear coupler anchor at the opposed native datum");
            // Production places this datum at MeyerPlan.RearCentre (S060Fairlie.Apply).
            var centre = (float)mod.GetType("MeyerPlan", true).GetField("RearCentre", All).GetRawConstantValue();
            var datum = Group(root.transform, "[Fairlie rigid rear lamp datum]"); datum.localPosition = new Vector3(0, 0, centre);
            var offset = (Vector3)supportType.GetProperty("RearOffset", All).GetValue(support, null);
            var lightsType = mod.GetType("RearrangedS060.S060MeyerLights", true);
            var binding = lightsType.GetMethod("BindFairlieDrawgear", All).Invoke(null, new object[] { root.transform, body, datum, offset });
            try
            {
                // Mirror of the native front drawgear about the retained cab.
                Vector3 Opposed(Vector3 p) => new Vector3(-p.x, p.y, 2 * cab - p.z);
                foreach (var head in rearHeads)
                {
                    var p = Local(head);
                    float error = frontHeadPositions.Select(f => Vector3.Distance(p, Opposed(f))).Min();
                    MaximumHeadError = Mathf.Max(MaximumHeadError, error);
                    Check(error < .002f, "Rear buffer head sits at the opposed native front head position (error " + error.ToString("F3") + " m)");
                    Check(Mathf.Abs((p.z - Local(plate).z) - (nativeRearHeads[0].z - nativeRearPlate.z)) < .002f, "Rear buffer head keeps its native standoff from the relocated hook plate");
                }
                Check(Mathf.Abs(Local(plate).z - Opposed(frontPlatePosition).z) < .002f, "Rear hook plate sits at the opposed native front plate position");
                // Head must sit on its own relocated stem: nearest stem vertex
                // within the native head-to-stem distance of the front end.
                var rearStems = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == "[Meyer native rear buffer stems]").ToArray();
                Check(rearStems.Length == 1, "One relocated rear buffer stem copy");
                var stemFilter = stem.GetComponent<MeshFilter>();
                float NearestStem(Vector3 head, MeshFilter f, bool front)
                {
                    var vertices = f.sharedMesh.vertices;
                    return f.sharedMesh.triangles.Distinct().Select(i => root.transform.InverseTransformPoint(f.transform.TransformPoint(vertices[i])))
                        .Where(v => front ? v.z > 0 : v.z < 0).Select(v => Vector3.Distance(v, head)).DefaultIfEmpty(float.PositiveInfinity).Min();
                }
                float nativeGap = frontHeadPositions.Select(h => NearestStem(h, stemFilter, true)).Max();
                foreach (var head in rearHeads)
                    Check(NearestStem(Local(head), rearStems[0], false) <= nativeGap + .002f, "Rear buffer head is attached to its relocated native stem");
            }
            finally { lightsType.GetMethod("Dispose").Invoke(binding, null); }
            Check(rearHeads.All(h => h.parent != null && h.parent.parent == rig), "Drawgear removal returns both buffer anchors to the native rig");
        }
        catch (Exception ex) { Failures.Add("Fairlie rear coupling audit error: " + ex.GetBaseException().Message); checks++; }
        finally { Object.DestroyImmediate(root); foreach (var item in owned) if (item != null) Object.DestroyImmediate(item); }
    }
    static Transform Group(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
    static Transform Tree(Node node, Transform parent, Dictionary<string, Mesh> meshes)
    {
        var part = Group(parent, node.name); part.localPosition = node.position; part.localRotation = node.rotation; part.localScale = node.scale;
        if (!string.IsNullOrEmpty(node.mesh)) part.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[node.mesh];
        foreach (var child in node.children) Tree(child, part, meshes); return part;
    }
    static Mesh Mesh(Entry entry, List<Object> owned) { var mesh = new Mesh { name = entry.name }; mesh.vertices = entry.vertices; mesh.triangles = entry.triangles; mesh.RecalculateBounds(); owned.Add(mesh); return mesh; }
}
#endif
