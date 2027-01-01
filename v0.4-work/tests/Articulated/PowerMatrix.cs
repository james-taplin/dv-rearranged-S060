using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using LocoSim.Implementations;
using RearrangedS060;

// Read-only power matrix (S282 merge ledger item C2; S282 approach 6b6cc83f).
// Every arrangement runs through the production S060 engine bank and the
// unmodified B99 engines at fixed road speed, boiler supply and reverser, and is
// compared with the stock 0-6-0 at the same point and with its native dry grip.
// No Unity scene, train, gradient, boiler model or ECS slip: see Limitations.
internal static partial class NativeProbe
{
    private const float MatrixBoilerBarAbs = 16f, MatrixBoilerC = 200f, ReferenceMassKg = ConventionalPhysics.ReferenceOperatingMassKg;
    // Native AdhesionControllerSystem: dry grip = wheelslipFrictionCoef (.26 native S060) x driver
    // weight; B99PhysicsState scales the coefficient so grip = .26 x share x mass x g (verified by
    // NativeSlipKernel). Sand multiplies by the native sand coefficient (1.25 measured there).
    // Mass is each arrangement's full working mass: the stock 50 t datum (41 t dry plus supplies)
    // plus what the runtime adds to dry mass and to stores. Arrangements the runtime does not
    // reweigh keep 50 t.
    private const double NativeSlipCoefficient = .26, Gravity = 9.81;

    private sealed class MatrixProfile
    {
        public string Name; public S060EngineMode Mode; public float Radius; public int Powered, Total; public float Share; public string Source; public float MassKg = ReferenceMassKg;
    }

    private static MatrixProfile[] MatrixProfiles() => new[]
    {
        P("Stock 0-6-0", S060EngineMode.Simple, S060Parts_DriverRadius, 3, 3, 1f, "native"),
        P("0-6-0 Tender", S060EngineMode.Simple, S060Parts_DriverRadius, 3, 3, 1f, "stock engine; coal is in the tender, tender mass not on drivers", ReferenceMassKg - StockCoalKg),
        P("0-4-0", S060EngineMode.Simple, S060Selection.StockDiameter / 2, 2, 2, ConventionalPhysics.RatedDriverWeightFraction(2, 2), "S060FourCoupled"),
        P("Short 0-6-0", S060EngineMode.Simple, S060Selection.StockDiameter / 2 * S060Selection.SmallSixScale, 3, 3, ConventionalPhysics.RatedDriverWeightFraction(3, 3), "S060Rescaled"),
        P("0-8-0", S060EngineMode.Simple, S060Selection.StockDiameter / 2 * S060EightLayout.MaximumScale, 4, 4, ConventionalPhysics.RatedDriverWeightFraction(4, 4), "S060EightCoupled", ReferenceMassKg + EightExtraCoalKg),
        P("0-10-0", S060EngineMode.Simple, S060TenLayout.Diameter / 2, 5, 5, ConventionalPhysics.RatedDriverWeightFraction(5, 5), "S060TenLayout", ReferenceMassKg + TenExtraCoalKg),
        P("0-6-2", S060EngineMode.Simple, S060Selection.StockDiameter / 2, 3, 4, S060TrailingLayout.DriverWeightFraction, "S060SixTwo", ReferenceMassKg + SixTwoExtraCoalKg),
        P("Meyer 0-4+4-0T", S060EngineMode.Meyer, S060Parts_DriverRadius, 4, 4, 1f, "S060Articulated (Meyer cycle)",
            ReferenceMassKg + MeyerAddedDryMassKg + (MeyerWaterL - StockWaterL) + (MeyerCoalKg - StockCoalKg)),
        P("Fairlie 0-6+6-0T", S060EngineMode.Meyer, S060FairliePlan.DriverRadius, 6, 6, 1f, "S060Fairlie (Meyer cycle)", ReferenceMassKg + S060FairliePlan.TotalAddedMass + StockWaterL + StockCoalKg),
        P("Saxon XV HTV", S060EngineMode.XvHtv, S060XvHtvPlan.Radius, 6, 6, 1f, "S060XvHtv (XV cycle)", S060XvHtvPlan.ServiceMass),
        P("Dockside 0-4-4-0T", S060EngineMode.Dockside, S060SteamCalibration.Dockside.DriverRadius, 4, 4, 1f, "S060Articulated (Dockside)"),
        P("Dryope geared", S060EngineMode.Dryope, S060Selection.DryopeRollingRadius, 3, 3, 1f, "S060Dryope"),
        P("Shay", S060EngineMode.Shay, S060Selection.ShayRollingRadius, 4, 4, 1f, "S060Shay"),
    };
    // Production constants from files the probe does not compile (S060Parts, S060MeyerSupport,
    // S060MeyerCapacity, S060SixTwo bunker); MatrixInputs() below fails if they drift. Stock tank
    // and bunker are the native S060's 4,500 L and 1,200 kg (docs/meyer/R2-PLAN.md).
    private const float S060Parts_DriverRadius = 0.712128f, MeyerAddedDryMassKg = 17460f,
        MeyerWaterL = 8800f, MeyerCoalKg = 3500f, StockWaterL = 4500f, StockCoalKg = 1200f, SixTwoExtraCoalKg = StockCoalKg * (1.4f - 1f), EightExtraCoalKg = StockCoalKg * (1.5f - 1f), TenExtraCoalKg = StockCoalKg * (1.9f - 1f); // S060ConventionalBunkerPlan.SixTwoFactor via S060MeyerCapacity.ScaleCoal
    private static MatrixProfile P(string n, S060EngineMode m, float r, int p, int t, float s, string src, float mass = ReferenceMassKg) =>
        new MatrixProfile { Name = n, Mode = m, Radius = r, Powered = p, Total = t, Share = s, Source = src, MassKg = mass };

    internal static void PowerMatrix(string csvPath, string sourceRoot)
    {
        MatrixInputs(sourceRoot);
        var speeds = new[] { 5f, 15f, 30f, 50f, 70f };
        var reversers = new[] { 1f, .5f, .25f };
        var rows = new List<string[]>();
        var stock = new Dictionary<(float, float), double>();
        var header = new[] { "arrangement", "mode", "speedKmh", "reverser", "cutoff", "driverRadiusM", "poweredAxles", "totalAxles", "driverShare",
            "meanForceKN", "wheelPowerKW", "boilerSteamKgS", "chestBarG", "receiverBarG", "vsStock", "workingMassT", "dryGripKN", "sandedGripKN", "vsDryGrip", "adhesionFactor", "source" };
        foreach (var profile in MatrixProfiles())
        foreach (float speed in speeds)
        foreach (float reverser in reversers)
        {
            var (force, steam, chest, receiver) = MeasurePoint(profile, speed, reverser, false);
            if (profile.Name == "Stock 0-6-0") stock[(speed, reverser)] = force;
            double dryGrip = NativeSlipCoefficient * profile.Share * profile.MassKg * Gravity;
            double adhesiveWeight = profile.Share * profile.MassKg * Gravity;
            float cutoff = Lerp(calibration.Value<float>("minCutoff"), calibration.Value<float>("maxCutoff"), reverser);
            rows.Add(new[] { profile.Name, profile.Mode.ToString(), F(speed, 0), F(reverser, 2), F(cutoff, 3), F(profile.Radius, 4),
                profile.Powered.ToString(), profile.Total.ToString(), F(profile.Share, 3),
                F(force / 1000, 1), F(force * speed / 3.6 / 1000, 0), F(steam, 2), F(chest - 1, 1), double.IsNaN(receiver) ? "" : F(receiver - 1, 1),
                F(force / stock[(speed, reverser)], 2), F(profile.MassKg / 1000, 1), F(dryGrip / 1000, 1), F(dryGrip * 1.25 / 1000, 1), F(force / dryGrip, 2),
                force > 1 ? F(adhesiveWeight / force, 1) : "", profile.Source });
        }
        File.WriteAllLines(csvPath, new[] { string.Join(",", header) }.Concat(rows.Select(r => string.Join(",", r.Select(Csv)))));
        Console.WriteLine($"Power matrix: {rows.Count} rows ({MatrixProfiles().Length} arrangements x {speeds.Length} speeds x {reversers.Length} reverser settings) -> {csvPath}");
        foreach (var r in rows.Where(r => r[3] == "1.00"))
            Console.WriteLine($"  {r[0],-18} {r[2],3} km/h full gear: {r[9],6} kN, {r[11]} kg/s, chest {r[12]} bar g, x{r[14]} stock, {r[15]} t, x{r[18]} dry grip, adhesion factor {r[19]}");
    }

    // One matrix point. boosted mirrors S060PowerBoost: +BoostBar at the boiler, and every
    // engine's throttleMaxFlow plus both compound cycles' intake scaled by MaximumScale.
    private static (double force, double steam, double chest, double receiver) MeasurePoint(MatrixProfile profile, float speed, float reverser, bool boosted)
    {
        var bank = Bank(); Connect(bank); bank.Select(profile.Mode);
        bool compound = profile.Mode == S060EngineMode.Meyer || profile.Mode == S060EngineMode.XvHtv;
        if (boosted) BoostBank(bank);
        float boilerBarAbs = MatrixBoilerBarAbs + (boosted ? (float)S060PowerBoostLimits.BoostBar : 0f);
        float wheelRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * profile.Radius);
        cocks.Value = 0; rpm.Value = wheelRpm; throttle.Value = 1;
        if (compound)
        {
            // As XvHtvChecks: both compound stages read one crank speed.
            var common = Input("matrixRpm", wheelRpm);
            foreach (var slot in new[] { bank.Main, bank.Auxiliary }) slot.Selected.crankRpm.port = common;
        }
        bank.Rear.reverserControl.port.Value = reverser;
        bank.Rear.intakePressure.port.Value = boilerBarAbs;
        foreach (var slot in new[] { bank.Rear, bank.Front }.Where(s => s.Selected != null))
        { slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; slot.Selected.temperatureInCylinders = MatrixBoilerC; }
        Tick(bank, 6000);
        double force = 0, steam = 0, chest = 0;
        const int samples = 3000;
        for (int i = 0; i < samples; i++)
        {
            Tick(bank, 1);
            double f = (bank.Rear.torqueOut.Value + bank.Front.torqueOut.Value) / profile.Radius;
            Check(!double.IsNaN(f) && !double.IsInfinity(f) && f >= -1, "Power matrix force is finite and non-negative");
            force += f;
            // Boiler draw: compounds take boiler steam through HP only; LP reads the receiver.
            steam += bank.Main.intakeFlowReadOut.Value + (compound || bank.Auxiliary.Selected == null ? 0 : bank.Auxiliary.intakeFlowReadOut.Value);
            chest += bank.Main.Selected.steamChestPressureReadOut.Value;
        }
        force /= samples; steam /= samples; chest /= samples;
        double receiver = profile.Mode == S060EngineMode.Meyer ? bank.Compound.Cycle.Receiver.Pressure / 1e5
            : profile.Mode == S060EngineMode.XvHtv ? bank.XvCompound.Cycle.Receiver.Pressure / 1e5 : double.NaN;
        return (force, steam, chest, receiver);
    }

    // The same float S060PowerBoost writes to both compound cycles, on and off again.
    private static void PowerBoostScaleChecks()
    {
        float scale = (float)S060PowerBoostLimits.MaximumScale;
        foreach (var cycle in new[] { S060SteamCalibration.Meyer.CreateCycle(), S060SteamCalibration.XvHtv.CreateCycle() })
        {
            double hp = cycle.Hp.MaximumIntake, lp = cycle.Lp.MaximumIntake;
            cycle.IntakeScale = scale;
            Check(Math.Abs(cycle.Hp.MaximumIntake - hp * 1.2) < 1e-6 && Math.Abs(cycle.Lp.MaximumIntake - lp * 1.2) < 1e-6, "Power boost's own float scale reaches both compound stages");
            cycle.IntakeScale = 1f;
            Check(cycle.Hp.MaximumIntake == hp && cycle.Lp.MaximumIntake == lp, "Power boost off restores both compound stages");
            foreach (double bad in new[] { .99, 1.21, double.NaN })
            { bool refused = false; try { cycle.IntakeScale = bad; } catch (ArgumentOutOfRangeException) { refused = true; } Check(refused, "Out-of-range boost is still refused: " + bad); }
        }
    }

    private static readonly System.Reflection.FieldInfo MatrixEngineFlow = typeof(ReciprocatingSteamEngine).GetField("throttleMaxFlow");
    private static void BoostBank(S060EngineBank bank)
    {
        foreach (var slot in new[] { bank.Main, bank.Auxiliary })
        foreach (var engine in slot.Engines.Where(e => e != null))
            MatrixEngineFlow.SetValue(engine, (float)MatrixEngineFlow.GetValue(engine) * (float)S060PowerBoostLimits.MaximumScale);
        bank.Compound.Cycle.IntakeScale = S060PowerBoostLimits.MaximumScale;
        bank.XvCompound.Cycle.IntakeScale = S060PowerBoostLimits.MaximumScale;
    }

    // Boosted pass: every converted arrangement (the stock 0-6-0 is never boosted).
    internal static void BoostedPowerMatrix(string csvPath)
    {
        var speeds = new[] { 5f, 15f, 30f, 50f, 70f };
        var reversers = new[] { 1f, .5f, .25f };
        var rows = new List<string[]>();
        var header = new[] { "arrangement", "speedKmh", "reverser", "meanForceKN", "boostedForceKN", "boostGain", "boilerSteamKgS", "boostedSteamKgS", "vsDryGrip", "boostedVsDryGrip", "boostedAdhesionFactor" };
        foreach (var profile in MatrixProfiles().Where(p => p.Name != "Stock 0-6-0"))
        foreach (float speed in speeds)
        foreach (float reverser in reversers)
        {
            var plain = MeasurePoint(profile, speed, reverser, false);
            var boost = MeasurePoint(profile, speed, reverser, true);
            double dryGrip = NativeSlipCoefficient * profile.Share * profile.MassKg * Gravity, adhesiveWeight = profile.Share * profile.MassKg * Gravity;
            Check(boost.force >= plain.force * .98, profile.Name + " boost does not reduce pull at " + speed + " km/h, reverser " + reverser);
            rows.Add(new[] { profile.Name, F(speed, 0), F(reverser, 2), F(plain.force / 1000, 1), F(boost.force / 1000, 1),
                plain.force > 1 ? F(boost.force / plain.force, 2) : "", F(plain.steam, 2), F(boost.steam, 2), F(plain.force / dryGrip, 2), F(boost.force / dryGrip, 2),
                boost.force > 1 ? F(adhesiveWeight / boost.force, 1) : "" });
        }
        File.WriteAllLines(csvPath, new[] { string.Join(",", header) }.Concat(rows.Select(r => string.Join(",", r.Select(Csv)))));
        Console.WriteLine($"Boosted power matrix: {rows.Count} rows -> {csvPath}");
        foreach (var r in rows.Where(r => r[2] == "1.00"))
            Console.WriteLine($"  {r[0],-18} {r[1],3} km/h full gear: {r[3],6} -> {r[4],6} kN (x{r[5]}), steam {r[6]} -> {r[7]} kg/s, x{r[9]} dry grip, FOA {r[10]}");
    }

    // Single-stage cross-check (S282 6b6cc83f approach). The compound rows come from S060's
    // own MeyerCompoundCycle, not a native engine. Configure that cycle with the native stock
    // S060 cylinders, chest and flow, and exhaust HP into a vast receiver held at atmosphere,
    // so it acts as one simple stage. Compare with the native stock engine at the same point.
    // This uses the cycle's own P-V torque (MechanicalTorqueRequest unset); production stages
    // request native mechanical torque, capped by the same enthalpy limit.
    internal static List<string[]> CycleCrossCheck(string csvPath)
    {
        var stockRows = File.ReadLines(csvPath).Skip(1).Select(l => l.Split(',')).Where(r => r[0] == "Stock 0-6-0").ToList();
        var result = new List<string[]>();
        float min = calibration.Value<float>("minCutoff"), max = calibration.Value<float>("maxCutoff");
        foreach (float speed in new[] { 5f, 15f, 30f, 50f })
        foreach (float reverser in new[] { 1f, .5f, .25f })
        {
            var c = new MeyerCompoundCycle(calibration.Value<double>("cylinderBore"), calibration.Value<double>("cylinderBore"), calibration.Value<double>("pistonStroke"),
                calibration.Value<double>("steamChestVolume") / 1000, calibration.Value<double>("steamChestVolume") / 1000, calibration.Value<double>("throttleMaxFlow"), 1e5);
            double wheelRpm = speed / 3.6 * 60 / (2 * Math.PI * S060Parts_DriverRadius);
            for (int i = 0; i < 120; i++) c.Advance(.5, MatrixBoilerBarAbs, MatrixBoilerC, 1, reverser, wheelRpm, 0, false, false, min, max);
            double torque = 0, intake = 0;
            for (int i = 0; i < 60; i++) { c.Advance(.5, MatrixBoilerBarAbs, MatrixBoilerC, 1, reverser, wheelRpm, 0, false, false, min, max); torque += c.Hp.Torque; intake += c.Hp.Intake; }
            double cycleKn = torque / 60 / S060Parts_DriverRadius / 1000;
            var native = stockRows.Single(r => r[2] == speed.ToString("F0") && r[3] == F(reverser, 2));
            double nativeKn = double.Parse(native[9], CultureInfo.InvariantCulture);
            result.Add(new[] { F(speed, 0), F(reverser, 2), F(nativeKn, 1), native[11], F(cycleKn, 1), F(intake / 60, 2), F(cycleKn / nativeKn, 3) });
        }
        Console.WriteLine("Single-stage cross-check (cycle as one simple stage with native S060 cylinders) vs native stock engine:");
        Console.WriteLine("  km/h reverser nativeKN nativeKgS cycleKN cycleKgS ratio");
        foreach (var r in result) Console.WriteLine("  " + string.Join("  ", r));
        return result;
    }

    // The same single-stage comparison through the production path: the real MeyerNativeStage in
    // the production bank, whose torque comes from native piston mechanics at the cycle's chest
    // pressure. The Meyer HP slot gets the native stock cylinders, chest and flow; HP exhausts into
    // a vast receiver held at atmosphere, so the LP stage never admits steam and does no work.
    internal static List<string[]> ProductionStageCrossCheck(string csvPath)
    {
        var stockRows = File.ReadLines(csvPath).Skip(1).Select(l => l.Split(',')).Where(r => r[0] == "Stock 0-6-0").ToList();
        var result = new List<string[]>();
        float bore = calibration.Value<float>("cylinderBore"), stroke = calibration.Value<float>("pistonStroke"),
            chest = calibration.Value<float>("steamChestVolume"), flow = calibration.Value<float>("throttleMaxFlow");
        foreach (float speed in new[] { 5f, 15f, 30f, 50f })
        foreach (float reverser in new[] { 1f, .5f, .25f })
        {
            var cycle = new MeyerCompoundCycle(bore, bore, stroke, chest / 1000, chest / 1000, flow, 1e5);
            var bank = Bank(cycle, def =>
            {
                if (def.IsFront) return;
                def.Meyer.cylinderBore = bore; def.Meyer.pistonStroke = stroke; def.Meyer.steamChestVolume = chest; def.Meyer.throttleMaxFlow = flow;
            });
            Connect(bank); bank.Select(S060EngineMode.Meyer);
            float wheelRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * S060Parts_DriverRadius);
            var common = Input("crossRpm", wheelRpm);
            foreach (var slot in new[] { bank.Main, bank.Auxiliary }) { slot.Selected.crankRpm.port = common; slot.Selected.temperatureInCylinders = MatrixBoilerC; slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; }
            cocks.Value = 0; throttle.Value = 1; bank.Rear.reverserControl.port.Value = reverser; bank.Rear.intakePressure.port.Value = MatrixBoilerBarAbs;
            Tick(bank, 6000);
            double force = 0, steam = 0, lp = 0;
            for (int i = 0; i < 3000; i++)
            {
                Tick(bank, 1);
                force += bank.Main.torqueOut.Value / S060Parts_DriverRadius; lp += Math.Abs(bank.Auxiliary.torqueOut.Value);
                steam += bank.Main.intakeFlowReadOut.Value;
            }
            force /= 3000; steam /= 3000;
            Check(lp < 1e-3, "Single-stage cross-check: the LP stage receives no steam and does no work");
            var native = stockRows.Single(r => r[2] == speed.ToString("F0") && r[3] == F(reverser, 2));
            double nativeKn = double.Parse(native[9], CultureInfo.InvariantCulture);
            result.Add(new[] { F(speed, 0), F(reverser, 2), F(nativeKn, 1), native[11], F(force / 1000, 1), F(steam, 2), F(force / 1000 / nativeKn, 3) });
        }
        Console.WriteLine("Production-stage cross-check (MeyerNativeStage as one simple stage, native S060 cylinders) vs native stock engine:");
        Console.WriteLine("  km/h reverser nativeKN nativeKgS stageKN stageKgS ratio");
        foreach (var r in result) Console.WriteLine("  " + string.Join("  ", r));
        return result;
    }

    // The matrix duplicates three production constants it cannot compile; fail if they drift.
    private static void MatrixInputs(string root)
    {
        string Read(string file) => File.ReadAllText(Path.Combine(root, "RearrangedS060", file));
        Check(Read("S060Parts.cs").Contains("DriverRadius = 0.712128f"), "Power matrix stock driver radius matches S060Parts");
        Check(Read("S060MeyerSupport.cs").Contains("internal const float AddedDryMass = 17460f;"), "Power matrix Meyer added dry mass matches S060MeyerSupport");
        Check(Read("S060ConventionalStretch.cs").Contains("SixTwoFactor = 1.4f") && Read("S060SixTwo.cs").Contains("S060MeyerCapacity.ScaleCoal"), "Power matrix 0-6-2 coal matches its bunker factor");
        Check(Read("S060ConventionalStretch.cs").Contains("EightCoupledFactor = 1.5f, TenCoupledFactor = 1.9f") && Read("S060EightCoupled.cs").Contains("S060MeyerCapacity.ScaleCoal"), "Power matrix 0-8-0 and 0-10-0 coal matches their bunker factors");
        Check(Read("S060Fairlie.cs").Contains("ScaleStores(simulation.Flow,IsRestoring,Parts.Car.gameObject,2f)"), "Power matrix Fairlie carries double stores");
        Check(Read("S060MeyerCapacity.cs").Contains("internal const float Water = 8800f, Coal = 3500f;"), "Power matrix Meyer stores match S060MeyerCapacity");
        Check(Read("S060FairlieSupport.cs").Contains("dryMass + S060FairliePlan.TotalAddedMass"), "Power matrix Fairlie mass matches what S060FairlieSupport applies");
        Check(Read("S060XvHtvSupport.cs").Contains("S060XvHtvPlan.EmptyMass"), "Power matrix XV HTV mass matches what S060XvHtvSupport applies");
        Check(Read("S060Articulated.cs").Contains("Physics.Apply(IsMeyer ? S060Parts.DriverRadius : .5f"), "Power matrix Meyer/Dockside radii match S060Articulated");
    }

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;
    private static string F(double v, int places) => v.ToString("F" + places, CultureInfo.InvariantCulture);
    private static string Csv(string v) => v.Contains(",") ? "\"" + v + "\"" : v;
}
