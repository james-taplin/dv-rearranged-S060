#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Simulation.Controllers;
using LocoSim.Implementations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Placeholder: the rear boiler is decorative and unsimulated, so its smoke
    // steam jets are copies that repeat whatever the front emitters do. There is
    // no jet at its dynamo (James, 1 Jan 2027). Its funnel carries the rear (LP)
    // engine's exhaust: the white steam plume of the S282 Erie Triplex tender,
    // pulsed by the native smoke reader on that engine's own chuffs.
    internal sealed class S060FairlieRearSteam : MonoBehaviour
    {
        internal static readonly string[] Emitters = { "SteamSafetyRelease", "Whistle", "Blowdown" };
        private readonly List<(ParticleSystem source, ParticleSystem copy)> pairs = new List<(ParticleSystem, ParticleSystem)>();

        internal SteamSmokeParticlePortReader Exhaust { get; private set; }

        internal static GameObject Create(Transform car, SimulationFlow flow)
        {
            var particles = car.Find("LocoS060_Particles") ?? throw new InvalidOperationException("Native S060 particle root missing.");
            var root = new GameObject("[Fairlie rear boiler steam]");
            try
            {
                // Inactive until the copied port readers are gone, so none of
                // them ever wakes, registers or subscribes to the simulation.
                root.SetActive(false);
                root.transform.SetParent(particles, false);
                var owner = root.AddComponent<S060FairlieRearSteam>();
                foreach (string name in Emitters)
                {
                    var source = particles.Find(name) ?? throw new InvalidOperationException("Native S060 emitter missing: " + name);
                    var copy = Object.Instantiate(source.gameObject, root.transform).transform;
                    copy.name = name + " rear";
                    // Keep the game's floating-origin helper on each system.
                    foreach (var behaviour in copy.GetComponentsInChildren<MonoBehaviour>(true))
                        if (behaviour != null && behaviour.GetType().Name != "WorldMoverParticleSimulationSpace") Object.DestroyImmediate(behaviour);
                    copy.position = car.TransformPoint(S060FairliePlan.RearPoint(car.InverseTransformPoint(source.position)));
                    copy.rotation = car.rotation * S060FairliePlan.Facing(true) * Quaternion.Inverse(car.rotation) * source.rotation;
                    var from = source.GetComponentsInChildren<ParticleSystem>(true);
                    var to = copy.GetComponentsInChildren<ParticleSystem>(true);
                    if (from.Length == 0 || from.Length != to.Length) throw new InvalidOperationException("Fairlie rear emitter did not copy: " + name);
                    for (int i = 0; i < from.Length; i++)
                    {
                        var main = to[i].main; main.playOnAwake = false;
                        owner.pairs.Add((from[i], to[i]));
                    }
                }
                var native = particles.Find("SteamSmoke")?.GetComponent<SteamSmokeParticlePortReader>() ?? throw new InvalidOperationException("Native S060 smoke reader missing.");
                var authored = car.GetComponent<TrainCar>()?.carLivery?.prefab?.transform.Find("LocoS060_Particles");
                var funnel = S060FairliePlan.RearPoint(car.InverseTransformPoint(native.transform.position));
                var exhaust = BuildExhaust(root.transform, authored, native);
                exhaust.transform.position = car.TransformPoint(funnel);
                root.SetActive(true);
                // Init captures the authored plume, so it runs on live objects.
                foreach (var id in new[] { exhaust.fireOnPortId, exhaust.chuffEventPortId, exhaust.exhaustPressurePortId })
                    if (flow == null || !flow.TryGetPort(id, out _)) throw new InvalidOperationException("Fairlie rear exhaust port missing: " + id);
                exhaust.Init(flow); owner.Exhaust = exhaust;
                return root;
            }
            catch { Object.DestroyImmediate(root); throw; }
        }

        // Port of AddTenderExhaust in Rearranged S282 (ArticulatedEffects.cs).
        internal static SteamSmokeParticlePortReader BuildExhaust(Transform parent, Transform authored, SteamSmokeParticlePortReader native)
        {
            // The live safety valve may already be modulated: copy the prefab's.
            var steam = authored?.Find("SteamSafetyRelease/SteamExhaust") ?? throw new InvalidOperationException("Native white steam template missing.");
            var root = new GameObject("Fairlie rear LP exhaust"); root.transform.SetParent(parent, false);
            var plume = Object.Instantiate(steam.gameObject, root.transform); plume.name = "white exhaust steam";
            plume.transform.localPosition = Vector3.zero;
            // The authored safety-valve steam is aimed along local +Z.
            plume.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); plume.transform.localScale = Vector3.one;
            foreach (var ps in plume.GetComponentsInChildren<ParticleSystem>(true))
            {
                ps.gameObject.SetActive(true);
                ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                var main = ps.main; main.playOnAwake = false; main.simulationSpace = ParticleSystemSimulationSpace.World;
                if (ps.name != "GasWave") continue;
                // The only two settings in which the S282's plume differs.
                var inherit = ps.inheritVelocity; inherit.curveMultiplier = 1f / 3;
                var size = ps.sizeOverLifetime; var curve = size.size;
                var keys = curve.curveMax.keys;
                keys[0].value = .18182f; keys[1].inTangent = keys[1].outTangent = 1.55909f;
                size.size = new ParticleSystem.MinMaxCurve(curve.curveMultiplier, new AnimationCurve(keys));
            }
            plume.SetActive(true);
            var empty = new GameObject("no embers"); empty.transform.SetParent(root.transform, false);
            var reader = root.AddComponent<SteamSmokeParticlePortReader>();
            // No fire of its own: the normally-zero broken-boiler state keeps the
            // reader's idle fire plume off.
            reader.fireOnPortId = reader.isBoilerBrokenPortId = native.isBoilerBrokenPortId;
            reader.chuffEventPortId = S060EngineMapping.LowPressureId + ".CHUFF_EVENT";
            reader.exhaustPressurePortId = S060EngineMapping.LowPressureId + ".EXHAUST_PRESSURE";
            reader.smokeParticlesParent = plume; reader.emberParticlesParent = empty;
            reader.smokeStartSpeedMultiplier = native.smokeStartSpeedMultiplier; reader.smokeEmissionRateMultiplier = native.smokeEmissionRateMultiplier;
            reader.smokeMaxParticlesMultiplier = native.smokeMaxParticlesMultiplier; reader.emberStartSpeedMultiplier = native.emberStartSpeedMultiplier;
            reader.emberEmissionRateMultiplier = native.emberEmissionRateMultiplier; reader.emberMaxParticlesMultiplier = native.emberMaxParticlesMultiplier;
            return reader;
        }

        internal void Release()
        {
            var exhaust = Exhaust; Exhaust = null;
            if (!ReferenceEquals(exhaust, null)) exhaust.Deinit();
        }
        private void OnDestroy() => Release();

        private void LateUpdate()
        {
            foreach (var (source, copy) in pairs)
            {
                if (source == null || copy == null) continue;
                // The native readers also switch idle systems off entirely.
                bool active = source.gameObject.activeInHierarchy;
                if (copy.gameObject.activeSelf != active) copy.gameObject.SetActive(active);
                if (!active) continue;
                var from = source.main; var to = copy.main;
                to.startSpeed = from.startSpeed; to.startSize = from.startSize; to.startLifetime = from.startLifetime;
                to.startColor = from.startColor; to.maxParticles = from.maxParticles;
                var emitted = source.emission; var emission = copy.emission;
                emission.enabled = emitted.enabled; emission.rateOverTime = emitted.rateOverTime;
                if (source.isEmitting) { if (!copy.isEmitting) copy.Play(false); }
                else if (copy.isEmitting) copy.Stop(false);
            }
        }
    }
}
#endif
