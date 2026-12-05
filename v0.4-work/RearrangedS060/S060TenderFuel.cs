#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.PitStops;
using DV.Simulation.Cars;
using HarmonyLib;
using LocoSim.Implementations;
using LocoSim.Resources;

namespace RearrangedS060
{
    // B99's S060 boiler uses writable/read-only port references for feedwater.
    // Point the same references at the coupled tender's native container.
    internal sealed class S060TenderFuel : IDisposable
    {
        private const string ShortTenderLivery = "RearrangedS282_ShortenedTender";
        private static readonly System.Reflection.FieldInfo CapacityField =
            AccessTools.Field(typeof(ResourceContainer), nameof(ResourceContainer.capacity));

        private readonly TrainCar car;
        private readonly List<(ResourceContainer container, float capacity, float amount,
            Action<float> refill, Action<float> consume)> stores =
            new List<(ResourceContainer, float, float, Action<float>, Action<float>)>();
        private Coupler rear;
        private ResourceContainer water;
        private PortReference boilerWater, boilerConsume;
        private bool applied;

        internal S060TenderFuel(TrainCar car) { this.car = car; }

        internal void Apply()
        {
            var controller = car.SimController;
            var components = controller.simFlow.OrderedSimComps;
            water = components.OfType<ResourceContainer>().Single(c => c.id == "water");
            var coal = components.OfType<ResourceContainer>().Single(c => c.id == "coal");
            var references = components.Single(c => c.id == "boiler").GetAllPortReferences();
            boilerWater = references.Single(p => p.id == "boiler.WATER");
            boilerConsume = references.Single(p => p.id == "boiler.WATER_CONSUMPTION");
            if (boilerWater.port != water.amountReadOut || boilerConsume.port != water.consumeExtIn)
                throw new InvalidOperationException("Native S060 boiler water connections do not match the tender conversion.");

            // The stock container divides by capacity in its refill and consume
            // handlers. Zero-capacity stores must swallow these writes instead.
            foreach (var store in new[] { water, coal })
            {
                Action<float> refill = value => { if (value != 0f) store.refillExtIn.Value = 0f; };
                Action<float> consume = value => { if (value != 0f) store.consumeExtIn.Value = 0f; };
                stores.Add((store, store.capacity, store.amountReadOut.Value, refill, consume));
                store.refillExtIn.ValueUpdatedInternally -= store.OnRefillValueUpdated;
                store.consumeExtIn.ValueUpdatedInternally -= store.OnConsumptionValueUpdated;
                store.refillExtIn.ValueUpdatedInternally += refill;
                store.consumeExtIn.ValueUpdatedInternally += consume;
                SetStore(store, 0f, 0f);
            }
            RefreshServicing();
            rear = car.rearCoupler;
            rear.Coupled += OnCoupled;
            rear.Uncoupled += OnUncoupled;
            Connect(rear.coupledTo);
        }

        internal void Commit() => applied = true;

        private static void SetStore(ResourceContainer store, float capacity, float amount)
        {
            CapacityField.SetValue(store, capacity);
            store.capacityReadOutPort.Value = capacity;
            store.amountReadOut.Value = amount;
            store.normalizedReadOutPort.Value = capacity == 0f ? 0f : amount / capacity;
        }

        private void OnCoupled(object sender, CoupleEventArgs args) => Connect(args.otherCoupler);
        private void OnUncoupled(object sender, UncoupleEventArgs args) => Connect(null);

        private void Connect(Coupler other)
        {
            ResourceContainer source = null;
            if (other != null && other.isFrontCoupler && other.train?.carLivery?.id == ShortTenderLivery &&
                S060MultiplayerSync.IsSimulationAuthority)
                source = other.train.SimController?.simFlow?.OrderedSimComps.OfType<ResourceContainer>()
                    .SingleOrDefault(c => c.id == "water");
            boilerWater.port = (source ?? water).amountReadOut;
            boilerConsume.port = (source ?? water).consumeExtIn;
        }

        private void RefreshServicing()
        {
            if (car == null) return;
            var pit = car.GetComponent<SimulatedCarPitStopParameters>()?.GetCarPitStopParameters();
            foreach (var entry in stores)
                if (pit != null && pit.TryGetValue(entry.container.resourceType.ConvertToDVResource(), out var data))
                    data.maxValue = entry.container.capacity;
            if (car.SimController?.resourceContainerController != null)
                car.massController?.UpdateTrainCarMass();
        }

        public void Dispose()
        {
            if (rear != null)
            {
                rear.Coupled -= OnCoupled;
                rear.Uncoupled -= OnUncoupled;
                Connect(null);
            }
            rear = null;
            foreach (var (store, capacity, amount, refill, consume) in stores)
            {
                store.refillExtIn.ValueUpdatedInternally -= refill;
                store.consumeExtIn.ValueUpdatedInternally -= consume;
                SetStore(store, capacity, applied ? 0f : amount);
                store.refillExtIn.ValueUpdatedInternally += store.OnRefillValueUpdated;
                store.consumeExtIn.ValueUpdatedInternally += store.OnConsumptionValueUpdated;
            }
            RefreshServicing();
            stores.Clear();
        }
    }

}
#endif
