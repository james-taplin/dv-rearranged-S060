#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using DV;
using DV.Simulation.Brake;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    internal sealed class S060Fairlie : S060Conversion
    {
        internal override string Name => "0-6+6-0T Double Fairlie compound";
        private S060ArticulatedSimulation simulation;
        private S060FairlieSupport support;
        private S060FairlieModel model;
        private S060IndependentDrive independent;
        private S060StockCocks stockCocks;
        private S060NativeQuartering quartering;
        private S060MeyerLights lights;
        private S060FairlieServices services;
        private S060FairlieCab cab;
        private S060FairlieCarChanger appearance;
        private S060MeyerCollision frontCollision;
        private BrakesOverheatingController brakeHeat;
        private Renderer[] oldBrakeRenderers;
        private readonly List<GameObject> added=new List<GameObject>();
        private readonly List<(GameObject go,bool active)> hidden=new List<(GameObject,bool)>();
        private readonly List<(Renderer r,bool enabled)> renderers=new List<(Renderer,bool)>();
        private readonly List<(Behaviour b,bool enabled)> readers=new List<(Behaviour,bool)>();
        private readonly List<S060ArticulatedPresentation> presentation=new List<S060ArticulatedPresentation>();
        internal Transform[] Frames {get;private set;}
        protected override void Apply()
        {
            simulation=S060ArticulatedSimulation.Ensure(Parts.Car);
            var donors=S060Articulated.Preflight(true);
            quartering=new S060NativeQuartering(Parts.MechanismLeft,Parts.MechanismRight);quartering.Retain();
            support=S060FairlieSupport.For(Parts.Car);support.Apply(IsRestoring);
            stockCocks=new S060StockCocks(Parts.Car);stockCocks.Mute();
            foreach(var mechanism in new[]{Parts.MechanismLeft,Parts.MechanismRight})Hide(mechanism.gameObject);
            for(int i=1;i<=3;i++)Hide(Parts.AxleFor(i).gameObject);
            foreach(var r in Parts.Body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("s060_cylinder_",StringComparison.Ordinal)||r.name.IndexOf("caliper",StringComparison.OrdinalIgnoreCase)>=0||r.name.IndexOf("brake_shoes",StringComparison.OrdinalIgnoreCase)>=0))
            {renderers.Add((r,r.enabled));r.enabled=false;}
            foreach(var r in Parts.Car.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)){readers.Add((r,r.enabled));r.enabled=false;}
            model=new S060FairlieModel();
            var material=Parts.Body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body").sharedMaterials;
            var powered=new List<PoweredWheel>(); Frames=new Transform[2];
            for(int i=0;i<2;i++)
            {
                bool rear=i==0;var bogie=rear?Parts.RearBogie:Parts.FrontBogie;
                var parent=bogie.transform.Find("bogie_car")??throw new InvalidOperationException("Native bogie_car missing.");
                var go=Object.Instantiate(donors[i].gameObject,parent);added.Add(go);go.SetActive(false);
                go.name=rear?"[S060 Fairlie rear]":"[S060 Fairlie front]";var frame=go.transform;Frames[i]=frame;
                frame.localPosition=Vector3.zero;frame.localRotation=S060FairliePlan.Facing(rear);frame.localScale=Vector3.one;
                model.RefitEngine(frame,material);
                foreach(var axle in frame.Cast<Transform>().Where(t=>t.name.StartsWith("[axle]",StringComparison.Ordinal)).OrderBy(t=>t.localPosition.z))
                {
                    var wheel=axle.Cast<Transform>().Single(w=>w.name.Contains("driver R"));
                    var live=Object.Instantiate(Parts.AxleFor(1).gameObject,parent);added.Add(live);live.name="[axle] Fairlie physical " + powered.Count;
                    live.transform.position=axle.position;live.transform.localRotation=Quaternion.identity;
                    foreach(var r in live.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                    var pw=live.GetComponent<PoweredWheel>()??throw new InvalidOperationException("Native powered axle missing.");pw.wheelTransform=wheel;powered.Add(pw);live.SetActive(true);
                    foreach(var inherited in axle.GetComponents<PoweredWheel>())inherited.enabled=false;
                }
                go.SetActive(true);bogie.axles=null;
                string engine=rear?S060EngineMapping.LowPressureId:S060EngineMapping.HighPressureId;
                var effects=new S060ArticulatedPresentation(Parts.Car,go,engine,false,reverseVisual:rear);presentation.Add(effects);effects.UseExternalMotion();effects.Bind();
                if(!simulation.Flow.TryGetPort(engine+".CRANK_ROTATION",out var phase))throw new InvalidOperationException("Fairlie crank port missing.");
                go.AddComponent<S060FairlieMotion>().Bind(frame,phase,rear);
            }
            Physics.Apply(S060FairliePlan.DriverRadius,powered.ToArray(),6,1);
            support.BindCollisionFrame(Frames[0]);
            var collisionRoot=Parts.Car.carColliders.collisionRoot;
            var native=collisionRoot.GetComponentsInChildren<Collider>(true).First(c=>!c.isTrigger);
            frontCollision=S060MeyerCollision.CreateFairlie(collisionRoot,Frames[1],native);frontCollision.BindNativeBogie(Parts.FrontBogie);frontCollision.BindNativeContacts(Parts.Car.CollisionInfoDispenser);
            appearance=Parts.Car.gameObject.AddComponent<S060FairlieCarChanger>();appearance.Bind(Parts.Car,Parts.Body);
            model.BuildBody(Parts.Car.transform,Parts.Body,appearance.AttachFixed);
            cab=Parts.Car.gameObject.AddComponent<S060FairlieCab>();cab.Bind(Parts.Car,appearance);
            brakeHeat=Parts.Car.GetComponent<BrakesOverheatingController>();
            if(brakeHeat==null)throw new InvalidOperationException("Native brake heat controller missing.");
            oldBrakeRenderers=brakeHeat.brakeRenderers;brakeHeat.brakeRenderers=oldBrakeRenderers.Concat(model.BrakeRenderers).Distinct().ToArray();
            var end=new GameObject("[Fairlie rigid rear lamp datum]");added.Add(end);end.transform.SetParent(Parts.Car.transform,false);end.transform.localPosition=new Vector3(0,0,MeyerPlan.RearCentre);
            lights=S060MeyerLights.BindFairlieDrawgear(Parts.Car.transform,Parts.Body,end.transform,support.RearOffset);
            appearance.BindLights(Parts.Body);
            services=Parts.Car.gameObject.AddComponent<S060FairlieServices>();services.Bind(model,Parts.Car.transform,Frames[1],Frames[0],material);
            appearance.FinishBody(model);
            // Reuse the existing finite-receiver compound and unchanged cylinder
            // dimensions. Only the primary boiler/firebox is simulated.
            simulation.Select(S060EngineMode.Meyer);
            var groups=new S060IndependentDrive.Definition[2];
            for(int i=0;i<2;i++)
            {
                var contacts=new int[Parts.Car.Bogies.Length];
                foreach(var pw in powered.Where(w=>w.wheelTransform.IsChildOf(Frames[i])))
                {int b=Array.FindIndex(Parts.Car.Bogies,bogie=>pw.transform.IsChildOf(bogie.transform));if(b<0)throw new InvalidOperationException("Fairlie powered contact has no native bogie.");contacts[b]++;}
                groups[i]=new S060IndependentDrive.Definition{Slot=i==0?simulation.Bank.LowPressure:simulation.Bank.HighPressure,EngineRoot=Frames[i],Contacts=contacts,Radius=S060FairliePlan.DriverRadius,Role=i==0?"Fairlie LP/rear":"Fairlie HP/front"};
            }
            independent=S060IndependentDrive.Attach(Parts.Car,simulation,groups);
        }
        private void Hide(GameObject go){hidden.Add((go,go.activeSelf));go.SetActive(false);}
        protected override void ReleasePresentationMeshes(){appearance?.Dispose();lights?.ReleaseMeshes();model?.Dispose();}
        protected override void Undo()
        {
            var errors=new List<Exception>();bool Attempt(Action action){try{action();return true;}catch(Exception ex){errors.Add(ex);return false;}}
            if(independent!=null&&Attempt(()=>{independent.Release();Object.Destroy(independent);}))independent=null;
            if(cab!=null&&Attempt(()=>{cab.Dispose();Object.Destroy(cab);}))cab=null;
            if(appearance!=null&&Attempt(()=>{appearance.Dispose();Object.Destroy(appearance);}))appearance=null;
            if(services!=null&&Attempt(()=>{services.enabled=false;Object.Destroy(services);}))services=null;
            if(lights!=null&&Attempt(lights.Dispose))lights=null;
            foreach(var p in presentation.ToArray())if(Attempt(p.Dispose))presentation.Remove(p);
            if(frontCollision!=null&&Attempt(frontCollision.Dispose))frontCollision=null;
            if(support!=null)Attempt(support.ReleaseCollision);
            if(brakeHeat!=null&&oldBrakeRenderers!=null){brakeHeat.brakeRenderers=oldBrakeRenderers;oldBrakeRenderers=null;}
            if(stockCocks!=null&&Attempt(stockCocks.Dispose))stockCocks=null;
            if(simulation!=null)Attempt(()=>simulation.Select(S060EngineMode.Simple));
            Attempt(Physics.Restore);
            foreach(var frame in Frames??Array.Empty<Transform>())if(frame!=null)frame.gameObject.SetActive(false);
            if(model!=null&&Attempt(model.Dispose))model=null;
            foreach(var h in hidden.ToArray())if(Attempt(()=>{if(h.go!=null)h.go.SetActive(h.active);}))hidden.Remove(h);
            foreach(var h in renderers.ToArray())if(Attempt(()=>{if(h.r!=null)h.r.enabled=h.enabled;}))renderers.Remove(h);
            foreach(var h in readers.ToArray())if(Attempt(()=>{if(h.b!=null)h.b.enabled=h.enabled;}))readers.Remove(h);
            if(quartering!=null&&Attempt(quartering.Dispose))quartering=null;
            if(errors.Count==0)
            {
                foreach(var go in added.ToArray())if(Attempt(()=>{if(go!=null){go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}}))added.Remove(go);
                if(support!=null&&Attempt(support.Restore))support=null;
            }
            Parts.FrontBogie.axles=Parts.RearBogie.axles=null;
            if(errors.Count>0)throw new AggregateException("Fairlie restoration failed; owner retained for retry.",errors);
        }
    }

    [DefaultExecutionOrder(150)]
    internal sealed class S060FairlieServices : MonoBehaviour
    {
        private sealed class Joint { internal Transform Frame,First,Second,Ball; internal int Side; internal Vector3 Socket; }
        private S060FairlieModel model;private Transform car;private readonly List<Joint> joints=new List<Joint>();
        internal void Bind(S060FairlieModel model,Transform car,Transform front,Transform rear,Material[] materials)
        {
            this.model=model;this.car=car;
            var root=S060FairlieModel.Group(model.BodyRoot.transform,"[Fairlie compound steam connections]").transform;
            foreach(int side in new[]{-1,1})model.Tube(root,side<0?"HP to LP receiver trunk":"LP exhaust to working front smokebox",new[]{new Vector3(side*1.48f,1.54f,2.75f),new Vector3(side*1.48f,1.54f,-7.55f)},side<0?.055f:.075f,materials);
            foreach(var frame in new[]{front,rear})foreach(int side in new[]{-1,1})
            {
                bool back=frame==rear;var joint=new Joint{Frame=frame,Side=side,Socket=new Vector3((back?-side:side)*1.48f,1.54f,back?-7.55f:2.75f)};
                var group=S060FairlieModel.Group(root,"Swivel steam joint " +(back?"rear ":"front ")+side).transform;
                joint.First=model.Tube(group,"Moving chest leg",new[]{Vector3.zero,Vector3.forward},.055f,materials).transform;
                joint.Second=model.Tube(group,"Swivel leg",new[]{Vector3.zero,Vector3.forward},.055f,materials).transform;
                joint.Ball=model.Draw(group,S060MeyerExhaustPipe.JointMesh(.075f),materials,"Spherical steam union").transform;joints.Add(joint);
            }
            LateUpdate();
        }
        private void LateUpdate()
        {
            if(car==null)return;
            foreach(var joint in joints)
            {
                if(joint.Frame==null)continue;
                var chest=car.InverseTransformPoint(joint.Frame.TransformPoint(new Vector3(joint.Side*1.075f,1.20f,3.0f)));
                var elbow=new Vector3(chest.x,1.54f,chest.z);
                Fit(joint.First,chest,elbow);Fit(joint.Second,elbow,joint.Socket);joint.Ball.localPosition=elbow;
            }
            model.RefreshPaint();
        }
        private static void Fit(Transform part,Vector3 from,Vector3 to)
        {var delta=to-from;part.localPosition=from;part.localRotation=Quaternion.FromToRotation(Vector3.forward,delta);part.localScale=new Vector3(1,1,delta.magnitude);}
    }
}
#endif
