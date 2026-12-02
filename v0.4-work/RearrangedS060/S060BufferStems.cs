
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Stock Buffer04 moves through 300 mm. The native split stem's exposed
    // rod is 267.23 mm long and is baked into the fixed housing. Once the
    // face has moved about 96 mm, that static rod starts piercing the plate.
    // Retract only the visible rod using the native anchor's actual travel.
    [DefaultExecutionOrder(100)]
    internal sealed class S060BufferStems : MonoBehaviour, IDisposable
    {
        internal const float NativeRodLength = .26723f;
        internal const float HeadBack = .03951f; // first wide ring of Buffer04
        private const float LipOverlap = .001f;

        private sealed class Stem
        {
            internal Transform rig, anchor, head;
            internal int[] indices;
            internal float[] stations;
            internal float start, end, previous;
        }

        private sealed class Surface
        {
            internal MeshFilter filter;
            internal Mesh original, copy;
            internal Vector3[] vertices, originalVertices;
            internal readonly List<Stem> stems = new List<Stem>();
        }

        private readonly List<Surface> surfaces = new List<Surface>();
        private bool disposed;

        internal static S060BufferStems Bind(TrainCar car)
        {
            var rigs = car.GetComponentsInChildren<TrainBufferController>(true);
            var filters = car.GetComponentsInChildren<MeshFilter>(true).Where(f =>
                f.name == "s060_buffer_stems" || f.name == "[Meyer native rear buffer stems]");
            var owner = car.gameObject.AddComponent<S060BufferStems>();
            try
            {
                foreach (var filter in filters) owner.Add(filter, rigs);
                owner.LateUpdate();
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private void Add(MeshFilter filter, TrainBufferController[] rigs)
        {
            var mesh = filter.sharedMesh;
            if (mesh == null || !mesh.isReadable) return;
            var vertices = mesh.vertices;
            var drawn = Enumerable.Range(0, mesh.subMeshCount).SelectMany(mesh.GetIndices).Distinct().ToArray();
            var surface = new Surface { filter = filter, original = mesh, originalVertices = vertices, vertices = (Vector3[])vertices.Clone() };
            foreach (var controller in rigs)
            {
                var rig = controller.transform;
                var local = rig.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                foreach (var buffer in new[] { (anchor: controller.bufferAnchorLeft, head: controller.bufferModelLeft),
                    (anchor: controller.bufferAnchorRight, head: controller.bufferModelRight) })
                {
                    if (buffer.anchor == null || buffer.head == null || buffer.anchor.parent != rig ||
                        buffer.head.parent != buffer.anchor || buffer.head.GetComponent<MeshFilter>()?.sharedMesh?.name != "Buffer04") continue;
                    var anchor = buffer.anchor.localPosition;
                    var points = drawn.Select(i => (index: i, p: local.MultiplyPoint3x4(vertices[i])))
                        .Where(v => Mathf.Abs(v.p.x - anchor.x) < .145f && Mathf.Abs(v.p.y - anchor.y) < .16f &&
                            v.p.z > -.5f && v.p.z < .45f).ToArray();
                    if (points.Length == 0) continue;
                    float end = points.Max(v => v.p.z), start = end - NativeRodLength;
                    // The complete native lip ring is required. Reject any
                    // partial/foreign geometry instead of reshaping its casing.
                    if (!points.Any(v => Mathf.Abs(v.p.z - start) < .001f)) continue;
                    var rod = points.Where(v => v.p.z > start + .001f).ToArray();
                    if (rod.Length == 0) continue;
                    surface.stems.Add(new Stem
                    {
                        rig = rig, anchor = buffer.anchor, head = buffer.head,
                        indices = rod.Select(v => v.index).ToArray(), stations = rod.Select(v => v.p.z).ToArray(),
                        start = start, end = end, previous = end
                    });
                }
            }
            if (surface.stems.Count != 0) surfaces.Add(surface);
        }

        internal static float RodTip(float rest, float start, float headBack) =>
            Mathf.Clamp(headBack + LipOverlap, start, rest);

        private void LateUpdate()
        {
            foreach (var surface in surfaces)
            {
                if (surface.filter == null) continue;
                bool changed = false;
                foreach (var stem in surface.stems)
                {
                    if (stem.anchor == null || stem.head == null) continue;
                    float headBack = stem.rig.InverseTransformPoint(stem.head.TransformPoint(Vector3.forward * HeadBack)).z;
                    float tip = RodTip(stem.end, stem.start, headBack);
                    if (Mathf.Abs(tip - stem.previous) < .0001f) continue;
                    stem.previous = tip;
                    var axis = surface.filter.transform.InverseTransformVector(stem.rig.TransformVector(Vector3.forward));
                    for (int i = 0; i < stem.indices.Length; i++)
                    {
                        int index = stem.indices[i];
                        float distance = stem.stations[i] - stem.start;
                        float delta = distance * (tip - stem.end) / (stem.end - stem.start);
                        surface.vertices[index] = surface.originalVertices[index] + axis * delta;
                    }
                    changed = true;
                }
                if (!changed) continue;
                if (surface.copy == null)
                {
                    surface.copy = Object.Instantiate(surface.original);
                    surface.copy.name = surface.original.name + " (retracting S060 buffer piston)";
                    surface.copy.MarkDynamic();
                    surface.filter.sharedMesh = surface.copy;
                }
                surface.copy.vertices = surface.vertices;
                // Compression only shrinks the original envelope.
                surface.copy.bounds = surface.original.bounds;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            RestoreMeshes();
            Release(this);
        }

        private void OnDestroy() => RestoreMeshes();

        private void RestoreMeshes()
        {
            if (disposed) return;
            disposed = true;
            foreach (var surface in surfaces)
            {
                if (surface.filter != null && surface.copy != null && surface.filter.sharedMesh == surface.copy)
                    surface.filter.sharedMesh = surface.original;
                Release(surface.copy);
            }
            surfaces.Clear();
        }

        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
}

