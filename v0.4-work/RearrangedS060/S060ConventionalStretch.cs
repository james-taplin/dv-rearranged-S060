
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    internal sealed class S060ConventionalBunkerPlan
    {
        internal const float Front = -3.499817f, Rear = -4.211569f;
        internal const float SixTwoFactor = 1.4f, EightCoupledFactor = 1.5f, TenCoupledFactor = 1.9f;

        internal S060ConventionalBunkerPlan(float factor) => Factor = factor;

        internal float Factor { get; }
        internal float Extension => (Front - Rear) * (Factor - 1f);

        internal static float FactorFor(S060Arrangement arrangement)
        {
            switch (arrangement)
            {
                case S060Arrangement.SixTwo: return SixTwoFactor;
                case S060Arrangement.EightCoupled: return EightCoupledFactor;
                case S060Arrangement.TenCoupled: return TenCoupledFactor;
                default: return 1f;
            }
        }

        // The rear face is stepped: the upper sheet ends at -4.21, the lower one
        // at -3.96 and the red beam spans -4.00 to -3.80. All of it, with its
        // lamps, brackets and buffers, moves back as one piece. Only the sheets
        // that cross this station, just behind the cab wall, get longer.
        internal const float Break = -3.558f;
        // Lengthens a coal stage so its own back end follows the rear sheet.
        internal float PileFactor(float rear) => 1f + Extension / (Front - rear);

        // Coal pickup and refill boxes keep their even fit along the bunker.
        internal float Coal(float z) => z >= Front ? z :
            z >= Rear ? Front + (z - Front) * Factor : z - Extension;

        internal float Shift(float z) => z < Break ? -Extension : 0f;
        internal float Z(float z) => z + Shift(z);
        internal static bool Crosses(Bounds bounds) => bounds.min.z < Break && bounds.max.z > Break;

        internal float RigidShift(Bounds bounds)
        {
            // Rungs and handrails sit part-way along a lengthened side sheet.
            // They follow its fitted surface; bolts share their rung's station.
            float side = Mathf.Max(bounds.min.x, -bounds.max.x);
            if (side >= .70f && bounds.min.z >= -3.94f && bounds.max.z < Break)
            {
                bool lower = bounds.center.y < 1.8f;
                float station = side < 1.2f ? bounds.center.z : lower ? -3.6965f : -3.7985f;
                return -Extension * (Front - station) / (Front - (lower ? -3.96f : -4.16f));
            }
            return Shift(bounds.center.z);
        }
    }

    // Uses the 0.4 0-6-2's owned mesh copies, native rear beam datum and
    // streamed interior lifecycle. All source meshes and controls stay native.
    internal sealed class S060ConventionalStretch : IDisposable
    {
        private sealed class Geometry
        {
            internal readonly List<(MeshFilter filter, Mesh original, Mesh copy)> Meshes = new List<(MeshFilter, Mesh, Mesh)>();
            internal readonly List<(MeshCollider collider, Mesh original, Mesh copy)> ColliderMeshes = new List<(MeshCollider, Mesh, Mesh)>();
            internal readonly List<(Collider collider, Vector3 centre, Vector3 size, float height)> Shapes = new List<(Collider, Vector3, Vector3, float)>();
            internal readonly List<(Transform part, Vector3 position)> Moved = new List<(Transform, Vector3)>();
            internal readonly List<(Transform part, Vector3 scale)> Scaled = new List<(Transform, Vector3)>();

            internal void Restore()
            {
                foreach (var entry in Meshes)
                {
                    if (entry.filter != null && entry.filter.sharedMesh == entry.copy) entry.filter.sharedMesh = entry.original;
                    Destroy(entry.copy);
                }
                Meshes.Clear();
                foreach (var entry in ColliderMeshes)
                {
                    if (entry.collider != null && entry.collider.sharedMesh == entry.copy) entry.collider.sharedMesh = entry.original;
                    Destroy(entry.copy);
                }
                ColliderMeshes.Clear();
                foreach (var entry in Shapes)
                    switch (entry.collider)
                    {
                        case BoxCollider box when box != null: box.center = entry.centre; box.size = entry.size; break;
                        case CapsuleCollider capsule when capsule != null: capsule.center = entry.centre; capsule.height = entry.height; break;
                        case SphereCollider sphere when sphere != null: sphere.center = entry.centre; break;
                    }
                Shapes.Clear();
                foreach (var home in Moved) if (home.part != null) home.part.localPosition = home.position;
                Moved.Clear();
                foreach (var home in Scaled) if (home.part != null) home.part.localScale = home.scale;
                Scaled.Clear();
            }
        }

        private readonly TrainCar car;
        private readonly S060ConventionalBunkerPlan plan;
        private readonly Geometry fixedGeometry = new Geometry(), cabGeometry = new Geometry(), externalGeometry = new Geometry();
        private Bounds bounds;
        private Vector3 rearAnchor, chainHome;
        private VisualCouplerInit chainVisual;
        private float interCoupler, logicLength;
        private ChainCouplerInteraction chain;
        private GameObject interior, external;
        private bool active;

        internal S060ConventionalStretch(TrainCar car, float factor)
        {
            this.car = car;
            plan = new S060ConventionalBunkerPlan(factor);
        }

        internal static void Preflight(TrainCar car, S060Arrangement arrangement, bool extending)
        {
            float factor = S060ConventionalBunkerPlan.FactorFor(arrangement);
            if (factor == 1f || S060MultiplayerSync.ApplyingRemote) return;
            var rear = car.rearCoupler;
            if (rear == null || rear.coupledTo != null || rear.rigidCJ != null ||
                rear.hoseAndCock != null && rear.hoseAndCock.IsHoseConnected)
                throw new InvalidOperationException("Uncouple and disconnect the rear hose before changing the long S060 layout.");
            if (!extending) return;
            // The stock rear anchor is -4.57 m. Check the added envelope against
            // nearby vehicles before taking apart an existing arrangement.
            const float nativeRearAnchor = -4.57f;
            float extension = new S060ConventionalBunkerPlan(factor).Extension;
            var centre = car.transform.TransformPoint(new Vector3(0, 1.9f, nativeRearAnchor - extension * .5f));
            foreach (var hit in UnityEngine.Physics.OverlapBox(centre, new Vector3(1.4f, 1.75f, extension * .5f), car.transform.rotation))
            {
                var other = hit.GetComponentInParent<TrainCar>();
                if (other != null && other != car)
                    throw new InvalidOperationException("Move clear of the vehicle behind before lengthening the S060.");
            }
        }

        internal void Apply(Transform body, Transform leftMechanism, Transform rightMechanism)
        {
            var visual = car.rearCoupler?.visualCoupler;
            if (visual?.chain == null || visual.hoses == null)
                throw new InvalidOperationException("Native rear coupling fittings are not ready.");
            bounds = car._bounds;
            rearAnchor = car.RearCouplerAnchor.localPosition;
            interCoupler = car._interCouplerDistance;
            logicLength = car.logicCar != null ? car.logicCar.length : interCoupler;
            active = true;

            var excluded = body.GetComponentsInChildren<Transform>(true)
                .Where(t => t.name == "s060_cylinder_left" || t.name == "s060_cylinder_right" ||
                            t.name.IndexOf("brake_shoes", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            t.name.IndexOf("s060_caliper_", StringComparison.OrdinalIgnoreCase) >= 0)
                .Concat(CouplingVisuals()).Concat(new[] { leftMechanism, rightMechanism }).ToArray();
            if (StretchMeshes(body, fixedGeometry, excluded) == 0)
                throw new InvalidOperationException("No readable native S060 body mesh was found.");
            StretchMeshes(car.transform.Find("[interior LOD]"), fixedGeometry, excluded);
            StretchCabLod();

            var roots = new List<Transform> { car.carColliders?.collisionRoot, car.transform.Find("[colliders]"), car.transform.Find("LocoLicenseBlocker") };
            foreach (string path in new[] { "[walkable]", "[items]", "[camera dampening]" })
                roots.Add(car.transform.Find("[colliders]/" + path) ?? car.transform.Find(path) ?? car.interior?.Find(path));
            var colliderRoots = roots.Where(t => t != null).Distinct().ToArray();
            foreach (var root in colliderRoots.Where(t => !colliderRoots.Any(parent => parent != t && t.IsChildOf(parent))))
                StretchColliders(root, fixedGeometry, excluded);

#if B99_S060_ARTICULATED
            using var zCouplers = S060ZCouplers.Follow(car.rearCoupler, plateMoves: true);
#endif
            var fittings = new List<Transform> { visual.transform, visual.chain, visual.hoses, car.transform.Find("LocoS060_Headlights/RearSide") };
            var buffers = car.transform.Find("[buffers]");
            if (buffers != null) fittings.AddRange(buffers.Cast<Transform>().Where(t => car.transform.InverseTransformPoint(t.position).z < 0));
            foreach (var part in fittings.Where(t => t != null).Distinct().Where(t => !fittings.Any(p => p != null && p != t && t.IsChildOf(p))))
                Move(part, -plan.Extension, fixedGeometry);
            chain = visual.chain.GetComponent<ChainCouplerInteraction>();
            if (chain != null)
            {
                chainHome = chain.originalLocalPosition;
                chain.originalLocalPosition = chain.transform.localPosition;
            }
            chainVisual = visual;
            S060ChainReset.Follow(visual);
            car.RearCouplerAnchor.localPosition = rearAnchor - Vector3.forward * plan.Extension;
            var extended = bounds;
            extended.Encapsulate(new Vector3(bounds.center.x, bounds.center.y, bounds.min.z - plan.Extension));
            extended.Encapsulate(car.RearCouplerAnchor.localPosition);
            car._bounds = extended;
            car._interCouplerDistance = Vector3.Distance(car.FrontCouplerAnchor.localPosition, car.RearCouplerAnchor.localPosition);
            if (car.logicCar != null) S060LogicLength.Set(car.logicCar, car._interCouplerDistance);
            if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();

            car.InteriorLoaded += OnInteriorLoaded;
            car.InteriorAboutToBeUnloaded += OnInteriorUnloading;
            car.ExternalInteractableLoaded += OnExternalLoaded;
            car.ExternalInteractableAboutToBeUnloaded += OnExternalUnloading;
            ApplyInterior(car.loadedInterior);
            ApplyExternal(car.loadedExternalInteractables);
        }

        private Transform[] CouplingVisuals() => (car.couplers ?? Array.Empty<Coupler>())
            .Where(c => c != null && c.visualCoupler != null)
            .SelectMany(c => new[] { c.visualCoupler.transform, c.visualCoupler.chain, c.visualCoupler.hoses })
            .Where(t => t != null).Distinct().ToArray();

        private void Move(Transform part, float shift, Geometry geometry)
        {
            if (part == null || Mathf.Abs(shift) < .00001f) return;
            geometry.Moved.Add((part, part.localPosition));
            part.position += car.transform.TransformVector(Vector3.forward * shift);
        }

        private void ApplyInterior(GameObject value)
        {
            if (!active || value == interior) return;
            ClearInterior();
            if (value == null) return;
            interior = value;
            StretchMeshes(value.transform, cabGeometry, CouplingVisuals());
        }

        private readonly S060EventGuard events = new S060EventGuard("bunker stretch");
        private void OnInteriorLoaded(GameObject value) => events.Run(ApplyInterior, value, "loading the cab interior");
        private void OnInteriorUnloading(GameObject value) => events.Run(BeforeInteriorUnload, value, "unloading the cab interior");
        private void OnExternalLoaded(GameObject value) => events.Run(ApplyExternal, value, "loading external controls");
        private void OnExternalUnloading(GameObject value) => events.Run(BeforeExternalUnload, value, "unloading external controls");
        private void ApplyExternal(GameObject value)
        {
            if (!active || value == external) return;
            ClearExternal();
            if (value == null) return;
            external = value;
            var root = value.transform;
            // B99's coal stages are unreadable, so fit each stage's transform.
            var pile = root.Find("Indicators/I_CoalStorage");
            if (pile != null)
                foreach (var stage in pile.Cast<Transform>().ToArray())
                {
                    var mesh = stage.GetComponent<MeshFilter>()?.sharedMesh;
                    if (mesh == null) continue;
                    if (Vector3.Dot(car.transform.forward, stage.forward) < .999f)
                        throw new InvalidOperationException("Native S060 coal pile orientation changed.");
                    float factor = plan.PileFactor(car.transform.InverseTransformPoint(stage.TransformPoint(mesh.bounds.min)).z);
                    float z = car.transform.InverseTransformPoint(stage.position).z;
                    Move(stage, (z - S060ConventionalBunkerPlan.Front) * (factor - 1f), externalGeometry);
                    externalGeometry.Scaled.Add((stage, stage.localScale));
                    var stageScale = stage.localScale;
                    stageScale.z *= factor;
                    stage.localScale = stageScale;
                }
            var coal = root.Find("Interactables/Coal");
            // Both native coal triggers lie inside the 0-6-2 bunker section.
            // Move their entire native parent so the interaction positions
            // follow the same affine fit as the visible fuel and trigger boxes.
            if (coal != null && plan.Factor == S060ConventionalBunkerPlan.SixTwoFactor &&
                Vector3.Dot(car.transform.forward, coal.forward) > .999f)
            {
                float z = car.transform.InverseTransformPoint(coal.position).z;
                Move(coal, plan.Coal(z) - z, externalGeometry);
                externalGeometry.Scaled.Add((coal, coal.localScale));
                var scale = coal.localScale;
                scale.z *= plan.Factor;
                coal.localScale = scale;
            }
            else
                StretchCoalTriggers(coal);
        }

        private void BeforeInteriorUnload(GameObject value) { if (value == interior) ClearInterior(); }
        private void BeforeExternalUnload(GameObject value) { if (value == external) ClearExternal(); }
        private void ClearInterior()
        {
            cabGeometry.Restore();
            interior = null;
        }

        private void ClearExternal()
        {
            externalGeometry.Restore();
            external = null;
        }

        // B99's cab LOD1 is unreadable. The interior prefab's readable cab has the
        // same origin, as the tender and Fairlie cabs already rely on.
        private void StretchCabLod()
        {
            var target = car.transform.Find("[interior LOD]")?.GetComponentsInChildren<MeshFilter>(true)
                .FirstOrDefault(f => f.name == "s060_cab_LOD1");
            if (target == null || target.sharedMesh == null || target.sharedMesh.isReadable) return;
            var interiorPrefab = car.carLivery != null ? car.carLivery.interiorPrefab : null;
            var donor = interiorPrefab != null ? interiorPrefab.transform.Find("Static/s060_cab")?.GetComponent<MeshFilter>()?.sharedMesh : null;
            if (donor == null || !donor.isReadable) return;
            var copy = MapMesh(donor, car.transform.worldToLocalMatrix * target.transform.localToWorldMatrix);
            if (copy == null) return;
            fixedGeometry.Meshes.Add((target, target.sharedMesh, copy));
            target.sharedMesh = copy;
        }

        private int StretchMeshes(Transform root, Geometry geometry, Transform[] excluded)
        {
            if (root == null) return 0;
            int count = 0;
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var source = filter.sharedMesh;
                if (source == null || !source.isReadable || excluded.Any(filter.transform.IsChildOf)) continue;
                var copy = MapMesh(source, car.transform.worldToLocalMatrix * filter.transform.localToWorldMatrix);
                if (copy == null) continue;
                geometry.Meshes.Add((filter, source, copy));
                filter.sharedMesh = copy;
                count++;
            }
            return count;
        }

        // As on the 0-6-2, LMS split meshes share source vertex arrays. Map
        // only their drawn vertices and keep short welded fittings rigid.
        private Mesh MapMesh(Mesh source, Matrix4x4 toCar)
        {
            var vertices = source.vertices;
            var sections = Enumerable.Range(0, source.subMeshCount).Select(source.GetTriangles).ToArray();
            var used = sections.SelectMany(indices => indices).Distinct().ToArray();
            var local = Array.ConvertAll(used, index => toCar.MultiplyPoint3x4(vertices[index]));
            if (!local.Any(p => p.z < S060ConventionalBunkerPlan.Break)) return null;

            var indicesByVertex = new int[vertices.Length];
            for (int i = 0; i < used.Length; i++) indicesByVertex[used[i]] = i;
            var islands = S060MeyerClearance.Islands(local,
                sections.Select(indices => Array.ConvertAll(indices, index => indicesByVertex[index])).ToArray(), out var boxes);
            // Sloping sheets that cross the break change pitch. Take the ratio
            // from the longest crossing face at each vertex.
            var spans = new float[used.Length];
            foreach (var indices in sections)
                for (int i = 0; i + 2 < indices.Length; i += 3)
                {
                    int a = indicesByVertex[indices[i]], b = indicesByVertex[indices[i + 1]], c = indicesByVertex[indices[i + 2]];
                    float low = Mathf.Min(local[a].z, Mathf.Min(local[b].z, local[c].z));
                    float high = Mathf.Max(local[a].z, Mathf.Max(local[b].z, local[c].z));
                    if (low >= S060ConventionalBunkerPlan.Break || high < S060ConventionalBunkerPlan.Break) continue;
                    foreach (int k in new[] { a, b, c }) spans[k] = Mathf.Max(spans[k], high - low);
                }
            var normals = source.normals;
            bool hasNormals = normals.Length == vertices.Length;
            var fromCar = toCar.inverse;
            var normalToCar = fromCar.transpose;
            var normalFromCar = toCar.transpose;
            for (int k = 0; k < used.Length; k++)
            {
                int index = used[k];
                var p = local[k];
                var box = boxes[islands[k]];
                bool rigid = box.size.z < .30f && !S060ConventionalBunkerPlan.Crosses(box);
                p.z = (rigid ? p.z + plan.RigidShift(box) : plan.Z(p.z));
                vertices[index] = fromCar.MultiplyPoint3x4(p);
                float scale = !rigid && spans[k] > 0f ? (spans[k] + plan.Extension) / spans[k] : 1f;
                if (hasNormals && scale != 1f)
                {
                    var normal = normalToCar.MultiplyVector(normals[index]);
                    normal.z /= scale;
                    normals[index] = normalFromCar.MultiplyVector(normal).normalized;
                }
            }
            var copy = Object.Instantiate(source);
            copy.name = source.name + " (S060 bunker stretch)";
            copy.vertices = vertices;
            if (hasNormals) copy.normals = normals;
            copy.RecalculateBounds();
            if (source.tangents.Length == vertices.Length) copy.RecalculateTangents();
            return copy;
        }

        private void StretchColliders(Transform root, Geometry geometry, Transform[] excluded)
        {
            if (root == null) return;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
            {
                if (excluded.Any(collider.transform.IsChildOf)) continue;
                var toCar = car.transform.worldToLocalMatrix * collider.transform.localToWorldMatrix;
                if (collider is MeshCollider mesh)
                {
                    var source = mesh.sharedMesh;
                    if (source == null || !source.isReadable) continue;
                    var copy = MapMesh(source, toCar);
                    if (copy == null) continue;
                    geometry.ColliderMeshes.Add((mesh, source, copy));
                    mesh.sharedMesh = copy;
                    continue;
                }
                FitShape(collider, toCar, geometry, false);
            }
        }

        private void StretchCoalTriggers(Transform root)
        {
            if (root == null) return;
            foreach (var collider in root.GetComponentsInChildren<Collider>(true))
                FitShape(collider, car.transform.worldToLocalMatrix * collider.transform.localToWorldMatrix, externalGeometry, true);
        }

        private void FitShape(Collider collider, Matrix4x4 toCar, Geometry geometry, bool coal)
        {
            Vector3 centre, extents;
            switch (collider)
            {
                case BoxCollider box: centre = box.center; extents = box.size * .5f; break;
                case CapsuleCollider capsule:
                    centre = capsule.center; extents = Vector3.one * capsule.radius;
                    extents[capsule.direction] = Mathf.Max(capsule.radius, capsule.height * .5f);
                    break;
                case SphereCollider sphere: centre = sphere.center; extents = Vector3.one * sphere.radius; break;
                default: return;
            }
            var middle = toCar.MultiplyPoint3x4(centre);
            float z = middle.z;
            float Half(int row) => Mathf.Abs(toCar[row, 0]) * extents.x + Mathf.Abs(toCar[row, 1]) * extents.y + Mathf.Abs(toCar[row, 2]) * extents.z;
            float halfZ = Half(2), min = z - halfZ, max = z + halfZ;
            if (min >= (coal ? S060ConventionalBunkerPlan.Front : S060ConventionalBunkerPlan.Break)) return;
            var extent = new Bounds(middle, 2f * new Vector3(Half(0), Half(1), halfZ));
            float lower, upper;
            if (coal) { lower = plan.Coal(min); upper = plan.Coal(max); }
            else if (halfZ < .15f || !S060ConventionalBunkerPlan.Crosses(extent))
            {
                float shift = plan.RigidShift(extent);
                lower = min + shift; upper = max + shift;
            }
            else { lower = plan.Z(min); upper = plan.Z(max); }
            var delta = toCar.inverse.MultiplyVector(Vector3.forward * ((lower + upper) * .5f - z));
            float scale = halfZ > 0f ? (upper - lower) / (2f * halfZ) : 1f;
            int axis = -1;
            for (int i = 0; i < 3; i++)
            {
                var basis = Vector3.zero; basis[i] = 1f;
                if (Mathf.Abs(toCar.MultiplyVector(basis).normalized.z) > .999f) axis = i;
            }
            switch (collider)
            {
                case BoxCollider box:
                    var size = box.size;
                    geometry.Shapes.Add((box, centre, size, 0f));
                    if (axis >= 0) size[axis] *= scale;
                    box.center += delta; box.size = size;
                    break;
                case CapsuleCollider capsule:
                    geometry.Shapes.Add((capsule, centre, Vector3.zero, capsule.height));
                    capsule.center += delta;
                    if (axis == capsule.direction && scale != 1f)
                        capsule.height = capsule.radius * 2f + Mathf.Max(0, capsule.height - capsule.radius * 2f) * scale;
                    break;
                case SphereCollider sphere:
                    geometry.Shapes.Add((sphere, centre, Vector3.zero, 0f));
                    sphere.center += delta;
                    break;
            }
        }

        public void Dispose()
        {
            if (!active) return;
#if B99_S060_ARTICULATED
            using var zCouplers = S060ZCouplers.Follow(car?.rearCoupler, plateMoves: true);
#endif
            car.InteriorLoaded -= OnInteriorLoaded;
            car.InteriorAboutToBeUnloaded -= OnInteriorUnloading;
            car.ExternalInteractableLoaded -= OnExternalLoaded;
            car.ExternalInteractableAboutToBeUnloaded -= OnExternalUnloading;
            ClearExternal();
            ClearInterior();
            fixedGeometry.Restore();
            if (chain != null) chain.originalLocalPosition = chainHome;
            S060ChainReset.Follow(chainVisual);
            chainVisual = null;
            if (car != null)
            {
                car.RearCouplerAnchor.localPosition = rearAnchor;
                car._bounds = bounds;
                car._interCouplerDistance = interCoupler;
                if (car.logicCar != null) S060LogicLength.Set(car.logicCar, logicLength);
                if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();
            }
            active = false;
        }

        private static void Destroy(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
}

