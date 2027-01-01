#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.Simulation.Cars;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    internal sealed class S060TenderConversion : S060Conversion
    {

        private S060TenderBody body;
        private S060TenderFuel fuel;
        private SteamTenderAutoCoupleMechanism autoCouple;

        internal override string Name => "0-6-0 Tender";

        internal static void RequireRearFree(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return;
            var rear = car.rearCoupler;
            if (rear == null || rear.coupledTo != null || rear.rigidCJ != null ||
                (rear.hoseAndCock != null && rear.hoseAndCock.IsHoseConnected))
                throw new InvalidOperationException("Uncouple and disconnect the rear hose before changing the S060 tender arrangement.");
        }

        protected override void Apply()
        {
            // A restored consist can couple the tender before this conversion.
            // Its joint was made at the stock spacing; remake it after the move.
            var rear = Parts.Car.rearCoupler;
            var coupled = rear?.coupledTo;
            if (coupled != null) rear.Uncouple(playAudio: false);
            body = new S060TenderBody(Parts.Car);
            body.Apply(Parts.Body);
            if (coupled != null && coupled.train != null)
            {
                UnityEngine.Physics.SyncTransforms();
                rear.TryCouple(playAudio: false, viaChainInteraction: false, 2.5f);
            }
            fuel = new S060TenderFuel(Parts.Car);
            fuel.Apply();
            // The tender's front coupler is hidden, as on the native S282, so
            // the player cannot hook it by hand. The game's own steam-loco
            // mechanism couples any tender whose front comes within 2.5 m.
            autoCouple = Parts.Car.GetComponent<SteamTenderAutoCoupleMechanism>();
            if (autoCouple == null) autoCouple = Parts.Car.gameObject.AddComponent<SteamTenderAutoCoupleMechanism>();
            else autoCouple = null;
            // The S060 handbrake is removed; the tender's handbrake is used.
            Parts.Car.GetComponentInChildren<BaseControlsOverrider>(true)?.Handbrake?.Set(0f);
        }

        // A random spawn has no player to clear the track, so the whole tender must
        // fit on the locomotive's own track with nothing standing there.
        internal static void RequireSpawnRoom(TrainCar car)
        {
            RequireRearFree(car);
            if (Globals.G?.Types == null || !Globals.G.Types.TryGetLivery(S060TenderIdentity.Livery, out var livery) || livery?.prefab == null)
                throw new InvalidOperationException(S060TenderIdentity.Livery + " is unavailable.");
            var track = car.RearBogie != null ? car.RearBogie.track : null;
            if (track == null) throw new InvalidOperationException("No track under the rear bogie.");
            float length = livery.prefab.GetComponent<TrainCar>().InterCouplerDistance;
            var rear = car.rearCoupler.transform.position;
            var end = rear - car.transform.forward * length;
            var (found, closest) = RailTrack.GetClosest(end, 0f, new[] { track });
            // Two metres allows for the sweep of a curve over the tender's length.
            if (found == null || !closest.HasValue ||
                Vector3.ProjectOnPlane((Vector3)closest.Value.position + WorldMover.currentMove - end, Vector3.up).magnitude > 2f)
                throw new InvalidOperationException("Not enough track behind for the tender.");
            var centre = (rear + end) * .5f + car.transform.up;
            foreach (var hit in UnityEngine.Physics.OverlapBox(centre, new Vector3(1.4f, 1.5f, length * .5f), car.transform.rotation))
            {
                var other = hit.GetComponentInParent<TrainCar>();
                if (other != null && other != car) throw new InvalidOperationException("Another vehicle is standing where the tender goes.");
            }
        }

        // The game leaves a spawned locomotive on its handbrake. This one has no
        // handbrake wheel, so its tender holds it instead.
        internal static void SettleSpawned(TrainCar car)
        {
            var tender = car.rearCoupler?.coupledTo?.train;
            if (tender == null || tender.carLivery?.id != S060TenderIdentity.Livery) throw new InvalidOperationException("Its tender was not attached.");
            if (!tender.brakeSystem.hasHandbrake) return;
            tender.brakeSystem.SetHandbrakePosition(1f);
            car.brakeSystem.SetHandbrakePosition(0f);
        }

        // Spawn the shortened tender behind a freshly converted locomotive and
        // couple it (air hose and cocks included). Saved consists restore
        // their own tender, and remote clients receive the host's car.
        internal static void AttachTender(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote || car.rearCoupler == null || car.rearCoupler.IsCoupled()) return;
            if (Globals.G?.Types == null || !Globals.G.Types.TryGetLivery(S060TenderIdentity.Livery, out var livery) || livery?.prefab == null)
            {
                Main.Logger.Log("S060 tender: " + S060TenderIdentity.Livery + " is unavailable. Check RearrangedS060/assets/Tender/ccl_bundle.");
                return;
            }
            var track = car.RearBogie != null ? car.RearBogie.track : null;
            if (track == null) { Main.Logger.Log("S060 tender: " + car.ID + " has no rear track; no tender was spawned."); return; }
            var forward = car.transform.forward;
            var tender = CarSpawner.Instance.SpawnCar(livery.prefab, track,
                car.rearCoupler.transform.position - forward * 3.3f, forward, playerSpawnedCar: true);
            if (tender == null) { Main.Logger.Log("S060 tender: the spawner refused the tender."); return; }
            var missing = MissingSetup(tender);
            if (missing != null)
            {
                // A Shortened Tender pack before 1.0.2 had no CarLightsOptimizerProxy:
                // native HeadlightsMainController.Init threw and TrainCar.Awake stopped
                // part-way, leaving no usable couplers, rigidbody or bogies
                // (S282 435f73af). Remove the unfinished car rather than couple it.
                try { CarSpawner.Instance.DeleteCar(tender); }
                catch (Exception ex) { Main.Logger.Warning("S060 tender: removing the unfinished tender failed: " + ex.Message); }
                Main.Logger.Warning("S060 tender: the game did not finish setting up " + S060TenderIdentity.Livery +
                    " (missing " + missing + "); no tender was attached. Check RearrangedS060/assets/Tender/ccl_bundle.");
                return;
            }
            // The game removes an unused locomotive once the player is far away.
            // Its tender goes with it, instead of being left on the track.
            var unused = UnusedTrainCarDeleter.Instance;
            if (unused != null && tender.logicCar != null && unused.GetUnusedTrainCarsList().Contains(car)) unused.MarkForDelete(tender.logicCar);
            // Bring the tender's front coupler to the locomotive's rear coupler.
            var gap = car.rearCoupler.transform.position - tender.frontCoupler.transform.position;
            tender.SetTrack(track, tender.transform.position + tender.transform.forward * tender.Bounds.center.z +
                forward * Vector3.Dot(gap, forward), forward);
            UnityEngine.Physics.SyncTransforms();
            car.rearCoupler.TryCouple(playAudio: false, viaChainInteraction: false, 2.5f);
            Main.Logger.Log("S060 tender: spawned " + tender.ID + " behind " + car.ID +
                (car.rearCoupler.coupledTo == tender.frontCoupler ? " and coupled it." : "; the native auto-coupler will attach it."));
        }

        // Only what AttachTender itself uses. S282's wider check (SimController and
        // every bogie rigidbody) also failed a healthy 1.0.5 tender here, because
        // DV finishes part of the car's setup after SpawnCar returns (log:
        // "initializeCoro wasn't finished"). The broken pre-1.0.2 pack lacks the
        // couplers and rigidbody, which this still catches.
        private static string MissingSetup(TrainCar car)
        {
            try
            {
                if (car.rb == null) return "rigidbody";
                if (car.frontCoupler == null) return "front coupler";
                if (car.rearCoupler == null) return "rear coupler";
                var bogies = car.Bogies;
                if (bogies == null || bogies.Length < 2) return "bogies";
                return null;
            }
            catch (Exception ex) { return "setup (" + ex.GetType().Name + ")"; }
        }

        // Leaving the arrangement: preserve legacy tenders. Remove our own only
        // when nothing else is coupled behind it. Any other rear coupling must
        // still be cleared by the player.
        internal static void DetachTender(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return;
            var other = car.rearCoupler?.coupledTo;
            var tender = other?.train;
            if (tender == null || !other.isFrontCoupler || !S060TenderIdentity.Accepts(tender.carLivery?.id)) { RequireRearFree(car); return; }
            var auto = car.GetComponent<SteamTenderAutoCoupleMechanism>();
            if (auto != null) Object.Destroy(auto);
            car.rearCoupler.Uncouple(playAudio: false);
            if (tender.carLivery.id == S060TenderIdentity.Livery && tender.rearCoupler != null && !tender.rearCoupler.IsCoupled())
            {
                CarSpawner.Instance.DeleteCar(tender);
                Main.Logger.Log("S060 tender: removed " + tender.ID + " with the arrangement.");
            }
            else Main.Logger.Log("S060 tender: uncoupled " + tender.ID + "; it stays in the world.");
        }

        internal void Commit() => fuel.Commit();

        protected override void Undo() => ReleasePresentationMeshes();

        protected override void ReleasePresentationMeshes()
        {
            if (autoCouple != null) { Object.Destroy(autoCouple); autoCouple = null; }
            try { fuel?.Dispose(); fuel = null; }
            finally { body?.Dispose(); body = null; }
        }
    }

    internal sealed class S060TenderBody : IDisposable
    {
        // Native outer roof skin across the cab, as (|x|, y) car metres. The
        // ceiling liner runs 0.021 m below it.
        private static readonly Vector2[] Roof =
        {
            new Vector2(0f, 3.870f), new Vector2(.13f, 3.870f), new Vector2(.27f, 3.867f),
            new Vector2(.40f, 3.860f), new Vector2(.55f, 3.845f), new Vector2(.70f, 3.820f),
            new Vector2(.83f, 3.786f), new Vector2(.97f, 3.737f), new Vector2(1.10f, 3.672f),
            new Vector2(1.21f, 3.592f), new Vector2(1.32f, 3.495f)
        };

        private static float RoofHeight(float x)
        {
            x = Mathf.Abs(x);
            for (int i = 1; i < Roof.Length; i++)
                if (x <= Roof[i].x)
                    return Mathf.Lerp(Roof[i - 1].y, Roof[i].y, Mathf.InverseLerp(Roof[i - 1].x, Roof[i].x, x));
            return Roof[Roof.Length - 1].y;
        }

        // The cab back's top and gussets, cut in narrow steps that stay under
        // the ceiling so the whole roof keeps one straight rear edge.
        private static IEnumerable<Bounds> UnderRoofCuts()
        {
            // Each step drops at most 8 mm along the curve.
            const float half = 1.21f, drop = .008f;
            for (float x0 = 0f; x0 < half;)
            {
                float x1 = x0 + .005f;
                while (x1 < half && x1 - x0 < .15f && RoofHeight(x0) - RoofHeight(x1 + .005f) <= drop) x1 += .005f;
                x1 = Mathf.Min(x1, half);
                float top = RoofHeight(x1) - .027f;
                yield return Box(x0, x1, 3.28f, top, -3.56f, -3.24f);
                yield return Box(-x1, -x0, 3.28f, top, -3.56f, -3.24f);
                x0 = x1;
            }
        }

        private static readonly Bounds[] BodyCuts = new[]
        {
            // The rear grab handles stop at Z -3.466. End the cladding
            // just behind them and keep the centre clear below the roof.
            Box(-2f, 2f, 1.22f, 4.4f, -5f, -3.47f),
            Box(-2f, 2f, -.5f, 1.39f, -5f, -3.795f),
            // Open the whole rear bay up to the doorframe tops (James,
            // 2026-12-07): the rear doorway pillars and the cab-back ladder,
            // shelf lip and roof-corner gussets, whose front faces reach
            // Z -3.25. The door lintels above Y 3.28 and the roof stay
            // (UnderRoofCuts).
            Box(-2f, 2f, 1.625f, 3.28f, -3.56f, -3.24f),
            // The stubs of the rear door pillars below the deck and their
            // cut-off handrails. The floor planks above Y 1.598 stay.
            Box(-2f, -1.19f, 1.28f, 1.598f, -3.48f, -3.37f),
            Box(1.19f, 2f, 1.28f, 1.598f, -3.48f, -3.37f),
            Box(-2f, -1.295f, 1.28f, 1.63f, -3.48f, -3.37f),
            Box(1.295f, 2f, 1.28f, 1.63f, -3.48f, -3.37f),
            // The pillar tops hung below the door lintels as open boxes
            // (James, 31 Dec 2026). End them level with the lintels, and cut
            // the last strip of cab back between the gussets and corner blocks.
            Box(-2f, -1.195f, 3.27f, 3.357f, -3.56f, -3.39f),
            Box(1.195f, 2f, 3.27f, 3.357f, -3.56f, -3.39f),
            Box(-1.2285f, -1.195f, 3.27f, 3.545f, -3.56f, -3.437f),
            Box(1.195f, 1.2285f, 3.27f, 3.545f, -3.56f, -3.437f)
        }.Concat(UnderRoofCuts()).ToArray();

        private static readonly Bounds[] RearGlassCut =
        {
            Box(-2f, 2f, -.5f, 4.4f, -5f, -3.38f)
        };

        private const float RearOpening = -3.24f;
        private readonly TrainCar car;
        private readonly Edits fixedParts = new Edits(), cabParts = new Edits(), exteriorParts = new Edits();
        private Mesh drawgear;
        private GameObject drawgearObject;
        private GameObject interior, exterior;
        private readonly HashSet<Collider> doorways = new HashSet<Collider>();

        internal S060TenderBody(TrainCar car) { this.car = car; }

        internal void Apply(Transform body)
        {
            var shell = body.Find("Static");
            var lod = shell.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_body_LOD2");
            var filters = shell.GetComponentsInChildren<MeshFilter>(true);
            var shells = shell.Find("body");
            foreach (var f in filters.Where(f => f.transform.IsChildOf(shells) || f.name == "s060_buffer_stems"))
                Cut(f, car.transform, BodyCuts, fixedParts);
            var cab = ReplaceCabLods();

            var windows = body.Find("windows");
            foreach (var f in windows.GetComponentsInChildren<MeshFilter>(true).Where(f =>
                f.name == "s060_cab_window_RL" || f.name == "s060_cab_window_RR"))
                fixedParts.Hide(f.GetComponent<Renderer>());
            fixedParts.Hide(car.transform.Find("LocoS060_Headlights/RearSide"));
            var wipers = car.transform.Find("StuffThatCanBeDisabledWhenNotClose/Wipers");
            foreach (string path in new[] { "WiperDriver_RL", "WiperDriver_RR" })
                if (wipers != null) fixedParts.Hide(wipers.Find(path));
            var brokenWindows = body.Find("broken_windows");
            if (brokenWindows != null) fixedParts.Hide(brokenWindows.GetComponent<Renderer>());
            var bufferRoot = car.transform.Find("[buffers]");
            var rearVisual = car.rearCoupler.visualCoupler;
            if (rearVisual?.chain == null) throw new InvalidOperationException("Native S060 rear chain is unavailable.");
            // A locomotive and its tender share a drawbar: no buffer heads,
            // hook plate, screw coupling, air hose, cock or MU socket shows at
            // the S060's rear. The game builds the hose ropes lazily, and the
            // bogie presenter copies renderers, so a watcher keeps them off.
            rearGear = car.gameObject.AddComponent<S060TenderRearGear>();
            // TrainBufferController moves each head from Buffer_R? under its
            // own anchor on Awake, so hide the heads through the controller.
            var rearHeads = car.GetComponentsInChildren<TrainBufferController>(true)
                .Where(b => car.transform.InverseTransformPoint(b.transform.position).z < 0)
                .SelectMany(b => new[] { b.bufferModelLeft, b.bufferModelRight });
            rearGear.Roots = bufferRoot.Cast<Transform>().Where(t => t.name == "Buffer_RL" ||
                t.name == "Buffer_RR" || t.name == "HookPlate_R")
                .Concat(new[] { rearVisual.chain, rearVisual.hoses }).Concat(rearHeads).Where(t => t != null).ToArray();
            rearGear.Refresh();
            ShiftRearCoupling(rearVisual);

            FitColliders(lod, cab, windows);
            AddDrawgear(filters.First(f => f.GetComponent<Renderer>()?.sharedMaterial != null)
                .GetComponent<Renderer>().sharedMaterial);
            AddRearFloor(filters.First(f => f.GetComponent<Renderer>()?.sharedMaterial != null)
                .GetComponent<Renderer>().sharedMaterial);
            car.InteriorLoaded += OnInteriorLoaded;
            car.InteriorAboutToBeUnloaded += OnInteriorUnloading;
            car.ExternalInteractableLoaded += OnExternalLoaded;
            car.ExternalInteractableAboutToBeUnloaded += OnExternalUnloading;
            LoadInterior(car.loadedInterior);
            LoadExterior(car.loadedExternalInteractables);
            rearGear.Sweep = ClearDoorways;
            ClearDoorways();
        }

        // Bring the tender up to the frame end. The stock rear coupling datum
        // (-4.57 m) leaves the tender front 0.69 m behind the frame, which now
        // ends at -3.795 m. Shift the coupling, chain, hoses and rear buffer
        // rigs forward together, as the conventional bunker stretch does in
        // the other direction, so the tender face sits about 1 cm behind it.
        internal const float CouplingAdvance = .68f;
        private S060TenderRearGear rearGear;

        private void ShiftRearCoupling(VisualCouplerInit visual)
        {
#if B99_S060_ARTICULATED
            using var zCouplers = S060ZCouplers.Follow(car.rearCoupler, plateMoves: true);
#endif
            var delta = Vector3.forward * CouplingAdvance;
            // Registered first, so it runs last on restore, after the parts are back.
            fixedParts.Then(() => S060ChainReset.Follow(visual));
            var parts = new List<Transform> { visual.transform, visual.chain, visual.hoses };
            var buffers = car.transform.Find("[buffers]");
            if (buffers != null) parts.AddRange(buffers.Cast<Transform>().Where(t => car.transform.InverseTransformPoint(t.position).z < 0));
            foreach (var part in parts.Where(t => t != null).Distinct().Where(t => !parts.Any(o => o != null && o != t && t.IsChildOf(o))))
                fixedParts.Move(part, car.transform.TransformVector(delta));
            var chain = visual.chain != null ? visual.chain.GetComponent<ChainCouplerInteraction>() : null;
            if (chain != null)
            {
                var home = chain.originalLocalPosition;
                chain.originalLocalPosition = chain.transform.localPosition;
                fixedParts.Then(() => { if (chain != null) chain.originalLocalPosition = home; });
            }
            S060ChainReset.Follow(visual);
            var anchor = car.RearCouplerAnchor.localPosition;
            var bounds = car._bounds;
            float inter = car._interCouplerDistance;
            float logic = car.logicCar != null ? car.logicCar.length : inter;
            fixedParts.Then(() =>
            {
                if (car == null) return;
#if B99_S060_ARTICULATED
                using var follow = S060ZCouplers.Follow(car.rearCoupler, plateMoves: true);
#endif
                car.RearCouplerAnchor.localPosition = anchor;
                car._bounds = bounds;
                car._interCouplerDistance = inter;
                if (car.logicCar != null) S060LogicLength.Set(car.logicCar, logic);
                if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();
            });
            car.RearCouplerAnchor.localPosition = anchor + delta;
            car._interCouplerDistance = Vector3.Distance(car.FrontCouplerAnchor.localPosition, car.RearCouplerAnchor.localPosition);
            if (car.logicCar != null) S060LogicLength.Set(car.logicCar, car._interCouplerDistance);
            if (Application.isPlaying) car.UpdateMassRatioWhenBogiesInitialized();

        }

        private void FitColliders(MeshFilter shell, MeshFilter cab, Transform windows)
        {
            var colliderRoot = car.transform.Find("[colliders]");
            // TrainCarColliders moves these three groups onto the car interior
            // when the car is set up, so a live car no longer has them under
            // [colliders].
            var groups = new[] { "[walkable]", "[items]", "[camera dampening]" }
                .Select(name => colliderRoot.Find(name) ?? (car.interior != null ? car.interior.Find(name) : null))
                .Where(root => root != null).ToArray();
            foreach (var collider in new[] { colliderRoot }.Concat(groups)
                .SelectMany(root => root.GetComponentsInChildren<MeshCollider>(true)).Distinct().ToArray())
            {
                var source = collider.sharedMesh;
                if (source == null) continue;
                Mesh copy = null;
                switch (source.name)
                {
                    case "s060_body_player_collider":
                    case "s060_body_item_collider":
                        // B99's player/item meshes are unreadable. Combine the
                        // trimmed native shell with the native cab deck and fittings.
                        copy = source.isReadable
                            ? S060FairlieClearance.TrimBoxes(source, collider.transform, car.transform, BodyCuts, " (tender)")
                            : CombineCollider(collider.transform, "S060 open cab collision", new[] { shell, cab }, car.transform);
                        break;
                    case "s060_body_LOD2":
                        copy = S060FairlieClearance.TrimBoxes(source, collider.transform, car.transform, BodyCuts, " (tender)");
                        break;
                    case "s060_cab_LOD2":
                        copy = CombineCollider(collider.transform, "S060 open cab camera collision", new[] { cab });
                        break;
                    case "s060_windows_collider":
                        copy = source.isReadable
                            ? S060FairlieClearance.TrimBoxes(source, collider.transform, car.transform, RearGlassCut, " (tender)")
                            : WindowCollider(windows, collider.transform);
                        break;
                    case "s060_headlight_glass_R_HI":
                    case "s060_headlight_glass_R_LO":
                        fixedParts.Disable(collider);
                        break;
                }
                if (copy != null) fixedParts.Replace(collider, copy);
            }

            // Walkable, item and camera primitives of the back wall, bunker,
            // rear ladders and doorway pillars, including ladder climbing
            // triggers. Deck-level boxes stay; roof slabs (above Y 3.4) end at
            // the old -3.47 cut, everything else above the deck at -3.24.
            foreach (var root in groups)
            {
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (c is MeshCollider) continue;
                    // The group's parent is in car space, before or after the move.
                    var b = CarBounds(c, root.parent);
                    if (b.max.y <= 1.64f) continue;
                    float limit = b.min.y < 3.4f ? RearOpening : -3.47f;
                    if (b.min.z >= limit) continue;
                    var box = c as BoxCollider;
                    var frame = root.parent.worldToLocalMatrix * c.transform.localToWorldMatrix;
                    var forward = frame.MultiplyVector(Vector3.forward);
                    float scale = forward.magnitude;
                    if (!c.isTrigger && box != null && b.center.z >= limit && Mathf.Abs(forward.z) > .99f * scale)
                    {
                        float local = (b.max.z - limit) / Mathf.Abs(forward.z);
                        float shift = (box.size.z - local) * .5f * Mathf.Sign(forward.z);
                        fixedParts.Shorten(box, box.center + Vector3.forward * shift, new Vector3(box.size.x, box.size.y, local));
                    }
                    else fixedParts.Disable(c);
                }
            }

            var collision = car.carColliders?.collisionRoot;
            if (collision == null) return;
            foreach (var box in collision.GetComponentsInChildren<BoxCollider>(true))
            {
                var frame = car.transform.worldToLocalMatrix * box.transform.localToWorldMatrix;
                var forward = frame.MultiplyVector(Vector3.forward);
                if (Mathf.Abs(forward.z) < .99f) continue;
                var center = frame.MultiplyPoint3x4(box.center);
                if (box.name != "body" && center.z >= -3.34f) continue;
                float halfLength = box.size.z * Mathf.Abs(forward.z) * .5f;
                float hi = center.z + halfLength;
                float lo = center.z - halfLength;
                float limit = box.name == "body" ? -3.795f : center.y > 1.54f ? -3.47f : -3.795f;
                if (hi <= limit) fixedParts.Disable(box);
                else if (lo < limit)
                {
                    float length = hi - limit;
                    fixedParts.Shorten(box, box.center + Vector3.forward * ((limit - lo) / (2f * forward.z)),
                        new Vector3(box.size.x, box.size.y, length / Mathf.Abs(forward.z)));
                }
            }
        }

        private static Bounds CarBounds(Collider c, Transform space)
        {
            Vector3 center, half;
            switch (c)
            {
                case BoxCollider box: center = box.center; half = box.size * .5f; break;
                case SphereCollider sphere: center = sphere.center; half = Vector3.one * sphere.radius; break;
                case CapsuleCollider capsule:
                    center = capsule.center; half = Vector3.one * capsule.radius;
                    half[capsule.direction] = Mathf.Max(capsule.radius, capsule.height * .5f); break;
                default: return new Bounds(space.InverseTransformPoint(c.bounds.center), Vector3.zero);
            }
            var frame = space.worldToLocalMatrix * c.transform.localToWorldMatrix;
            var bounds = new Bounds(frame.MultiplyPoint3x4(center), Vector3.zero);
            for (int i = 0; i < 8; i++)
                bounds.Encapsulate(frame.MultiplyPoint3x4(center + Vector3.Scale(half,
                    new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1))));
            return bounds;
        }

        private static Mesh WindowCollider(Transform windows, Transform target)
        {
            var source = windows.GetComponentsInChildren<MeshFilter>(true)
                .Where(f => f.name.StartsWith("s060_cab_window_") && f.name != "s060_cab_window_RL" &&
                    f.name != "s060_cab_window_RR" && f.sharedMesh != null);
            return CombineCollider(target, "S060 tender front and side window collision", source);
        }

        // With carRoot set, each readable source is trimmed by the body cuts
        // first: the stock LOD2 shell still carries the cab back wall.
        private static Mesh CombineCollider(Transform target, string name, IEnumerable<MeshFilter> filters, Transform carRoot = null)
        {
            var trimmed = new List<Mesh>();
            var source = filters.SelectMany(f =>
            {
                var mesh = f.sharedMesh;
                if (carRoot != null && mesh.isReadable)
                {
                    var cut = S060FairlieClearance.TrimBoxes(mesh, f.transform, carRoot, BodyCuts, " (tender collision)");
                    if (cut != null) { trimmed.Add(cut); mesh = cut; }
                }
                return Enumerable.Range(0, mesh.subMeshCount).Select(section => new CombineInstance
                {
                    mesh = mesh, subMeshIndex = section,
                    transform = target.worldToLocalMatrix * f.transform.localToWorldMatrix
                });
            }).ToArray();
            if (source.Length == 0) throw new InvalidOperationException("Native geometry is missing for " + name + ".");
            var copy = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            copy.CombineMeshes(source);
            foreach (var mesh in trimmed) Destroy(mesh);
            return copy;
        }

        private MeshFilter ReplaceCabLods()
        {
            var root = car.transform.Find("[interior LOD]");
            var targets = root.GetComponentsInChildren<MeshFilter>(true);
            var target = targets.Single(f => f.name == "s060_cab_LOD1");
            var distant = targets.Single(f => f.name == "s060_cab_LOD2");
            var original = target.sharedMesh;
            var donor = car.carLivery.interiorPrefab?.transform.Find("Static/s060_cab")?.GetComponent<MeshFilter>();
            // The stock cab LOD1 is unreadable in B99. The readable donor uses
            // the same cab-local origin and adds the deck for player/item collision.
            var source = original != null && original.isReadable ? original : donor?.sharedMesh;
            if (source == null || !source.isReadable)
                throw new InvalidOperationException("Readable native S060 cab is unavailable.");
            var copy = S060FairlieClearance.TrimBoxes(source, target.transform, car.transform,
                BodyCuts, " (open tender cab LOD)");
            if (copy == null) throw new InvalidOperationException("Native S060 cab LOD could not be opened.");
            fixedParts.Replace(target, copy);
            // At the last interior LOD, the outside shell provides the silhouette.
            fixedParts.Hide(distant.GetComponent<Renderer>());
            return target;
        }

        // The game moves the interior to the car as a separate step, so while it
        // loads the two can be a few millimetres apart. The ceiling clears the
        // cuts by only 4 mm: measured from the car, they opened hairline gaps.
        // The interior prefab shares the car's origin, so cut in its own space.
        private void CutRenderers(Transform root, Transform space, Edits owner)
        {
            if (root == null) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("s060_cab")))
                Cut(f, space, BodyCuts, owner);
        }

        private void Cut(MeshFilter filter, Transform space, Bounds[] cuts, Edits owner)
        {
            var source = filter.sharedMesh;
            if (source == null || !source.isReadable) return;
            var copy = S060FairlieClearance.TrimBoxes(source, filter.transform, space, cuts, " (open tender cab)");
            if (copy != null) owner.Replace(filter, copy);
        }

        private void AddDrawgear(Material material)
        {
            // Low drawbar (James, 2026-12-07): forward under the tender's front
            // plate, with the pin head touching its lowest centre edge, 0.915 m
            // above the rail. The pin sits on the advanced coupling datum; the
            // native joint and hidden hoses carry the connection.
            float pinZ = car.RearCouplerAnchor.localPosition.z - .30f;
            const float pinY = .78f;
            var gear = new S060MeyerBodywork.Builder { Paint = new Vector2(.6868f, .8948f) };
            gear.Box(new Vector3(-.26f, pinY - .11f, pinZ + .20f), new Vector3(.26f, pinY + .11f, -3.55f));
            gear.Box(new Vector3(-.20f, pinY + .11f, -3.80f), new Vector3(.20f, pinY + .27f, -3.55f));
            foreach (float y in new[] { pinY - .075f, pinY + .040f })
            {
                gear.EyeY(pinZ, .125f, .05f, y, y + .035f);
                gear.Box(new Vector3(-.10f, y, pinZ + .08f), new Vector3(.10f, y + .035f, pinZ + .22f));
            }
            gear.CylinderY(new Vector3(0, pinY - .11f, pinZ), .045f, .23f, 24);
            gear.CylinderY(new Vector3(0, pinY + .11f, pinZ), .065f, .025f, 12);
            drawgear = new Mesh { name = "S060 tender locomotive drawgear" };
            drawgear.SetVertices(gear.V);
            drawgear.SetUVs(0, gear.UV);
            drawgear.SetTriangles(gear.T, 0);
            drawgear.RecalculateNormals();
            drawgear.RecalculateTangents();
            drawgearObject = new GameObject("[S060 tender locomotive drawgear]");
            drawgearObject.transform.SetParent(car.transform, false);
            drawgearObject.AddComponent<MeshFilter>().sharedMesh = drawgear;
            drawgearObject.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        // The opened cab left a see-through step behind the deck (James,
        // 2026-12-07): a thick chassis slab with a dropped rear lip closes the
        // floor back to the frame end, and a plate in the cab floor's paint
        // closes the riser between the slab and the deck.
        private void AddRearFloor(Material chassis)
        {
            var deck = car.carLivery.interiorPrefab?.transform.Find("Static/s060_cab")?
                .GetComponent<Renderer>()?.sharedMaterial;
            if (deck == null) throw new InvalidOperationException("Native S060 cab floor material is unavailable.");
            const float half = 1.30f, top = 1.30f, under = 1.06f, rear = -3.795f, front = -3.40f;

            // UVs stay inside the native frame-side strip of the body atlas.
            var slab = new S060MeyerBodywork.Builder
            {
                Map = (p, n) => new Vector2(
                    .792f + .014f * Mathf.Clamp01(Mathf.Abs(n.y) > .5f ? (p.z - rear) / .4f : (p.y - .85f) / .45f),
                    .676f + .115f * Mathf.Clamp01(Mathf.Abs(n.x) > .5f ? (p.z - rear) / 2.6f : (p.x + half) / 2.6f))
            };
            slab.Box(new Vector3(-half, under, rear), new Vector3(half, top, front));
            slab.Box(new Vector3(-half, .85f, rear), new Vector3(half, under, rear + .075f));
            AddPart("[S060 tender rear floor]", slab, chassis);

            // The patch of the cab atlas that the native floor planks use.
            var riser = new S060MeyerBodywork.Builder
            {
                Map = (p, n) => new Vector2(.729f + .004f * (p.x + half) / (2 * half),
                    .280f + .006f * Mathf.Clamp01((p.y - top) / .303f))
            };
            var lo = new Vector3(-half, top, -3.455f);
            var hi = new Vector3(half, 1.603f, -3.425f);
            riser.Box(lo, hi);
            AddPart("[S060 tender floor riser]", riser, deck);
            AddRoofLip(chassis, deck);

            foreach (string name in new[] { "[walkable]", "[items]" })
            {
                var group = car.transform.Find("[colliders]/" + name) ??
                    (car.interior != null ? car.interior.Find(name) : null);
                var native = group?.GetComponentInChildren<Collider>(true);
                if (native == null) continue;
                var go = new GameObject("[S060 tender rear floor collision]") { layer = native.gameObject.layer };
                go.transform.SetParent(group, false);
                go.transform.SetPositionAndRotation(car.transform.position, car.transform.rotation);
                foreach (var b in new[] {
                    Box(-half, half, under, top, rear, front), Box(lo.x, hi.x, lo.y, hi.y, lo.z, hi.z) })
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = b.center;
                    box.size = b.size;
                    box.sharedMaterial = native.sharedMaterial;
                }
                fixedParts.Then(() => { if (go != null) go.SetActive(false); Destroy(go); });
            }
        }

        // Behind the ceiling liner the native roof is a single sheet, so it
        // showed through from below. Close its straight rear edge with an end
        // face in the roof paint, an underside strip in the ceiling paint and
        // blocks over the two hollow eave corners.
        private void AddRoofLip(Material paint, Material ceiling)
        {
            const float rear = -3.472f, front = -3.38f, depth = .036f;
            var end = new S060MeyerBodywork.Builder
            {
                Map = (p, n) => new Vector2(.21f + .057f * p.x, .36f + .057f * (p.y - 3.5f))
            };
            var under = new S060MeyerBodywork.Builder
            {
                Map = (p, n) => new Vector2(.215f + .107f * (front - p.z), .442f - .107f * (Mathf.Abs(p.x) - .39f))
            };
            var xs = Roof.Skip(1).Reverse().Select(p => -p.x).Concat(Roof.Select(p => p.x)).ToArray();
            for (int i = 1; i < xs.Length; i++)
            {
                float a = xs[i - 1], b = xs[i], ya = RoofHeight(a), yb = RoofHeight(b);
                Vector3 A(float y, float z) => new Vector3(a, y, z);
                Vector3 B(float y, float z) => new Vector3(b, y, z);
                end.Quad(A(ya - depth, rear), B(yb - depth, rear), B(yb, rear), A(ya, rear), Vector3.back);
                under.Quad(A(ya - depth, rear), A(ya - depth, front), B(yb - depth, front), B(yb - depth, rear), Vector3.down);
                under.Quad(A(ya - depth, front), A(ya - .003f, front), B(yb - .003f, front), B(yb - depth, front), Vector3.forward);
            }
            foreach (float side in new[] { -1f, 1f })
                end.PrismZ(rear, front, new[]
                {
                    new Vector2(side * 1.222f, 3.356f), new Vector2(side * 1.30f, 3.356f),
                    new Vector2(side * 1.318f, 3.492f), new Vector2(side * 1.222f, 3.567f)
                });
            AddPart("[S060 tender roof lip]", end, paint);
            AddPart("[S060 tender roof underside]", under, ceiling);
        }

        private void AddPart(string name, S060MeyerBodywork.Builder shape, Material material)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(shape.V);
            mesh.SetUVs(0, shape.UV);
            mesh.SetTriangles(shape.T, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            var part = new GameObject(name);
            part.transform.SetParent(car.transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            fixedParts.Then(() =>
            {
                if (part != null) part.SetActive(false);
                Destroy(part);
                Destroy(mesh);
            });
        }

        private void LoadInterior(GameObject value)
        {
            if (value == interior) return;
            UnloadInterior(interior);
            interior = value;
            if (value == null) return;
            CutRenderers(value.transform.Find("Static"), value.transform, cabParts);
            cabParts.Hide(value.transform.Find("Center/CoalDump"));
            // No locomotive handbrake: the tender's handbrake is used.
            cabParts.Hide(value.transform.Find("Back/Handbrake"));
            cabParts.Hide(value.transform.Find("LocoS060_Interior_Labels/Handbrake"));
        }

        private void UnloadInterior(GameObject value)
        {
            if (value != interior) return;
            cabParts.Restore();
            interior = null;
        }

        private readonly S060EventGuard events = new S060EventGuard("tender cab and doorway");
        private void OnInteriorLoaded(GameObject value) => events.Run(LoadInterior, value, "loading the cab interior");
        private void OnInteriorUnloading(GameObject value) => events.Run(UnloadInterior, value, "unloading the cab interior");
        private void OnExternalLoaded(GameObject value) => events.Run(LoadExterior, value, "loading external controls");
        private void OnExternalUnloading(GameObject value) => events.Run(UnloadExterior, value, "unloading external controls");
        private void LoadExterior(GameObject value)
        {
            if (value == exterior) return;
            UnloadExterior(exterior);
            exterior = value;
            if (value == null) return;
            // The cab doors and their collider/walkable boxes go with the
            // rear doorway pillars.
            // The side-tank water hatches, fill points and level indicators
            // stay: the tanks are linked to the tender (S060TenderFuel).
            foreach (string path in new[] { "Interactables/Doors", "Interactables/Coal", "Indicators/I_CoalStorage" })
                exteriorParts.Hide(value.transform.Find(path));
        }

        // Each stock side door has a player box and a walkable box. Hiding the
        // door objects does not reliably remove them in game, so also disable
        // whatever door-shaped collider stands in either doorway, wherever it
        // is parented, and keep it that way.
        private void ClearDoorways()
        {
            if (car == null) return;
            foreach (var (root, space) in new[] { (car.transform, car.transform), (car.interior, car.interior) })
            {
                if (root == null) continue;
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (!c.enabled || c.isTrigger || !(c is BoxCollider)) continue;
                    if (!InDoorway(CarBounds(c, space))) continue;
                    if (doorways.Add(c)) fixedParts.Disable(c);
                    else c.enabled = false;
                }
            }
        }

        // The stock door leaf: X 1.20 to 1.25, Y 1.62 to 2.40, Z -3.39 to -2.81.
        internal static bool InDoorway(Bounds b) =>
            Mathf.Abs(b.center.x) > 1.15f && Mathf.Abs(b.center.x) < 1.28f && b.size.x < .12f &&
            b.min.y > 1.55f && b.max.y < 2.46f && b.size.y > .5f &&
            b.min.z > -3.45f && b.max.z < -2.75f;

        private void UnloadExterior(GameObject value)
        {
            if (value != exterior) return;
            exteriorParts.Restore();
            exterior = null;
        }

        public void Dispose()
        {
            if (car != null)
            {
                car.InteriorLoaded -= OnInteriorLoaded;
                car.InteriorAboutToBeUnloaded -= OnInteriorUnloading;
                car.ExternalInteractableLoaded -= OnExternalLoaded;
                car.ExternalInteractableAboutToBeUnloaded -= OnExternalUnloading;
            }
            UnloadInterior(interior);
            UnloadExterior(exterior);
            if (rearGear != null) { rearGear.Dispose(); rearGear = null; }
            fixedParts.Restore();
            doorways.Clear();
            if (drawgearObject != null) drawgearObject.SetActive(false);
            Destroy(drawgearObject);
            Destroy(drawgear);
        }

        private static Bounds Box(float minX, float maxX, float minY, float maxY, float minZ, float maxZ)
        {
            var box = new Bounds();
            box.SetMinMax(new Vector3(minX, minY, minZ), new Vector3(maxX, maxY, maxZ));
            return box;
        }

        private static void Destroy(Object value)
        {
            if (value == null) return;
            if (Application.isPlaying) Object.Destroy(value);
            else Object.DestroyImmediate(value);
        }

        private sealed class Edits
        {
            private readonly List<Action> restore = new List<Action>();

            internal void Replace(MeshFilter filter, Mesh copy)
            {
                var original = filter.sharedMesh;
                restore.Add(() =>
                {
                    if (filter != null && filter.sharedMesh == copy) filter.sharedMesh = original;
                    Destroy(copy);
                });
                filter.sharedMesh = copy;
            }

            internal void Replace(MeshCollider collider, Mesh copy)
            {
                var original = collider.sharedMesh;
                restore.Add(() =>
                {
                    if (collider != null && collider.sharedMesh == copy) collider.sharedMesh = original;
                    Destroy(copy);
                });
                collider.sharedMesh = copy;
            }

            internal void Hide(Transform part)
            {
                if (part == null) return;
                bool active = part.gameObject.activeSelf;
                restore.Add(() => { if (part != null) part.gameObject.SetActive(active); });
                part.gameObject.SetActive(false);
            }

            internal void Hide(Renderer renderer)
            {
                if (renderer == null) return;
                bool hidden = renderer.forceRenderingOff;
                restore.Add(() => { if (renderer != null) renderer.forceRenderingOff = hidden; });
                renderer.forceRenderingOff = true;
            }

            internal void Move(Transform part, Vector3 worldDelta)
            {
                var home = part.localPosition;
                restore.Add(() => { if (part != null) part.localPosition = home; });
                part.position += worldDelta;
            }

            internal void Then(Action undo) => restore.Add(undo);

            internal void Disable(Collider collider)
            {
                bool enabled = collider.enabled;
                restore.Add(() => { if (collider != null) collider.enabled = enabled; });
                collider.enabled = false;
            }

            internal void Shorten(BoxCollider collider, Vector3 center, Vector3 size)
            {
                var originalCenter = collider.center;
                var originalSize = collider.size;
                restore.Add(() => { if (collider != null) { collider.center = originalCenter; collider.size = originalSize; } });
                collider.center = center;
                collider.size = size;
            }

            internal void Restore()
            {
                for (int i = restore.Count - 1; i >= 0; i--) restore[i]();
                restore.Clear();
            }
        }
    }

    // Keeps the S060's rear coupling gear invisible while it runs with a
    // tender, including hose ropes the game instantiates later. Uses
    // Renderer.enabled, which Dad's Toolbox presentation copies follow.
    internal sealed class S060TenderRearGear : MonoBehaviour, IDisposable
    {
        internal Transform[] Roots = Array.Empty<Transform>();
        internal Action Sweep;
        private readonly Dictionary<Renderer, (bool enabled, bool forced)> hidden = new Dictionary<Renderer, (bool, bool)>();
        private float next;

        internal void Refresh()
        {
            foreach (var root in Roots)
            {
                if (root == null) continue;
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!hidden.ContainsKey(r)) hidden.Add(r, (r.enabled, r.forceRenderingOff));
                    if (r.enabled) r.enabled = false;
                    if (!r.forceRenderingOff) r.forceRenderingOff = true;
                }
            }
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + .25f;
            Refresh();
            Sweep?.Invoke();
        }

        public void Dispose()
        {
            foreach (var pair in hidden)
                if (pair.Key != null) { pair.Key.enabled = pair.Value.enabled; pair.Key.forceRenderingOff = pair.Value.forced; }
            hidden.Clear();
            Roots = Array.Empty<Transform>();
            Sweep = null;
            if (this != null) { if (Application.isPlaying) Destroy(this); else DestroyImmediate(this); }
        }
    }
}
#endif