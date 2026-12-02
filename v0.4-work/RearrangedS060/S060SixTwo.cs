using System;
using System.Collections.Generic;
using System.Linq;
using DV.Wheels;
using UnityEngine;

namespace RearrangedS060
{
    // Native S282 precedent: unpowered axle presentation and physics live under
    // the existing rear bogie. Do not add an unsupported third support bogie.
    internal sealed class S060SixTwo : S060Conversion
    {
        private readonly List<GameObject> added = new List<GameObject>();
        private WheelRotationViaCode rotation;
        private Mesh ponyMount;
        private S060ConventionalStretch bunker;
        private S060MeyerCapacity coalCapacity;
        internal override string Name => "0-6-2 (stock drivers, unpowered rear pony axle)";

        protected override void Apply()
        {
            if (Scale.Factor != 1f) throw new InvalidOperationException("The first 0-6-2 layout uses stock-size drivers.");
            var donor = S060PonyAssets.Resolve();
            if (donor.Support == null) throw new InvalidOperationException("Native S282 pony support is unavailable.");
            var parent = Parts.AxleFor(1).parent;
            var axle = UnityEngine.Object.Instantiate(donor.Axle.gameObject, parent);
            added.Add(axle);
            axle.name = "[axle] rearranged S060 trailing";
            axle.SetActive(false);
            // Stock S282 uses radius .355 and axle height .36. Retain the native
            // rail-height offset, wheel mesh width and complete wheelset.
            float height = donor.Radius + .005f;
            var centre = new Vector3(0f, height, S060TrailingLayout.CentreZ);
            axle.transform.localPosition = parent.InverseTransformPoint(Parts.Car.transform.TransformPoint(centre));
            axle.transform.localRotation = donor.Axle.localRotation;
            axle.transform.localScale = donor.Axle.localScale;

            AddSupport(donor, centre);
            AddFrameMount(centre);
            // The stock LOD0 support alone is retained initially; its tiny mesh
            // avoids a second unregistered LOD renderer drawing on top of it.
            rotation = Parts.Car.gameObject.AddComponent<WheelRotationViaCode>();
            rotation.wheelRadius = donor.Radius;
            rotation.wheelCircumference = 2f * Mathf.PI * donor.Radius;
            rotation.rotationAxis = donor.RotationAxis;
            rotation.affectedByWheelSlide = donor.AffectedBySlide;
            rotation.transformsToRotate = new[] { axle.transform };
            axle.SetActive(true);
            Parts.RearBogie.axles = null;

            foreach (int driver in new[] { 1, 2, 3 })
                AxlePairs.Add((Parts.AxleFor(driver), Parts.RightWheel(driver)));
            Physics.Apply(Scale.DriverRadius,
                new[] { Parts.PoweredFor(1), Parts.PoweredFor(2), Parts.PoweredFor(3) },
                S060TrailingLayout.TotalAxles, ConventionalPhysics.RatedDriverWeightFraction(
                    S060TrailingLayout.PoweredAxles, S060TrailingLayout.TotalAxles));
            // The bunker fitter can also copy the body. Retire the fixed
            // casting first so cleanup can unwind those mesh owners in order.
            Scale.RetireFixedValveGear();
            float bunkerFactor = S060ConventionalBunkerPlan.SixTwoFactor;
            bunker = new S060ConventionalStretch(Parts.Car, bunkerFactor);
            bunker.Apply(Parts.Body, Parts.MechanismLeft, Parts.MechanismRight);
            coalCapacity = S060MeyerCapacity.ScaleCoal(Parts.Car.SimController?.simFlow,
                IsRestoring, Parts.Car.gameObject, bunkerFactor);
            Main.Logger.Log("S060 0-6-2 donor: " + donor.Axle.name + ", native pony radius " + donor.Radius +
                ", rear centre Z " + S060TrailingLayout.CentreZ + ". In-game truck/frame clearance remains unverified.");
        }

        private void AddSupport(S060PonyAssets donor, Vector3 centre)
        {
            var source = donor.Support;
            var support = UnityEngine.Object.Instantiate(source.gameObject, Parts.Body);
            added.Add(support);
            support.name = "[Rearranged S060 pony support]";
            var offset = donor.Root.InverseTransformPoint(source.position) - donor.Root.InverseTransformPoint(donor.Axle.position);
            support.transform.position = Parts.Car.transform.TransformPoint(centre + offset);
            support.transform.localRotation = source.localRotation;
            support.transform.localScale = source.localScale;
            support.SetActive(true);
        }

        private void AddFrameMount(Vector3 axleCentre)
        {
            var part = new GameObject("[Rearranged S060 pony frame mount]");
            added.Add(part);
            part.transform.SetParent(Parts.Body, false);
            part.transform.SetPositionAndRotation(Parts.Car.transform.TransformPoint(axleCentre), Parts.Car.transform.rotation);
            var iron = new S060MeyerBodywork.Builder
            {
                Map = (p, n) => new Vector2(
                    .6868f + .008f * (Mathf.Abs(n.x) > .5f ? p.z : p.x),
                    .8948f + .008f * (Mathf.Abs(n.y) > .5f ? p.z : p.y))
            };
            // This is the fixed interface between the reused truck support
            // and the S060's central frame casting, above the wheel envelope.
            iron.CylinderY(new Vector3(0f, S060TrailingLayout.MountBottomY - axleCentre.y, -.004f),
                S060TrailingLayout.MountRadius, S060TrailingLayout.MountTopY - S060TrailingLayout.MountBottomY, 24);
            ponyMount = new Mesh { name = "S060 0-6-2 pony frame mount" };
            ponyMount.SetVertices(iron.V);
            ponyMount.SetUVs(0, iron.UV);
            ponyMount.SetTriangles(iron.T, 0);
            ponyMount.RecalculateNormals();
            ponyMount.RecalculateBounds();
            ponyMount.RecalculateTangents();
            part.AddComponent<MeshFilter>().sharedMesh = ponyMount;
            part.AddComponent<MeshRenderer>().sharedMaterial = Parts.Body.GetComponentsInChildren<MeshRenderer>(true)
                .First(r => r.name == "s060_body" && r.sharedMaterial != null).sharedMaterial;
        }

        protected override void ReleasePresentationMeshes()
        {
            try
            {
                bunker?.Dispose();
                bunker = null;
            }
            finally
            {
                if (ponyMount != null)
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(ponyMount);
                    else UnityEngine.Object.DestroyImmediate(ponyMount);
                }
                ponyMount = null;
            }
        }

        protected override void Undo()
        {
            var errors = new List<Exception>();
            void Attempt(Action restore) { try { restore(); } catch (Exception ex) { errors.Add(ex); } }
            Attempt(() => { coalCapacity?.Dispose(); coalCapacity = null; });
            Attempt(ReleasePresentationMeshes);
            try { Attempt(Physics.Restore); }
            finally
            {
                if (rotation != null)
                {
                    rotation.enabled = false;
                    rotation.transformsToRotate = Array.Empty<Transform>();
                    // Native Awake subscribes to this event; native destruction
                    // has no matching unsubscribe. Remove our transient reader
                    // before destroying it, including failed conversion cleanup.
                    Parts.Car.MovementStateChanged -= rotation.OnMovementStateChanged;
                    UnityEngine.Object.Destroy(rotation);
                    rotation = null;
                }
                foreach (var item in added)
                    if (item != null) { item.SetActive(false); UnityEngine.Object.Destroy(item); }
                added.Clear();
                Parts.RearBogie.axles = null;
            }
            if (errors.Count != 0) throw new AggregateException("0-6-2 restoration incomplete.", errors);
        }
    }
}
