#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using DV.Simulation.Ports;
using LocoSim.Implementations;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // James, 1 Jan 2027: the rear whistle sounds too, under the main one: the
    // native chime a major third higher and slightly quieter, on the same cord.
    // The game's own layered-audio reader plays it; the main whistle is untouched.
    internal sealed class S060FairlieWhistle : IDisposable
    {
        internal const float MajorThird = 5f / 4, Level = .7f;
        internal const string EmitterPath = "[sim] Engine/Whistle/Whistle_Layered", CopyName = "[S060 Fairlie rear whistle]";
        private static readonly ConditionalWeakTable<TrainCar, S060FairlieWhistle> Owners = new ConditionalWeakTable<TrainCar, S060FairlieWhistle>();
        private readonly TrainCar car;
        private readonly SimulationFlow flow;
        private readonly List<LayeredAudioPortReader> copies = new List<LayeredAudioPortReader>();

        internal S060FairlieWhistle(TrainCar car, SimulationFlow flow)
        {
            this.car = car; this.flow = flow;
            Owners.Add(car, this);
            if (car.interior != null)
                foreach (var audio in car.interior.GetComponentsInChildren<TrainAudio>(true)) Guard(() => Add(audio.transform));
        }
        // Native audio is pooled and streams in and out separately from the car.
        internal static void AudioReady(TrainAudio audio, TrainCar car)
        { if (car != null && Owners.TryGetValue(car, out var owner)) Guard(() => owner.Add(audio.transform)); }
        internal static void AudioReturning(TrainAudio audio, TrainCar car)
        { if (car != null && Owners.TryGetValue(car, out var owner)) Guard(() => owner.Remove(audio.transform)); }
        // A missing second note must never cost the loco its native sound.
        private static void Guard(Action action)
        {
            try { action(); }
            catch (Exception ex) { if (Main.Logger != null) Main.Logger.LogException("Fairlie rear whistle", ex); else Debug.LogException(ex); }
        }
        private void Add(Transform audio)
        {
            var main = audio.Find(EmitterPath);
            if (main == null || copies.Any(c => c != null && c.transform.IsChildOf(audio))) return; // other audio modules
            var prefab = car.carLivery?.parentType?.audioPrefab;
            var template = prefab == null ? null : prefab.transform.Find(EmitterPath);
            if (template == null) throw new InvalidOperationException("Authored S060 whistle sound missing.");
            // Copy the prefab, never the live source, whose pitch and volume move.
            // It stays asleep until tuned: native code stores its pitch on waking.
            var holder = new GameObject(CopyName); holder.SetActive(false); holder.transform.SetParent(main.parent, false);
            try
            {
                var copy = Object.Instantiate(template.gameObject, holder.transform);
                copy.transform.localPosition = S060FairliePlan.RearPoint(template.parent.localPosition + template.localPosition) - template.parent.localPosition;
                copy.transform.localRotation = template.localRotation;
                Tune(copy.GetComponent<LayeredAudio>());
                var reader = copy.GetComponent<LayeredAudioPortReader>() ?? throw new InvalidOperationException("Native whistle reader missing.");
                if (!flow.TryGetPort(reader.portId, out _)) throw new InvalidOperationException("Native whistle port missing: " + reader.portId);
                holder.SetActive(true);
                copies.Add(reader); reader.Init(car, flow);
            }
            catch { copies.RemoveAll(c => c == null || c.transform.IsChildOf(holder.transform)); Destroy(holder); throw; }
        }
        internal static void Tune(LayeredAudio sound)
        {
            // The steam hiss carries no note; the main whistle already has it.
            foreach (var hiss in sound.layers.Where(Hiss)) { hiss.source.Stop(); hiss.source.enabled = false; }
            sound.layers = sound.layers.Where(l => !Hiss(l)).ToArray();
            if (sound.layers.Length == 0) throw new InvalidOperationException("Native whistle has no chime.");
            foreach (var layer in sound.layers)
            {
                layer.source.pitch *= MajorThird;
                var keys = layer.volumeCurve.keys;
                for (int i = 0; i < keys.Length; i++) { keys[i].value *= Level; keys[i].inTangent *= Level; keys[i].outTangent *= Level; }
                layer.volumeCurve = new AnimationCurve(keys) { preWrapMode = layer.volumeCurve.preWrapMode, postWrapMode = layer.volumeCurve.postWrapMode };
            }
        }
        private static bool Hiss(LayeredAudio.Layer layer) => layer.source.name.EndsWith("_steam", StringComparison.Ordinal);
        private void Remove(Transform audio)
        {
            foreach (var copy in copies.Where(c => c == null || audio == null || c.transform.IsChildOf(audio)).ToArray())
            {
                copies.Remove(copy);
                if (copy == null) continue;
                copy.Deinit(); copy.GetComponent<LayeredAudio>().Stop(); Destroy(copy.transform.parent.gameObject);
            }
        }
        private static void Destroy(GameObject holder)
        { holder.SetActive(false); if (Application.isPlaying) Object.Destroy(holder); else Object.DestroyImmediate(holder); }
        public void Dispose() { Owners.Remove(car); Remove(null); }
    }
}
#endif
