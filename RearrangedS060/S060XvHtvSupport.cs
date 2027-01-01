#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS060
{
    // One native car, two native track-following carriers. The visible engine
    // frames remain rigid. Carrier yaw is an explicit guidance approximation.
    internal sealed class S060XvHtvSupport : MonoBehaviour
    {
        private sealed class Home {internal Bogie bogie;internal Vector3 start,anchor;internal Quaternion rotation;}
        private readonly List<Home> homes=new List<Home>();
        private readonly List<(Transform part,Vector3 position)> moved=new List<(Transform,Vector3)>();
        private readonly List<(ChainCouplerInteraction chain,Vector3 position)> chains=new List<(ChainCouplerInteraction,Vector3)>();
        private readonly List<(MeshFilter f,Mesh original,Mesh copy)> fittings=new List<(MeshFilter,Mesh,Mesh)>();
        private readonly List<GameObject> added=new List<GameObject>();
        private TrainCar car;private Bounds bounds;private Vector3 frontAnchor,rearAnchor,centreOfMass;
        private float interCoupler,logicLength,dryMass;
        private S060XvHtvPlant plant;
        internal bool Active {get;private set;}
        internal float FrontShift {get;private set;}
        internal static S060XvHtvSupport For(TrainCar car)
        {var p=car.GetComponent<S060XvHtvSupport>()??car.gameObject.AddComponent<S060XvHtvSupport>();p.car=car;return p;}
        internal Vector3 OriginalAxlePosition(Bogie bogie,Transform axle)
        {
            var home=homes.SingleOrDefault(h=>h.bogie==bogie);
            if(!Active||home==null)return car.transform.InverseTransformPoint(axle.position);
            // Save restoration moves the bogies before the stock axles are
            // identified. Their offsets still belong to the original pivots.
            return S060AxleGeometry.FromSupport(home.start,home.rotation,bogie.transform.InverseTransformPoint(axle.position));
        }
        internal static void RequireFree(TrainCar car)
        {
            if (S060MultiplayerSync.ApplyingRemote) return; // host validated before publishing
            if(car.couplers==null||car.couplers.Length!=2||car.couplers.Any(c=>c==null||c.IsCoupled()||c.rigidCJ!=null||c.IsJointAdaptationActive||c.hoseAndCock!=null&&c.hoseAndCock.IsHoseConnected))
                throw new InvalidOperationException("Detach both couplers and air hoses before adding or removing XV HTV.");
        }
        internal void Apply(bool restoring=false)
        {
            if(Active)return;if(!restoring)RequireFree(car);
            foreach(var b in car.Bogies)if(b==null||b.HasDerailed)throw new InvalidOperationException("XV HTV requires rerailed native bogies.");
            var body=car.transform.Find("LocoS060_Body");
            var filter=body.GetComponentsInChildren<MeshFilter>(true).First(f=>f.name=="s060_body");
            if(!filter.sharedMesh.isReadable)throw new InvalidOperationException("Native split S060 body is not readable.");
            FrontShift=S060XvHtvPlan.BaseLengthOverBuffers-MeasureBufferLength(car.transform);
            if(FrontShift<1.5f||FrontShift>5.5f)throw new InvalidOperationException("Native S060 body no longer matches the measured XV HTV datum.");
            if(!restoring && !S060MultiplayerSync.ApplyingRemote)
                foreach(var hit in UnityEngine.Physics.OverlapBox(car.transform.TransformPoint(new Vector3(0,1.7f,6.1f)),new Vector3(1.65f,1.7f,4.0f),car.transform.rotation))
                {var other=hit.GetComponentInParent<TrainCar>();if(other!=null&&other!=car)throw new InvalidOperationException("Move clear of the vehicle ahead before extending to XV HTV.");}
            bounds=car.Bounds;interCoupler=car._interCouplerDistance;logicLength=car.logicCar?.length??car.InterCouplerDistance;
            frontAnchor=car.FrontCouplerAnchor.localPosition;rearAnchor=car.RearCouplerAnchor.localPosition;dryMass=car.massController.CarMass;centreOfMass=car.rb.centerOfMass;
            if(!restoring && !S060MultiplayerSync.ApplyingRemote)
                foreach(var hit in UnityEngine.Physics.OverlapBox(car.transform.TransformPoint(new Vector3(0,1.7f,rearAnchor.z-S060XvHtvPlan.RearExtension/2)),new Vector3(1.65f,1.7f,S060XvHtvPlan.RearExtension/2+.15f),car.transform.rotation))
                {var other=hit.GetComponentInParent<TrainCar>();if(other!=null&&other!=car)throw new InvalidOperationException("Move clear of the vehicle behind before extending the bunker.");}
            var rearPivot=new Vector3(0,car.RearBogie.startingLocalPosition.y,S060XvHtvPlan.RearCentre);
            var frontPivot=new Vector3(0,car.FrontBogie.startingLocalPosition.y,S060XvHtvPlan.FrontCentre);
            // Resolve both track positions before changing a joint or pivot.
            foreach(var pivot in new[]{rearPivot,frontPivot})S060MeyerSupport.TrackPose(car.transform.TransformPoint(pivot));
            // A loading car has no bogie joint yet, so its native anchor is
            // still zero; use the pivot the joint will be created with.
            foreach(var b in car.Bogies)homes.Add(new Home{bogie=b,start=b.startingLocalPosition,rotation=b.startingLocalRotation,
                anchor=b.GetComponent<ConfigurableJoint>()!=null?b.initialConnectedAnchor:b.startingLocalPosition+Vector3.up});
            Active=true;
            try
            {
                Relocate(car.RearBogie,rearPivot,car.RearBogie.startingLocalRotation,null);
                Relocate(car.FrontBogie,frontPivot,car.FrontBogie.startingLocalRotation,null);
                using var frontZCouplers = S060ZCouplers.Follow(car.frontCoupler, plateMoves: true);
                using var rearZCouplers = S060ZCouplers.Follow(car.rearCoupler, plateMoves: true);
                car.FrontCouplerAnchor.localPosition=frontAnchor+Vector3.forward*FrontShift;
                car.RearCouplerAnchor.localPosition=rearAnchor-Vector3.forward*S060XvHtvPlan.RearExtension;
                MoveFrontFittings(body);
                MoveRearFittings(body);
                plant=S060XvHtvPlant.Apply(car);
                AccessTools.PropertySetter(typeof(TrainMassController),"CarMass").Invoke(car.massController,new object[]{S060XvHtvPlan.EmptyMass});
                // Proportioned loaded-body centre; native suspension remains.
                car.rb.centerOfMass=new Vector3(0,1.65f,S060XvHtvPlan.ReferenceCentreZ);
                car.massController.UpdateTrainCarMass();
                AddCollision();
                var b=bounds;b.Encapsulate(new Vector3(-1.65f,0,car.FrontCouplerAnchor.localPosition.z));b.Encapsulate(new Vector3(1.65f,4.25f,car.FrontCouplerAnchor.localPosition.z));car._bounds=b;
                b.Encapsulate(new Vector3(-1.65f,0,car.RearCouplerAnchor.localPosition.z));b.Encapsulate(new Vector3(1.65f,4.25f,car.RearCouplerAnchor.localPosition.z));car._bounds=b;
                car._interCouplerDistance=Vector3.Distance(car.FrontCouplerAnchor.localPosition,car.RearCouplerAnchor.localPosition);
                S060LogicLength.Set(car.logicCar,car._interCouplerDistance);car.UpdateMassRatioWhenBogiesInitialized();
            }
            catch{Restore();throw;}
        }
        internal static float MeasureBufferLength(Transform car)
        {
            var root=car.Find("[buffers]")??throw new InvalidOperationException("Native buffer root is missing.");
            float front=float.NegativeInfinity,rear=float.PositiveInfinity;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var r=f.GetComponent<Renderer>();if(f.sharedMesh==null||r==null||!r.enabled)continue;
                bool head=f.name.StartsWith("Buffer_",StringComparison.Ordinal),visible=true;
                for(var t=f.transform;t!=null&&t!=root;t=t.parent)
                {visible&=t.gameObject.activeSelf;head|=t.name.StartsWith("buffer anchor",StringComparison.Ordinal);}
                if(!visible||!head)continue;
                var b=f.sharedMesh.bounds;var matrix=car.worldToLocalMatrix*f.transform.localToWorldMatrix;
                for(int i=0;i<8;i++)
                {var p=matrix.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));front=Mathf.Max(front,p.z);rear=Mathf.Min(rear,p.z);}
            }
            float length=front-rear;
            if(float.IsNaN(length)||float.IsInfinity(length)||length<8f||length>11f)throw new InvalidOperationException("Native uncompressed S060 buffer faces are not ready.");
            return length;
        }
        private void MoveFrontFittings(Transform body)
        {
            var visual=car.frontCoupler?.visualCoupler;
            if(visual?.chain==null||visual.hoses==null)throw new InvalidOperationException("Native front coupling fittings are not ready.");
            var parts=new List<Transform>{visual.transform,visual.chain,visual.hoses};
            var bufferRoot=car.transform.Find("[buffers]");
            if(bufferRoot!=null)parts.AddRange(bufferRoot.Cast<Transform>().Where(t=>car.transform.InverseTransformPoint(t.position).z>0));
            foreach(var t in parts.Distinct().Where(t=>t!=null&&!parts.Any(p=>p!=t&&t.IsChildOf(p))).ToArray())
            {moved.Add((t,t.localPosition));t.position+=car.transform.TransformVector(Vector3.forward*FrontShift);}
            S060XvHtvFixtures.MoveLighting(car.transform,body,FrontShift,moved);
            var chain=visual.chain.GetComponent<ChainCouplerInteraction>();
            if(chain!=null){chains.Add((chain,chain.originalLocalPosition));chain.originalLocalPosition=chain.transform.localPosition;}
            S060ChainReset.Follow(visual);
            FitBufferStems(body,car.transform,FrontShift,fittings);
        }
        // Shared with the offline fixture: a zero-pivot mesh contains both ends.
        internal static void FitBufferStems(Transform body,Transform car,float shift,List<(MeshFilter f,Mesh original,Mesh copy)> fittings)
        {
            foreach(var f in body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="s060_buffer_stems"))
            {
                if(!f.sharedMesh.isReadable)throw new InvalidOperationException("Readable native buffer stems required.");
                var original=f.sharedMesh;var copy=Instantiate(original);var verts=copy.vertices;var toCar=car.worldToLocalMatrix*f.transform.localToWorldMatrix;
                for(int i=0;i<verts.Length;i++)verts[i]+=f.transform.InverseTransformVector(car.TransformVector(Vector3.forward*(toCar.MultiplyPoint3x4(verts[i]).z>0?shift:-S060XvHtvPlan.RearExtension)));
                copy.vertices=verts;copy.RecalculateBounds();fittings.Add((f,original,copy));f.sharedMesh=copy;
            }
        }
        private void MoveRearFittings(Transform body)
        {
            var visual=car.rearCoupler?.visualCoupler;
            if(visual?.chain==null||visual.hoses==null)throw new InvalidOperationException("Native rear coupling fittings are not ready.");
            var parts=new List<Transform>{visual.transform,visual.chain,visual.hoses};
            var buffers=car.transform.Find("[buffers]");if(buffers!=null)parts.AddRange(buffers.Cast<Transform>().Where(t=>car.transform.InverseTransformPoint(t.position).z<0));
            MoveRearLighting(car.transform,body,parts);
            foreach(var t in parts.Distinct().Where(t=>t!=null&&!parts.Any(p=>p!=t&&t.IsChildOf(p))).ToArray())
            {moved.Add((t,t.localPosition));t.position-=car.transform.TransformVector(Vector3.forward*S060XvHtvPlan.RearExtension);}
            var chain=visual.chain.GetComponent<ChainCouplerInteraction>();if(chain!=null){chains.Add((chain,chain.originalLocalPosition));chain.originalLocalPosition=chain.transform.localPosition;}
            S060ChainReset.Follow(visual);
        }
        internal static void MoveRearLighting(Transform car,Transform body,List<Transform> parts)
        {
            var rear=car.Find("LocoS060_Headlights/RearSide");if(rear!=null)parts.Add(rear);
            parts.AddRange(body.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="s060_taillight_upper"||t.name=="s060_taillight_lower_left"||t.name=="s060_taillight_lower_right"));
        }
        private void AddCollision()
        {
            var root=car.carColliders.collisionRoot;var native=root.GetComponentsInChildren<Collider>(true).First(c=>!c.isTrigger);
            var go=new GameObject("[XV HTV rigid body collision]");added.Add(go);go.layer=native.gameObject.layer;go.transform.SetParent(root,false);go.transform.SetPositionAndRotation(car.transform.position,car.transform.rotation);
            void Box(Transform parent,string name,Vector3 centre,Vector3 size,int layer)
            {var box=new GameObject(name);box.layer=layer;box.transform.SetParent(parent,false);var c=box.AddComponent<BoxCollider>();c.center=centre;c.size=size;c.sharedMaterial=native.sharedMaterial;}
            float end=4.092069f+FrontShift;
            // Walk/item tank tops match the native S060 tank surfaces (2.80 m),
            // just beneath the native hatch lid colliders (2.822 m), so they
            // never cover the lids; the rigid-body proxy keeps its 2.83 m top.
            void Tanks(Transform parent,int layer,float top)
            {foreach(int side in new[]{-1,1})Box(parent,"XV HTV side water tank "+side,new Vector3(side*1.014f,(1.65f+top)/2,(-1.31f+2.9158f+FrontShift)/2),new Vector3(.542f,top-1.65f,4.2258f+FrontShift),layer);}
            Tanks(go.transform,go.layer,2.83f);
            void Bunker(Transform parent,int layer)
            {
                float rear=S060XvHtvPlan.BunkerZ(S060XvHtvPlan.NativeBunkerRear),length=S060XvHtvPlan.BunkerFront-rear,z=(rear+S060XvHtvPlan.BunkerFront)/2;
                Box(parent,"Extended bunker lower",new Vector3(0,1.855f,z),new Vector3(2.60f,1.29f,length),layer);
                Box(parent,"Extended bunker upper",new Vector3(0,3.175f,z),new Vector3(1.45f,1.35f,length),layer);
            }
            Bunker(go.transform,go.layer);
            Box(go.transform,"Front ancillary equipment",new Vector3(0,1.875f,end-1.05f),new Vector3(1.22f,.43f,1.25f),go.layer);
            Box(go.transform,"XV HTV boiler",new Vector3(0,S060XvHtvPlan.BoilerY,(end-1.30f)/2),new Vector3(1.54f,1.54f,end+1.30f),go.layer);
            Box(go.transform,"XV HTV front beam",new Vector3(0,1.10f,end-.105f),new Vector3(2.50f,.35f,.20f),go.layer);
            foreach(string path in new[]{"[walkable]","[items]","[camera dampening]"})
            {
                var surface=car.transform.Find(path)??car.interior?.Find(path);if(surface==null)continue;
                var existing=surface.GetComponentsInChildren<Collider>(true).FirstOrDefault();if(existing==null)continue;
                // Before adding the extension, whose own front boxes must stay.
                MoveFrontSurfaces(car.transform,surface,FrontShift,moved);
                var extension=new GameObject("[XV HTV "+path+" extension]");added.Add(extension);extension.transform.SetParent(surface,false);extension.transform.SetPositionAndRotation(car.transform.position,car.transform.rotation);
                Box(extension.transform,"Extended running plate",new Vector3(0,1.63f,(end-.01f+S060XvHtvPlan.CabFront)/2),new Vector3(2.50f,.06f,end-.01f-S060XvHtvPlan.CabFront),existing.gameObject.layer);
                Tanks(extension.transform,existing.gameObject.layer,NativeTankTop);
                Bunker(extension.transform,existing.gameObject.layer);
                Box(extension.transform,"Front ancillary equipment",new Vector3(0,1.875f,end-1.05f),new Vector3(1.22f,.43f,1.25f),existing.gameObject.layer);
            }
        }
        internal const float NativeTankTop=2.80f,FrontSurfaceZ=2.85f;
        // Native front-end walk/item surfaces (front steps and their climbing
        // triggers, buffer-beam platform, stack, front fall safety) lie wholly
        // ahead of the native tank front (2.784 m). Their meshes move with the
        // front shift, so they do too; otherwise they would stand invisibly
        // between the engines. The native cylinder surfaces start at 2.72 m
        // and stay with the retained cylinders. Whole-car mesh colliders span
        // the car and stay.
        internal static void MoveFrontSurfaces(Transform car,Transform surface,float shift,List<(Transform part,Vector3 position)> moved)
        {
            var parts=surface.GetComponentsInChildren<Collider>(true).Where(c=>!(c is MeshCollider)&&!c.GetComponentsInParent<Transform>(true).Any(t=>t.name.StartsWith("[XV HTV",StringComparison.Ordinal))&&CarBounds(c,car).min.z>FrontSurfaceZ).Select(c=>c.transform).Distinct().ToList();
            foreach(var t in parts.Where(t=>!parts.Any(p=>p!=t&&t.IsChildOf(p))&&!moved.Any(m=>m.part==t)).ToArray())
            {moved.Add((t,t.localPosition));t.position+=car.TransformVector(Vector3.forward*shift);}
        }
        // Car-space bounds from the collider's own shape: the surface roots are
        // inactive away from the player, where Collider.bounds is empty.
        internal static Bounds CarBounds(Collider c,Transform car)
        {
            Vector3 centre,extent;
            switch(c)
            {
                case BoxCollider b:centre=b.center;extent=b.size/2;break;
                case SphereCollider s:centre=s.center;extent=Vector3.one*s.radius;break;
                case CapsuleCollider k:centre=k.center;extent=Vector3.one*k.radius;extent[k.direction]=Mathf.Max(k.radius,k.height/2);break;
                default:return new Bounds(car.InverseTransformPoint(c.transform.position),Vector3.zero);
            }
            var matrix=car.worldToLocalMatrix*c.transform.localToWorldMatrix;var result=new Bounds(matrix.MultiplyPoint3x4(centre),Vector3.zero);
            for(int i=0;i<8;i++)result.Encapsulate(matrix.MultiplyPoint3x4(centre+Vector3.Scale(extent,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            return result;
        }
        private void Relocate(Bogie b,Vector3 position,Quaternion rotation,Vector3? anchor)
        {
            var (track,p)=S060MeyerSupport.TrackPose(car.transform.TransformPoint(position));
            var forward=p.worldForward;if(Vector3.Dot(forward,car.transform.forward)<0)forward=-forward;
            b.startingLocalPosition=position;b.startingLocalRotation=rotation;
            b.transform.SetPositionAndRotation((Vector3)p.worldPosition+WorldMover.currentMove,Quaternion.LookRotation(forward,p.worldUp));
            if(b.rb!=null){b.rb.position=b.transform.position;b.rb.rotation=b.transform.rotation;}
            var joint=b.GetComponent<ConfigurableJoint>();if(joint!=null){b.initialConnectedAnchor=anchor??position+rotation*joint.anchor;b.SetupJointSettings(car.massController.TotalMass);}
            b.SetTrack(track,p.Span);b.PreventSlopePositionHolding();b.axles=null;
        }
        internal void Restore()
        {
            if(!Active)return;
            using var frontZCouplers = S060ZCouplers.Follow(car?.frontCoupler, plateMoves: true);
            using var rearZCouplers = S060ZCouplers.Follow(car?.rearCoupler, plateMoves: true);
            var errors=new List<Exception>();
            void Attempt(Action a){try{a();}catch(Exception ex){errors.Add(ex);}}
            foreach(var h in homes.ToArray())Attempt(()=>{if(h.bogie!=null)Relocate(h.bogie,h.start,h.rotation,h.anchor);homes.Remove(h);});
            Attempt(()=>{plant?.Dispose();plant=null;});
            foreach(var p in moved)if(p.part!=null){p.part.localPosition=p.position;S060ChainReset.Follow(p.part);}moved.Clear();
            foreach(var p in chains)if(p.chain!=null)p.chain.originalLocalPosition=p.position;chains.Clear();
            foreach(var p in fittings){if(p.f!=null)p.f.sharedMesh=p.original;if(p.copy!=null)S060FairlieCarChanger.DestroyOwned(p.copy);}fittings.Clear();
            foreach(var go in added)if(go!=null){go.SetActive(false);S060FairlieCarChanger.DestroyOwned(go);}added.Clear();
            Attempt(()=>{car.FrontCouplerAnchor.localPosition=frontAnchor;car.RearCouplerAnchor.localPosition=rearAnchor;car._bounds=bounds;car._interCouplerDistance=interCoupler;S060LogicLength.Set(car.logicCar,logicLength);
                AccessTools.PropertySetter(typeof(TrainMassController),"CarMass").Invoke(car.massController,new object[]{dryMass});car.rb.centerOfMass=centreOfMass;car.massController.UpdateTrainCarMass();car.UpdateMassRatioWhenBogiesInitialized();});
            Active=errors.Count!=0;if(Active)throw new AggregateException("XV HTV support restore incomplete",errors);
        }
        internal static void Register(Harmony h)=>h.CreateClassProcessor(typeof(PhysicsCreated)).Patch();
        [HarmonyPatch(typeof(Bogie),"SetupPhysics")]
        private static class PhysicsCreated
        {
            private static void Postfix(Bogie __instance)
            {var s=__instance.Car.GetComponent<S060XvHtvSupport>();var joint=__instance.GetComponent<ConfigurableJoint>();if(s?.Active!=true||joint==null)return;
                __instance.initialConnectedAnchor=__instance.startingLocalPosition+__instance.startingLocalRotation*joint.anchor;__instance.SetupJointSettings(__instance.Car.massController.TotalMass);}
        }
    }
}
#endif
