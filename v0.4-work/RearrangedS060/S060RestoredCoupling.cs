#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using UnityEngine;

namespace RearrangedS060
{
    // DV couples a loaded consist in the load frame and samples both coupler
    // transforms once, when it creates the joint. A longer layout applied on a
    // later frame moves the anchor, but not that joint, and the vehicle behind
    // is then drawn in to the stock spacing. Remake the joint at the new anchor.
    //
    // Both calls are the native chain-interaction path, which leaves the air
    // hose, cocks and the parked end's chain state alone. The new joint starts
    // at the vehicles' actual distance, so remaking it does not jolt them.
    internal sealed class S060RestoredCoupling
    {
        private readonly List<(Coupler coupler, Vector3 position)> before = new List<(Coupler, Vector3)>();

        private S060RestoredCoupling() { }

        internal static S060RestoredCoupling Capture(TrainCar car)
        {
            var result = new S060RestoredCoupling();
            foreach (var coupler in new[] { car.frontCoupler, car.rearCoupler })
                if (coupler != null && coupler.IsCoupled())
                    result.before.Add((coupler, car.transform.InverseTransformPoint(coupler.transform.position)));
            return result;
        }

        internal void Remake(TrainCar car)
        {
            foreach (var (coupler, position) in before)
            {
                var other = coupler != null ? coupler.coupledTo : null;
                if (other == null || other.train == null) continue;
                float moved = Vector3.Distance(position, car.transform.InverseTransformPoint(coupler.transform.position));
                if (moved < .001f) continue;
                try
                {
                    // Only one end owns the joint and the attached chain state.
                    var owner = coupler.rigidCJ != null ? coupler : other;
                    var partner = owner == coupler ? other : coupler;
                    bool tight = owner.IsTightened();
                    owner.Uncouple(playAudio: false, viaChainInteraction: true);
                    UnityEngine.Physics.SyncTransforms();
                    owner.CoupleTo(partner, playAudio: false, viaChainInteraction: true);
                    if (tight) owner.SetChainTight(true);
                    Main.Logger.Log(car.ID + ": remade the restored coupling to " + other.train.ID + " after its anchor moved " + moved.ToString("F3") + " m.");
                }
                catch (Exception ex) { Main.Logger.LogException(car.ID + ": the restored coupling could not be remade; uncouple and recouple it by hand", ex); }
            }
        }
    }
}
#endif
