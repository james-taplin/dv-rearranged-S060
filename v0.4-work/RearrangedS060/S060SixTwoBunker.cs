#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Measured native S060 bunker datum (shared with the XV HTV): the fixed
    // cab back plate and the bunker's native rear plate. The 0-6-2 bunker is
    // 1.2x that length; everything behind the rear plate moves rigidly aft.
    internal static class S060SixTwoBunkerPlan
    {
        internal const float Front = S060XvHtvPlan.BunkerFront, NativeRear = S060XvHtvPlan.NativeBunkerRear, Factor = 1.2f;
        internal const float Extension = (Front - NativeRear) * (Factor - 1);
        internal const float Rear = NativeRear - Extension;
        // Welded islands shorter than this (steps, rivets, lamp housings,
        // stems, bolts) translate at their mapped centre instead of stretching.
        internal const float RigidLength = .30f;
        internal const float CoalFactor = Factor;
        internal static float Z(float z) => z >= Front ? z : z >= NativeRear ? Front + (z - Front) * Factor : z - Extension;
        internal static bool Stretched(float z) => z < Front && z >= NativeRear;
        // A short part reaching behind the rear plate (lamp heads, beam
        // fittings) moves with the beam and its native lamp glass; other short
        // parts translate to their mapped centre.
        internal static float RigidShift(Bounds b) => b.min.z < NativeRear ? -Extension : Z(b.center.z) - b.center.z;
    }

    // Native-first: the same car, native meshes/colliders re-pointed to
    // per-car mapped copies, native rear beam equipment moved as one datum
    // and native finite coal/servicing resized. Every change is restored.
    internal sealed class S060SixTwoBunker : MonoBehaviour, IDisposable
    {
        private TrainCar car;
        private readonly List<(MeshFilter filter, Mesh original, Mesh copy)> meshes = new List<(MeshFilter, Mesh, Mesh)>();
        private readonly List<(MeshFilter filter, Mesh original, Mesh copy)> interiorMeshes = new List<(MeshFilter, Mesh, Mesh)>();
        private readonly List<(MeshCollider collider, Mesh original, Mesh copy)> colliderMeshes = new List<(MeshCollider, Mesh, Mesh)>();
        private readonly List<(Collider collider, Vector3 centre, Vector3 size, float height)> shapes = new List<(Collider, Vector3, Vector3, float)>();
        private readonly List<(Transform part, Vector3 position)> moved = new List<(Transform, Vector3)>();
        private readonly List<(ChainCouplerInteraction chain, Vector3 position)> chains = new List<(ChainCouplerInteraction, Vector3)>();
        private Bounds bounds; private Vector3 rearAnchor; private float interCoupler, logicLength;
        private GameObject interior;
        private S060XvHtvBunker coal;
        private S060MeyerCapacity capacity;
        private bool subscribed;
        internal bool Active { get; private set; }
        internal int UnreadableColliders { get; private set; }

        internal static S060SixTwoBunker Attach(TrainCar car, bool restoring)
        {
            var owner = car.gameObject.AddComponent<S060SixTwoBunker>(); owner.car = car;
            try
            {
                owner.Apply(restoring);
                owner.coal = S060XvHtvBunker.Attach(car, S060SixTwoBunkerPlan.Front, S060SixTwoBunkerPlan.Factor, null, "0-6-2");
                var flow = car.SimController?.simFlow ?? throw new InvalidOperationException("The native S060 simulation is not ready.");
                owner.capacity = S060MeyerCapacity.ScaleCoal(flow, restoring, car.gameObject, S060SixTwoBunkerPlan.CoalFactor);
                return owner;
            }
            catch { owner.Dispose(); S060FairlieCarChanger.DestroyOwned(owner); throw; }
        }

        internal static void RequireRearFree(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return; // host validated before publishing
            if (car.rearCoupler == null || car.rearCoupler.coupledTo != null || car.rearCoupler.rigidCJ != null ||
                car.rearCoupler.hoseAndCock != null && car.rearCoupler.hoseAndCock.IsHoseConnected)
                throw new InvalidOperationException("Uncouple and disconnect the rear hose before lengthening or restoring the 0-6-2 bunker.");
        }

        private void Apply(bool restoring)
        {
            if (Active) return;
            if (!restoring)
            {
                RequireRearFree(car);
                if (!S060MultiplayerSync.ApplyingRemote)
                    foreach (var hit in UnityEngine.Physics.OverlapBox(car.transform.TransformPoint(new Vector3(0, 1.7f, car.RearCouplerAnchor.localPosition.z - S060SixTwoBunkerPlan.Extension / 2)),
                        new Vector3(1.65f, 1.7f, S060SixTwoBunkerPlan.Extension / 2 + .15f), car.transform.rotation))
                    {
                        var other = hit.GetComponentInParent<TrainCar>();
                        if (other != null && other != car) throw new InvalidOperationException("Move clear of the vehicle behind before lengthening the 0-6-2 bunker.");
                    }
            }
            ApplyGeometry();
        }

        // Track-free geometry shared with the offline audit.
        internal void ApplyGeometry()
        {
            if (Active) return;
            bounds = car._bounds; interCoupler = car._interCouplerDistance; rearAnchor = car.RearCouplerAnchor.localPosition;
            logicLength = car.logicCar != null ? car.logicCar.length : car._interCouplerDistance;
            Active = true;
            try
            {
                var body = car.transform.Find("LocoS060_Body") ?? throw new InvalidOperationException("Native S060 body is missing.");
                int stretched = StretchMeshes(body, car.transform, meshes, CouplingVisuals());
                if (stretched == 0) throw new InvalidOperationException("No readable native S060 bunker mesh was found.");
                var lod = car.transform.Find("[interior LOD]"); if (lod != null) StretchMeshes(lod, car.transform, meshes, CouplingVisuals());
                foreach (var root in ColliderRoots()) StretchColliders(root, car.transform, shapes, colliderMeshes, n => UnreadableColliders += n);
                if (UnreadableColliders > 0) Main.Logger.Warning("S060 0-6-2 bunker: " + UnreadableColliders + " unreadable native mesh collider(s) keep the stock rear end.");
                MoveRearFittings();
                car.RearCouplerAnchor.localPosition = rearAnchor - Vector3.forward * S060SixTwoBunkerPlan.Extension;
                var b = bounds; b.Encapsulate(car.RearCouplerAnchor.localPosition);
                b.Encapsulate(new Vector3(b.center.x, b.center.y, bounds.min.z - S060SixTwoBunkerPlan.Extension)); car._bounds = b;
                car._interCouplerDistance = Vector3.Distance(car.FrontCouplerAnchor.localPosition, car.RearCouplerAnchor.localPosition);
                if (car.logicCar != null) S060LogicLength.Set(car.logicCar, car._interCouplerDistance);
                if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();
                car.InteriorLoaded += ApplyInterior; car.InteriorAboutToBeUnloaded += BeforeInteriorUnload; subscribed = true;
                ApplyInterior(car.loadedInterior);
            }
            catch { Restore(); throw; }
        }

        // VisualCouplerInit reparents the live chain and hoses into the cab
        // interior; they move rigidly with the beam, never through the map.
        private Transform[] CouplingVisuals() => (car.couplers ?? Array.Empty<Coupler>()).Where(c => c != null && c.visualCoupler != null)
            .SelectMany(c => new[] { c.visualCoupler.transform, c.visualCoupler.chain, c.visualCoupler.hoses }).Where(t => t != null).Distinct().ToArray();

        private IEnumerable<Transform> ColliderRoots()
        {
            var roots = new List<Transform> { car.carColliders?.collisionRoot, car.transform.Find("[colliders]"), car.transform.Find("LocoLicenseBlocker") };
            foreach (string path in new[] { "[walkable]", "[items]", "[camera dampening]" })
                roots.Add(car.transform.Find("[colliders]/" + path) ?? car.transform.Find(path) ?? car.interior?.Find(path));
            // Outermost distinct roots only: each collider is mapped once.
            var distinct = roots.Where(r => r != null).Distinct().ToList();
            return distinct.Where(r => !distinct.Any(o => o != r && r.IsChildOf(o))).ToArray();
        }

        private void MoveRearFittings()
        {
            var visual = car.rearCoupler?.visualCoupler;
            if (visual?.chain == null || visual.hoses == null) throw new InvalidOperationException("Native rear coupling fittings are not ready.");
            // The complete native buffer rig, hook plate, chain and hoses keep
            // their stock offset from the moved anchor: native compression and
            // coupled spacing stay in one datum (0.3.5 hotfix f35266f).
            var parts = new List<Transform> { visual.transform, visual.chain, visual.hoses };
            var buffers = car.transform.Find("[buffers]");
            if (buffers != null) parts.AddRange(buffers.Cast<Transform>().Where(t => car.transform.InverseTransformPoint(t.position).z < 0));
            var lamps = car.transform.Find("LocoS060_Headlights/RearSide"); if (lamps != null) parts.Add(lamps);
            foreach (var t in parts.Distinct().Where(t => t != null && !parts.Any(p => p != null && p != t && t.IsChildOf(p))).ToArray())
            { moved.Add((t, t.localPosition)); t.position -= car.transform.TransformVector(Vector3.forward * S060SixTwoBunkerPlan.Extension); }
            var chain = visual.chain.GetComponent<ChainCouplerInteraction>();
            if (chain != null) { chains.Add((chain, chain.originalLocalPosition)); chain.originalLocalPosition = chain.transform.localPosition; }
        }

        private void ApplyInterior(GameObject value)
        {
            if (!Active || value == interior) return;
            ClearInterior(); if (value == null) return;
            interior = value;
            StretchMeshes(value.transform, car.transform, interiorMeshes, CouplingVisuals());
        }
        private void BeforeInteriorUnload(GameObject value) { if (value == interior) ClearInterior(); }
        private void ClearInterior() { RestoreMeshes(interiorMeshes); interior = null; }

        internal static int StretchMeshes(Transform root, Transform car, List<(MeshFilter filter, Mesh original, Mesh copy)> homes, Transform[] exclude)
        {
            int count = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.sharedMesh;
                if (source == null || !source.isReadable || homes.Any(h => h.filter == filter) || exclude.Any(filter.transform.IsChildOf)) continue;
                var copy = MapMesh(source, car.worldToLocalMatrix * filter.transform.localToWorldMatrix);
                if (copy == null) continue;
                homes.Add((filter, source, copy)); filter.sharedMesh = copy; count++;
            }
            return count;
        }

        // Returns null when no drawn vertex lies behind the fixed cab back
        // plate. LMS split parts retain the whole body's vertex array; only
        // vertices their triangles reference are classified and fitted.
        internal static Mesh MapMesh(Mesh source, Matrix4x4 toCar)
        {
            var vertices = source.vertices;
            var triangles = Enumerable.Range(0, source.subMeshCount).Select(source.GetTriangles).ToArray();
            var compact = new int[vertices.Length]; var used = new List<int>();
            for (int i = 0; i < compact.Length; i++) compact[i] = -1;
            foreach (var list in triangles) foreach (int i in list) if (compact[i] < 0) { compact[i] = used.Count; used.Add(i); }
            var local = new Vector3[used.Count]; bool behind = false;
            for (int k = 0; k < used.Count; k++) { local[k] = toCar.MultiplyPoint3x4(vertices[used[k]]); behind |= local[k].z < S060SixTwoBunkerPlan.Front - .00001f; }
            if (!behind) return null;
            var islands = S060MeyerClearance.Islands(local, triangles.Select(list => list.Select(i => compact[i]).ToArray()).ToArray(), out var boxes);
            var normals = source.normals; bool hasNormals = normals.Length == vertices.Length;
            var fromCar = toCar.inverse; var normalToCar = fromCar.transpose; var normalFromCar = toCar.transpose;
            for (int k = 0; k < used.Count; k++)
            {
                int i = used[k]; var p = local[k]; var box = boxes[islands[k]];
                bool rigid = box.size.z < S060SixTwoBunkerPlan.RigidLength;
                var q = rigid ? p + Vector3.forward * S060SixTwoBunkerPlan.RigidShift(box) : new Vector3(p.x, p.y, S060SixTwoBunkerPlan.Z(p.z));
                vertices[i] = fromCar.MultiplyPoint3x4(q);
                if (hasNormals && !rigid && S060SixTwoBunkerPlan.Stretched(p.z))
                {
                    var n = normalToCar.MultiplyVector(normals[i]); n.z /= S060SixTwoBunkerPlan.Factor;
                    normals[i] = normalFromCar.MultiplyVector(n.normalized).normalized;
                }
            }
            var copy = Object.Instantiate(source); copy.name = source.name + " (0-6-2 bunker)";
            copy.vertices = vertices; if (hasNormals) copy.normals = normals;
            copy.RecalculateBounds(); if (source.tangents.Length == vertices.Length) copy.RecalculateTangents();
            return copy;
        }

        internal static void StretchColliders(Transform root, Transform car, List<(Collider collider, Vector3 centre, Vector3 size, float height)> shapes,
            List<(MeshCollider collider, Mesh original, Mesh copy)> meshes, Action<int> unreadable)
        {
            int skipped = 0;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (collider is MeshCollider mc)
                {
                    var source = mc.sharedMesh; if (source == null || meshes.Any(m => m.collider == mc)) continue;
                    var toCar = car.worldToLocalMatrix * mc.transform.localToWorldMatrix;
                    if (!source.isReadable) { if (source.bounds.size != Vector3.zero && ReachesBunker(source.bounds, toCar)) skipped++; continue; }
                    var copy = MapMesh(source, toCar); if (copy == null) continue;
                    meshes.Add((mc, source, copy)); mc.sharedMesh = copy; continue;
                }
                if (shapes.Any(s => s.collider == collider)) continue;
                MapShape(collider, car, shapes);
            }
            if (skipped > 0) unreadable(skipped);
        }
        private static bool ReachesBunker(Bounds b, Matrix4x4 toCar)
        {
            for (int i = 0; i < 8; i++)
                if (toCar.MultiplyPoint3x4(b.center + Vector3.Scale(b.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))).z < S060SixTwoBunkerPlan.Front) return true;
            return false;
        }

        // Primitive colliders follow the same map as the meshes: short parts
        // translate at their mapped centre, longer ones map both ends.
        internal static bool MapShape(Collider collider, Transform car, List<(Collider collider, Vector3 centre, Vector3 size, float height)> shapes)
        {
            if (!(collider is BoxCollider || collider is CapsuleCollider || collider is SphereCollider)) return false;
            var b = S060XvHtvSupport.CarBounds(collider, car);
            if (b.min.z >= S060SixTwoBunkerPlan.Front) return false;
            float lo = b.min.z, hi = b.max.z, newLo, newHi;
            // Short parts, and parts centred behind the rear plate (buffers,
            // beam), move rigidly; longer bunker/body parts map both ends.
            if (hi - lo < S060SixTwoBunkerPlan.RigidLength || b.center.z < S060SixTwoBunkerPlan.NativeRear) { float d = S060SixTwoBunkerPlan.RigidShift(b); newLo = lo + d; newHi = hi + d; }
            else { newLo = S060SixTwoBunkerPlan.Z(lo); newHi = S060SixTwoBunkerPlan.Z(hi); }
            float shift = (newLo + newHi - lo - hi) / 2, scale = hi > lo ? (newHi - newLo) / (hi - lo) : 1;
            var t = collider.transform; var delta = t.InverseTransformVector(car.TransformVector(Vector3.forward * shift));
            int axis = -1; var forward = car.forward;
            for (int k = 0; k < 3; k++) { var a = Vector3.zero; a[k] = 1; if (Mathf.Abs(Vector3.Dot(t.TransformDirection(a), forward)) > .999f) axis = k; }
            switch (collider)
            {
                case BoxCollider box:
                    shapes.Add((box, box.center, box.size, 0));
                    box.center += delta; if (axis >= 0 && scale != 1) { var s = box.size; s[axis] *= scale; box.size = s; }
                    break;
                case CapsuleCollider capsule:
                    shapes.Add((capsule, capsule.center, Vector3.zero, capsule.height));
                    capsule.center += delta;
                    if (axis == capsule.direction && scale != 1) capsule.height = capsule.radius * 2 + Mathf.Max(0, capsule.height - capsule.radius * 2) * scale;
                    break;
                case SphereCollider sphere:
                    shapes.Add((sphere, sphere.center, Vector3.zero, 0));
                    sphere.center += delta; break;
            }
            return true;
        }

        private static void RestoreMeshes(List<(MeshFilter filter, Mesh original, Mesh copy)> homes)
        {
            foreach (var h in homes) { if (h.filter != null && h.filter.sharedMesh == h.copy) h.filter.sharedMesh = h.original; S060FairlieCarChanger.DestroyOwned(h.copy); }
            homes.Clear();
        }

        internal void Restore()
        {
            if (!Active) return;
            var errors = new List<Exception>();
            void Attempt(Action a) { try { a(); } catch (Exception ex) { errors.Add(ex); } }
            if (subscribed && !ReferenceEquals(car, null)) { car.InteriorLoaded -= ApplyInterior; car.InteriorAboutToBeUnloaded -= BeforeInteriorUnload; subscribed = false; }
            Attempt(ClearInterior);
            Attempt(() => RestoreMeshes(meshes));
            Attempt(() =>
            {
                foreach (var h in colliderMeshes) { if (h.collider != null && h.collider.sharedMesh == h.copy) h.collider.sharedMesh = h.original; S060FairlieCarChanger.DestroyOwned(h.copy); }
                colliderMeshes.Clear();
            });
            foreach (var s in shapes)
                Attempt(() =>
                {
                    switch (s.collider)
                    {
                        case BoxCollider box when box != null: box.center = s.centre; box.size = s.size; break;
                        case CapsuleCollider capsule when capsule != null: capsule.center = s.centre; capsule.height = s.height; break;
                        case SphereCollider sphere when sphere != null: sphere.center = s.centre; break;
                    }
                });
            shapes.Clear();
            foreach (var p in moved) if (p.part != null) p.part.localPosition = p.position; moved.Clear();
            foreach (var p in chains) if (p.chain != null) p.chain.originalLocalPosition = p.position; chains.Clear();
            if (car != null) Attempt(() =>
            {
                car.RearCouplerAnchor.localPosition = rearAnchor; car._bounds = bounds; car._interCouplerDistance = interCoupler;
                if (car.logicCar != null) S060LogicLength.Set(car.logicCar, logicLength);
                if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();
            });
            UnreadableColliders = 0;
            Active = errors.Count != 0;
            if (Active) throw new AggregateException("0-6-2 bunker restoration incomplete; owner retained for retry.", errors);
        }

        public void Dispose()
        {
            var errors = new List<Exception>();
            if (capacity != null) try { capacity.Dispose(); capacity = null; } catch (Exception ex) { errors.Add(ex); }
            if (coal != null) try { coal.Dispose(); S060FairlieCarChanger.DestroyOwned(coal); coal = null; } catch (Exception ex) { errors.Add(ex); }
            try { Restore(); } catch (Exception ex) { errors.Add(ex); }
            if (errors.Count != 0) throw new AggregateException("0-6-2 bunker restoration incomplete.", errors);
        }
        private void OnDestroy() { try { Dispose(); } catch (Exception ex) { Main.Logger.LogException(ex); } }
    }
}
#endif
