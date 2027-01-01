using System;

namespace RearrangedS060
{
    // A finite-volume, ideal-vapour compound model for DV. SI units throughout.
    // This is a gameplay approximation (constant gamma, no two-phase receiver),
    // not an IF97 steam plant model. Unlike two parallel native engines, LP
    // receives only conserved HP exhaust and HP works against receiver pressure.
    internal sealed class MeyerCompoundCycle
    {
        internal const double GasConstant = 461.5, Gamma = 4.0 / 3.0;
        internal const double Cv = GasConstant / (Gamma - 1), Cp = Cv + GasConstant;
        internal const double Atmosphere = 100000;

        internal struct Parcel
        {
            internal double Mass, Energy;
            internal Parcel(double mass, double energy) { Mass = mass; Energy = energy; }
        }

        internal sealed class Vessel
        {
            internal readonly double Volume;
            internal double Mass { get; private set; }
            internal double Energy { get; private set; }
            internal double Pressure => (Gamma - 1) * Energy / Volume;
            internal double Temperature => Mass > 1e-12 ? Energy / (Mass * Cv) : 298.15;
            internal Vessel(double volume) { if (!(volume > 0)) throw new ArgumentOutOfRangeException(nameof(volume)); Volume = volume; }
            internal void Add(Parcel parcel) { Mass += parcel.Mass; Energy += parcel.Energy; }
            internal Parcel Take(double requested)
            {
                double removed = Math.Min(Math.Max(0, requested), Mass);
                if (removed == 0) return default(Parcel);
                // Adiabatic blowdown of a well-mixed rigid vessel. The parcel
                // carries the exact energy lost; transferring it cannot create heat.
                double remaining = Mass - removed;
                double nextEnergy = remaining > 1e-12 ? Energy * Math.Pow(remaining / Mass, Gamma) : 0;
                var parcel = new Parcel(removed, Energy - nextEnergy);
                Mass = remaining; Energy = nextEnergy;
                return parcel;
            }
            internal double Cool(double seconds)
            {
                double heat = Math.Min(Energy, Math.Max(0, Temperature - 298.15) * 4 * seconds);
                Energy -= heat; return heat;
            }
            internal void Restore(double mass, double energy)
            {
                if (!Finite(mass) || !Finite(energy) || mass < 0 || energy < 0 || mass > 100 ||
                    energy > 1e9 || (mass == 0 && energy != 0) || (mass > 0 && energy / (mass * Cv) > 2500))
                    throw new ArgumentException("Invalid saved Meyer vapour vessel.");
                Mass = mass; Energy = energy;
            }
        }

        internal sealed class Stage
        {
            internal readonly Vessel Chest;
            internal readonly double SweptPerRevolution, BaseIntake;
            // S060PowerBoost scales regulator/valve flow (1 = calibrated).
            internal double IntakeScale = 1;
            internal double MaximumIntake => BaseIntake * IntakeScale;
            // Native piston mechanics may request shaft torque. The circuit
            // still owns the steam transfer and caps work by actual enthalpy.
            // This delegate is runtime wiring, never part of a saved vessel.
            internal Func<double, double, double> MechanicalTorqueRequest;
            internal double Torque, Intake, Exhaust, Vent, VentEnergy, ExhaustTemperature, AdmissionPressure;
            internal Stage(double bore, double stroke, double chestCubicMetres, double maximumIntake)
            {
                if (!(bore > 0 && stroke > 0 && maximumIntake > 0)) throw new ArgumentException("Invalid Meyer stage calibration.");
                Chest = new Vessel(chestCubicMetres);
                SweptPerRevolution = 4 * Math.PI * bore * bore / 4 * stroke; // two double-acting cylinders
                BaseIntake = maximumIntake;
            }
            internal void Clear() { Torque = Intake = Exhaust = Vent = VentEnergy = 0; }
        }

        internal readonly Stage Hp, Lp;
        internal double IntakeScale
        {
            get => Hp.IntakeScale;
            set
            {
                // S060PowerBoost passes a float: 1.2f is 1.20000005, above the double
                // limit, which refused every boost (James's log, 1 Jan 2027).
                if (!(value >= 1 && (float)value <= (float)S060PowerBoostLimits.MaximumScale)) throw new ArgumentOutOfRangeException(nameof(value));
                Hp.IntakeScale = Lp.IntakeScale = value;
            }
        }
        internal readonly Vessel Receiver;
        internal double BoilerMass, BoilerEnergy, AtmosphereMass, AtmosphereEnergy, Work, HeatLoss;
        internal double StoredMass => Hp.Chest.Mass + Receiver.Mass + Lp.Chest.Mass;
        internal double StoredEnergy => Hp.Chest.Energy + Receiver.Energy + Lp.Chest.Energy;
        internal double MassResidual => BoilerMass - AtmosphereMass - StoredMass;
        internal double EnergyResidual => BoilerEnergy - AtmosphereEnergy - Work - HeatLoss - StoredEnergy;

        internal MeyerCompoundCycle(double hpBore, double lpBore, double stroke, double hpChest, double lpChest, double flow,
            double receiverVolume = .25, double lpFlow = 0)
        { Hp = new Stage(hpBore, stroke, hpChest, flow); Lp = new Stage(lpBore, stroke, lpChest, lpFlow > 0 ? lpFlow : flow * 2); Receiver = new Vessel(receiverVolume); }

        internal void Advance(double seconds, double boilerBarAbsolute, double boilerCelsius,
            double regulator, double reverser, double rpm, double cocks, bool hpCracked, bool lpCracked,
            double minimumCutoff, double maximumCutoff)
            => Advance(seconds, boilerBarAbsolute, boilerCelsius, regulator, reverser, rpm, rpm,
                cocks, hpCracked, lpCracked, minimumCutoff, maximumCutoff);

        internal void Advance(double seconds, double boilerBarAbsolute, double boilerCelsius,
            double regulator, double reverser, double hpRpm, double lpRpm, double cocks, bool hpCracked, bool lpCracked,
            double minimumCutoff, double maximumCutoff)
        {
            if (!Finite(seconds) || seconds <= 0 || seconds > 1 || !Finite(boilerBarAbsolute) ||
                !Finite(boilerCelsius) || !Finite(regulator) || !Finite(reverser) || !Finite(hpRpm) || !Finite(lpRpm) || !Finite(cocks))
                throw new ArgumentException("Invalid Meyer compound input.");
            Hp.Clear(); Lp.Clear();
            double remaining = seconds;
            while (remaining > 1e-10)
            {
                double dt = Math.Min(.005, remaining); remaining -= dt;
                double supplyP = Math.Max(Atmosphere, boilerBarAbsolute * 100000);
                double supplyT = Math.Max(298.15, Math.Min(1500, boilerCelsius + 273.15));
                // Native ReciprocatingSteamEngine.SimulateSteamChest admits up to
                // throttleMaxFlow x regulator until the chest reaches boiler
                // pressure, with no orifice taper. The former sqrt taper here cut
                // HP admission to ~45% near working pressure, so the chest only
                // held pressure at short cutoff and the boiler blew off unused
                // steam (player report, 9 Dec 2026). pressureRoom below still
                // stops the chest exceeding boiler pressure.
                double requested = BoilerIntakeMass(supplyP, Hp.Chest.Pressure, Hp.MaximumIntake * Clamp01(regulator), dt);
                // Pressure-limited filling; source carries enthalpy, not an
                // arbitrary second boiler/pressure multiplier for the LP stage.
                double pressureRoom = Math.Max(0, supplyP * Hp.Chest.Volume / (Gamma - 1) - Hp.Chest.Energy);
                double mass = Math.Min(requested, pressureRoom / (Cp * supplyT));
                var fresh = new Parcel(mass, mass * Cp * supplyT);
                Hp.Chest.Add(fresh); Hp.Intake += mass; BoilerMass += mass; BoilerEnergy += fresh.Energy;

                double cutoff = minimumCutoff + (maximumCutoff - minimumCutoff) * Clamp01(Math.Abs(reverser));
                double sign = reverser < 0 ? -1 : 1;
                // Each powered unit sweeps and does work at its own wheel speed.
                // Their only steam coupling remains this finite receiver.
                var hpExhaust = Expand(Hp, Math.Max(Atmosphere, Receiver.Pressure), cutoff, hpRpm, sign, dt);
                Receiver.Add(hpExhaust);
                Vent(Hp, cocks, hpCracked, dt);

                double lpMass = BoilerIntakeMass(Receiver.Pressure, Lp.Chest.Pressure, Lp.MaximumIntake, dt);
                lpMass = Math.Min(lpMass, Receiver.Mass * .1);
                double lpRoom = Math.Max(0, Receiver.Pressure * Lp.Chest.Volume / (Gamma - 1) - Lp.Chest.Energy);
                lpMass = Math.Min(lpMass, lpRoom / Math.Max(1, Cp * Receiver.Temperature));
                var transferred = Receiver.Take(lpMass);
                Lp.Chest.Add(transferred); Lp.Intake += transferred.Mass;
                var tail = Expand(Lp, Atmosphere, LpCutoff(cutoff, maximumCutoff), lpRpm, sign, dt);
                AtmosphereMass += tail.Mass; AtmosphereEnergy += tail.Energy;
                Vent(Lp, cocks, lpCracked, dt);
                HeatLoss += Receiver.Cool(dt);
            }
            Hp.Torque /= seconds; Lp.Torque /= seconds;
            Hp.Intake /= seconds; Lp.Intake /= seconds;
            Hp.Exhaust /= seconds; Lp.Exhaust /= seconds;
            Hp.Vent /= seconds; Lp.Vent /= seconds;
        }

        private Parcel Expand(Stage stage, double backPressure, double cutoff, double rpm, double direction, double dt)
        {
            double chestPressure = stage.Chest.Pressure;
            stage.AdmissionPressure = chestPressure;
            if (stage.Chest.Mass <= 1e-12 || chestPressure <= backPressure || cutoff <= 0) return default(Parcel);
            double cut = Math.Max(.001, Math.Min(1, cutoff));
            double revs = Math.Abs(rpm) / 60;
            // Native ReciprocatingSteamEngine.SimulateValveFlow: each stroke's
            // cut-off volume fills by sharing the chest's steam, and no more
            // than the valve's flow for the time it is open (cutoff / revs / 2).
            // The pistons then see the pressure of that steam in the cut-off
            // volume, not full chest pressure. Without this the stage pulled
            // 1.1-1.6x native, up to 2.7x, with identical cylinders
            // (tests/Articulated/AdmissionProbe history, 9 Dec 2026).
            // Two double-acting cylinders: four strokes per revolution.
            // Masses and pressures here use native SteamTables, not this
            // vessel's ideal gas: adiabatic filling leaves the chest near
            // gamma x boiler temperature, where 1 kg gives ~1.5x the native
            // pressure, so flow-limited speeds still over-pulled ~1.4x.
            double cutLitres = stage.SweptPerRevolution / 4 * cut * 1000, chestLitres = stage.Chest.Volume * 1000;
            double chestBar = chestPressure / 100000;
            double nativeChestMass = chestLitres / NativeSpecificVolume(chestBar);
            double perStroke = cutLitres / (cutLitres + chestLitres) * nativeChestMass;
            if (revs > 1e-9) perStroke = Math.Min(perStroke, cut / revs / 2 * stage.MaximumIntake);
            // Native: a stationary crank sees full chest pressure (no stroke fills).
            double pressure = revs <= 1e-9 ? chestPressure : perStroke > 1e-12
                ? Math.Min(chestPressure, NativePressure(cutLitres / perStroke) * 100000) : Atmosphere;
            stage.AdmissionPressure = pressure;
            if (pressure <= backPressure) return default(Parcel);
            // Integral of P dV over admission then polytropic expansion, minus
            // the actual exhaust back-pressure work over the complete stroke.
            double integral = cut + (Math.Pow(cut, Gamma) - cut) / (1 - Gamma);
            double workPerRev = Math.Max(0, (pressure * integral - backPressure) * stage.SweptPerRevolution);
            double wanted = perStroke * 4 * revs * dt;
            var packet = stage.Chest.Take(Math.Min(wanted, stage.Chest.Mass * .1));
            double fraction = wanted > 1e-12 ? packet.Mass / wanted : 1;
            double requestedTorque = stage.MechanicalTorqueRequest == null
                ? direction * workPerRev / (2 * Math.PI)
                : stage.MechanicalTorqueRequest(pressure, backPressure);
            if (!Finite(requestedTorque)) throw new InvalidOperationException("Invalid Meyer mechanical torque request.");
            double targetWork = Math.Abs(requestedTorque) * 2 * Math.PI * revs * dt * fraction;
            // No work may exceed the isentropic enthalpy drop of the steam
            // actually discharged. Leave the remaining energy in HP exhaust.
            double available = packet.Energy * (1 - Math.Pow(backPressure / pressure, (Gamma - 1) / Gamma));
            double work = Math.Min(targetWork, Math.Max(0, available));
            double torque = revs > 1e-9 ? work / (2 * Math.PI * revs * dt) : Math.Abs(requestedTorque);
            stage.Torque += Math.Sign(requestedTorque) * torque * dt;
            stage.Exhaust += packet.Mass;
            packet.Energy -= work; Work += work;
            stage.ExhaustTemperature = packet.Mass > 1e-12 ? packet.Energy / (packet.Mass * Cp) - 273.15 : 25;
            return packet;
        }

        private void Vent(Stage stage, double cocks, bool cracked, double dt)
        {
            double control = Clamp01(cocks) + (cracked ? 5 : 0);
            double mass = .004 * control * Math.Max(0, stage.Chest.Pressure / 100000 - 1) * dt;
            var packet = stage.Chest.Take(Math.Min(mass, stage.Chest.Mass * .1));
            stage.Vent += packet.Mass; stage.VentEnergy += packet.Energy;
            AtmosphereMass += packet.Mass; AtmosphereEnergy += packet.Energy;
        }

        private static double BoilerIntakeMass(double source, double destination, double capacity, double dt) =>
            source <= Math.Max(Atmosphere, destination) ? 0 : capacity * dt;
        // Native SteamTables.SteamSpecificVolume / SteamSpecificVolumeToPressure (bar abs, L/kg).
        private static double NativeSpecificVolume(double bar) => 1720 * Math.Pow(bar, -.951);
        private static double NativePressure(double litresPerKg) => Math.Pow(litresPerKg / 1720, -1.0515248);
        // LP cutoff (James, 9 Dec 2026). Real compounds gave LP a longer cutoff
        // than HP. With one shared cutoff the receiver backed up on short
        // cutoff and HP did little work (Meyer 0.67x, Saxon 0.42x stock at
        // 50 km/h, 25%). LP's cut-off volume is never less than HP's swept
        // volume, so it can take HP's exhaust at about HP release pressure:
        // LP cutoff = max(HP cutoff, HP/LP volume ratio), within maxCutoff.
        internal double LpCutoff(double hpCutoff, double maximumCutoff) =>
            Math.Min(Math.Max(hpCutoff, Hp.SweptPerRevolution / Lp.SweptPerRevolution), Math.Max(hpCutoff, maximumCutoff));
        // Strength of the LP exhaust beat in the terms DV's chuff and smoke
        // readers are tuned for (James, 1 Jan 2027: Saxon silent at half
        // regulator, full gear). Native publishes admission pressure x cutoff,
        // the pressure of one stroke's steam filling its own cylinder. In the
        // far larger LP cylinder the same steam reads near or below 1 bar and
        // the readers go silent. Measure the steam each LP stroke really sends
        // up the chimney in one HP cylinder instead, so equal steam per beat
        // sounds as it does on a simple engine; none discharged is silent.
        internal double BeatBar(Stage stage, double rpm)
        {
            double strokes = 4 * Math.Abs(rpm) / 60;
            if (strokes <= 1e-6 || stage.Exhaust <= 1e-9) return 1;
            return Math.Max(1, NativePressure(Hp.SweptPerRevolution / 4 * 1000 * strokes / stage.Exhaust));
        }
        internal static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
        private static double Clamp01(double value) => Math.Max(0, Math.Min(1, value));
    }
}
