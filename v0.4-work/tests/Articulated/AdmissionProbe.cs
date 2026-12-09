using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using RearrangedS060;

// Isolation probe for the compound stage's excess pull (docs/POWER-MATRIX.md finding 1).
// Runs the real MeyerNativeStage as one simple stage with native S060 cylinders, as the
// production-stage cross-check does, and swaps only the admission pressure handed to the
// native torque mechanics. The steam the stage takes is never changed here, so the force
// can be split into steam used (stageKgS / nativeKgS) and work per kg of steam.
//   base       production: torque from full chest pressure
//   share      native chest sharing: the cut-off volume fills from the chest, so
//              admission = chest x Vchest / (Vchest + Vcut) (ideal gas, as the cycle)
//   shareValve sharing plus the native valve-flow cap: no more than throttleMaxFlow for
//              the time the valve is open (cutoff / revs / 2) per stroke
// Native law: ReciprocatingSteamEngine.SimulateValveFlow.
internal static partial class NativeProbe
{
    internal static List<string[]> AdmissionProbe(string csvPath)
    {
        var stockRows = File.ReadLines(csvPath).Skip(1).Select(l => l.Split(',')).Where(r => r[0] == "Stock 0-6-0").ToList();
        float bore = calibration.Value<float>("cylinderBore"), stroke = calibration.Value<float>("pistonStroke"),
            chest = calibration.Value<float>("steamChestVolume"), flow = calibration.Value<float>("throttleMaxFlow"),
            minCut = calibration.Value<float>("minCutoff"), maxCut = calibration.Value<float>("maxCutoff");
        int cylinders = calibration.Value<int>("numCylinders");
        double chestM3 = chest / 1000.0, cylinderM3 = Math.PI / 4 * bore * bore * stroke;
        var result = new List<string[]>();
        foreach (float speed in new[] { 5f, 15f, 30f, 50f })
        foreach (float reverser in new[] { 1f, .5f, .25f })
        {
            var native = stockRows.Single(r => r[2] == speed.ToString("F0") && r[3] == F(reverser, 2));
            double nativeKn = double.Parse(native[9], CultureInfo.InvariantCulture), nativeKgS = double.Parse(native[11], CultureInfo.InvariantCulture);
            float wheelRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * S060Parts_DriverRadius);
            double cut = minCut + (maxCut - minCut) * reverser, cutM3 = cylinderM3 * cut, revs = wheelRpm / 60.0;
            foreach (var variant in new[] { "base", "share", "shareValve" })
            {
                double requested = 0, delivered = 0, factor = 0; int calls = 0;
                var cycle = new MeyerCompoundCycle(bore, bore, stroke, chestM3, chestM3, flow, 1e5);
                var bank = Bank(cycle, def =>
                {
                    if (def.IsFront) return;
                    def.Meyer.cylinderBore = bore; def.Meyer.pistonStroke = stroke; def.Meyer.steamChestVolume = chest; def.Meyer.throttleMaxFlow = flow;
                });
                Connect(bank); bank.Select(S060EngineMode.Meyer);
                var production = cycle.Hp.MechanicalTorqueRequest;
                Check(production != null, "Admission probe: production stage wires its native torque request");
                cycle.Hp.MechanicalTorqueRequest = (chestPa, backPa) =>
                {
                    double ratio = 1;
                    if (variant != "base")
                    {
                        ratio = chestM3 / (chestM3 + cutM3);
                        if (variant == "shareValve" && cycle.Hp.Chest.Mass > 1e-9 && revs > 1e-9)
                        {
                            double valveMass = cut / revs / 2 * flow;
                            ratio = Math.Min(ratio, valveMass * chestM3 / (cutM3 * cycle.Hp.Chest.Mass));
                        }
                    }
                    double admission = Math.Max(backPa, chestPa * ratio);
                    double torque = production(admission, backPa);
                    requested += Math.Abs(torque); factor += ratio; calls++;
                    return torque;
                };
                var common = Input("admissionRpm", wheelRpm);
                foreach (var slot in new[] { bank.Main, bank.Auxiliary }) { slot.Selected.crankRpm.port = common; slot.Selected.temperatureInCylinders = MatrixBoilerC; slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; }
                cocks.Value = 0; throttle.Value = 1; bank.Rear.reverserControl.port.Value = reverser; bank.Rear.intakePressure.port.Value = MatrixBoilerBarAbs;
                Tick(bank, 6000);
                requested = 0; factor = 0; calls = 0;
                double force = 0, steam = 0, chestBar = 0;
                for (int i = 0; i < 3000; i++)
                {
                    Tick(bank, 1);
                    force += bank.Main.torqueOut.Value / S060Parts_DriverRadius; delivered += Math.Abs(bank.Main.torqueOut.Value);
                    steam += bank.Main.intakeFlowReadOut.Value; chestBar += cycle.Hp.Chest.Pressure / 1e5 - 1;
                }
                force /= 3000; steam /= 3000; delivered /= 3000; chestBar /= 3000;
                double meanRequested = calls > 0 ? requested / calls : 0, meanFactor = calls > 0 ? factor / calls : 1;
                double forceRatio = force / 1000 / nativeKn, steamRatio = nativeKgS > 0 ? steam / nativeKgS : 0;
                result.Add(new[] { F(speed, 0), F(reverser, 2), variant, F(nativeKn, 1), F(nativeKgS, 2), F(force / 1000, 1), F(steam, 2),
                    F(chestBar, 1), F(meanFactor, 3), F(forceRatio, 3), F(steamRatio, 3), F(steamRatio > 0 ? forceRatio / steamRatio : 0, 3),
                    F(meanRequested > 0 ? delivered / meanRequested : 1, 3) });
            }
        }
        Console.WriteLine("Admission probe (real MeyerNativeStage, single stage, native S060 cylinders; only admission pressure varied):");
        Console.WriteLine("  km/h rev variant nativeKN nativeKgS stageKN stageKgS chestBarG admRatio force/native steam/native work-per-kg/native delivered/requested");
        foreach (var r in result) Console.WriteLine("  " + string.Join("  ", r));
        return result;
    }
    internal const string AdmissionProbeHeader = "speedKmh,reverser,variant,nativeKN,nativeKgS,stageKN,stageKgS,chestBarG,admissionRatio,forceOverNative,steamOverNative,workPerKgOverNative,deliveredOverRequested";
}
