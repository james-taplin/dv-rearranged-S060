using System;
using System.Linq;
using RearrangedS060;

// How loud DV's own chuff reader plays each funnel. Every arrangement runs through the
// production engine bank; the exhaust pressure of the engine heard at the funnel goes through
// the loudness curve read from the installed LocoS060_Audio prefab. Unity audio is not run.
internal static partial class NativeProbe
{
    // (pressure, loudness, slope in, slope out) of pressureToVolumeCurve.
    private static readonly float[][] NativeChuffLoudness =
    { new[] { 0f, 0f, -.008f, -.008f }, new[] { 1f, 0f, 0f, 0f }, new[] { 2f, .699f, .097f, .097f }, new[] { 11f, 1f, 0f, 0f } };
    private static float ChuffLoudness(float pressure)
    {
        var k = NativeChuffLoudness;
        if (pressure <= 1) return 0; // the native reader plays nothing at or below 1 bar
        if (pressure >= 11) return 1;
        int i = pressure < 2 ? 1 : 2; float d = k[i + 1][0] - k[i][0], t = (pressure - k[i][0]) / d, t2 = t * t, t3 = t2 * t;
        return (2 * t3 - 3 * t2 + 1) * k[i][1] + (t3 - 2 * t2 + t) * d * k[i][3] + (-2 * t3 + 3 * t2) * k[i + 1][1] + (t3 - t2) * d * k[i + 1][2];
    }

    // Single beats fade out from 1 to 2 a second; the native loops take over at (pressure - 1) / 6.
    private static float HeardLoudness(float pressure, float beatsPerSecond)
    {
        float single = Math.Max(0, Math.Min(1, 2 - beatsPerSecond)), loop = Math.Max(0, Math.Min(1, (pressure - 1) / 6));
        return Math.Max(single * ChuffLoudness(pressure), (1 - single) * loop);
    }

    internal static void ChuffLevels()
    {
        var funnels = new (string name, S060EngineMode mode, float radius, string engine)[] {
            ("Stock 0-6-0", S060EngineMode.Simple, S060Parts_DriverRadius, S060EngineMapping.MainId),
            ("Dockside rear", S060EngineMode.Dockside, S060SteamCalibration.Dockside.DriverRadius, S060EngineMapping.MainId),
            ("Dockside front", S060EngineMode.Dockside, S060SteamCalibration.Dockside.DriverRadius, S060EngineMapping.AuxiliaryId),
            ("Dryope", S060EngineMode.Dryope, S060Selection.DryopeRollingRadius, S060EngineMapping.MainId),
            ("Shay", S060EngineMode.Shay, S060Selection.ShayRollingRadius, S060EngineMapping.MainId),
            ("Meyer LP", S060EngineMode.Meyer, S060Parts_DriverRadius, S060EngineMapping.LowPressureId),
            ("Fairlie front HP", S060EngineMode.Meyer, S060FairliePlan.DriverRadius, S060EngineMapping.HighPressureId),
            ("Fairlie rear LP", S060EngineMode.Meyer, S060FairliePlan.DriverRadius, S060EngineMapping.LowPressureId),
            ("Saxon LP", S060EngineMode.XvHtv, S060XvHtvPlan.Radius, S060EngineMapping.LowPressureId),
        };
        foreach (float cock in new[] { 0f, 1f })
        foreach (var f in funnels)
        {
            Console.WriteLine($"{f.name}, cocks {cock}: exhaust bar (loudness, chest bar) at 5 / 15 / 30 / 50 km/h");
            foreach (var (reg, rev) in new[] { (.25f, 1f), (.5f, 1f), (.5f, .5f), (1f, 1f), (1f, .5f), (1f, .25f) })
                Console.WriteLine($"   reg {reg:F2} rev {rev:F2}  " + string.Join("  ", new[] { 5f, 15f, 30f, 50f }.Select(s =>
                { var p = ChuffPoint(f.mode, f.radius, f.engine, s, reg, rev, cock); return $"{p.exhaust,5:F2} ({HeardLoudness(p.exhaust, p.beats):F2}, {p.chest,5:F2})"; })));
            Console.WriteLine("   coasting, full gear  " + string.Join("  ", new[] { 5f, 15f, 30f, 50f }.Select(s =>
            { var p = ChuffPoint(f.mode, f.radius, f.engine, s, 1, 1, cock, true); return $"{p.exhaust,5:F2} ({HeardLoudness(p.exhaust, p.beats):F2}, {p.chest,5:F2})"; })));
        }
    }

    // James, 1 Jan 2027: the Saxon could not be heard at half regulator, full gear. Every
    // compound funnel must be heard wherever the stock engine is, and no funnel once steam is shut.
    private static void ChuffLevelChecks()
    {
        float Level(S060EngineMode mode, float radius, string engine, float speed, float reg, float rev, bool coast = false)
        { var p = ChuffPoint(mode, radius, engine, speed, reg, rev, 0, coast); return HeardLoudness(p.exhaust, p.beats); }
        var compounds = new (string name, S060EngineMode mode, float radius, string engine)[] {
            ("Meyer chimney", S060EngineMode.Meyer, S060Parts_DriverRadius, S060EngineMapping.LowPressureId),
            ("Fairlie front funnel", S060EngineMode.Meyer, S060FairliePlan.DriverRadius, S060EngineMapping.HighPressureId),
            ("Fairlie rear funnel", S060EngineMode.Meyer, S060FairliePlan.DriverRadius, S060EngineMapping.LowPressureId),
            ("Saxon chimney", S060EngineMode.XvHtv, S060XvHtvPlan.Radius, S060EngineMapping.LowPressureId) };
        foreach (float speed in new[] { 5f, 15f, 30f })
        {
            foreach (var (reg, rev) in new[] { (.5f, 1f), (.5f, .5f), (1f, 1f), (1f, .5f), (1f, .25f) })
            {
                float stock = Level(S060EngineMode.Simple, S060Parts_DriverRadius, S060EngineMapping.MainId, speed, reg, rev);
                foreach (var c in compounds)
                {
                    float heard = Level(c.mode, c.radius, c.engine, speed, reg, rev);
                    Check(heard > stock * .5f && heard < stock * 1.5f, $"{c.name} is about as loud as the stock engine at {speed} km/h, regulator {reg}, reverser {rev}: {heard:F2} against {stock:F2}");
                }
            }
            foreach (var c in compounds) Check(Level(c.mode, c.radius, c.engine, speed, 1, 1, true) == 0, c.name + " falls silent with the regulator shut");
        }
    }

    private static (float exhaust, float chest, float beats) ChuffPoint(S060EngineMode mode, float radius, string engine, float speed, float regulator, float reverser, float cock, bool coast = false)
    {
        var bank = Bank(); Connect(bank); bank.Select(mode);
        float wheelRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * radius);
        cocks.Value = cock; rpm.Value = wheelRpm; throttle.Value = regulator;
        if (mode == S060EngineMode.Meyer || mode == S060EngineMode.XvHtv)
        {
            var common = Input("chuffRpm", wheelRpm);
            foreach (var slot in new[] { bank.Main, bank.Auxiliary }) slot.Selected.crankRpm.port = common;
        }
        bank.Rear.reverserControl.port.Value = reverser; bank.Rear.intakePressure.port.Value = 14;
        foreach (var slot in new[] { bank.Rear, bank.Front }.Where(s => s.Selected != null))
        { slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; slot.Selected.temperatureInCylinders = MatrixBoilerC; }
        Tick(bank, 3000);
        if (coast) { throttle.Value = 0; Tick(bank, 1500); } // regulator shut for 30 s, still rolling
        var heard = engine == S060EngineMapping.MainId ? bank.Main : bank.Auxiliary;
        float exhaust = 0, chest = 0; const int samples = 200;
        for (int i = 0; i < samples; i++) { Tick(bank, 1); exhaust += heard.Selected.exhaustPressureReadOut.Value; chest += heard.Selected.steamChestPressureReadOut.Value; }
        return (exhaust / samples, chest / samples, heard.Selected.chuffFrequencyReadOut.Value);
    }
}
