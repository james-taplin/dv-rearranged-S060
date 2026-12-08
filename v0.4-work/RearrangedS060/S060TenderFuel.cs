#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.HUD;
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
    // Coal comes only from the tender: the bunker store stays at zero, and the
    // S060's coal-storage indicator (read by the F4 HUD) shows the tender's coal.
    // Its water-storage indicator shows side tanks and tender together.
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
        private ResourceContainer tenderCoal;
        private Indicator coalGauge;
        private float coalGaugeMax;
        private ResourceContainer shownWater;
        private Indicator waterGauge;
        private float waterGaugeMax;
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
            ResourceContainer Store(string id) =>
                other != null && other.isFrontCoupler && other.train?.carLivery?.id == ShortTenderLivery
                    ? other.train.SimController?.simFlow?.OrderedSimComps.OfType<ResourceContainer>()
                        .SingleOrDefault(c => c.id == id)
                    : null;
            tenderWater = S060MultiplayerSync.IsSimulationAuthority ? Store("water") : null;
            // Display only, so multiplayer clients read it too.
            tenderCoal = Store("coal");
            shownWater = Store("water");
        }

        // The S060's storage indicators are on its streamed external
        // interactables, not the cab interior, so look the indicator up on
        // whichever instance is loaded. The native reader only rewrites it
        // when the empty bunker port changes.
        internal void ShowCoal()
        {
            var fittings = car != null ? car.loadedExternalInteractables : null;
            var reader = fittings != null ? fittings.GetComponent<LocoIndicatorReader>() : null;
            var gauge = reader != null ? reader.tenderCoalLevel : null;
            if (gauge != coalGauge)
            {
                RestoreCoalGauge();
                coalGauge = gauge;
                if (gauge != null) coalGaugeMax = gauge.maxValue;
            }
            if (gauge == null) return;
            float max = tenderCoal != null ? tenderCoal.capacity : coalGaugeMax;
            float amount = tenderCoal != null ? tenderCoal.amountReadOut.Value : 0f;
            if (gauge.maxValue == max && gauge.Value == amount) return;
            gauge.maxValue = max;
            gauge.Value = amount;
        }

        // Runs after the native reader, which rewrites this gauge with the side
        // tanks alone whenever they change. The balance pipe keeps both stores
        // at one fill level, so a needle driven by it reads the same.
        internal void ShowWater()
        {
            var fittings = car != null ? car.loadedExternalInteractables : null;
            var reader = fittings != null ? fittings.GetComponent<LocoIndicatorReader>() : null;
            var gauge = reader != null ? reader.tenderWaterLevel : null;
            if (gauge != waterGauge)
            {
                RestoreWaterGauge();
                waterGauge = gauge;
                if (gauge != null) waterGaugeMax = gauge.maxValue;
            }
            if (gauge == null || water == null) return;
            float max = shownWater != null ? waterGaugeMax + shownWater.capacity : waterGaugeMax;
            float amount = water.amountReadOut.Value + (shownWater != null ? shownWater.amountReadOut.Value : 0f);
            if (gauge.maxValue == max && gauge.Value == amount) return;
            gauge.maxValue = max;
            gauge.Value = amount;
        }

        private void RestoreWaterGauge()
        {
            if (waterGauge != null)
            {
                waterGauge.maxValue = waterGaugeMax;
                if (water != null) waterGauge.Value = water.amountReadOut.Value;
            }
            waterGauge = null;
        }

        private void RestoreCoalGauge()
        {
            if (coalGauge != null) { coalGauge.maxValue = coalGaugeMax; coalGauge.Value = 0f; }
            coalGauge = null;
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
            RestoreCoalGauge();
            RestoreWaterGauge();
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

    // Drives the balance pipe and storage readouts; the fuel owner removes it.
    internal sealed class S060TenderWaterLink : UnityEngine.MonoBehaviour
    {
        internal S060TenderFuel Fuel;
        private void FixedUpdate() => Fuel?.Balance(UnityEngine.Time.fixedDeltaTime);
        private void LateUpdate() { Fuel?.ShowCoal(); Fuel?.ShowWater(); }
    }
}
#endif
