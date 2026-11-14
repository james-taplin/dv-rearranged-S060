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
using Object = UnityEngine.Object;

// Actual candidate + installed Car Changer 1.5.4 components. The native car is
// deliberately inactive: no rail scene, TrainCar.Awake, simulation or saves run.
public static class CarChangerBodyworkNativeAudit
{
    private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    [Serializable] private sealed class MeshData { public string name, role; public Vector3[] vertices, normals; public Vector2[] uv; public Vector4[] tangents; public int[] triangles; }
    [Serializable] private sealed class Geometry { public string runtimeSha256, movingFrameHash; public Vector3 rearFrameCarPosition; public MeshData[] meshes; }
    [Serializable] private sealed class NativeData { public MeshData[] meshes; }
    [Serializable] private sealed class Report
    {
        public bool passed, actualCarChanger, candidateBodywork, originalGeometry, colliderFingerprintUnchanged, movingFramePreserved, materialRefresh, nativeExplosionAndRecovery, exactCleanup, noAppliedChange;
        public bool fixedNormalsPreserved, authoredUvReferenceVerified, authoredTangentsVerified;
        public bool gameLaunched = false, gameplayValidated = false, activeNativeCarStartup = false;
        public int checks, fixedMeshes, bodyworkBoxes, correctedUvMeshes;
        public string runtimeSha256, baselineRuntimeSha256, bundleSha256, carChangerGameSha256, carChangerCommonSha256, authoredGeometrySha256;
    }
    private static readonly List<Object> owned = new List<Object>();
    private static readonly List<string> assertions = new List<string>();
    private static Assembly runtime, cc;
    private static int checks;
    private static string output;

    public static void RunBatch()
    {
        output = Environment.GetEnvironmentVariable("S060_CC_AUDIT_OUTPUT");
        Directory.CreateDirectory(output);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        GameObject host = null;
        IDisposable bodywork = null;
        try
        {
            string candidate = Environment.GetEnvironmentVariable("S060_CC_AUDIT_RUNTIME");
            string mod = Environment.GetEnvironmentVariable("S060_CC_AUDIT_MOD_PATH");
            string baselinePath = Environment.GetEnvironmentVariable("S060_CC_BASELINE_GEOMETRY");
            var expected = JsonUtility.FromJson<Geometry>(File.ReadAllText(baselinePath));
            string authoredPath = Environment.GetEnvironmentVariable("S060_CC_AUTHORED_GEOMETRY");
            var authored = string.IsNullOrEmpty(authoredPath) ? null : JsonUtility.FromJson<Geometry>(File.ReadAllText(authoredPath));
            Require(expected.runtimeSha256 == Environment.GetEnvironmentVariable("S060_CC_GEOMETRY_RUNTIME_SHA"), "Retained authoring geometry matches its recorded original runtime provenance.");
            runtime = Assembly.LoadFrom(candidate);
            cc = Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("S060_CC_MOD_DIRECTORY"), "CarChanger.Game.dll"));
            Require(cc.GetType("CarChanger.Game.ChangeObject", true).GetConstructors().Length > 0, "Installed public Car Changer ChangeObject API exists.");
            var main = runtime.GetType("RearrangedS060.Main", true);
            main.GetProperty("ModPath", All).GetSetMethod(true).Invoke(null, new object[] { mod });

            host = new GameObject("S060 CC bodywork inactive native host"); host.SetActive(false); owned.Add(host);
            var game = Assembly.LoadFrom(Path.Combine(Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED"), "Assembly-CSharp.dll"));
            var car = host.AddComponent(game.GetType("TrainCar", true));
            var body = Child(host.transform, "Native body");
            var nativeBody = JsonUtility.FromJson<NativeData>(File.ReadAllText(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW"))).meshes.Single(m => m.name == "s060_body");
            var normal = Material("normal source", new Color(.18f, .32f, .14f));
            var alternative = Material("alternative source", new Color(.12f, .20f, .40f));
            var exploded = Material("exploded source", new Color(.08f, .075f, .065f));
            string atlasPath = Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")), "native-preview-atlas.png");
            if (File.Exists(atlasPath))
            {
                var atlas = new Texture2D(2, 2); atlas.LoadImage(File.ReadAllBytes(atlasPath)); owned.Add(atlas);
                normal.mainTexture = alternative.mainTexture = atlas; normal.color = Color.white; alternative.color = new Color(.55f,.70f,1f);
            }
            var filter = MakeBody(body, nativeBody, normal);
            SetupLivery(car, exploded);
            SetupColliders(car, host.transform);
            var rear = Child(host.transform, "live rear frame"); rear.localPosition = expected.rearFrameCarPosition;
            string[] oldNames = { "[Attached rear platform]", "[Meyer rear pannier L]", "[Meyer rear pannier R]", "[Period rear chassis]" };
            foreach (string name in oldNames) Child(rear, name);
            PrepareNativeExplosionManager(host);
            var bodyType = runtime.GetType("RearrangedS060.S060MeyerBodywork", true);
            var apply = bodyType.GetMethod("Apply", All);
            var originalBodies = host.GetComponentsInChildren<MeshFilter>(true).ToArray();
            var originalCollider = ColliderSignature(host);
            int originalApplied = AppliedChanges(host);
            bodywork = (IDisposable)apply.Invoke(null, new object[] { car, body, rear });
            var root = (Transform)bodyType.GetProperty("Root", All).GetValue(bodywork, null);
            Require(root != null && root.IsChildOf(host.transform), "Fixed prototype bodywork is attached to the same native car.");
            int correctedUvMeshes = CompareFixed(root, expected, authored);
            Require(root.GetComponentsInChildren<Collider>(true).Length == 0 && root.GetComponentsInChildren<Rigidbody>(true).Length == 0, "Car Changer visual prefab adds no physical components.");
            Require(AppliedChanges(host) == originalApplied, "Visual attachment creates no independently saved AppliedChange.");
            Require(oldNames.All(n => !rear.Find(n).gameObject.activeSelf), "All four retired bogie bodywork pieces stay hidden.");
            var moving = root.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "Meyer rear plate frame and spring saddles");
            string movingBefore = MeshSignature(moving.sharedMesh);
            Require(movingBefore == expected.movingFrameHash, "Moving frame geometry exactly matches the frozen installed baseline.");
            Require(moving.transform.IsChildOf(root.Find("Rear unit visuals")) && !moving.transform.IsChildOf(rear), "Moving rear frame remains within the DVCC visual lease and follows its native bogie.");
            var rearHome=rear.localPosition;
            foreach(float yaw in new[]{-6f,0f,6f})foreach(float heave in new[]{-.02f,0f,.02f})
            {
                rear.localPosition=rearHome+Vector3.up*heave;rear.localRotation=Quaternion.Euler(heave*50,yaw,-heave*50);
                bodyType.GetMethod("UpdateGeometry",All).Invoke(bodywork,null);
                var follower=root.Find("Rear unit visuals");
                Require(Vector3.Distance(follower.position,rear.position)<.00001f&&Quaternion.Angle(follower.rotation,rear.rotation)<.001f,"DVCC rear frame follows native yaw/heave exactly.");
                var link=root.Find("Meyer heavy articulated drawbar");
                Require(Vector3.Distance(link.TransformPoint(Vector3.zero),root.Find("Meyer loco drawgear pin").position)<.0001f&&Vector3.Distance(link.TransformPoint(new Vector3(0,0,.675f)),follower.Find("Meyer bogie drawgear pin").position)<.0001f,"Both rigid drawbar eyes remain seated in their pins.");
            }
            rear.localPosition=rearHome;rear.localRotation=Quaternion.identity;bodyType.GetMethod("UpdateGeometry",All).Invoke(bodywork,null);
            var boxes = host.GetComponentsInChildren<BoxCollider>(true).Where(b => b.transform.parent != null && b.transform.parent.name.StartsWith("[Meyer R2 bodywork", StringComparison.Ordinal)).ToArray();
            Require(boxes.Length == 15, "Exactly the existing fifteen collision/walkable/item boxes are retained.");
            CheckExpectedBoxes(boxes);
            string appliedColliders = ColliderSignature(host);
            var renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            var nativeRenderers = renderers.Where(r => r.name != "Meyer R2 hopper tarpaulin").ToArray();
            Require(nativeRenderers.Length == 9 && nativeRenderers.All(r => r.sharedMaterial == normal), "Actual native processor assigns the live source material to nine body/drawgear parts.");
            var canvas = renderers.Single(r => r.name == "Meyer R2 hopper tarpaulin"); var canvasMaterial = canvas.sharedMaterial;
            Require(canvasMaterial != null && canvasMaterial != normal && canvasMaterial.mainTexture == null, "Canvas retains its authored untextured material.");
            RenderFixed(root, "cc-native-applied-normal");
            if (authored != null)
            {
                RenderFixed(root, "cc-native-bunker-slope-closeup", new Vector3(4.5f,4.6f,-6.7f), new Vector3(.7f,3.05f,-5.2f), 1.05f);
                RenderFixed(root, "cc-native-tank-corner-closeup", new Vector3(4.5f,3.6f,-8.6f), new Vector3(1.05f,2.75f,-7.63f), .8f);
            }
            var lease = runtime.GetType("RearrangedS060.S060CarChangerBodywork", true);
            object adapter = FindAdapter(bodywork, lease);
            TestNativeInactiveProcessing(root, adapter, lease, nativeRenderers, normal, alternative);
            filter.GetComponent<MeshRenderer>().sharedMaterial = alternative;
            RefreshNative(lease, adapter);
            Require(nativeRenderers.All(r => r.sharedMaterial == alternative), "Car Changer minimal processing refreshes all nine live paint materials.");
            Require(canvas.sharedMaterial == canvasMaterial, "Repainting does not recolour the canvas.");
            RenderFixed(root, "cc-native-applied-alternative-fixture");
            Require(ColliderSignature(host) == appliedColliders && MeshSignature(moving.sharedMesh) == movingBefore, "Material refresh leaves collider geometry and moving frame unchanged.");
            TestExplosion(host, root, nativeRenderers, alternative, exploded, canvas, canvasMaterial);
            Require(ColliderSignature(host) == appliedColliders && MeshSignature(moving.sharedMesh) == movingBefore, "Explosion presentation and recovery preserve all physical fingerprints.");
            var prefabMeshes = root.GetComponentsInChildren<MeshFilter>(true).Select(f => f.sharedMesh).ToArray();
            bodywork.Dispose(); bodywork.Dispose(); bodywork = null;
            Require(root == null, "Repeated bodywork disposal removes the fixed prototype instance immediately in Editor mode.");
            Require(oldNames.All(n => rear.Find(n).gameObject.activeSelf), "Removing Meyer restores all original donor visibility flags.");
            Require(ColliderSignature(host) == originalCollider, "Removing Meyer restores exact pre-apply collider fingerprint.");
            Require(rear.Find("[Meyer rear underframe]") == null, "Meyer moving-frame owner removes only its own underframe on disposal.");
            Require(originalBodies.All(f => f != null && f.sharedMesh != null), "Original native body mesh is retained.");
            Require(prefabMeshes.All(m => m != null), "Shared exported asset meshes survive runtime owner disposal.");
            Require(AppliedChanges(host) == originalApplied, "Removing Meyer leaves no extra Car Changer save authority.");
            for (int repeat = 0; repeat < 2; repeat++)
            {
                bodywork = (IDisposable)apply.Invoke(null, new object[] { car, body, rear });
                root = (Transform)bodyType.GetProperty("Root", All).GetValue(bodywork, null);
                Require(root.GetComponentsInChildren<MeshFilter>(true).Length == 10, "Reapply creates one complete fixed bodywork instance.");
                bodywork.Dispose(); bodywork = null;
                Require(ColliderSignature(host) == originalCollider, "Repeated remove/reapply preserves the native collider fingerprint.");
            }
            string bundle = Path.Combine(mod, "assets", "MeyerBodywork", "meyer_bodywork");
            File.WriteAllText(Path.Combine(output, "car-changer-bodywork-validation.json"), JsonUtility.ToJson(new Report {
                passed = true, actualCarChanger = true, candidateBodywork = true, originalGeometry = true,
                colliderFingerprintUnchanged = true, movingFramePreserved = true, materialRefresh = true,
                nativeExplosionAndRecovery = true, exactCleanup = true, noAppliedChange = true,
                checks = checks, fixedMeshes = 10, bodyworkBoxes = 15, correctedUvMeshes = correctedUvMeshes,
                fixedNormalsPreserved = true, authoredUvReferenceVerified = authored != null, authoredTangentsVerified = authored != null, authoredGeometrySha256 = authored == null ? null : Hash(authoredPath),
                runtimeSha256 = Hash(candidate), baselineRuntimeSha256 = expected.runtimeSha256,
                bundleSha256 = Hash(bundle), carChangerGameSha256 = Hash(cc.Location), carChangerCommonSha256 = Hash(Path.Combine(Environment.GetEnvironmentVariable("S060_CC_MOD_DIRECTORY"), "CarChanger.Common.dll")) }, true));
            File.WriteAllLines(Path.Combine(output, "assertions.txt"), assertions);
            EditorApplication.Exit(0);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(output, "error.txt"), error.ToString()); Debug.LogException(error); EditorApplication.Exit(1); }
        finally { bodywork?.Dispose(); foreach (var item in owned.AsEnumerable().Reverse()) if (item != null) Object.DestroyImmediate(item); AppDomain.CurrentDomain.AssemblyResolve -= Resolve; }
    }

    private static Assembly Resolve(object sender, ResolveEventArgs args)
    {
        string name = new AssemblyName(args.Name).Name;
        var present = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == name);
        if (present != null) return present;
        string managed = Environment.GetEnvironmentVariable("S060_AUDIT_MANAGED");
        string ccFolder = Environment.GetEnvironmentVariable("S060_CC_MOD_DIRECTORY");
        foreach (string folder in new[] { ccFolder, managed, Path.Combine(managed, "UnityModManager"), Path.Combine(Path.GetDirectoryName(ccFolder), "DVLangHelper") })
        { if (string.IsNullOrEmpty(folder)) continue; string path = Path.Combine(folder, name + ".dll"); if (File.Exists(path)) return Assembly.LoadFrom(path); }
        return null;
    }
    private static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); checks++; assertions.Add(message); File.WriteAllLines(Path.Combine(output, "assertions.txt"), assertions); }
    private static Transform Child(Transform parent, string name) { var go = new GameObject(name); go.transform.SetParent(parent, false); return go.transform; }
    private static Material Material(string name, Color color) { var material = new Material(Shader.Find("Standard")) { name = name, color = color }; owned.Add(material); return material; }
    private static MeshFilter MakeBody(Transform parent, MeshData data, Material material)
    {
        var go = Child(parent, "s060_body").gameObject; var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = data.vertices, uv = data.uv, triangles = data.triangles }; mesh.RecalculateNormals(); owned.Add(mesh);
        var filter = go.AddComponent<MeshFilter>(); filter.sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = material; return filter;
    }
    private static void Set(object target, string name, object value) { target.GetType().GetField(name, All).SetValue(target, value); }
    private static void SetupLivery(Component car, Material exploded)
    {
        var field = car.GetType().GetField("carLivery", All); var livery = ScriptableObject.CreateInstance(field.FieldType); owned.Add(livery);
        var source = new GameObject("native exploded material fixture"); source.SetActive(false); owned.Add(source);
        var door = Child(Child(Child(Child(source.transform, "Interactables"), "Doors"), "DoorL"), "C_DoorL");
        Child(door, "s060_ext_door_L").gameObject.AddComponent<MeshRenderer>().sharedMaterial = exploded;
        Set(livery, "explodedExternalInteractablesPrefab", source); field.SetValue(car, livery);
    }
    private static void SetupColliders(Component car, Transform root)
    {
        var field = car.GetType().GetField("carColliders", All); var colliders = FormatterServices.GetUninitializedObject(field.FieldType);
        Set(colliders, "car", car); var collision = Child(root, "native collision"); collision.gameObject.layer = 8;
        var sentinel = Child(collision, "native collider sentinel").gameObject.AddComponent<BoxCollider>(); sentinel.size = new Vector3(1, 2, 3);
        Set(colliders, "collisionRoot", collision); Set(colliders, "walkableRoot", Child(root, "native walkable")); Set(colliders, "itemsEnvironmentRoot", Child(root, "native items"));
        field.SetValue(car, colliders);
    }
    private static void PrepareNativeExplosionManager(GameObject host)
    {
        var type = cc.GetType("CarChanger.Game.Components.CarChangerExplosionManager", true);
        // Native Awake uses TrainCar.Resolve/GetComponentInParent, which excludes
        // this intentionally inactive car. Seed only its empty visual parent;
        // native handler creation/material methods themselves remain unchanged.
        var manager = host.AddComponent(type);
        type.GetField("_explodeParent", All).SetValue(manager, Child(host.transform, "[car changer explosion stuff]"));
    }
    private static int AppliedChanges(GameObject host) => host.GetComponentsInChildren(cc.GetType("CarChanger.Game.Components.AppliedChange", true), true).Length;
    private static object FindAdapter(object owner, Type type)
    {
        var field = owner.GetType().GetFields(All).Single(f => f.FieldType == type); return field.GetValue(owner);
    }
    private static void TestNativeInactiveProcessing(Transform root, object adapter, Type adapterType, MeshRenderer[] paint, Material normal, Material alternative)
    {
        Require(!root.gameObject.activeInHierarchy, "Native processor inactive-context fixture keeps TrainCar.Awake disabled.");
        var holder = adapterType.GetField("materials", All).GetValue(adapter);
        holder.GetType().GetField("Body", All).SetValue(holder, alternative);
        cc.GetType("CarChanger.Game.ComponentProcessor", true).GetMethod("ProcessComponents", All).Invoke(null, new object[] { root.gameObject, holder });
        Require(paint.All(r => r.sharedMaterial == alternative), "Actual native ComponentProcessor processes all nine default-material markers beneath an inactive car.");
        holder.GetType().GetField("Body", All).SetValue(holder, normal);
        cc.GetType("CarChanger.Game.ComponentProcessor", true).GetMethod("ProcessComponents", All).Invoke(null, new object[] { root.gameObject, holder });
    }
    private static void RefreshNative(Type type, object adapter)
    {
        // Raw native processing above establishes that no fixture activation or
        // hierarchy workaround is required; exercise the candidate as written.
        type.GetMethod("Refresh", All).Invoke(adapter, null);
    }
    private static int CompareFixed(Transform root, Geometry expected, Geometry authored)
    {
        var filters = root.GetComponentsInChildren<MeshFilter>(true);
        int corrected = 0;
        if (authored != null) Require(authored.meshes.Length == expected.meshes.Length, "Corrected authored UV reference covers exactly the original ten authored meshes.");
        Require(filters.Length == expected.meshes.Length && filters.Length == 10, "Exactly ten original authored meshes are exported/applied.");
        foreach (var sample in expected.meshes)
        {
            var filter = filters.Single(f => f.name == sample.name); var mesh = filter.sharedMesh;
            Require(mesh != null && mesh.isReadable, "Prototype generated mesh remains readable for exact geometry checks: " + sample.name);
            Require(mesh.vertices.Length == sample.vertices.Length && mesh.vertices.Zip(sample.vertices, (a,b) => (a-b).sqrMagnitude).All(d => d < 1e-10f), "Original bodywork vertex positions retained: " + sample.name);
            Require(mesh.triangles.SequenceEqual(sample.triangles), "Original bodywork triangle topology retained: " + sample.name);
            Require(mesh.normals.Length == sample.normals.Length && mesh.normals.Zip(sample.normals, (a,b) => (a-b).sqrMagnitude).All(d => d < 1e-10f), "Original bodywork normals retained: " + sample.name);
            var uvReference = authored == null ? sample : authored.meshes.Single(m => m.name == sample.name);
            Require(mesh.uv.Length == uvReference.uv.Length && mesh.uv.Zip(uvReference.uv, (a,b) => (a-b).sqrMagnitude).All(d => d < 1e-10f), (authored == null ? "Original bodywork UVs retained: " : "Corrected authored bodywork UVs applied exactly: ") + sample.name);
            Require(mesh.tangents.Length == uvReference.tangents.Length && mesh.tangents.Zip(uvReference.tangents, (a,b) => (a-b).sqrMagnitude).All(d => d < 1e-10f), (authored == null ? "Original bodywork tangents retained: " : "Corrected authored bodywork tangents applied exactly: ") + sample.name);
            if (mesh.uv.Length != sample.uv.Length || mesh.uv.Zip(sample.uv, (a,b) => (a-b).sqrMagnitude).Any(d => d >= 1e-10f)) corrected++;
            Require(filter.transform.localScale == Vector3.one, "No additional mesh scaling: " + sample.name);
            Require(filter.transform.parent == (sample.role=="rear_native_body"?root.Find("Rear unit visuals"):root), "Authored body/bogie ownership: "+sample.name);
        }
        if (authored != null) Require(corrected == 0, "Exact 0.3.2 clean paint UVs preserved without a second projection.");
        return corrected;
    }
    private static void CheckExpectedBoxes(BoxCollider[] boxes)
    {
        var expected = new Dictionary<string, (Vector3 lo, Vector3 hi)> {
            ["Coal hopper"] = (new Vector3(-1.28f,1.66f,-5.55f),new Vector3(1.28f,3.45f,-4.38f)),
            ["Rear tanks"] = (new Vector3(-1.28f,1.66f,-7.70f),new Vector3(1.28f,2.82f,-5.55f)),
            ["Rear bulkhead"] = (new Vector3(-1.30f,1.62f,MeyerPlan.BulkheadRear),new Vector3(1.30f,MeyerPlan.BulkheadTop,-7.70f)),
            ["Rear running plate"] = (new Vector3(-1.40f,1.62f,MeyerPlan.BulkheadRear),new Vector3(1.40f,1.66f,-4.38f)),
            ["Rear buffer beam"] = (new Vector3(-1.25f,.90f,-7.98f),new Vector3(1.25f,1.25f,-7.82f)) };
        foreach (var box in boxes) { var pair = expected[box.name]; Require((box.center-(pair.lo+pair.hi)*.5f).sqrMagnitude < 1e-10f && (box.size-(pair.hi-pair.lo)).sqrMagnitude < 1e-10f && !box.isTrigger, "Existing collision dimensions retained: " + box.transform.parent.name + "/" + box.name); }
    }
    private static string ColliderSignature(GameObject root) => string.Join("|", root.GetComponentsInChildren<Collider>(true).OrderBy(c => c.name).ThenBy(c => c.transform.parent.name).Select(c => c.GetType().Name + ":" + c.name + ":" + c.transform.parent.name + ":" + c.transform.localPosition.ToString("R") + ":" + c.transform.localRotation.ToString("R") + ":" + c.transform.localScale.ToString("R") + ":" + c.gameObject.layer + ":" + c.isTrigger + ":" + (c is BoxCollider b ? b.center.ToString("R") + b.size.ToString("R") : "")));
    private static string MeshSignature(Mesh mesh)
    {
        using (var stream = new MemoryStream()) using (var writer = new BinaryWriter(stream))
        { foreach(var v in mesh.vertices) { writer.Write(v.x); writer.Write(v.y); writer.Write(v.z); } foreach(var n in mesh.normals) { writer.Write(n.x); writer.Write(n.y); writer.Write(n.z); } foreach(var uv in mesh.uv) { writer.Write(uv.x); writer.Write(uv.y); } foreach(var tangent in mesh.tangents) { writer.Write(tangent.x); writer.Write(tangent.y); writer.Write(tangent.z); writer.Write(tangent.w); } foreach(var t in mesh.triangles)writer.Write(t); writer.Flush(); using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-", ""); }
    }
    private static void TestExplosion(GameObject host, Transform root, MeshRenderer[] paint, Material normal, Material exploded, MeshRenderer canvas, Material canvasMaterial)
    {
        var explosionType = carGameType("ExplosionModelHandler");
        var handlers = host.GetComponentsInChildren(explosionType, true).Cast<Component>().Where(h => h.transform.parent != null && h.transform.parent.name == "[car changer explosion stuff]").ToArray();
        Require(handlers.Length == 1, "Exactly one bodywork-only native explosion handler is owned.");
        var handler = handlers[0]; explosionType.GetMethod("Awake", All).Invoke(handler, null);
        var disabled = (GameObject[])explosionType.GetField("gameObjectsToDisable", All).GetValue(handler);
        var swaps = (Array)explosionType.GetField("gameObjectSwaps", All).GetValue(handler);
        Require(disabled.Length == 0 && swaps.Length == 0, "Explosion handling has no geometry/collider swap or disable operations.");
        explosionType.GetMethod("HandleExplosionModelChange", All).Invoke(handler, null);
        Require(paint.All(r => r.sharedMaterial == exploded), "Actual native explosion handler applies the provided exploded material.");
        Require(canvas.sharedMaterial == canvasMaterial, "Native explosion handling leaves the authored canvas material alone.");
        RenderFixed(root, "cc-native-exploded-fixture");
        explosionType.GetMethod("RevertToUnexplodedModel", All).Invoke(handler, null);
        Require(paint.All(r => r.sharedMaterial == normal), "Native recovery restores the current repaint material.");
        RenderFixed(root, "cc-native-recovered-fixture");
    }
    private static void RenderFixed(Transform root, string name) => RenderFixed(root, name, new Vector3(7,4.6f,-9), new Vector3(0,2.35f,-6), 2.0f);
    private static void RenderFixed(Transform root, string name, Vector3 eye, Vector3 at, float size)
    {
        // Flatten just the fixed renderers into a script-free preview. Cloning
        // an inactive TrainCar then activating it would invoke native Awake;
        // removing a cloned adapter could also remove its visual container.
        var visual = new GameObject("Native CC processed fixed bodywork preview");
        try
        {
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.GetComponent<MeshRenderer>(); if (source == null || !source.enabled) continue;
                var copy = new GameObject(filter.name); copy.transform.SetParent(visual.transform, false);
                copy.transform.position = filter.transform.position; copy.transform.rotation = filter.transform.rotation; copy.transform.localScale = filter.transform.lossyScale;
                copy.AddComponent<MeshFilter>().sharedMesh = filter.sharedMesh;
                var renderer = copy.AddComponent<MeshRenderer>(); renderer.sharedMaterials = source.sharedMaterials;
                var block = new MaterialPropertyBlock(); source.GetPropertyBlock(block); renderer.SetPropertyBlock(block);
            }
            var fill = new GameObject("QA camera fill"); fill.transform.SetParent(visual.transform, false);
            fill.transform.rotation = Quaternion.LookRotation(at - eye);
            var light = fill.AddComponent<Light>(); light.type = LightType.Directional; light.intensity = .65f;
            typeof(ConventionalNativeAudit).GetField("output", All).SetValue(null, output);
            typeof(ConventionalNativeAudit).GetMethod("RenderWide", All).Invoke(null, new object[] { visual, name, eye, at, size });
        }
        finally { Object.DestroyImmediate(visual); }
    }
    private static Type carGameType(string name) => AppDomain.CurrentDomain.GetAssemblies().First(a => a.GetName().Name == "Assembly-CSharp").GetType(name, true);
    private static string Hash(string path) { using(var sha=SHA256.Create())using(var stream=File.OpenRead(path))return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", ""); }
}
#endif
