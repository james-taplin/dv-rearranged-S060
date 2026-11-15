#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using LocoSim.Definitions;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS060
{
    // Native vessel/ports are retained. This follows the existing S282 factory-
    // derived cache method; effective water space is explicitly an estimate.
    internal sealed class S060XvHtvPlant : IDisposable
    {
        internal const float EffectiveLength=7.5f, CapacityMultiplier=.80f;
        private readonly List<(FieldInfo field,object value)> definitions=new List<(FieldInfo,object)>(),caches=new List<(FieldInfo,object)>();
        private BoilerDefinition definition;
        private Boiler boiler;
        private TrainCar car;
        private bool disposed;
        private static readonly string[] CacheNames={"totalVolume","aspectRatio","exteriorThermalConductance","spawnWaterMass","waterConsumptionMultiplier"};
        private static readonly FieldInfo Vessel=AccessTools.Field(typeof(Boiler),"vessel");
        internal static S060XvHtvPlant Apply(TrainCar car)
        {
            var p=new S060XvHtvPlant{car=car};
            try{p.Configure();return p;}catch{p.Dispose();throw;}
        }
        private void Configure()
        {
            definition=car.SimController.connectionsDefinition.executionOrder.OfType<BoilerDefinition>().Single();
            if(!definition.transform.IsChildOf(car.transform))throw new InvalidOperationException("XV HTV boiler definition must be instance-owned.");
            boiler=car.SimController.simFlow.OrderedSimComps.OfType<Boiler>().Single();
            var current=(WaterPressureVessel)Vessel.GetValue(boiler);
            if(S060MultiplayerSync.IsSimulationAuthority && current.pressure>16.01f)throw new InvalidOperationException("Let the boiler fall below 15 bar gauge before selecting XV HTV.");
            foreach(var name in new[]{"diameter","length","capacityMultiplier","spawnWaterLevel","safetyValveOpeningPressure","safetyValveClosingPressure","waterConsumptionMultiplier"})
            {var f=AccessTools.Field(typeof(BoilerDefinition),name);definitions.Add((f,f.GetValue(definition)));}
            foreach(var name in CacheNames){var f=AccessTools.Field(typeof(Boiler),name);caches.Add((f,f.GetValue(boiler)));}
            definition.diameter=S060XvHtvPlan.BoilerDiameter;definition.length=EffectiveLength;definition.capacityMultiplier=CapacityMultiplier;
            var fire=car.SimController.connectionsDefinition.executionOrder.OfType<FireboxDefinition>().Single();
            definition.spawnWaterLevel=S060XvHtvPlan.BoilerDesignContents-fire.DefaultMassValue();
            definition.safetyValveOpeningPressure=16f;definition.safetyValveClosingPressure=15.5f;
            // Historical stores use one litre per litre injected. The native
            // S060's gameplay 2x tank-water consumption is not inherited here.
            definition.waterConsumptionMultiplier=1f;
            var derived=new Boiler(definition);
            if(!S060MultiplayerSync.IsSimulationAuthority)
            {
                // Match local vessel dimensions, but leave replicated water,
                // pressure and energy outputs entirely to native Multiplayer.
                foreach(var c in caches)c.field.SetValue(boiler,c.field.GetValue(derived));
                return;
            }
            float old=(float)caches[0].value,next=(float)caches[0].field.GetValue(derived);
            var resized=Resize(current,old,next);
            float level=resized.waterVolume/next+(EffectiveLength/definition.diameter)*.5f*Mathf.Tan(-boiler.angleExtIn.Value*Mathf.Deg2Rad);
            if(resized.mass>0&&level<definition.crownSheetNormalizedWaterLevel)throw new InvalidOperationException("Add boiler water or use level track before selecting XV HTV.");
            foreach(var c in caches)c.field.SetValue(boiler,c.field.GetValue(derived));
            Vessel.SetValue(boiler,resized);Publish();
        }
        internal static WaterPressureVessel Resize(WaterPressureVessel source,float before,float after)
        {
            bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
            if(source==null||!Finite(before)||!Finite(after)||before<=0||after<=0||!Finite(source.mass)||source.mass<0||!Finite(source.enthalpy)||!Finite(source.pressure)||!Finite(source.waterVolume))throw new InvalidOperationException("Invalid native XV HTV boiler state.");
            float ratio=after/before;var next=new WaterPressureVessel(after,source.pressure,source.mass*ratio){enthalpy=source.enthalpy*ratio};next.Update();
            if(!Finite(next.pressure)||!Finite(next.waterTemp)||!Finite(next.waterVolume)||next.waterVolume/after>=.95f)throw new InvalidOperationException("XV HTV boiler would be overfilled.");
            return next;
        }
        private void Publish()
        {
            var v=(WaterPressureVessel)Vessel.GetValue(boiler);
            boiler.pressureReadOut.Value=v.pressure;boiler.temperatureReadOut.Value=v.waterTemp;boiler.enthalpyReadOut.Value=v.enthalpy*1000f;
            AccessTools.Method(typeof(Boiler),"SimulateWaterLevel").Invoke(boiler,new object[]{0f});
        }
        public void Dispose()
        {
            if(disposed)return;
            if(boiler!=null&&caches.Count>0)
            {
                if(!S060MultiplayerSync.IsSimulationAuthority)
                {
                    foreach(var d in definitions)d.field.SetValue(definition,d.value);
                    foreach(var c in caches)c.field.SetValue(boiler,c.value);
                    definitions.Clear();caches.Clear();disposed=true;return;
                }
                var v=(WaterPressureVessel)Vessel.GetValue(boiler);float now=(float)caches[0].field.GetValue(boiler),original=(float)caches[0].value;
                var resized=Resize(v,now,original);
                foreach(var d in definitions)d.field.SetValue(definition,d.value);
                foreach(var c in caches)c.field.SetValue(boiler,c.value);
                Vessel.SetValue(boiler,resized);Publish();
            }
            definitions.Clear();caches.Clear();disposed=true;
        }
    }
}
#endif
