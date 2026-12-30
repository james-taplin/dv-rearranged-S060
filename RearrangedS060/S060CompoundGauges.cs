#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Simulation.Controllers;
using DV.Simulation.Ports;
using LocoSim.Implementations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // LP steam-chest gauge for the Meyer, Fairlie and Saxon cabs (James, 30 Dec
    // 2026), after the Rearranged S282 compounds. The native CHEST gauge already
    // reads the HP cylinders here, because "steamEngine" is the HP stage, so it is
    // never touched. Every visible part is copied from the loaded native cab: the
    // 0-8 bar main-reservoir face, and the CHEST gauge's needle, brass body and glass.
    internal sealed class S060CompoundGauges : MonoBehaviour, IDisposable
    {
        internal const string Name = "[S060 LP chest gauge]";
        internal const string HighPressurePort = S060EngineMapping.HighPressureId + ".STEAM_CHEST_PRESSURE";
        internal const string LowPressurePort = S060EngineMapping.LowPressureId + ".STEAM_CHEST_PRESSURE";
        // Directly above CHEST: two .048 m body radii plus 10 mm, as on the S282.
        internal const float Rise = .106f;
        private const float Reach = .06f, PipeRadius = .0095f;
        private TrainCar car;
        private SimulationFlow flow;
        private GameObject interior, root;
        private IndicatorPortReader reader;
        private IndicatorPortReadersController controller;
        private readonly List<Mesh> meshes = new List<Mesh>();
        private readonly List<(MeshRenderer source, MeshRenderer copy)> finishes = new List<(MeshRenderer, MeshRenderer)>();
        private int wait;
        private bool disposed;
        private readonly S060EventGuard events = new S060EventGuard("LP chest gauge");

        internal static S060CompoundGauges Attach(TrainCar car, SimulationFlow flow)
        {
            var owner = car.gameObject.AddComponent<S060CompoundGauges>();
            owner.car = car; owner.flow = flow;
            car.InteriorLoaded += owner.OnInteriorLoaded;
            car.InteriorAboutToBeUnloaded += owner.OnInteriorUnloading;
            owner.Queue(car.loadedInterior);
            return owner;
        }

        private void OnInteriorLoaded(GameObject value) => events.Run(Queue, value, "loading the cab interior");
        private void OnInteriorUnloading(GameObject value) => events.Run(_ => { Clear(); interior = null; }, value, "unloading the cab interior");
        // The native controller binds every listed reader once in Start. Joining
        // its list a few frames later avoids a second subscription.
        private void Queue(GameObject value) { Clear(); interior = value; wait = 3; }

        private void LateUpdate()
        {
            if (disposed) return;
            if (interior != null && wait > 0 && --wait == 0)
            {
                try { Build(interior); }
                catch (Exception error)
                {
                    Clear();
                    Main.Logger?.Warning("LP chest gauge unavailable; the native CHEST gauge still reads HP: " + error.Message);
                }
            }
            // Follow interior paint changes on the native parts.
            foreach (var pair in finishes)
                if (pair.source != null && pair.copy != null && !ReferenceEquals(pair.source.sharedMaterial, pair.copy.sharedMaterial))
                    pair.copy.sharedMaterials = pair.source.sharedMaterials;
        }

        internal void Build(GameObject cab)
        {
            Clear();
            var readers = cab.GetComponentsInChildren<IndicatorPortReader>(true);
            var chest = readers.SingleOrDefault(r => r.portId == HighPressurePort);
            if (chest == null) return; // a wrecked cab may have no gauges
            var scale = cab.transform.Find("Indicators/I_MainRes")?.GetComponent<IndicatorGauge>()
                ?? throw new InvalidOperationException("the native 0-8 bar gauge is missing.");
            if (!flow.TryGetPort(LowPressurePort, out var low)) throw new InvalidOperationException("the LP chest pressure is missing.");
            controller = cab.GetComponentInChildren<IndicatorPortReadersController>(true)
                ?? throw new InvalidOperationException("the cab indicator controller is missing.");

            // The root repeats CHEST's own frame, so its parts keep their coordinates.
            root = new GameObject(Name); root.transform.SetParent(chest.transform.parent, false);
            root.transform.localPosition = chest.transform.localPosition + chest.transform.localRotation * (Vector3.up * Rise);
            root.transform.localRotation = chest.transform.localRotation;
            var faces = Named(cab, "s060_gauge_labels");
            // Each native gauge pivots at the centre of its own print, upright.
            Add("face", faces, Slice(faces, scale.transform.worldToLocalMatrix * faces.transform.localToWorldMatrix, false));

            var needle = Object.Instantiate(chest.gameObject, root.transform);
            needle.name = Name + " needle"; needle.transform.localPosition = Vector3.zero; needle.transform.localRotation = Quaternion.identity;
            var gauge = needle.GetComponent<IndicatorGauge>();
            if (gauge == null || gauge.needle == null || !gauge.needle.IsChildOf(needle.transform)) throw new InvalidOperationException("the native CHEST needle is missing.");
            // Range and sweep belong to the copied print, not to CHEST's 0-18 bar.
            gauge.minValue = scale.minValue; gauge.maxValue = scale.maxValue; gauge.minAngle = scale.minAngle; gauge.maxAngle = scale.maxAngle;
            reader = needle.GetComponent<IndicatorPortReader>(); reader.portId = LowPressurePort; reader.Init(low, null, null);
            controller.entries = (controller.entries ?? Array.Empty<IndicatorPortReader>()).Where(e => e != null).Concat(new[] { reader }).ToArray();

            // A missing cosmetic part must not remove a working gauge.
            var body = Try("brass body", () =>
            {
                var source = Named(cab, "s060_cab");
                return Add("brass body", source, Slice(source, chest.transform.worldToLocalMatrix * source.transform.localToWorldMatrix, true));
            });
            Try("glass", () =>
            {
                // Native cab glass is on the locomotive; the interior shares its origin.
                var source = Named(car.gameObject, "s060_gauge_glass");
                return Add("glass", source, Slice(source, chest.transform.worldToLocalMatrix * cab.transform.localToWorldMatrix *
                    car.transform.worldToLocalMatrix * source.transform.localToWorldMatrix, false));
            });
            if (body != null) Try("steam pipe", () => Add("steam pipe", Named(cab, "s060_cab"), Pipe()));
        }

        private MeshRenderer Try(string part, Func<MeshRenderer> build)
        {
            try { return build(); }
            catch (Exception error) { Main.Logger?.Warning("LP chest gauge has no " + part + ": " + error.Message); return null; }
        }

        private static MeshFilter Named(GameObject owner, string name) =>
            owner.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f => f.name == name && f.sharedMesh != null && f.GetComponent<MeshRenderer>() != null)
                ?? throw new InvalidOperationException("native " + name + " is missing.");

        private MeshRenderer Add(string part, MeshFilter source, Mesh mesh)
        {
            mesh.name = Name + " " + part; meshes.Add(mesh);
            var copy = new GameObject(mesh.name) { layer = source.gameObject.layer }; copy.transform.SetParent(root.transform, false);
            copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            var from = source.GetComponent<MeshRenderer>(); var to = copy.AddComponent<MeshRenderer>();
            to.sharedMaterials = from.sharedMaterials; to.shadowCastingMode = from.shadowCastingMode; to.receiveShadows = from.receiveShadows;
            to.lightProbeUsage = from.lightProbeUsage; to.reflectionProbeUsage = from.reflectionProbeUsage;
            finishes.Add((from, to));
            return to;
        }

        // Triangles lying wholly within Reach of a gauge centre, in that gauge's
        // frame. In the cab shell only the largest joined piece is the gauge body;
        // pipes and the label holder also pass close by.
        internal static Mesh Slice(MeshFilter source, Matrix4x4 toGauge, bool largestPiece)
        {
            var mesh = source.sharedMesh;
            if (!mesh.isReadable) throw new InvalidOperationException("native " + mesh.name + " is not readable.");
            var points = mesh.vertices; var normals = mesh.normals; var tangents = mesh.tangents; var uv = mesh.uv; var all = mesh.triangles;
            for (int i = 0; i < points.Length; i++) points[i] = toGauge.MultiplyPoint3x4(points[i]);
            var corners = new List<int>();
            for (int t = 0; t < all.Length; t += 3)
                if (Near(points[all[t]]) && Near(points[all[t + 1]]) && Near(points[all[t + 2]])) corners.AddRange(new[] { all[t], all[t + 1], all[t + 2] });
            if (largestPiece && corners.Count > 0) corners = Largest(corners, points);
            if (corners.Count == 0) throw new InvalidOperationException("native " + mesh.name + " has no part at the gauge.");
            var used = corners.Distinct().ToList(); var index = used.Select((v, i) => (v, i)).ToDictionary(p => p.v, p => p.i);
            var result = new Mesh { vertices = used.Select(i => points[i]).ToArray(), uv = used.Select(i => uv[i]).ToArray() };
            result.normals = used.Select(i => toGauge.MultiplyVector(normals[i]).normalized).ToArray();
            if (tangents.Length == points.Length)
                result.tangents = used.Select(i => { var d = toGauge.MultiplyVector(tangents[i]).normalized; return new Vector4(d.x, d.y, d.z, tangents[i].w); }).ToArray();
            result.triangles = corners.Select(i => index[i]).ToArray(); result.RecalculateBounds();
            return result;
        }
        private static bool Near(Vector3 point) => point.sqrMagnitude < Reach * Reach;

        private static List<int> Largest(List<int> corners, Vector3[] points)
        {
            var joined = new Dictionary<(int, int, int), (int, int, int)>();
            (int, int, int) Key(int i) => (Mathf.RoundToInt(points[i].x * 1e5f), Mathf.RoundToInt(points[i].y * 1e5f), Mathf.RoundToInt(points[i].z * 1e5f));
            (int, int, int) Find((int, int, int) k)
            {
                if (!joined.ContainsKey(k)) joined[k] = k;
                while (!joined[k].Equals(k)) k = joined[k] = joined[joined[k]];
                return k;
            }
            for (int t = 0; t < corners.Count; t += 3)
            {
                joined[Find(Key(corners[t]))] = Find(Key(corners[t + 1]));
                joined[Find(Key(corners[t]))] = Find(Key(corners[t + 2]));
            }
            var piece = Enumerable.Range(0, corners.Count / 3).GroupBy(t => Find(Key(corners[t * 3]))).OrderByDescending(g => g.Count()).First();
            return piece.SelectMany(t => new[] { corners[t * 3], corners[t * 3 + 1], corners[t * 3 + 2] }).ToList();
        }

        // Carries CHEST's native copper riser (centre x -.0015, z .0265) up to the
        // new gauge. The lower end is buried in that riser; UVs use its copper.
        private static Mesh Pipe()
        {
            const int sides = 12; const float bottom = -Rise - .02f, top = .008f;
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uv = new List<Vector2>(); var triangles = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float angle = i * Mathf.PI * 2 / sides; var d = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                foreach (float y in new[] { bottom, top })
                {
                    points.Add(new Vector3(-.0015f, y, .0265f) + d * PipeRadius); normals.Add(d);
                    uv.Add(new Vector2(Mathf.Lerp(.917f, .925f, i / (float)sides), y == bottom ? .40f : .43f));
                }
                if (i < sides) { int a = i * 2; triangles.AddRange(new[] { a, a + 1, a + 2, a + 2, a + 1, a + 3 }); }
            }
            int centre = points.Count; points.Add(new Vector3(-.0015f, top, .0265f)); normals.Add(Vector3.up); uv.Add(new Vector2(.921f, .43f));
            for (int i = 0; i <= sides; i++) { points.Add(points[i * 2 + 1]); normals.Add(Vector3.up); uv.Add(uv[i * 2 + 1]); }
            for (int i = 0; i < sides; i++) triangles.AddRange(new[] { centre, centre + 2 + i, centre + 1 + i });
            var mesh = new Mesh { vertices = points.ToArray(), normals = normals.ToArray(), uv = uv.ToArray(), triangles = triangles.ToArray() };
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        private void Clear()
        {
            wait = 0;
            if (!ReferenceEquals(reader, null))
            {
                reader.Deinit();
                if (controller != null && controller.entries != null) controller.entries = controller.entries.Where(e => e != null && e != reader).ToArray();
            }
            reader = null; controller = null; finishes.Clear();
            if (root != null) { root.SetActive(false); Remove(root); }
            root = null;
            foreach (var mesh in meshes) if (mesh != null) Remove(mesh);
            meshes.Clear();
        }

        // Kept free of Car Changer types, which the Meyer path need not load here.
        private static void Remove(Object item) { if (Application.isPlaying) Destroy(item); else DestroyImmediate(item); }

        internal void Release() { Dispose(); Remove(this); }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            if (!ReferenceEquals(car, null)) { car.InteriorLoaded -= OnInteriorLoaded; car.InteriorAboutToBeUnloaded -= OnInteriorUnloading; }
            Clear(); interior = null;
        }
        private void OnDestroy() => Dispose();
    }
}
#endif
