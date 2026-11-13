#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using CCL.Types;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Original fixed bodywork only. Native meshes/textures in the temporary scene
// are private QA references and never assigned to the exported prefab.
public static class CarChangerBodyworkAuthoring
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    private const string Folder = "Assets/MeyerBodyworkPrototype";
    public const string PrefabAsset = "assets/meyerbodyworkprototype/meyer_bodywork.prefab";
    private static readonly List<Object> native = new List<Object>();
    private static readonly List<IDisposable> owners = new List<IDisposable>();
    private static int checks;
    private static string output;

    [Serializable] private sealed class MeshProof { public string name, hash, positionNormalTopologyHash, uvHash, tangentHash; public int vertices, triangles; }
    [Serializable] private sealed class BaselineMesh
    {
        public string name, role;
        public Vector3[] vertices, normals;
        public Vector2[] uv;
        public Vector4[] tangents;
        public int[] triangles;
    }
    [Serializable] private sealed class BaselineGeometry
    {
        public string runtimeSha256, movingFrameHash;
        public Vector3 rearFrameCarPosition;
        public BaselineMesh[] meshes;
    }
    [Serializable] private sealed class Report
    {
        public bool passed, originalFixedGeometryOnly, positionsNormalsTopologyMatchBaseline, deliberateUVsApplied, tangentBasisRecalculated, tarpaulinUnchanged, nativeAssetsExcluded;
        public bool gameLaunched = false, installed = false, movingFrameUnchanged = true;
        public string runtimeSha256, bundleSha256, prefabAddress, commonAssemblySha256;
        public int checks, meshes, bodyMaterialMarkers, explosionMarkers;
        public MeshProof[] geometry;
    }

    public static void RunBatch()
    {
        output = Environment.GetEnvironmentVariable("S060_CC_BODYWORK_OUTPUT");
        Directory.CreateDirectory(output);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        GameObject sceneRoot = null, exportRoot = null;
        AssetBundle donorBundle = null, reopened = null;
        try
        {
            string runtimePath = Environment.GetEnvironmentVariable("S060_EXHAUST_AUDIT_RUNTIME");
            var runtime = Assembly.LoadFrom(runtimePath);
            donorBundle = AssetBundle.LoadFromFile(Environment.GetEnvironmentVariable("S060_MEYER_AUDIT_BUNDLE"));
            var donor = donorBundle.LoadAllAssets<CustomCarPack>().Single().Cars.SelectMany(c => c.liveries).Select(l => l.prefab)
                .First(g => g != null && g.GetComponentsInChildren<Transform>(true).Count(t => t.name == "bogie_car") == 2);
            sceneRoot = Object.Instantiate(donor); sceneRoot.SetActive(false);
            Require(SteamNativePreview.Apply(sceneRoot, native), "Native private body/wheel fixture is required.");
            foreach (var script in sceneRoot.GetComponentsInChildren<MonoBehaviour>(true)) Object.DestroyImmediate(script);
            var frames = sceneRoot.GetComponentsInChildren<Transform>(true).Where(t => t.name == "bogie_car")
                .OrderBy(t => sceneRoot.transform.InverseTransformPoint(t.position).z).ToArray();
            var rear = frames[0]; var front = frames[1];
            var layout = runtime.GetType("RearrangedS060.S060MeyerLayout", true);
            front.localRotation = (Quaternion)layout.GetProperty("FrontRotation", All).GetValue(null, null);
            rear.localPosition += (Vector3)layout.GetProperty("RearVisualOffset", All).GetValue(null, null);
            sceneRoot.SetActive(true);
            var detail = MeyerRunningGearAudit.Prepare(sceneRoot, native);
            var frontMotion = Call(runtime, "S060MeyerFrontMotion", "Bind", front);
            owners.Add((IDisposable)frontMotion);
            SteamNativePreview.RodSources(sceneRoot.transform, native);
            owners.Add((IDisposable)Call(runtime, "S060MeyerGearMounts", "Bind", front, sceneRoot.transform));
            owners.Add((IDisposable)Call(runtime, "S060MeyerGearMounts", "Bind", rear, sceneRoot.transform));
            owners.Add(detail.Bind(runtime, front, rear));
            float shift = (float)layout.GetField("FrontCylinderShift", All).GetRawConstantValue();
            foreach (var filter in front.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("Native S060 full-size cylinder QA ", StringComparison.Ordinal)))
                filter.transform.localPosition += Vector3.forward * shift;
            foreach (string side in new[] { "L", "R" })
                foreach (var renderer in front.Find("[Round cylinders " + side + "]").GetComponentsInChildren<Renderer>(true))
                    renderer.enabled = renderer.name == "Cylinder saddle";
            owners.Add((IDisposable)Call(runtime, "S060MeyerFrontEquipment", "Bind", sceneRoot.transform, sceneRoot.transform));
            var bodywork = Call(runtime, "S060MeyerBodywork", "Build", sceneRoot.transform, sceneRoot.transform, rear);
            owners.Add((IDisposable)bodywork);
            var fixedRoot = (Transform)bodywork.GetType().GetProperty("Root", All).GetValue(bodywork, null);
            var moving = rear.Find("[Meyer rear underframe]");
            Require(moving != null, "Moving rear frame remains with the engine unit.");
            var movingHash = MeshHash(moving.GetComponentInChildren<MeshFilter>().sharedMesh);
            var baselineProof = new BaselineGeometry {
                runtimeSha256 = Hash(runtimePath), movingFrameHash = movingHash,
                rearFrameCarPosition = sceneRoot.transform.InverseTransformPoint(rear.position),
                meshes = fixedRoot.GetComponentsInChildren<MeshFilter>(true).Select(f => new BaselineMesh {
                    name = f.name, role = f.name == "Meyer R2 hopper tarpaulin" ? "canvas" : "native_body",
                    vertices = f.sharedMesh.vertices, normals = f.sharedMesh.normals, uv = f.sharedMesh.uv,
                    tangents = f.sharedMesh.tangents, triangles = f.sharedMesh.triangles }).ToArray()
            };
            // UV correction has distinct provenance. Preserve the first-pass frozen
            // baseline instead of overwriting its exact-UV evidence.
            File.WriteAllText(Path.Combine(output, "source-geometry.json"), JsonUtility.ToJson(baselineProof, true));
            foreach (var pose in new[] { (frame: front, phase: .625f), (frame: rear, phase: .125f) })
            {
                var animator = pose.frame.GetComponent<Animator>();
                var clip = animator.runtimeAnimatorController.animationClips.Distinct().Single();
                clip.SampleAnimation(pose.frame.gameObject, pose.phase * clip.length); animator.enabled = false;
            }
            frontMotion.GetType().GetMethod("ApplyPose", All).Invoke(frontMotion, null);
            owners.Add((IDisposable)Call(runtime, "S060MeyerClearance", "Apply", sceneRoot.transform));
            owners.Add((IDisposable)Call(runtime, "S060SteamPipes", "Bind", sceneRoot.transform, front, rear, sceneRoot.transform));
            NativeCouplingPreview.Apply(sceneRoot, native);
            Render(sceneRoot, "baseline-rear", new Vector3(9, 4.5f, -12), new Vector3(0, 1.9f, -4.5f), 3.6f);
            Render(sceneRoot, "baseline-side", new Vector3(12, 2.0f, -2.2f), new Vector3(0, 2.0f, -2.2f), 4.3f);

            Render(sceneRoot, "baseline-hopper-closeup", new Vector3(6, 4.9f, -9), new Vector3(0, 2.85f, -5.25f), 1.30f);
            Render(sceneRoot, "baseline-inner-corner-closeup", new Vector3(5, 4.6f, -10), new Vector3(0, 2.65f, -6.0f), 1.20f);
            Directory.CreateDirectory(Folder); AssetDatabase.Refresh();
            var common = AppDomain.CurrentDomain.GetAssemblies().Single(a => a.GetName().Name == "CarChanger.Common");
            var materialMarker = common.GetType("CarChanger.Common.Components.UseDefaultMaterial", true);
            var explosionMarker = common.GetType("CarChanger.Common.Components.SwapMaterialOnExplosion", true);
            var sourceMaterial = common.GetType("CarChanger.Common.SourceMaterial", true);
            var bodyValue = Enum.Parse(sourceMaterial, "Body");
            var explodedValue = Enum.Parse(sourceMaterial, "BodyExploded");
            var placeholder = new Material(Shader.Find("Standard")) { name = "CC Meyer native body placeholder", color = Color.gray };
            AssetDatabase.CreateAsset(placeholder, Folder + "/NativeBodyPlaceholder.mat");
            var canvas = new Material(Shader.Find("Standard")) { name = "Meyer original canvas", color = new Color(.17f, .11f, .07f) };
            canvas.SetFloat("_Metallic", 0); canvas.SetFloat("_Glossiness", .12f);
            AssetDatabase.CreateAsset(canvas, Folder + "/OriginalCanvas.mat");
            exportRoot = new GameObject("[Meyer Car Changer fixed bodywork]"); exportRoot.SetActive(false);
            var proof = new List<MeshProof>();
            foreach (var source in fixedRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Require(source.transform.parent == fixedRoot && source.sharedMesh != null, "Fixed bodywork has five direct generated mesh children.");
                var mesh = Object.Instantiate(source.sharedMesh); mesh.name = source.name;
                bool tarp = source.name == "Meyer R2 hopper tarpaulin";
                if (!tarp) AuthorUV(mesh, source.name);
                string asset = Folder + "/" + source.name.Replace(' ', '_') + ".asset";
                AssetDatabase.CreateAsset(mesh, asset);
                var part = new GameObject(source.name); part.transform.SetParent(exportRoot.transform, false);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = part.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = tarp ? canvas : placeholder;
                if (!tarp)
                {
                    var bind = part.AddComponent(materialMarker);
                    materialMarker.GetField("Material").SetValue(bind, bodyValue);
                    materialMarker.GetField("GenerateExplodedMaterialProcedurally").SetValue(bind, false);
                    materialMarker.GetField("UseForPaint").SetValue(bind, false);
                    var explode = part.AddComponent(explosionMarker);
                    explosionMarker.GetField("DefaultMaterial").SetValue(explode, explodedValue);
                    explosionMarker.GetField("GenerateExplodedMaterialProcedurally").SetValue(explode, false);
                    explosionMarker.GetField("AffectedGameObjects").SetValue(explode, new[] { part });
                }
                string hash = MeshHash(mesh);
                Require(ShapeHash(mesh) == ShapeHash(source.sharedMesh), "Exported positions/normals/indices exactly match the frozen baseline.");
                Require(tarp ? hash == MeshHash(source.sharedMesh) : ArrayHash(mesh.uv) != ArrayHash(source.sharedMesh.uv), "Canvas remains exact; each native body section has deliberately authored UVs.");
                proof.Add(new MeshProof { name = source.name, hash = hash, positionNormalTopologyHash = ShapeHash(mesh), uvHash = ArrayHash(mesh.uv), tangentHash = TangentHash(mesh.tangents), vertices = mesh.vertexCount, triangles = mesh.triangles.Length / 3 });
            }
            File.WriteAllText(Path.Combine(output, "authored-geometry.json"), JsonUtility.ToJson(new BaselineGeometry {
                runtimeSha256 = Hash(runtimePath), movingFrameHash = movingHash,
                rearFrameCarPosition = sceneRoot.transform.InverseTransformPoint(rear.position),
                meshes = exportRoot.GetComponentsInChildren<MeshFilter>(true).Select(f => new BaselineMesh {
                    name = f.name, role = f.name == "Meyer R2 hopper tarpaulin" ? "canvas" : "native_body",
                    vertices = f.sharedMesh.vertices, normals = f.sharedMesh.normals, uv = f.sharedMesh.uv,
                    tangents = f.sharedMesh.tangents, triangles = f.sharedMesh.triangles }).ToArray()
            }, true));
            Require(proof.Count == 5, "Five fixed body meshes exported, with no moving frame.");
            // Native ChangeObject processes child markers immediately. Its
            // constructor does not activate an inactive source prefab.
            exportRoot.SetActive(true);
            string prefabPath = Folder + "/meyer_bodywork.prefab";
            PrefabUtility.SaveAsPrefabAsset(exportRoot, prefabPath); AssetDatabase.SaveAssets();
            var build = new AssetBundleBuild { assetBundleName = "meyer_bodywork", assetNames = new[] { prefabPath } };
            var manifest = BuildPipeline.BuildAssetBundles(output, new[] { build }, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.StandaloneWindows64);
            Require(manifest != null, "Original-only prefab bundle export completed.");
            string bundlePath = Path.Combine(output, "meyer_bodywork");
            reopened = AssetBundle.LoadFromFile(bundlePath);
            Require(reopened != null, "The exported original bundle reopens.");
            var prefab = reopened.LoadAsset<GameObject>(PrefabAsset);
            Require(prefab != null, "The exact runtime prefab address is present.");
            var loaded = prefab.GetComponentsInChildren<MeshFilter>(true);
            Require(loaded.Length == 5 && prefab.GetComponentsInChildren<Collider>(true).Length == 0 && prefab.GetComponentsInChildren<Rigidbody>(true).Length == 0, "Only fixed visual meshes are bundled; no physical components.");
            Require(prefab.GetComponentsInChildren(materialMarker, true).Length == 4 && prefab.GetComponentsInChildren(explosionMarker, true).Length == 4, "Four native body material and four native explosion markers survive serialization.");
            Require(reopened.LoadAllAssets<Texture>().Length == 0 && reopened.LoadAllAssets<AudioClip>().Length == 0, "No native texture or audio is distributed.");
            Require(reopened.LoadAllAssets<Mesh>().All(m => proof.Any(p => p.name == m.name && p.hash == MeshHash(m))), "Every bundled mesh is one of the five generated original meshes.");
            Require(reopened.LoadAllAssets<Material>().All(m => m.GetTexturePropertyNames().All(p => m.GetTexture(p) == null)), "Neither authored placeholder nor canvas embeds a native texture.");
            var replacement = Object.Instantiate(prefab, sceneRoot.transform); replacement.transform.localPosition = Vector3.zero; replacement.SetActive(true);
            var originals = fixedRoot.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f => f.name);
            foreach (var filter in replacement.GetComponentsInChildren<MeshFilter>(true))
            {
                Require(ShapeHash(filter.sharedMesh) == ShapeHash(originals[filter.name].sharedMesh), "Reopened prefab positions/normals/indices exactly match frozen baseline.");
                filter.GetComponent<MeshRenderer>().sharedMaterial = originals[filter.name].GetComponent<MeshRenderer>().sharedMaterial;
            }
            fixedRoot.gameObject.SetActive(false);
            Require(MeshHash(moving.GetComponentInChildren<MeshFilter>().sharedMesh) == movingHash, "Moving frame mesh is untouched by fixed body migration.");
            Render(sceneRoot, "prototype-rear", new Vector3(9, 4.5f, -12), new Vector3(0, 1.9f, -4.5f), 3.6f);
            Render(sceneRoot, "prototype-side", new Vector3(12, 2.0f, -2.2f), new Vector3(0, 2.0f, -2.2f), 4.3f);
            Render(sceneRoot, "prototype-bodywork-detail", new Vector3(7, 4.6f, -9), new Vector3(0, 2.35f, -6.0f), 2.0f);
            Render(sceneRoot, "prototype-hopper-closeup", new Vector3(6, 4.9f, -9), new Vector3(0, 2.85f, -5.25f), 1.30f);
            Render(sceneRoot, "prototype-inner-corner-closeup", new Vector3(5, 4.6f, -10), new Vector3(0, 2.65f, -6.0f), 1.20f);
            Render(sceneRoot, "prototype-other-side", new Vector3(-9, 4.3f, -12), new Vector3(0, 2.0f, -5.5f), 3.1f);
            Render(sceneRoot, "prototype-rear-face", new Vector3(6, 3.5f, -15), new Vector3(0, 2.0f, -7.0f), 2.4f);
            var report = new Report { passed = true, checks = checks, meshes = 5, bodyMaterialMarkers = 4, explosionMarkers = 4,
                originalFixedGeometryOnly = true, positionsNormalsTopologyMatchBaseline = true, deliberateUVsApplied = true, tangentBasisRecalculated = true, tarpaulinUnchanged = true, nativeAssetsExcluded = true,
                runtimeSha256 = Hash(runtimePath), bundleSha256 = Hash(bundlePath), prefabAddress = PrefabAsset,
                commonAssemblySha256 = Hash(Environment.GetEnvironmentVariable("S060_CC_COMMON_PATH")), geometry = proof.ToArray() };
            File.WriteAllText(Path.Combine(output, "authoring-validation.json"), JsonUtility.ToJson(report, true));
            File.WriteAllText(Path.Combine(output, "PREVIEW-LIMITS.txt"), "Actual offline Unity native-reference renders. Baseline and reopened original prefab use identical positions/normals/indices, native preview atlas, cameras and lighting. Four native-body mesh sections now have deliberate nondegenerate per-plane UVs within clean green/dark/red native atlas islands; their tangents are recalculated. Tarpaulin is unchanged. No native atlas is bundled. Preview material assignment is direct for comparison; actual Car Changer ChangeObject processing, paint/explosion lifecycle and installed/runtime acceptance are validated separately. Native fixture art is private and not in the bundle. No game launched or installed.");
            Debug.Log("Car Changer fixed bodywork exported; " + checks + " checks passed. " + bundlePath);
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
        finally
        {
            if (exportRoot != null) Object.DestroyImmediate(exportRoot);
            for (int i = owners.Count - 1; i >= 0; i--) owners[i]?.Dispose(); owners.Clear();
            if (sceneRoot != null) Object.DestroyImmediate(sceneRoot);
            foreach (var item in native) if (item != null) Object.DestroyImmediate(item); native.Clear();
            if (reopened != null) reopened.Unload(true); if (donorBundle != null) donorBundle.Unload(true);
            AppDomain.CurrentDomain.AssemblyResolve -= Resolve;
        }
    }


    // Authoring-only atlas islands, measured from the private native S060 body
    // atlas (2048 square). These interiors exclude hinges, seams, rivets and
    // adjacent islands. No source texture is copied into the distributed asset.
    // The tall native tank island is rotated: height runs along atlas U.
    private static void AuthorUV(Mesh mesh, string section)
    {
        Rect pixels = section == "Meyer R2 paintwork" ? new Rect(1686, 1480, 106, 240) :
            section == "Meyer R2 buffer beam" ? new Rect(660, 1115, 50, 165) : new Rect(1008, 1705, 130, 140);
        float desiredDensity = section == "Meyer R2 paintwork" || section == "Meyer R2 buffer beam" ? 55f : 40f;
        var vertices = mesh.vertices; var normals = mesh.normals; var triangles = mesh.triangles;
        var uv = new Vector2[vertices.Length];
        var faces = new Dictionary<string, List<int>>();
        for (int at = 0; at < triangles.Length; at += 3)
        {
            var n = normals[triangles[at]];
            string key = Mathf.RoundToInt(n.x * 10000) + "/" + Mathf.RoundToInt(n.y * 10000) + "/" +
                Mathf.RoundToInt(n.z * 10000) + "/" + Mathf.RoundToInt(Vector3.Dot(n, vertices[triangles[at]]) * 10000);
            if (!faces.TryGetValue(key, out var indices)) faces.Add(key, indices = new List<int>());
            indices.Add(triangles[at]); indices.Add(triangles[at + 1]); indices.Add(triangles[at + 2]);
        }
        foreach (var face in faces.Values)
        {
            var n = normals[face[0]];
            var vertical = Mathf.Abs(n.y) > .999f ? Vector3.right : (Vector3.up - n * n.y).normalized;
            var horizontal = Vector3.Cross(vertical, n).normalized;
            if (Mathf.Abs(horizontal.z) > Mathf.Abs(horizontal.x) ? horizontal.z < 0 : horizontal.x < 0) horizontal = -horizontal;
            float v0 = face.Min(i => Vector3.Dot(vertices[i], vertical)), v1 = face.Max(i => Vector3.Dot(vertices[i], vertical));
            float h0 = face.Min(i => Vector3.Dot(vertices[i], horizontal)), h1 = face.Max(i => Vector3.Dot(vertices[i], horizontal));
            float density = Mathf.Min(desiredDensity, (pixels.width - 8) / Mathf.Max(v1 - v0, .00001f),
                (pixels.height - 8) / Mathf.Max(h1 - h0, .00001f));
            // Equal density on both in-plane axes avoids diagonal stretch on
            // hopper slopes, and prevents the old inner-face UV collapse.
            float u0 = pixels.center.x - (v1 - v0) * density / 2;
            float y0 = pixels.center.y - (h1 - h0) * density / 2;
            foreach (int i in face)
                uv[i] = new Vector2((u0 + (Vector3.Dot(vertices[i], vertical) - v0) * density) / 2048f,
                    1 - (y0 + (Vector3.Dot(vertices[i], horizontal) - h0) * density) / 2048f);
        }
        mesh.uv = uv;
        mesh.RecalculateTangents();
        int checkedTriangles = 0;
        for (int at = 0; at < triangles.Length; at += 3)
        {
            int a = triangles[at], b = triangles[at + 1], c = triangles[at + 2];
            if (Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).sqrMagnitude < 1e-14f) continue;
            var ab = uv[b] - uv[a]; var ac = uv[c] - uv[a];
            Require(Mathf.Abs(ab.x * ac.y - ab.y * ac.x) > 1e-12f, "Every physical body face has a nondegenerate deliberate UV projection.");
            checkedTriangles++;
        }
        Require(checkedTriangles > 0 && mesh.tangents.Length == mesh.vertexCount, "Authored section has a recalculated tangent basis.");
    }
    private static string ShapeHash(Mesh mesh)
    {
        using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
        {
            foreach (var p in mesh.vertices) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); }
            foreach (var p in mesh.normals) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); }
            foreach (var i in mesh.triangles) writer.Write(i);
            writer.Flush(); return BytesHash(stream.ToArray());
        }
    }
    private static string ArrayHash(Vector2[] values)
    {
        using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
        { foreach (var p in values) { writer.Write(p.x); writer.Write(p.y); } writer.Flush(); return BytesHash(stream.ToArray()); }
    }
    private static string TangentHash(Vector4[] values)
    {
        using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
        { foreach (var p in values) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); writer.Write(p.w); } writer.Flush(); return BytesHash(stream.ToArray()); }
    }
    private static string BytesHash(byte[] bytes) { using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", ""); }

    private static object Call(Assembly runtime, string type, string method, params object[] args)
    { return runtime.GetType("RearrangedS060." + type, true).GetMethod(method, All, null, args.Select(a => a.GetType()).ToArray(), null).Invoke(null, args); }
    private static void Require(bool value, string why) { if (!value) throw new InvalidOperationException(why); checks++; }
    private static string MeshHash(Mesh mesh)
    {
        using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
        {
            foreach (var p in mesh.vertices) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); }
            foreach (var p in mesh.normals) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); }
            foreach (var p in mesh.uv) { writer.Write(p.x); writer.Write(p.y); }
            foreach (var p in mesh.tangents) { writer.Write(p.x); writer.Write(p.y); writer.Write(p.z); writer.Write(p.w); }
            foreach (var i in mesh.triangles) writer.Write(i);
            writer.Flush(); using (var sha = SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-", "");
        }
    }
    private static string Hash(string path) { using (var sha = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", ""); }
    private static void Render(GameObject root, string name, Vector3 eye, Vector3 at, float size)
    {
        typeof(ConventionalNativeAudit).GetField("output", All).SetValue(null, output);
        var fill = new GameObject("QA camera fill"); fill.transform.SetParent(root.transform, false);
        fill.transform.rotation = Quaternion.LookRotation(at - eye); var light = fill.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = .65f;
        try { typeof(ConventionalNativeAudit).GetMethod("RenderWide", All).Invoke(null, new object[] { root, name, eye, at, size }); }
        finally { Object.DestroyImmediate(fill); }
    }
    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        var loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name); if (loaded != null) return loaded;
        string managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED");
        foreach (var dir in new[] { managed, Path.Combine(managed, "UnityModManager") }) { string path = Path.Combine(dir, name + ".dll"); if (File.Exists(path)) return Assembly.LoadFrom(path); }
        return null;
    }
}
#endif
