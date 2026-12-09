#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS060
{
    // A longer two-bogie configuration of the SAME car. Native travellers,
    // rigidbodies and suspension joints remain; no car spawn or logic reset.
    internal sealed class S060FairlieSupport : MonoBehaviour
    {
        private sealed class Home
        {
            internal Bogie Bogie;
            internal Vector3 Start, Anchor;
            internal Quaternion Rotation;
        }
        private TrainCar car;
        private readonly List<Home> homes = new List<Home>();
        private readonly List<(CapsuleCollider collider, Vector3 centre, float height)> capsules = new List<(CapsuleCollider, Vector3, float)>();
        private readonly List<(Transform part, Vector3 position)> couplingVisuals = new List<(Transform, Vector3)>();
        private readonly List<(ChainCouplerInteraction chain, Vector3 position)> chainHomes = new List<(ChainCouplerInteraction, Vector3)>();
        private Bounds bounds;
        private float interCoupler;
        private float logicLength;
        private Vector3 rearAnchor;
        private S060MeyerCollision collision;
        private readonly List<GameObject> bodyColliders = new List<GameObject>();
        private float dryMass; private Vector3 centreOfMass;
        internal bool Active { get; private set; }
        internal void BindCollisionFrame(Transform frame)
        {
            if (!Active || collision == null) throw new InvalidOperationException("Fairlie support must be active before binding its collision frame.");
            collision.BindFrame(frame);
            // Legacy shell collision keeps its original body-space footprint;
            // only the power unit and its four physical axle halves move aft.
            collision.transform.localPosition = Vector3.zero;
            var extended = collision.Encapsulate(bounds, car.transform);
            extended.Encapsulate(new Vector3(-1.672f,0,S060FairliePlan.RearBodyEnd));extended.Encapsulate(new Vector3(1.672f,3.878f,S060FairliePlan.RearBodyEnd));
            extended.Encapsulate(car.RearCouplerAnchor.localPosition); car._bounds = extended;
        }
        internal Vector3 RearOffset => car.RearCouplerAnchor.localPosition - rearAnchor;
        internal void ReleaseCollision()
        {
            if (collision != null) collision.Dispose();
            collision = null;
        }
        internal Vector3 OriginalAxlePosition(Bogie bogie, Transform axle)
        {
            var home = homes.SingleOrDefault(h => h.Bogie == bogie);
            if (!Active || home == null) return car.transform.InverseTransformPoint(axle.position);
            // Save restoration prepares the longer supports before connections
            // load. The stock axle offsets still belong to the original pivot.
            return S060AxleGeometry.FromSupport(home.Start, home.Rotation,
                bogie.transform.InverseTransformPoint(axle.position));
        }
        internal static void Register(Harmony harmony) => harmony.CreateClassProcessor(typeof(PhysicsCreated)).Patch();
        internal static S060FairlieSupport For(TrainCar car)
        {
            var support = car.GetComponent<S060FairlieSupport>();
            if (support == null) support = car.gameObject.AddComponent<S060FairlieSupport>();
            support.car = car; return support;
        }
        internal static void RequireRearFree(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return; // host validated before publishing
            if (car.rearCoupler == null || car.rearCoupler.coupledTo != null || car.rearCoupler.hoseAndCock.IsHoseConnected)
                throw new InvalidOperationException("Uncouple and disconnect the rear hose before adding or removing the Fairlie rear engine.");
        }
        internal void Apply(bool restoring = false)
        {
            if (Active) return;
            if (!restoring) RequireRearFree(car);
            var targets = new[] { (bogie: car.FrontBogie, z: S060FairliePlan.FrontCentre), (bogie: car.RearBogie, z: S060FairliePlan.RearCentre) };
            // Resolve both track positions before changing a joint or pivot.
            foreach (var target in targets) CheckTrack(target.bogie, new Vector3(0, target.bogie.startingLocalPosition.y, target.z));
            if (!restoring && !S060MultiplayerSync.ApplyingRemote)
                foreach (var hit in UnityEngine.Physics.OverlapBox(car.transform.TransformPoint(new Vector3(0, 1.8f, -6.10f)), new Vector3(1.65f, 1.8f, 2.85f), car.transform.rotation))
                {
                    var other = hit.GetComponentInParent<TrainCar>();
                    if (other != null && other != car) throw new InvalidOperationException("Move clear of the vehicle behind before adding the Fairlie rear engine.");
                }
            bounds = car.Bounds; interCoupler = car._interCouplerDistance; rearAnchor = car.RearCouplerAnchor.localPosition;
            logicLength = car.logicCar != null ? car.logicCar.length : car.InterCouplerDistance;
            foreach (var target in targets)
                homes.Add(new Home { Bogie = target.bogie, Start = target.bogie.startingLocalPosition,
                    Rotation = target.bogie.startingLocalRotation,
                    Anchor = target.bogie.GetComponent<ConfigurableJoint>() != null ? target.bogie.initialConnectedAnchor : target.bogie.startingLocalPosition + Vector3.up });
            dryMass = car.massController.CarMass; centreOfMass = car.rb.centerOfMass;
            Active = true;
            try
            {
                foreach (var target in targets)
                    Relocate(target.bogie, new Vector3(0, target.bogie.startingLocalPosition.y, target.z), target.bogie.startingLocalRotation, null);
                using var zCouplers = S060ZCouplers.Follow(car.rearCoupler);
                MoveRearCoupling();
                // Rear machinery plus the second boiler's steel and water.
                HarmonyLib.AccessTools.PropertySetter(typeof(TrainMassController), "CarMass").Invoke(car.massController,new object[]{dryMass + S060FairliePlan.TotalAddedMass});
                car.rb.centerOfMass = (centreOfMass*dryMass + S060FairliePlan.RearMachineryCentre*S060FairliePlan.AddedDryMass
                    + S060FairliePlan.SecondBoilerCentre*S060FairliePlan.SecondBoilerMass)/(dryMass+S060FairliePlan.TotalAddedMass);
                car.massController.UpdateTrainCarMass();
                // SetupTrainCar reparents collision out of [colliders] into
                // the live rigidbody root; use its cached native reference.
                var root = car.carColliders?.collisionRoot;
                if (root == null) throw new InvalidOperationException("Native S060 collision root is missing.");
                var materialSource = root.GetComponentsInChildren<Collider>(true).FirstOrDefault(c => !c.isTrigger);
                var rearFrame = car.RearBogie.transform.Find("bogie_car");
                if (rearFrame == null) throw new InvalidOperationException("Native Meyer rear bogie frame is missing.");
                collision = S060MeyerCollision.CreateFairlie(root, rearFrame, materialSource);
                collision.BindNativeBogie(car.RearBogie);
                collision.BindNativeContacts(car.CollisionInfoDispenser);
                AddBodyColliders(root,materialSource);
                AddBodyColliders(car.carColliders.walkableRoot,null);
                AddBodyColliders(car.carColliders.itemsEnvironmentRoot,null);
                var bogieRoot = car.carColliders.GetBogies();
                if (bogieRoot != null)
                    foreach (var capsule in bogieRoot.GetComponentsInChildren<CapsuleCollider>(true))
                    {
                        capsules.Add((capsule, capsule.center, capsule.height));
                        var c = car.transform.InverseTransformPoint(capsule.transform.TransformPoint(capsule.center));
                        c.z = c.z >= 0 ? S060FairliePlan.FrontCentre : S060FairliePlan.RearCentre + 0f;
                        capsule.center = capsule.transform.InverseTransformPoint(car.transform.TransformPoint(c));
                        capsule.height = S060FairliePlan.OuterAxle - S060FairliePlan.InnerAxle + capsule.radius * 2;
                    }
                var extended = collision.Encapsulate(bounds, car.transform);
                extended.Encapsulate(new Vector3(-1.672f,0,S060FairliePlan.RearBodyEnd));extended.Encapsulate(new Vector3(1.672f,3.878f,S060FairliePlan.RearBodyEnd));
            extended.Encapsulate(car.RearCouplerAnchor.localPosition); car._bounds = extended;
                car._interCouplerDistance = Vector3.Distance(car.FrontCouplerAnchor.position, car.RearCouplerAnchor.position);
                SetLogicLength(car._interCouplerDistance);
                car.UpdateMassRatioWhenBogiesInitialized();
            }
            catch (Exception apply)
            {
                try { Restore(); }
                catch (Exception undo) { throw new AggregateException("Fairlie support apply and restoration failed; support remains available for retry.", apply, undo); }
                throw;
            }
        }
        private void AddBodyColliders(Transform parent,Collider source)
        {
            if(parent==null)throw new InvalidOperationException("Fairlie body collider root missing.");
            var go=new GameObject("[Fairlie rigid body collision]");bodyColliders.Add(go);go.layer=source!=null?source.gameObject.layer:parent.gameObject.layer;go.transform.SetParent(parent,false);go.transform.position=car.transform.position;go.transform.rotation=car.transform.rotation;
            void Box(Vector3 c,Vector3 size){var p=new GameObject("Fairlie body");p.layer=go.layer;p.transform.SetParent(go.transform,false);var b=p.AddComponent<BoxCollider>();b.center=c;b.size=size;if(source!=null)b.sharedMaterial=source.sharedMaterial;}
            Box(new Vector3(0,1.64f,-6.10f),new Vector3(2.60f,.08f,5.24f));
            Box(new Vector3(0,2.53f,-6.05f),new Vector3(1.40f,1.16f,5.10f));
            foreach(int side in new[]{-1,1})Box(new Vector3(side*1.015f,2.23f,-5.54f),new Vector3(.55f,1.16f,4.10f));
            Box(new Vector3(0,1.07f,-8.75f),new Vector3(2.40f,.34f,.16f));
        }
        private void MoveRearCoupling()
        {
            // Keep the native hook, hose and physical anchor together at the
            // R2 hook pocket. Buffer heads are retained at their fixed beam by
            // S060MeyerLights when it binds the native buffer anchors.
            var anchor = rearAnchor;
            anchor.z = S060FairliePlan.RearCouplerZ;
            car.RearCouplerAnchor.localPosition = anchor;
            MoveCouplingVisuals(car.transform.TransformVector(anchor - rearAnchor));
        }
        private void MoveCouplingVisuals(Vector3 delta)
        {
            var visual = car.rearCoupler.visualCoupler;
            if (visual == null) throw new InvalidOperationException("Native rear coupling visuals are not ready.");
            // VisualCouplerInit reparents the live chain and hoses to the cab
            // interior. Moving just the anchor or original rig leaves them at
            // the old end. Move the existing objects, preserving their controls.
            var parts = new[] { visual.transform, visual.chain, visual.hoses }.Where(t => t != null).Distinct().ToArray();
            var chain = visual.chain != null ? visual.chain.GetComponent<ChainCouplerInteraction>() : null;
            if (chain == null) throw new InvalidOperationException("Native rear chain interaction is not ready.");
            chainHomes.Add((chain, chain.originalLocalPosition));
            foreach (var part in parts.Where(t => !parts.Any(parent => parent != t && t.IsChildOf(parent))))
            {
                couplingVisuals.Add((part, part.localPosition));
                part.position += delta;
            }
            chain.originalLocalPosition = chain.transform.localPosition;
            S060ChainReset.Follow(visual);
        }
        private static void CheckTrack(Bogie bogie, Vector3 position)
        {
            if (bogie == null || bogie.HasDerailed) throw new InvalidOperationException("Meyer requires two rerailed native bogies.");
            var world = bogie.Car.transform.TransformPoint(position);
            var (track, point) = RailTrack.GetClosest(world, 2f);
            if (track == null || !point.HasValue) throw new InvalidOperationException("No track beneath the requested Meyer engine pivot.");
        }
        private void Relocate(Bogie bogie, Vector3 position, Quaternion rotation, Vector3? originalAnchor)
        {
            var desired = car.transform.TransformPoint(position);
            var (track, point) = RailTrack.GetClosest(desired, 2f);
            if (track == null || !point.HasValue) throw new InvalidOperationException("Could not restore the S060 bogie to track.");
            var p = point.Value;
            var forward = p.forward; if (Vector3.Dot(forward, car.transform.forward) < 0) forward = -forward;
            bogie.startingLocalPosition = position; bogie.startingLocalRotation = rotation;
            bogie.transform.position = (Vector3)p.position + WorldMover.currentMove;
            bogie.transform.rotation = Quaternion.LookRotation(forward, p.up);
            if (bogie.rb != null) { bogie.rb.position = bogie.transform.position; bogie.rb.rotation = bogie.transform.rotation; }
            var joint = bogie.GetComponent<ConfigurableJoint>();
            if (joint != null)
            {
                bogie.initialConnectedAnchor = originalAnchor ?? position + rotation * joint.anchor;
                bogie.SetupJointSettings(car.massController.TotalMass);
            }
            bogie.SetTrack(track, p.span); bogie.PreventSlopePositionHolding(); bogie.axles = null;
        }
        internal void Restore()
        {
            if (!Active) return;
            using var zCouplers = S060ZCouplers.Follow(car?.rearCoupler);
            var errors = new List<Exception>();
            try { ReleaseCollision(); }
            catch (Exception ex) { errors.Add(ex); }
            foreach (var home in homes.ToArray())
                try
                {
                    if (home.Bogie != null) Relocate(home.Bogie, home.Start, home.Rotation, home.Anchor);
                    homes.Remove(home);
                }
                catch (Exception ex) { errors.Add(ex); }
            foreach (var home in capsules) if (home.collider != null) { home.collider.center = home.centre; home.collider.height = home.height; }
            capsules.Clear();
            foreach (var home in couplingVisuals) if (home.part != null) { home.part.localPosition = home.position; S060ChainReset.Follow(home.part); }
            couplingVisuals.Clear();
            foreach (var home in chainHomes) if (home.chain != null) home.chain.originalLocalPosition = home.position;
            chainHomes.Clear();
            if (car != null)
            {
                foreach(var go in bodyColliders)if(go!=null){go.SetActive(false);if(Application.isPlaying)Destroy(go);else DestroyImmediate(go);}bodyColliders.Clear();
                HarmonyLib.AccessTools.PropertySetter(typeof(TrainMassController), "CarMass").Invoke(car.massController,new object[]{dryMass});car.rb.centerOfMass=centreOfMass;car.massController.UpdateTrainCarMass();
                car.RearCouplerAnchor.localPosition = rearAnchor; car._bounds = bounds; car._interCouplerDistance = interCoupler;
                SetLogicLength(logicLength);
                car.UpdateMassRatioWhenBogiesInitialized();
            }
            // A failed track/joint restore must retain its captured home and
            // keep this owner active so a later cleanup can retry it.
            Active = errors.Count != 0;
            if (errors.Count != 0) throw new AggregateException("Fairlie support restoration failed", errors);
        }
        private void SetLogicLength(float length)
        {
            // DV has no resize setter; the existing logical car's length is an
            // instance readonly field. Retain that car/GUID and change only this
            // geometry datum, with the original restored on removal.
            S060LogicLength.Set(car.logicCar, length);
        }
        [HarmonyPatch(typeof(Bogie), "SetupPhysics")]
        private static class PhysicsCreated
        {
            private static void Postfix(Bogie __instance)
            {
                var support = __instance.Car.GetComponent<S060FairlieSupport>();
                if (support == null || !support.Active) return;
                var joint = __instance.GetComponent<ConfigurableJoint>();
                if (joint == null) return;
                // Native Start/rerail can create the joint after save support
                // preparation. Keep its body-space anchor at the chosen pivot.
                __instance.initialConnectedAnchor = __instance.startingLocalPosition + __instance.startingLocalRotation * joint.anchor;
                __instance.SetupJointSettings(__instance.Car.massController.TotalMass);
            }
        }
    }
}
#endif
