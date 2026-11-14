#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV.Simulation.Brake;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS060
{
    internal sealed class S060XvHtv : S060Conversion
    {
        internal override string Name=>"0-6-6-0T Saxon XV HTV sketch";
        private S060ArticulatedSimulation simulation;
        private S060XvHtvSupport support;
        private S060XvHtvModel model;
        private S060CarChangerBodywork appearance;
        private S060IndependentDrive independent;
        private S060MeyerCapacity capacity;
        private S060XvHtvBunker bunker;
        private S060XvHtvPresentation presentation;
        private S060XvHtvSkin skin;
        private S060XvHtvHatches hatches;
        private readonly S060XvHtvMotion[] motions=new S060XvHtvMotion[2];
        private S060NativeQuartering quartering;
        private S060StockCocks stockCocks;
        private BrakesOverheatingController brakeHeat;
        private Renderer[] originalBrakes;
        private readonly List<S060DryopeEffects> effects=new List<S060DryopeEffects>();
        private readonly List<GameObject> physical=new List<GameObject>();
        private readonly List<(GameObject go,bool active)> hidden=new List<(GameObject,bool)>();
        private readonly List<(Renderer r,bool enabled)> renderers=new List<(Renderer,bool)>();
        private readonly List<(Behaviour b,bool enabled)> readers=new List<(Behaviour,bool)>();
        internal Transform[] Frames {get;private set;}
        protected override void Apply()
        {
            simulation=S060ArticulatedSimulation.Ensure(Parts.Car);
            quartering=new S060NativeQuartering(Parts.MechanismLeft,Parts.MechanismRight);quartering.Retain();
            support=S060XvHtvSupport.For(Parts.Car);support.Apply(IsRestoring);
            stockCocks=new S060StockCocks(Parts.Car);stockCocks.Mute();
            foreach(var m in new[]{Parts.MechanismLeft,Parts.MechanismRight})Hide(m.gameObject);
            for(int i=1;i<=3;i++)Hide(Parts.AxleFor(i).gameObject);
            foreach(var r in Parts.Car.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)){readers.Add((r,r.enabled));r.enabled=false;}
            var source=Parts.Body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body");
            model=new S060XvHtvModel();var template=model.Build(Parts.Body,source.sharedMaterial,support.FrontShift);
            appearance=S060CarChangerBodywork.AttachPrefab(Parts.Car,Parts.Body,template,"XV HTV sketch DVCC");
            presentation=S060XvHtvPresentation.Attach(Parts.Car,Parts.Body,support.FrontShift);
            hatches=S060XvHtvHatches.Attach(Parts.Car,support.FrontShift);
            skin=S060XvHtvSkin.Attach(Parts.Car,appearance.Root,source);
            renderers.AddRange(S060XvHtvFixtures.HideReplaced(Parts.Body));
            Frames=new[]{appearance.Root.Find("Rear HP fixed engine"),appearance.Root.Find("Front LP fixed engine")};
            var powered=new List<PoweredWheel>();
            for(int group=0;group<2;group++)
            {
                var bogie=group==0?Parts.RearBogie:Parts.FrontBogie;
                var parent=bogie.transform.Find("bogie_car")??throw new InvalidOperationException("Native bogie_car missing.");
                for(int i=0;i<3;i++)
                {
                    var axle=Object.Instantiate(Parts.AxleFor(1).gameObject,parent);physical.Add(axle);axle.name="[axle] XV HTV "+group+" "+i;
                    axle.transform.position=Parts.Car.transform.TransformPoint(new Vector3(0,.70f,S060XvHtvPlan.AxleZ(group,i)));
                    foreach(var r in axle.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                    var pw=axle.GetComponent<PoweredWheel>()??throw new InvalidOperationException("Native powered axle missing.");
                    pw.wheelTransform=Frames[group].Find("Moving/Axle "+i+"/Wheel 1");powered.Add(pw);axle.SetActive(true);
                }
                bogie.axles=null;
            }
            Physics.Apply(S060XvHtvPlan.Radius,powered.ToArray(),6,1f);
            capacity=S060MeyerCapacity.ApplyFor(simulation.Flow,IsRestoring,Parts.Car.gameObject,S060XvHtvPlan.Water,S060XvHtvPlan.Coal);
            bunker=S060XvHtvBunker.Attach(Parts.Car);
            simulation.Select(S060EngineMode.XvHtv);
            var groups=new S060IndependentDrive.Definition[2];
            for(int group=0;group<2;group++)
            {
                bool rear=group==0;var bogie=rear?Parts.RearBogie:Parts.FrontBogie;var contacts=new int[Parts.Car.Bogies.Length];contacts[Array.IndexOf(Parts.Car.Bogies,bogie)]=3;
                var slot=rear?simulation.Bank.HighPressure:simulation.Bank.LowPressure;
                groups[group]=new S060IndependentDrive.Definition{Slot=slot,EngineRoot=Frames[group],Contacts=contacts,Radius=.70f,Role=rear?"XV HTV rear HP":"XV HTV front LP"};
                var phase=slot.crankRotationReadOut??throw new InvalidOperationException("XV HTV native crank phase is unavailable.");
                motions[group]=Parts.Car.gameObject.AddComponent<S060XvHtvMotion>();
                motions[group].Bind(Frames[group],Parts.Car.transform,bogie,phase,group);
                effects.Add(S060DryopeEffects.BindStage(Parts.Car,Frames[group].gameObject,rear?S060EngineMapping.HighPressureId:S060EngineMapping.LowPressureId,Frames[group].Find("Fixed")));
            }
            independent=S060IndependentDrive.Attach(Parts.Car,simulation,groups);
            brakeHeat=Parts.Car.GetComponent<BrakesOverheatingController>();
            if(brakeHeat==null)throw new InvalidOperationException("Native brake heating is unavailable.");
            originalBrakes=brakeHeat.brakeRenderers;
            brakeHeat.brakeRenderers=appearance.Root.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("Brake shoe ",StringComparison.Ordinal)).ToArray();
        }
        internal Dictionary<int,Transform> OilSeats()
        {
            var result=new Dictionary<int,Transform>();
            foreach(bool left in new[]{true,false})
            {
                int side=left?-1:1;var circuits=S060OilingTopology.SideCircuits(S060Arrangement.XvHtv,left);
                for(int i=0;i<6;i++)result.Add(circuits[i],motions[i/3].OilSeat(i%3,side));
            }
            return result;
        }
        private void Hide(GameObject go){hidden.Add((go,go.activeSelf));go.SetActive(false);}
        protected override void ReleasePresentationMeshes(){foreach(var motion in motions)if(motion!=null)motion.enabled=false;appearance?.Dispose();model?.Dispose();}
        protected override void Undo()
        {
            var errors=new List<Exception>();bool Attempt(Action a){try{a();return true;}catch(Exception e){errors.Add(e);return false;}}
            for(int i=0;i<motions.Length;i++)if(motions[i]!=null&&Attempt(()=>{motions[i].enabled=false;S060FairlieCarChanger.DestroyOwned(motions[i]);}))motions[i]=null;
            if(independent!=null&&Attempt(()=>{independent.Release();S060FairlieCarChanger.DestroyOwned(independent);}))independent=null;
            foreach(var e in effects.ToArray())if(Attempt(e.Dispose))effects.Remove(e);
            if(brakeHeat!=null&&originalBrakes!=null){brakeHeat.brakeRenderers=originalBrakes;originalBrakes=null;}
            if(hatches!=null&&Attempt(()=>{hatches.Dispose();S060FairlieCarChanger.DestroyOwned(hatches);}))hatches=null;
            if(presentation!=null&&Attempt(presentation.Dispose))presentation=null;
            if(appearance!=null&&Attempt(appearance.Dispose))appearance=null;
            if(skin!=null&&Attempt(()=>{skin.Dispose();S060FairlieCarChanger.DestroyOwned(skin);}))skin=null;
            if(model!=null&&Attempt(model.Dispose))model=null;
            foreach(var go in physical.ToArray())if(Attempt(()=>{if(go!=null){go.SetActive(false);S060FairlieCarChanger.DestroyOwned(go);}}))physical.Remove(go);
            if(capacity!=null&&Attempt(capacity.Dispose))capacity=null;
            if(bunker!=null&&Attempt(()=>{bunker.Dispose();S060FairlieCarChanger.DestroyOwned(bunker);}))bunker=null;
            if(simulation!=null)Attempt(()=>simulation.Select(S060EngineMode.Simple));Attempt(Physics.Restore);
            foreach(var h in hidden.ToArray())if(Attempt(()=>{if(h.go!=null)h.go.SetActive(h.active);}))hidden.Remove(h);
            foreach(var h in renderers.ToArray())if(Attempt(()=>{if(h.r!=null)h.r.enabled=h.enabled;}))renderers.Remove(h);
            foreach(var h in readers.ToArray())if(Attempt(()=>{if(h.b!=null)h.b.enabled=h.enabled;}))readers.Remove(h);
            if(quartering!=null&&Attempt(quartering.Dispose))quartering=null;
            if(stockCocks!=null&&Attempt(stockCocks.Dispose))stockCocks=null;
            if(support!=null&&Attempt(support.Restore))support=null;
            Parts.FrontBogie.axles=Parts.RearBogie.axles=null;
            if(errors.Count>0)throw new AggregateException("XV HTV restoration incomplete; owner retained for retry.",errors);
        }
    }
}
#endif
