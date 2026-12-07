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
        internal const string ShortTenderLivery = "RearrangedS282_ShortenedTender";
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
            body = new S060TenderBody(Parts.Car);
            body.Apply(Parts.Body);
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

        // Spawn the shortened tender behind a freshly converted locomotive and
        // couple it (air hose and cocks included). Saved consists restore
        // their own tender, and remote clients receive the host's car.
        internal static void AttachTender(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote || car.rearCoupler == null || car.rearCoupler.IsCoupled()) return;
            if (Globals.G?.Types == null || !Globals.G.Types.TryGetLivery(ShortTenderLivery, out var livery) || livery?.prefab == null)
            {
                Main.Logger.Log("S060 tender: " + ShortTenderLivery + " is not installed, so no tender was spawned.");
                return;
            }
            var track = car.RearBogie != null ? car.RearBogie.track : null;
            if (track == null) { Main.Logger.Log("S060 tender: " + car.ID + " has no rear track; no tender was spawned."); return; }
            var forward = car.transform.forward;
            var tender = CarSpawner.Instance.SpawnCar(livery.prefab, track,
                car.rearCoupler.transform.position - forward * 3.3f, forward, playerSpawnedCar: true);
            if (tender == null) { Main.Logger.Log("S060 tender: the spawner refused the tender."); return; }
            // Bring the tender's front coupler to the locomotive's rear coupler.
            var gap = car.rearCoupler.transform.position - tender.frontCoupler.transform.position;
            tender.SetTrack(track, tender.transform.position + tender.transform.forward * tender.Bounds.center.z +
                forward * Vector3.Dot(gap, forward), forward);
            UnityEngine.Physics.SyncTransforms();
            car.rearCoupler.TryCouple(playAudio: false, viaChainInteraction: false, 2.5f);
            Main.Logger.Log("S060 tender: spawned " + tender.ID + " behind " + car.ID +
                (car.rearCoupler.coupledTo == tender.frontCoupler ? " and coupled it." : "; the native auto-coupler will attach it."));
        }

        // Leaving the arrangement: uncouple the shortened tender and remove it
        // when nothing else is coupled behind it. Any other rear coupling must
        // still be cleared by the player.
        internal static void DetachTender(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return;
            var other = car.rearCoupler?.coupledTo;
            var tender = other?.train;
            if (tender == null || !other.isFrontCoupler || tender.carLivery?.id != ShortTenderLivery) { RequireRearFree(car); return; }
            var auto = car.GetComponent<SteamTenderAutoCoupleMechanism>();
            if (auto != null) Object.Destroy(auto);
            car.rearCoupler.Uncouple(playAudio: false);
            if (tender.rearCoupler != null && !tender.rearCoupler.IsCoupled())
            {
                CarSpawner.Instance.DeleteCar(tender);
                Main.Logger.Log("S060 tender: removed " + tender.ID + " with the arrangement.");
            }
            else Main.Logger.Log("S060 tender: uncoupled " + tender.ID + "; it stays because cars are coupled behind it.");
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
        private static readonly Bounds[] BodyCuts =
        {
            // The rear grab handles stop at Z -3.466. End the cladding
            // just behind them and keep the centre clear below the roof.
            Box(-2f, 2f, 1.22f, 4.4f, -5f, -3.47f),
            Box(-1.21f, 1.21f, 1.625f, 3.52f, -3.48f, -3.32f),
            Box(-.98f, .98f, 3.52f, 3.795f, -3.48f, -3.32f),
            Box(-2f, 2f, -.5f, 1.39f, -5f, -3.795f),
            // Open the whole rear bay up to the doorframe tops (James,
            // 2026-12-07): the rear doorway pillars and the cab-back ladder,
            // shelf lip and roof-corner gussets, whose front faces reach
            // Z -3.25. The door lintels above Y 3.28 and the roof stay.
            Box(-2f, 2f, 1.625f, 3.28f, -3.56f, -3.24f),
            Box(-1f, 1f, 3.28f, 3.74f, -3.56f, -3.24f),
            Box(-1.21f, 1.21f, 3.28f, 3.6f, -3.56f, -3.24f)
        };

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

        internal S060TenderBody(TrainCar car) { this.car = car; }

        internal void Apply(Transform body)
        {
            var shell = body.Find("Static");
            var lod = shell.GetComponentsInChildren<MeshFilter>(true).Single(f => f.name == "s060_body_LOD2");
            var filters = shell.GetComponentsInChildren<MeshFilter>(true);
            var shells = shell.Find("body");
            foreach (var f in filters.Where(f => f.transform.IsChildOf(shells) || f.name == "s060_buffer_stems"))
                Cut(f, BodyCuts, fixedParts);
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
            foreach (var child in bufferRoot.Cast<Transform>().Where(t => t.name == "Buffer_RL" ||
                t.name == "Buffer_RR" || t.name == "HookPlate_R"))
                foreach (var r in child.GetComponentsInChildren<Renderer>(true)) fixedParts.Hide(r);
            var rearChain = car.rearCoupler.visualCoupler?.chain;
            if (rearChain == null) throw new InvalidOperationException("Native S060 rear chain is unavailable.");
            foreach (var r in rearChain.GetComponentsInChildren<Renderer>(true)) fixedParts.Hide(r);

            FitColliders(lod, cab, windows);
            AddDrawgear(filters.First(f => f.GetComponent<Renderer>()?.sharedMaterial != null)
                .GetComponent<Renderer>().sharedMaterial);
            car.InteriorLoaded += LoadInterior;
            car.InteriorAboutToBeUnloaded += UnloadInterior;
            car.ExternalInteractableLoaded += LoadExterior;
            car.ExternalInteractableAboutToBeUnloaded += UnloadExterior;
            LoadInterior(car.loadedInterior);
            LoadExterior(car.loadedExternalInteractables);
        }

        private void FitColliders(MeshFilter shell, MeshFilter cab, Transform windows)
        {
            var colliderRoot = car.transform.Find("[colliders]");
            foreach (var collider in colliderRoot.GetComponentsInChildren<MeshCollider>(true))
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
            foreach (var group in new[] { "[walkable]", "[items]", "[camera dampening]" })
            {
                var root = colliderRoot.Find(group);
                if (root == null) continue;
                foreach (var c in root.GetComponentsInChildren<Collider>(true))
                {
                    if (c is MeshCollider) continue;
                    var b = CarBounds(c);
                    if (b.max.y <= 1.64f) continue;
                    float limit = b.min.y < 3.4f ? RearOpening : -3.47f;
                    if (b.min.z >= limit) continue;
                    var box = c as BoxCollider;
                    var frame = car.transform.worldToLocalMatrix * c.transform.localToWorldMatrix;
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

        private Bounds CarBounds(Collider c)
        {
            Vector3 center, half;
            switch (c)
            {
                case BoxCollider box: center = box.center; half = box.size * .5f; break;
                case SphereCollider sphere: center = sphere.center; half = Vector3.one * sphere.radius; break;
                case CapsuleCollider capsule:
                    center = capsule.center; half = Vector3.one * capsule.radius;
                    half[capsule.direction] = Mathf.Max(capsule.radius, capsule.height * .5f); break;
                default: return new Bounds(car.transform.InverseTransformPoint(c.bounds.center), Vector3.zero);
            }
            var frame = car.transform.worldToLocalMatrix * c.transform.localToWorldMatrix;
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

        private void CutRenderers(Transform root, Edits owner)
        {
            if (root == null) return;
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.StartsWith("s060_cab")))
                Cut(f, BodyCuts, owner);
        }

        private void Cut(MeshFilter filter, Bounds[] cuts, Edits owner)
        {
            var source = filter.sharedMesh;
            if (source == null || !source.isReadable) return;
            var copy = S060FairlieClearance.TrimBoxes(source, filter.transform, car.transform, cuts, " (open tender cab)");
            if (copy != null) owner.Replace(filter, copy);
        }

        private void AddDrawgear(Material material)
        {
            // The pin sits at the rear native coupling-joint datum. The stock
            // joint and brake hose carry the connection to the separate tender.
            float pinZ = car.RearCouplerAnchor.localPosition.z + .10f;
            const float pinY = 1.05f;
            var gear = new S060MeyerBodywork.Builder { Paint = new Vector2(.6868f, .8948f) };
            gear.Box(new Vector3(-.29f, .93f, pinZ + .22f), new Vector3(.29f, 1.19f, -3.64f));
            foreach (float y in new[] { pinY - .090f, pinY + .045f })
            {
                gear.EyeY(pinZ, .145f, .055f, y, y + .035f);
                gear.Box(new Vector3(-.11f, y, pinZ + .09f), new Vector3(.11f, y + .035f, pinZ + .31f));
            }
            gear.CylinderY(new Vector3(0, pinY - .13f, pinZ), .050f, .265f, 24);
            gear.CylinderY(new Vector3(0, pinY + .13f, pinZ), .075f, .030f, 12);
            gear.Box(new Vector3(-.085f, pinY - .13f, pinZ - .014f), new Vector3(.085f, pinY - .115f, pinZ + .014f));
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

        private void LoadInterior(GameObject value)
        {
            if (value == interior) return;
            UnloadInterior(interior);
            interior = value;
            if (value == null) return;
            CutRenderers(value.transform.Find("Static"), cabParts);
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

        private void LoadExterior(GameObject value)
        {
            if (value == exterior) return;
            UnloadExterior(exterior);
            exterior = value;
            if (value == null) return;
            // The cab doors and their collider/walkable boxes go with the
            // rear doorway pillars.
            foreach (string path in new[] { "Interactables/Doors", "Interactables/Coal", "Interactables/WaterHatchL",
                "Interactables/WaterHatchR", "Indicators/I_CoalStorage", "Indicators/I_WaterStorageL",
                "Indicators/I_WaterStorageR" })
                exteriorParts.Hide(value.transform.Find(path));
        }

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
                car.InteriorLoaded -= LoadInterior;
                car.InteriorAboutToBeUnloaded -= UnloadInterior;
                car.ExternalInteractableLoaded -= LoadExterior;
                car.ExternalInteractableAboutToBeUnloaded -= UnloadExterior;
            }
            UnloadInterior(interior);
            UnloadExterior(exterior);
            fixedParts.Restore();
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
}
#endif
