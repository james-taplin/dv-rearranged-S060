#if B99_S060_FUNCTIONAL
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS060
{
    // Optional power boost (S060Settings.powerBoost), ported from S282
    // PowerBoost (ef68129b, 6d143bb9). Converted arrangements only: the stock
    // 0-6-0 is never boosted. Native DV: the boiler explodes when pressure
    // exceeds safetyValveOpeningPressure x explosionPressureThreshold(health);
    // the firebox burns at most maxCoalCapacity / burnTime kg/s.
    // The boost raises both safety-valve pressures by BoostBar, the coal
    // capacity and regulator/valve steam flow by Scale, and halves the
    // explosion curve's climb with health (S282: explodes at working pressure
    // below about 40% health instead of 20%). Low-water explosions are
    // unchanged. Only the simulation authority (offline or host) boosts, so
    // the host's setting decides in multiplayer.
    //
    // It is always switched off before an arrangement change and re-applied
    // after, so its captured originals are the arrangement's own values
    // (XV HTV edits the boiler definition) and never stack.
    internal sealed class S060PowerBoost : MonoBehaviour
    {
        internal const float BoostBar = (float)S060PowerBoostLimits.BoostBar, Scale = (float)S060PowerBoostLimits.MaximumScale;
        private static readonly FieldInfo BoilerOpen = Field(typeof(Boiler), "safetyValveOpeningPressure"),
            BoilerClose = Field(typeof(Boiler), "safetyValveClosingPressure"), BoilerCurve = Field(typeof(Boiler), "explosionPressureThreshold"),
            Capacity = Field(typeof(Firebox), "maxCoalCapacity"), Rate = Field(typeof(Firebox), "maxCombustionRate"),
            Heat = Field(typeof(Firebox), "maxHeatOutput"), Coal = Field(typeof(Firebox), "coalMass"),
            BurnTime = Field(typeof(Firebox), "burnTime"), Efficiency = Field(typeof(Firebox), "efficiencyAtMaxCombustion"),
            CapacityReadOut = Field(typeof(Firebox), "coalCapacityReadOut"),
            EngineFlow = Field(typeof(ReciprocatingSteamEngine), "throttleMaxFlow");
        private const float CoalHeatContent = 3.2e7f; // Firebox.COAL_HEAT_CONTENT

        private SimulationFlow simFlow;
        private Boiler boiler;
        private Firebox firebox;
        private BoilerDefinition boilerDefinition;
        private FireboxDefinition fireboxDefinition;
        private float open, close, capacity, rate, heat;
        private AnimationCurve curve;
        private readonly List<(ReciprocatingSteamEngine engine, float flow)> engines = new List<(ReciprocatingSteamEngine, float)>();
#if B99_S060_ARTICULATED
        private readonly List<MeyerCompoundCycle> cycles = new List<MeyerCompoundCycle>();
#endif
        internal bool Active { get; private set; }

        private static FieldInfo Field(Type type, string name) =>
            AccessTools.Field(type, name) ?? throw new MissingFieldException(type.Name, name);

        internal static bool Wanted(TrainCar car)
        {
            var current = S060Conversion.Current(car);
            return Main.Options != null && Main.Options.powerBoost && S060MultiplayerSync.IsSimulationAuthority &&
                current != null && !current.CleanupPending;
        }

        // Before an arrangement change or pooling: a failure refuses the change.
        internal static void Off(TrainCar car)
        {
            var owner = car == null ? null : car.GetComponent<S060PowerBoost>();
            if (owner == null || !owner.Active) return;
            owner.Restore();
            Main.Logger.Log(car.ID + ": power boost off; native boiler, firebox and steam flow restored.");
        }

        // After an arrangement change or a settings change. Never throws: the
        // arrangement stays valid unboosted.
        internal static void Refresh(TrainCar car)
        {
            if (car == null) return;
            try
            {
                bool wanted = Wanted(car);
                var owner = car.GetComponent<S060PowerBoost>();
                if (!wanted) { Off(car); return; }
                owner = owner ?? car.gameObject.AddComponent<S060PowerBoost>();
                if (owner.Active) return;
                owner.Bind(car);
                try { owner.Boost(); }
                catch { owner.Restore(); throw; }
                Main.Logger.Log($"{car.ID}: power boost on: safety valve {owner.open:F1} to {owner.open + BoostBar:F1} bar, firebox {owner.capacity * Scale:F0} kg, " +
                    $"steam flow x{Scale} on {owner.engines.Count} engine(s), explosion margin halved.");
            }
            catch (Exception ex) { Main.Logger.LogException(car.ID + ": power boost not applied; the arrangement runs unboosted", ex); }
        }

        internal static void RefreshAll()
        {
            foreach (var car in S060Conversion.ConvertedCars()) Refresh(car);
        }

        private void Bind(TrainCar car)
        {
            var flow = car.SimController?.simFlow;
            var liveBoiler = flow?.OrderedSimComps.OfType<Boiler>().SingleOrDefault();
            var liveFirebox = flow?.OrderedSimComps.OfType<Firebox>().SingleOrDefault();
            if (liveBoiler == null || liveFirebox == null) throw new InvalidOperationException("The native S060 boiler and firebox must be initialized first.");
            var order = car.SimController.connectionsDefinition.executionOrder;
            var bd = order.OfType<BoilerDefinition>().Single();
            var fd = order.OfType<FireboxDefinition>().Single();
            // Never edit a prefab or shared definition through its reference.
            if (!bd.transform.IsChildOf(car.transform) || !fd.transform.IsChildOf(car.transform))
                throw new InvalidOperationException("Boiler or firebox definition is not owned by this locomotive instance.");
            simFlow = flow; boiler = liveBoiler; firebox = liveFirebox; boilerDefinition = bd; fireboxDefinition = fd;
            open = (float)BoilerOpen.GetValue(liveBoiler); close = (float)BoilerClose.GetValue(liveBoiler);
            curve = (AnimationCurve)BoilerCurve.GetValue(liveBoiler);
            capacity = (float)Capacity.GetValue(liveFirebox); rate = (float)Rate.GetValue(liveFirebox); heat = (float)Heat.GetValue(liveFirebox);
            if (!(open > close) || curve == null || curve.length == 0 || !(capacity > 0f) || fd.maxCoalCapacity != capacity)
                throw new InvalidOperationException("Native boiler or firebox values are invalid or differ from their definitions.");
            engines.Clear();
            foreach (var engine in flow.OrderedSimComps.OfType<ReciprocatingSteamEngine>()) AddEngine(engine);
#if B99_S060_ARTICULATED
            cycles.Clear();
            foreach (var slot in flow.OrderedSimComps.OfType<S060EngineSlot>())
            {
                foreach (var engine in slot.Engines) if (engine != null) AddEngine(engine);
                foreach (var owner in new[] { slot.Bank.Compound, slot.Bank.XvCompound })
                    if (owner?.Cycle != null && !cycles.Contains(owner.Cycle)) cycles.Add(owner.Cycle);
            }
#endif
            if (engines.Count == 0) throw new InvalidOperationException("No native steam engine found.");
        }

        private void AddEngine(ReciprocatingSteamEngine engine)
        {
            if (engines.Any(e => ReferenceEquals(e.engine, engine))) return;
            float flow = (float)EngineFlow.GetValue(engine);
            if (!(flow > 0f) || float.IsInfinity(flow)) throw new InvalidOperationException("Invalid native steam flow on " + engine.id + ".");
            engines.Add((engine, flow));
        }

        // Halve the rise of the explosion factor with body health, keeping its 0% value.
        internal static AnimationCurve HalvedMargin(AnimationCurve native)
        {
            float start = native.Evaluate(0f);
            return new AnimationCurve(native.keys.Select(k => new Keyframe(k.time, start + (k.value - start) * .5f,
                k.inTangent * .5f, k.outTangent * .5f, k.inWeight, k.outWeight) { weightedMode = k.weightedMode }).ToArray())
                { preWrapMode = native.preWrapMode, postWrapMode = native.postWrapMode };
        }

        private void Boost()
        {
            Active = true; // Restore() must undo a partial boost
            WriteBoiler(open + BoostBar, close + BoostBar, HalvedMargin(curve));
            float cap = capacity * Scale;
            float maxRate = cap / (float)BurnTime.GetValue(firebox);
            WriteFirebox(cap, maxRate, maxRate * CoalHeatContent * (float)Efficiency.GetValue(firebox));
            WriteFlow(Scale);
        }

        private void Restore()
        {
            if (boiler == null) { Active = false; return; }
            var errors = new List<Exception>();
            void Attempt(Action action) { try { action(); } catch (Exception ex) { errors.Add(ex); } }
            Attempt(() => WriteBoiler(open, close, curve));
            Attempt(() =>
            {
                WriteFirebox(capacity, rate, heat);
                // Coal above the native grate capacity is spilled, never kept as extra heat.
                if ((float)Coal.GetValue(firebox) > capacity) Coal.SetValue(firebox, capacity);
            });
            Attempt(() => WriteFlow(1f));
            if (errors.Count != 0) throw new AggregateException("Power boost restoration is incomplete.", errors);
            Active = false;
        }

        private void WriteBoiler(float opening, float closing, AnimationCurve threshold)
        {
            boilerDefinition.safetyValveOpeningPressure = opening; boilerDefinition.safetyValveClosingPressure = closing;
            boilerDefinition.explosionPressureThreshold = threshold;
            BoilerOpen.SetValue(boiler, opening); BoilerClose.SetValue(boiler, closing); BoilerCurve.SetValue(boiler, threshold);
        }

        private void WriteFirebox(float cap, float maxRate, float maxHeat)
        {
            fireboxDefinition.maxCoalCapacity = cap;
            Capacity.SetValue(firebox, cap); Rate.SetValue(firebox, maxRate); Heat.SetValue(firebox, maxHeat);
            ((Port)CapacityReadOut.GetValue(firebox)).Value = cap;
        }

        // The regulator and valves pass more steam, so the gain holds at speed
        // (S282 6d143bb9). Every engine in the flow follows, including the
        // dormant modes, so a later mode change stays boosted.
        private void WriteFlow(float scale)
        {
            foreach (var (engine, flow) in engines)
            {
                EngineFlow.SetValue(engine, flow * scale);
                if (engine.maxFlowReadOut != null) engine.maxFlowReadOut.Value = flow * scale;
            }
#if B99_S060_ARTICULATED
            // The compound cycle copies its flows when built; it has its own scale.
            foreach (var cycle in cycles) cycle.IntakeScale = scale;
#endif
            // DV caches the maximum blast flow; re-read it (as Select does).
            var exhaust = simFlow?.OrderedSimComps.OfType<SteamExhaust>().SingleOrDefault();
            exhaust?.InitializationAfterConnecting();
        }
    }
}
#endif
