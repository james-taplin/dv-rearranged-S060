using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RearrangedS060;

// Near-start tractive effort and factor of adhesion for the published graph
// (docs/te-foa). Warm engine, 0.1 km/h, full regulator and gear, before grip
// limits, averaged over five whole wheel turns: a whole number of exhaust beats
// for every arrangement, including 4.3:1 Shay gearing.
internal static partial class NativeProbe
{
    internal static void NearStart(string csvPath, string sourceRoot)
    {
        MatrixInputs(sourceRoot);
        const float speed = .1f;
        const int turns = 5;
        var rows = new List<string> { "arrangement,driverDiameterM,workingMassT,driverShare,tractiveEffortKN,adhesiveWeightKN,factorOfAdhesion" };
        foreach (var profile in MatrixProfiles())
        {
            var bank = Bank(); Connect(bank); bank.Select(profile.Mode);
            cocks.Value = 0; rpm.Value = speed / 3.6f * 60f / (2 * (float)Math.PI * profile.Radius); throttle.Value = 1;
            if (profile.Mode == S060EngineMode.Meyer || profile.Mode == S060EngineMode.XvHtv)
            {
                var common = Input("nearStartRpm", rpm.Value);
                foreach (var slot in new[] { bank.Main, bank.Auxiliary }) slot.Selected.crankRpm.port = common;
            }
            bank.Rear.reverserControl.port.Value = 1;
            bank.Rear.intakePressure.port.Value = MatrixBoilerBarAbs;
            foreach (var slot in new[] { bank.Rear, bank.Front }.Where(s => s.Selected != null))
            { slot.Selected.waterInCylindersNormalizedReadOut.Value = 0; slot.Selected.temperatureInCylinders = MatrixBoilerC; }
            int ticks = (int)Math.Round(turns * 60 / rpm.Value / .02);
            double Mean()
            {
                double sum = 0;
                for (int i = 0; i < ticks; i++) { Tick(bank, 1); sum += (bank.Rear.torqueOut.Value + bank.Front.torqueOut.Value) / profile.Radius; }
                return sum / ticks;
            }
            Mean(); Mean(); // warm up; a compound needs up to ten turns to fill its receiver
            double first = Mean(), force = Mean();
            Check(force > 0 && Math.Abs(force - first) < force * .002, profile.Name + " near-start effort is steady: " + first + " then " + force);
            double adhesive = profile.Share * profile.MassKg * Gravity;
            rows.Add(string.Join(",", Csv(profile.Name), F(profile.Radius * 2, 3), F(profile.MassKg / 1000, 2), F(profile.Share, 3), F(force / 1000, 3), F(adhesive / 1000, 2), F(adhesive / force, 4)));
        }
        File.WriteAllLines(csvPath, rows);
        foreach (var row in rows) Console.WriteLine(row);
    }
}
