using System;
using System.Collections.Generic;
using System.Linq;
using RearrangedS060;

// Diagnostic: where does the Meyer lose pull against the stock engine on short cutoff at
// speed? Runs both through the production bank at one point and reports each stage's
// pressures, torque and steam, side by side with the native stock engine's own admission.
internal static partial class NativeProbe
{
    internal static void CompoundLossProbe()
    {
        CompoundLossProbe(S060EngineMode.Meyer, S060Parts_DriverRadius);
        CompoundLossProbe(S060EngineMode.XvHtv, S060XvHtvPlan.Radius);
    }
    private static void CompoundLossProbe(S060EngineMode mode, float radius)
    {
        Console.WriteLine($"Compound loss probe ({mode} production stages vs native stock, 16 bar, full regulator):");
        foreach (var (speed, reverser) in new[] { (30f, .25f), (50f, .25f), (50f, .5f), (15f, .25f), (5f, .25f) })
        {
            float stockRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * S060Parts_DriverRadius);
            float wheelRpm = speed / 3.6f * 60f / (2 * (float)Math.PI * radius);
            // Stock.
            var s = Bank(); Connect(s); s.Select(S060EngineMode.Simple);
            cocks.Value = 0; rpm.Value = stockRpm; throttle.Value = 1;
            s.Rear.reverserControl.port.Value = reverser; s.Rear.intakePressure.port.Value = MatrixBoilerBarAbs;
            foreach (var slot in new[] { s.Rear, s.Front }.Where(x => x.Selected != null)) { slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; slot.Selected.temperatureInCylinders = MatrixBoilerC; }
            Tick(s, 6000);
            double sf = 0, ss = 0, sChest = 0, sAdm = 0, sCut = 0;
            for (int i = 0; i < 3000; i++)
            {
                Tick(s, 1); var e = s.Main.Selected;
                sf += (s.Rear.torqueOut.Value + s.Front.torqueOut.Value) / S060Parts_DriverRadius; ss += e.intakeFlowReadOut.Value;
                sChest += e.steamChestPressureReadOut.Value; sAdm += e.admissionPressure; sCut = e.cutoff;
            }
            sf /= 3000; ss /= 3000; sChest /= 3000; sAdm /= 3000;

            // Meyer.
            var m = Bank(); Connect(m); m.Select(mode);
            cocks.Value = 0; rpm.Value = wheelRpm; throttle.Value = 1;
            var common = Input("lossRpm", wheelRpm);
            foreach (var slot in new[] { m.Main, m.Auxiliary }) slot.Selected.crankRpm.port = common;
            m.Rear.reverserControl.port.Value = reverser; m.Rear.intakePressure.port.Value = MatrixBoilerBarAbs;
            foreach (var slot in new[] { m.Rear, m.Front }.Where(x => x.Selected != null)) { slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; slot.Selected.temperatureInCylinders = MatrixBoilerC; }
            var c = mode == S060EngineMode.Meyer ? m.Compound.Cycle : m.XvCompound.Cycle;
            var acc = new Dictionary<string, double>(); int calls = 0;
            void Add(string k, double v) { acc[k] = (acc.TryGetValue(k, out var o) ? o : 0) + v; }
            var hpReq = c.Hp.MechanicalTorqueRequest; var lpReq = c.Lp.MechanicalTorqueRequest;
            bool record = false;
            c.Hp.MechanicalTorqueRequest = (p, b) => { var t = hpReq(p, b); if (record) { Add("hpAdm", p); Add("hpBack", b); Add("hpReqT", Math.Abs(t)); Add("hpN", 1); } return t; };
            c.Lp.MechanicalTorqueRequest = (p, b) => { var t = lpReq(p, b); if (record) { Add("lpAdm", p); Add("lpBack", b); Add("lpReqT", Math.Abs(t)); Add("lpN", 1); } return t; };
            Tick(m, 6000); record = true;
            double mf = 0, ms = 0, hpT = 0, lpT = 0, hpChest = 0, rec = 0, lpChest = 0, lpIn = 0, hpEx = 0, lpEx = 0, hpCut = 0, lpCut = 0, hpCr = 0, lpCr = 0, lpTin = 0, hpTex = 0, recT = 0;
            for (int i = 0; i < 3000; i++)
            {
                Tick(m, 1); calls++;
                mf += (m.Rear.torqueOut.Value + m.Front.torqueOut.Value) / radius; ms += m.Main.intakeFlowReadOut.Value;
                hpT += Math.Abs(m.Main.torqueOut.Value); lpT += Math.Abs(m.Auxiliary.torqueOut.Value);
                hpChest += c.Hp.Chest.Pressure; rec += c.Receiver.Pressure; lpChest += c.Lp.Chest.Pressure;
                lpIn += c.Lp.Intake; hpEx += c.Hp.Exhaust; lpEx += c.Lp.Exhaust;
                hpCut = m.Main.Selected.cutoff; lpCut = m.Auxiliary.Selected.cutoff; hpCr += m.Main.Selected.condensationExpansionRatio; lpCr += m.Auxiliary.Selected.condensationExpansionRatio; lpTin += m.Auxiliary.Selected.intakeTemperature.Value; hpTex += c.Hp.ExhaustTemperature; recT += c.Receiver.Temperature - 273.15;
            }
            double n = 3000; mf /= n; ms /= n; hpT /= n; lpT /= n; hpChest /= n; rec /= n; lpChest /= n; lpIn /= n; hpEx /= n; lpEx /= n;
            Console.WriteLine($"     temps: HP condensation ratio {hpCr / 3000:F2}, LP {lpCr / 3000:F2}; LP intake {lpTin / 3000:F0} C, HP exhaust {hpTex / 3000:F0} C, receiver {recT / 3000:F0} C; stock ratio {s.Main.Selected.condensationExpansionRatio:F2}");
            double hn = Math.Max(1, acc.TryGetValue("hpN", out var h) ? h : 0), ln = Math.Max(1, acc.TryGetValue("lpN", out var l) ? l : 0);
            double Bar(double pa) => pa / 1e5;
            Console.WriteLine($"  {speed} km/h rev {reverser}: STOCK {sf / 1000:F1} kN, {ss:F2} kg/s, chest {sChest:F2} bar abs, admission {sAdm:F2}, cutoff {sCut:F3}");
            Console.WriteLine($"     {mode} {mf / 1000:F1} kN ({mf / sf:F2}x), boiler {ms:F2} kg/s | HP cut {hpCut:F3}: chest {Bar(hpChest):F2}, adm {Bar(acc["hpAdm"] / hn):F2}, back {Bar(acc["hpBack"] / hn):F2}, req {acc["hpReqT"] / hn / 1000:F1} kNm, out {hpT / 1000:F1} kNm, exhaust {hpEx:F2} kg/s");
            Console.WriteLine($"           receiver {Bar(rec):F2} | LP cut {lpCut:F3}: in {lpIn:F2} kg/s, chest {Bar(lpChest):F2}, adm {Bar(acc.TryGetValue("lpAdm", out var la) ? la / ln : 0):F2}, req {(acc.TryGetValue("lpReqT", out var lr) ? lr / ln : 0) / 1000:F1} kNm, out {lpT / 1000:F1} kNm, exhaust {lpEx:F2} kg/s | stock torque {sf * S060Parts_DriverRadius / 1000:F1} kNm");
        }
    }
}
