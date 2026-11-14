#if B99_S060_ARTICULATED
using System;
using LocoSim.Definitions;
using LocoSim.Implementations;
using Newtonsoft.Json.Linq;
namespace RearrangedS060
{
    // Two crank revolutions repeat the complete 2:1 wheel/engine phase.
    // Native engine owns consumption, chuffs, cylinder water, lubrication and damage.
    internal sealed class S060DryopeEngine : ReciprocatingSteamEngine
    {
        internal double GearTurns { get; private set; }
        internal S060DryopeEngine(ReciprocatingSteamEngineDefinition definition) : base(definition) { }
        internal static double Wrap(double turns) => turns - Math.Floor(turns / 2) * 2;
        public override void Tick(float delta)
        {
            float previous = crankRotation;
            base.Tick(delta);
            double advanced = previous + crankRpm.Value / 60.0 * delta;
            GearTurns = Wrap(Math.Floor(GearTurns) + Math.Floor(advanced) + crankRotation);
        }
        internal void SynchronizePhase() => GearTurns = Wrap(Math.Floor(GearTurns) + crankRotationReadOut.Value);
        internal JObject SaveGeared() { var data = S060EngineState.Save(this); data["gearTurns"] = GearTurns; return data; }
        internal void LoadGeared(JObject data)
        {
            double turns = (double?)data["gearTurns"] ?? throw new InvalidOperationException("Missing Dryope gear phase.");
            if (double.IsNaN(turns) || double.IsInfinity(turns) || turns < 0 || turns >= 2) throw new InvalidOperationException("Invalid Dryope gear phase.");
            S060EngineState.Load(this, data);
            if (Math.Abs(turns - Math.Floor(turns) - crankRotation) > .00001) throw new InvalidOperationException("Dryope wheel/crank phase mismatch.");
            GearTurns = turns;
        }
    }
}
#endif
