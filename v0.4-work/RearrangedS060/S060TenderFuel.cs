#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.PitStops;
using DV.Simulation.Cars;
using HarmonyLib;
using LocoSim.Implementations;
using LocoSim.Resources;
using UnityEngine;

namespace RearrangedS060
{
    // The S060 keeps its native side tanks, hatches and fill points (James,
    // 2026-12-07); the boiler draws from them as on stock. While the
    // shortened tender is coupled, a balance pipe moves water between its
    // container and the side tanks through their native refill/consume ports
    // until both are at the same fill level, so filling either fills both.
    // Coal comes only from the tender: the bunker store stays at zero.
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
        private ResourceContainer tenderWater;
        private S060TenderWaterLink link;
        private bool applied;

        internal S060TenderFuel(TrainCar car) { this.car = car; }

        internal void Apply()
        {
            var controller = car.SimController;
            var components = controller.simFlow.OrderedSimComps;
            water = components.OfType<ResourceContainer>().Single(c => c.id == "water");
            var coal = components.OfType<ResourceContainer>().Single(c => c.id == "coal");

            // The stock container divides by capacity in its refill and consume
            // handlers. Zero-capacity stores must swallow these writes instead.
            foreach (var store in new[] { coal })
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
            link = car.gameObject.AddComponent<S060TenderWaterLink>();
            link.Fuel = this;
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
            tenderWater = source;
        }

        // Balance pipe: up to FlowRate litres per second, toward equal fill
        // levels. Uses the containers' own refill/consume ports, so their
        // clamping, readouts and saves stay native.
        internal const float FlowRate = 150f;

        internal void Balance(float dt)
        {
            var tender = tenderWater;
            if (tender == null || water == null || dt <= 0f || water.capacity <= 0f || tender.capacity <= 0f) return;
            if (!S060MultiplayerSync.IsSimulationAuthority) return;
            float loco = water.amountReadOut.Value, store = tender.amountReadOut.Value;
            float level = (loco + store) / (water.capacity + tender.capacity);
            float move = Mathf.Clamp(level * water.capacity - loco, -FlowRate * dt, FlowRate * dt);
            move = Mathf.Clamp(move, -loco, store);
            if (Mathf.Abs(move) < .01f) return;
            if (move > 0f) { tender.consumeExtIn.Value = move; water.refillExtIn.Value = move; }
            else { water.consumeExtIn.Value = -move; tender.refillExtIn.Value = -move; }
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
            if (link != null) { link.Fuel = null; UnityEngine.Object.Destroy(link); link = null; }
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

    // Drives the balance pipe from the frame loop; the fuel owner removes it.
    internal sealed class S060TenderWaterLink : UnityEngine.MonoBehaviour
    {
        internal S060TenderFuel Fuel;
        private void FixedUpdate() => Fuel?.Balance(UnityEngine.Time.fixedDeltaTime);
    }
}
#endif
