#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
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
        private S060MeyerCapacity stores;
        private S060CompoundGauges gauges;
        private S060FairlieWhistle whistle;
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
            var material=S060FairlieCarChanger.BodyMaterialSource(Parts.Body).sharedMaterials;
            var powered=new List<PoweredWheel>(); Frames=new Transform[2];
            for(int i=0;i<2;i++)
            {
                bool rear=i==0;var bogie=rear?Parts.RearBogie:Parts.FrontBogie;
                var parent=bogie.transform.Find("bogie_car")??throw new InvalidOperationException("Native bogie_car missing.");
                var go=Object.Instantiate(donors[i].gameObject,parent);added.Add(go);go.SetActive(false);
                go.name=rear?"[S060 Fairlie rear]":"[S060 Fairlie front]";var frame=go.transform;Frames[i]=frame;
                frame.localPosition=Vector3.zero;frame.localRotation=S060FairliePlan.Facing(rear);frame.localScale=Vector3.one;
                model.RefitEngine(frame,material,Parts.Body);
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
            appearance.BindRearWindows();
            services=Parts.Car.gameObject.AddComponent<S060FairlieServices>();services.Bind(model,Parts.Car.transform,Frames[1],Frames[0],material);
            appearance.FinishBody(model);
            var rearSteam=S060FairlieRearSteam.Create(Parts.Car.transform,simulation.Flow);added.Add(rearSteam);
            whistle=new S060FairlieWhistle(Parts.Car,simulation.Flow);
            // Reuse the existing finite-receiver compound and unchanged cylinder
            // dimensions. Only the primary boiler/firebox is simulated.
            simulation.Exhaust.SplitFunnels=true;
            simulation.Select(S060EngineMode.Meyer);
            stores=S060MeyerCapacity.ScaleStores(simulation.Flow,IsRestoring,Parts.Car.gameObject,2f);
            gauges=S060CompoundGauges.Attach(Parts.Car,simulation.Flow);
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
            if(gauges!=null&&Attempt(gauges.Release))gauges=null;
            if(stores!=null&&Attempt(stores.Dispose))stores=null;
            if(cab!=null&&Attempt(()=>{cab.Dispose();Object.Destroy(cab);}))cab=null;
            if(appearance!=null&&Attempt(()=>{appearance.Dispose();Object.Destroy(appearance);}))appearance=null;
            if(services!=null&&Attempt(()=>{services.enabled=false;Object.Destroy(services);}))services=null;
            if(lights!=null&&Attempt(lights.Dispose))lights=null;
            foreach(var p in presentation.ToArray())if(Attempt(p.Dispose))presentation.Remove(p);
            if(frontCollision!=null&&Attempt(frontCollision.Dispose))frontCollision=null;
            if(support!=null)Attempt(support.ReleaseCollision);
            if(brakeHeat!=null&&oldBrakeRenderers!=null){brakeHeat.brakeRenderers=oldBrakeRenderers;oldBrakeRenderers=null;}
            if(stockCocks!=null&&Attempt(stockCocks.Dispose))stockCocks=null;
            if(whistle!=null&&Attempt(whistle.Dispose))whistle=null;
            if(simulation!=null)Attempt(()=>{if(simulation.Exhaust!=null)simulation.Exhaust.SplitFunnels=false;simulation.Select(S060EngineMode.Simple);});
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
        private sealed class Joint { internal Transform Frame,Chest,Collar,First;internal S060MeyerExhaustPipe.Bend Bend; internal int Side; internal Vector3 Boiler; }
        private Transform car;private readonly List<Joint> joints=new List<Joint>();
        internal void Bind(S060FairlieModel model,Transform car,Transform front,Transform rear,Material[] materials)
        {
            this.car=car;
            var root=S060FairlieModel.Group(model.BodyRoot.transform,"[Fairlie compound steam connections]").transform;
            // James requested the long receiver/exhaust routes be internal and
            // unmodelled. Their unchanged simulation does not need visual pipes.
            foreach(var frame in new[]{front,rear})foreach(int side in new[]{-1,1})
            {
                bool back=frame==rear;var joint=new Joint{Frame=frame,Side=side};
                joint.Chest=frame.Find("[Fairlie three-axle frame]/Native steam socket "+side)??throw new InvalidOperationException("Native cylinder admission socket missing.");
                var group=S060FairlieModel.Group(root,"Swivel steam joint " +(back?"rear ":"front ")+side).transform;
                var boiler=model.BoilerSocket(side,back);joint.Boiler=boiler+Vector3.down*.110f;
                Vector3[] Circle(float down)
                {
                    var points=new List<Vector3>();var centre=boiler-Vector3.up*down;
                    for(int n=0;n<32;n++)foreach(int edge in new[]{n,n+1}){float angle=edge*2*Mathf.PI/32;points.Add(centre+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.125f);}return points.ToArray();
                }
                var reducer=new Mesh{name="Native boiler wall-profile reducer"};
                S060SteamSleeve.Fit(reducer,model.BoilerSection(side,2.11f,back),model.BoilerSection(side,2.10f,back),Circle(.095f),Circle(.110f));
                DarkPipeUV(reducer);
                model.Draw(group,reducer,materials,"Native boiler neck reducer");
                var collar=S060SteamSleeve.Create(Vector3.zero,.154f,.125f);DarkPipeUV(collar);
                joint.Collar=model.Draw(group,collar,materials,"Native chest admission collar").transform;
                joint.Bend=new S060MeyerExhaustPipe.Bend(.125f);joint.First=model.Draw(group,joint.Bend.Mesh,materials,"Moving chest leg").transform;joint.Bend.Part=joint.First;
                joints.Add(joint);
            }
            S060FairlieCarChanger.BodyMarkers(root.gameObject);LateUpdate();
        }
        private static void DarkPipeUV(Mesh mesh)
        {
            // Fit/Create supply metric UVs, rather than coordinates in the S060
            // body atlas. Keep their unwrap inside the same measured clean steel
            // island used by Meyer authoring (2048px; 4px edge padding).
            // Otherwise the reducer crosses the green cab/tank atlas islands.
            var uv=mesh.uv;var lo=uv[0];var hi=uv[0];
            foreach(var p in uv){lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);}
            var span=hi-lo;var centre=(hi+lo)*.5f;
            float scale=Mathf.Min(122f/Mathf.Max(span.x,.00001f),132f/Mathf.Max(span.y,.00001f))/2048f;
            var steel=new Vector2(1073f/2048f,1-1775f/2048f);
            for(int i=0;i<uv.Length;i++)uv[i]=steel+(uv[i]-centre)*scale;
            mesh.uv=uv;mesh.RecalculateTangents();
        }
        private void LateUpdate()
        {
            if(car==null)return;
            foreach(var joint in joints)
            {
                if(joint.Frame==null)continue;
                var chest=car.InverseTransformPoint(joint.Chest.TransformPoint(Vector3.up*.110f));
                var up=car.InverseTransformDirection(joint.Chest.up);
                joint.Collar.localPosition=car.InverseTransformPoint(joint.Chest.position);
                joint.Collar.localRotation=Quaternion.Inverse(car.rotation)*joint.Chest.rotation*Quaternion.Euler(180,0,0);
                joint.Bend.Move(chest,joint.Boiler,up,Vector3.up);
            }
        }
    }
}
#endif
