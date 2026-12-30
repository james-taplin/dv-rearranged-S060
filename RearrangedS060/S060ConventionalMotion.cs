
using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Retarget the existing animated mesh poses using the same fixed-end
    // principle as the S282: retain the native poses and refit the spanning
    // rods. Renderer, LOD, material and animation paths keep their identities.
    [DefaultExecutionOrder(1500)]
    internal sealed class S060ConventionalMotion : MonoBehaviour, IDisposable
    {
        private static readonly string[] CylinderSide =
        {
            "s060_mech_03", "s060_mech_05", "s060_mech_06", "s060_mech_07",
            "s060_mech_09", "s060_mech_push_rod", "s060_mech_lifting_arm"
        };

        internal const float MainPin = 3.117108f, EccentricPin = 2.147f;

        private sealed class Surface
        {
            internal Transform root;
            internal MeshFilter filter;
            internal Mesh native, fitted;
            internal Vector3[] vertices, normals, result, fittedNormals;
            internal Matrix4x4 toRoot, fromRoot;
            internal float pin, endLength;
            internal Vector3 previous;
            internal bool initialized, hasUv;
        }

        private readonly List<Surface> surfaces = new List<Surface>();
        private readonly List<(Transform provider, Vector3 position)> cups = new List<(Transform, Vector3)>();
        private Transform car;
        private float setback;
        private bool disposed;

        internal static S060ConventionalMotion Bind(S060Parts parts, float setback)
        {
            var owner = parts.Car.gameObject.AddComponent<S060ConventionalMotion>();
            owner.car = parts.Car.transform;
            owner.setback = setback;
            try
            {
                foreach (var side in new[] { parts.MechanismLeft, parts.MechanismRight })
                {
                    foreach (string name in CylinderSide)
                    {
                        // The left side has inactive native lubricator versions
                        // of 05 and 06. They stay inactive and unmodified.
                        var front = side.Find(name);
                        if (front != null) owner.Add(front, 0f, 0f);
                    }
                    owner.Add(side.Find("s060_mech_push_rod_to_connect"), MainPin, .18f);
                    owner.Add(side.Find("s060_mech_connect_to_cutoff_rod"), EccentricPin, .065f);
                    var cup = side.Find("s060_mech_push_rod/Oiling1");
                    if (cup != null) owner.cups.Add((cup, cup.localPosition));
                }
                owner.LateUpdate();
                return owner;
            }
            catch { owner.Dispose(); throw; }
        }

        private void Add(Transform root, float pin, float endLength)
        {
            if (root == null) throw new InvalidOperationException("Native conventional linkage root is missing.");
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var native = filter.sharedMesh;
                if (native == null) continue;
                if (!native.isReadable) throw new InvalidOperationException("Readable native linkage required: " + native.name);
                var vertices = native.vertices;
                var normals = native.normals;
                var toRoot = root.worldToLocalMatrix * filter.transform.localToWorldMatrix;
                var fitted = Object.Instantiate(native);
                fitted.name = native.name + " (S060 motion fit)";
                fitted.MarkDynamic();
                surfaces.Add(new Surface
                {
                    root = root, filter = filter, native = native, fitted = fitted, vertices = vertices, normals = normals,
                    result = new Vector3[vertices.Length], fittedNormals = pin > 0f && normals.Length == vertices.Length
                        ? new Vector3[vertices.Length] : null,
                    toRoot = toRoot, fromRoot = toRoot.inverse, pin = pin, endLength = endLength,
                    hasUv = pin > 0f && native.uv.Length == vertices.Length
                });
                filter.sharedMesh = fitted;
            }
        }

        private void LateUpdate()
        {
            if (disposed || car == null) return;
            var forward = car.TransformVector(Vector3.forward * setback);
            foreach (var surface in surfaces)
            {
                if (surface.filter == null || surface.root == null) continue;
                var offset = surface.pin == 0f ? surface.filter.transform.InverseTransformVector(forward)
                    : surface.root.InverseTransformVector(forward);
                if (surface.initialized && (offset - surface.previous).sqrMagnitude < 1e-10f) continue;
                surface.initialized = true;
                surface.previous = offset;
                if (surface.pin == 0f)
                {
                    for (int i = 0; i < surface.result.Length; i++) surface.result[i] = surface.vertices[i] + offset;
                }
                else FitRod(surface, offset);
                surface.fitted.vertices = surface.result;
                if (surface.fittedNormals != null) surface.fitted.normals = surface.fittedNormals;
                surface.fitted.RecalculateBounds();
                if (surface.fittedNormals != null && surface.hasUv)
                    surface.fitted.RecalculateTangents();
            }
            foreach (var cup in cups)
                if (cup.provider != null)
                    cup.provider.localPosition = cup.position + cup.provider.parent.InverseTransformVector(forward);
        }

        private static void FitRod(Surface surface, Vector3 offset)
        {
            // The rear pin follows the drivers. The front pin matches its
            // original world pose by undoing the setback at that endpoint.
            var target = Vector3.forward * surface.pin + offset;
            var aim = Quaternion.FromToRotation(Vector3.forward, target.normalized);
            float increase = target.magnitude - surface.pin;
            float web = surface.pin - 2f * surface.endLength;
            var normalToRoot = surface.fromRoot.transpose;
            var normalBack = surface.toRoot.transpose;
            for (int i = 0; i < surface.result.Length; i++)
            {
                var point = surface.toRoot.MultiplyPoint3x4(surface.vertices[i]);
                float fraction = Mathf.Clamp01((point.z - surface.endLength) / web);
                point.z += increase * fraction;
                surface.result[i] = surface.fromRoot.MultiplyPoint3x4(aim * point);
                if (surface.fittedNormals == null) continue;
                var normal = normalToRoot.MultiplyVector(surface.normals[i]);
                if (fraction > 0f && fraction < 1f) normal.z /= 1f + increase / web;
                surface.fittedNormals[i] = normalBack.MultiplyVector(aim * normal).normalized;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            Restore();
            Release(this);
        }

        private void OnDestroy() => Restore();

        private void Restore()
        {
            if (disposed) return;
            disposed = true;
            foreach (var surface in surfaces)
            {
                if (surface.filter != null && surface.filter.sharedMesh == surface.fitted)
                    surface.filter.sharedMesh = surface.native;
                Release(surface.fitted);
            }
            foreach (var cup in cups)
                if (cup.provider != null) cup.provider.localPosition = cup.position;
            surfaces.Clear();
            cups.Clear();
        }

        private static void Release(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value); else Object.DestroyImmediate(value);
        }
    }
}

