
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

        internal float Z(float z) => z >= Front ? z :
            z >= Rear ? Front + (z - Front) * Factor : z - Extension;

        internal float RigidShift(Bounds bounds) => bounds.min.z < Rear
            ? -Extension : Z(bounds.center.z) - bounds.center.z;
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
            var pile = root.Find("Indicators/I_CoalStorage");
            StretchMeshes(pile, externalGeometry, Array.Empty<Transform>());
            StretchColliders(pile, externalGeometry, Array.Empty<Transform>());
            var coal = root.Find("Interactables/Coal");
            // Both native coal triggers lie inside the 0-6-2 bunker section.
            // Move their entire native parent so the interaction positions
            // follow the same affine fit as the visible fuel and trigger boxes.
            if (coal != null && plan.Factor == S060ConventionalBunkerPlan.SixTwoFactor &&
                Vector3.Dot(car.transform.forward, coal.forward) > .999f)
            {
                float z = car.transform.InverseTransformPoint(coal.position).z;
                Move(coal, plan.Z(z) - z, externalGeometry);
                externalGeometry.Scaled.Add((coal, coal.localScale));
                var scale = coal.localScale;
                scale.z *= plan.Factor;
                coal.localScale = scale;
            }
            else
                StretchColliders(coal, externalGeometry, Array.Empty<Transform>());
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
            if (!local.Any(p => p.z < S060ConventionalBunkerPlan.Front - .00001f)) return null;

            var indicesByVertex = new int[vertices.Length];
            for (int i = 0; i < used.Length; i++) indicesByVertex[used[i]] = i;
            var islands = S060MeyerClearance.Islands(local,
                sections.Select(indices => Array.ConvertAll(indices, index => indicesByVertex[index])).ToArray(), out var boxes);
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
                bool rigid = box.size.z < .30f;
                p.z = (rigid ? p.z + plan.RigidShift(box) : plan.Z(p.z));
                vertices[index] = fromCar.MultiplyPoint3x4(p);
                float z = local[k].z;
                float scale = !rigid && z >= S060ConventionalBunkerPlan.Rear && z < S060ConventionalBunkerPlan.Front
                    ? plan.Factor : 1f;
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
                FitShape(collider, toCar, geometry);
            }
        }

        private void FitShape(Collider collider, Matrix4x4 toCar, Geometry geometry)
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
            float z = toCar.MultiplyPoint3x4(centre).z;
            float halfZ = Mathf.Abs(toCar.m20) * extents.x + Mathf.Abs(toCar.m21) * extents.y + Mathf.Abs(toCar.m22) * extents.z;
            if (z - halfZ >= S060ConventionalBunkerPlan.Front) return;
            var extent = new Bounds(new Vector3(0, 0, z), new Vector3(0, 0, 2f * halfZ));
            float min = z - halfZ, max = z + halfZ;
            bool rigid = halfZ < .15f || z < S060ConventionalBunkerPlan.Rear;
            float lower = rigid ? min + plan.RigidShift(extent) : plan.Z(min);
            float upper = rigid ? max + plan.RigidShift(extent) : plan.Z(max);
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

