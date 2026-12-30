#if B99_S060_FUNCTIONAL
using System;
using System.Linq;
using DV.Simulation.Cars;
using LocoSim.Implementations;

namespace RearrangedS060
{
    // James (9 Dec 2026): an arrangement chosen through the mod always starts
    // with full coal and water. Capacity changes run first (S060MeyerCapacity):
    // a smaller store has already discarded its excess when the larger
    // arrangement was removed, so only filling remains here. Saved-game
    // restores keep their saved amounts; clients mirror the host.
    internal static class S060Stores
    {
        internal static void Fill(TrainCar car)
        {
            if (car == null || !S060MultiplayerSync.IsSimulationAuthority) return;
            var flow = car.SimController?.simFlow;
            if (flow == null) return;
            bool changed = false;
            foreach (var container in flow.OrderedSimComps.OfType<ResourceContainer>().Where(c => c.id == "water" || c.id == "coal"))
            {
                float capacity = container.capacity;
                if (!(capacity > 0f) || container.amountReadOut.Value >= capacity) continue;
                container.amountReadOut.Value = capacity;
                container.normalizedReadOutPort.Value = 1f;
                changed = true;
            }
            // Native mass refreshes on a two-minute timer; apply the full stores now.
            if (changed && car.SimController?.resourceContainerController != null && car.massController != null)
                car.massController.UpdateTrainCarMass();
        }
    }
}
#endif
