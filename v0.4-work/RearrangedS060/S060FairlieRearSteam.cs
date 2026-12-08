#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Placeholder: the rear boiler is decorative and unsimulated, so its smoke
    // and steam jets are copies that repeat whatever the front emitters do.
    internal sealed class S060FairlieRearSteam : MonoBehaviour
    {
        internal static readonly string[] Emitters = { "SteamSmoke", "SteamSafetyRelease", "Whistle", "DynamoSteam", "Blowdown" };
        private readonly List<(ParticleSystem source, ParticleSystem copy)> pairs = new List<(ParticleSystem, ParticleSystem)>();

        internal static GameObject Create(Transform car)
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
                root.SetActive(true);
                return root;
            }
            catch { Object.DestroyImmediate(root); throw; }
        }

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
