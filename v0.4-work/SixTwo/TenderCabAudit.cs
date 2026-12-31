#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// The 0-6-0 Tender's opened cab on exact installed meshes, using the production
// interior cut while the interior sits a few millimetres off the car.
public static class TenderCabAudit
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    private static readonly List<Object> owned = new List<Object>();
    private static readonly List<string> failures = new List<string>();
    private static string managed, mods; private static int checks;
    private static void Check(bool ok, string why) { checks++; if (!ok) failures.Add(why); }

    public static void RunBatch()
    {
        string output = Environment.GetEnvironmentVariable("S060_STRETCH_FIXTURE_OUTPUT"), runtime = Environment.GetEnvironmentVariable("S060_EXHAUST_AUDIT_RUNTIME");
        managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED"); mods = Environment.GetEnvironmentVariable("S060_AUDIT_MODS");
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        try
        {
            var game = Assembly.LoadFrom(Path.Combine(managed, "Assembly-CSharp.dll")); var mod = Assembly.LoadFrom(runtime);
            var data = JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("S060_STRETCH_FIXTURE")));
            foreach (float off in new[] { 0f, -.005f, .005f, .02f }) Validate(game, mod, data, off);
            if (failures.Count > 0) throw new InvalidOperationException(string.Join("\n", failures.Distinct()));
            File.WriteAllText(Path.Combine(output, "stretch-validation.json"), "{\"passed\":true,\"checks\":" + checks + ",\"runtimeSha256\":\"" + Hash(runtime) + "\"}");
            EditorApplication.Exit(0);
        }
        catch (Exception ex) { File.WriteAllText(Path.Combine(output, "error.txt"), ex.ToString()); Debug.LogException(ex); EditorApplication.Exit(1); }
        finally { AppDomain.CurrentDomain.AssemblyResolve -= Resolve; foreach (var o in owned) if (o != null) Object.DestroyImmediate(o); }
    }

    private static void Validate(Assembly game, Assembly mod, Data data, float off)
    {
        var host = new GameObject("Tender cab fixture"); host.SetActive(false); owned.Add(host);
        host.transform.SetPositionAndRotation(new Vector3(27, 1, -40), Quaternion.Euler(0, 73, 0));
        var meshes = data.meshes.ToDictionary(m => m.name); var built = new Dictionary<string, Mesh>();
        var car = host.AddComponent(game.GetType("TrainCar", true));
        Tree(data.car, host.transform, meshes, built);
        var interior = Group(null, "Interior"); owned.Add(interior.gameObject); interior.gameObject.SetActive(false);
        interior.SetPositionAndRotation(host.transform.position + Vector3.up * off, host.transform.rotation * Quaternion.Euler(0, 0, off * 8));
        Tree(data.interior, interior, meshes, built);
        var type = mod.GetType("RearrangedS060.S060TenderBody", true);
        var body = Activator.CreateInstance(type, All, null, new object[] { car }, null);
        var cab = interior.Find("Static").GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_cab");
        var native = cab.sharedMesh; string at = (off * 1000).ToString("F0") + " mm: ";
        type.GetMethod("LoadInterior", All).Invoke(body, new object[] { interior.gameObject });
        Check(cab.sharedMesh != native, at + "the interior is opened.");
        var before = Faces(cab, interior, native); var after = Faces(cab, interior, cab.sharedMesh);
        int rays = 0; float gap = 0;
        for (float z = -3.375f; z < -3.24f; z += .03f)
            for (float x = -1.2f; x <= 1.2f; x += .0005f)
            {
                if (Mathf.Abs(x) < .45f || !Ceiling(before, x, z)) continue; // the roof hatch is at the centre
                rays++; if (!Ceiling(after, x, z)) gap++;
            }
        Check(rays > 5000, at + "the native ceiling is measured: " + rays);
        Check(gap == 0, at + gap + " of " + rays + " rays pass through the ceiling.");
        Pillars(after, at + "interior");
        type.GetMethod("UnloadInterior", All).Invoke(body, new object[] { interior.gameObject });
        Check(cab.sharedMesh == native, at + "the native interior returns.");
        var cuts = (Bounds[])type.GetField("BodyCuts", All).GetValue(null); var trim = mod.GetType("RearrangedS060.S060FairlieClearance", true).GetMethod("TrimBoxes", All);
        foreach (var f in host.transform.Find("LocoS060_Body").GetComponentsInChildren<MeshFilter>(true).Where(f => f.name == "s060_body" || f.name == "s060_body_LOD1" || f.name == "s060_body_LOD2"))
        {
            var mesh = (Mesh)trim.Invoke(null, new object[] { f.sharedMesh, f.transform, host.transform, cuts, "" }); owned.Add(mesh);
            Pillars(Faces(f, host.transform, mesh), at + f.name);
        }
    }

    // Nothing of the rear pillars may hang below the lintels, or stand between the gussets and corner blocks.
    private static void Pillars(Vector3[][] faces, string at)
    {
        var left = faces.Where(t =>
        {
            var c = (t[0] + t[1] + t[2]) / 3; float x = Mathf.Abs(c.x);
            return Vector3.Cross(t[1] - t[0], t[2] - t[0]).magnitude > 1e-7f && c.z < -3.391f && c.z > -3.56f &&
                (x > 1.195f && c.y > 3.275f && c.y < 3.3565f || x > 1.196f && x < 1.228f && c.y > 3.275f && c.y < 3.544f && c.z < -3.438f);
        }).ToArray();
        Check(left.Length == 0, at + ": " + left.Length + " faces of the rear pillars remain.");
    }
    private static Vector3[][] Faces(MeshFilter f, Transform space, Mesh mesh)
    {
        var v = mesh.vertices.Select(p => space.InverseTransformPoint(f.transform.TransformPoint(p))).ToArray(); var t = mesh.triangles;
        return Enumerable.Range(0, t.Length / 3).Select(i => new[] { v[t[i * 3]], v[t[i * 3 + 1]], v[t[i * 3 + 2]] })
            .Where(q => q.Max(p => p.y) > 3.2f && q.Min(p => p.z) < -3.2f && q.Max(p => p.z) > -3.6f).ToArray();
    }
    private static bool Ceiling(Vector3[][] faces, float x, float z)
    {
        foreach (var t in faces)
        {
            if (Mathf.Max(t[0].x, Mathf.Max(t[1].x, t[2].x)) < x || Mathf.Min(t[0].x, Mathf.Min(t[1].x, t[2].x)) > x) continue;
            float d = (t[1].x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (t[1].z - t[0].z); if (d <= 1e-10f && d >= -1e-10f) continue;
            float u = ((x - t[0].x) * (t[2].z - t[0].z) - (t[2].x - t[0].x) * (z - t[0].z)) / d, w = ((t[1].x - t[0].x) * (z - t[0].z) - (x - t[0].x) * (t[1].z - t[0].z)) / d;
            if (u < -1e-4f || w < -1e-4f || u + w > 1.0001f) continue;
            if (t[0].y + u * (t[1].y - t[0].y) + w * (t[2].y - t[0].y) > 3.55f) return true;
        }
        return false;
    }
    [Serializable] public class Shape { public string type; public bool isTrigger; public Vector3 center, size; public float radius, height; public int direction; }
    [Serializable] public class Node { public string name, mesh, meshCollider; public int parent; public bool active; public Vector3 position, scale; public Quaternion rotation; public Shape[] colliders; }
    [Serializable] public class Entry { public string name; public bool readable; public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles; }
    [Serializable] public class Data { public float coalCapacity, waterCapacity; public Node[] car, interior, explodedInterior, external; public Entry[] meshes; public string sha256; }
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
