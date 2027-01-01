#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Relocate the original native emitters, audio holders and the dynamo and
    // brake-compressor controls.
    // Their readers, simulation ports and audio/particle configuration stay native.
    internal sealed class S060XvHtvPresentation : IDisposable
    {
        private sealed class Home
        {
            internal Transform Part;internal Vector3 Position;
            internal Home(Transform part){Part=part;Position=part.localPosition;}
            internal void Restore(){if(Part!=null)Part.localPosition=Position;}
        }
        private readonly TrainCar car;
        private readonly Vector3 front,safety;
        private readonly List<Home> native=new List<Home>(),externalHomes=new List<Home>();
        private GameObject external;private bool disposed;
        private S060XvHtvPresentation(TrainCar car,Transform body,float shift)
        {
            this.car=car;front=Vector3.forward*shift;
            var dome=S060XvHtvFixtures.NamedParts(body)["s060_steam_dome"];
            var vertices=dome.sharedMesh.vertices;var matrix=car.transform.worldToLocalMatrix*dome.transform.localToWorldMatrix;
            float lo=float.PositiveInfinity,hi=float.NegativeInfinity;
            foreach(int index in dome.sharedMesh.triangles)
            {float z=matrix.MultiplyPoint3x4(vertices[index]).z;lo=Mathf.Min(lo,z);hi=Mathf.Max(hi,z);}
            safety=new Vector3(0,S060XvHtvPlan.DomeY(3.9135f)-3.9135f,1.50f-(lo+hi)*.5f);
        }
        internal static S060XvHtvPresentation Attach(TrainCar car,Transform body,float shift)
        {
            var owner=new S060XvHtvPresentation(car,body,shift);
            try
            {
                owner.FitParticles(car.transform);owner.RefreshAudio();
                car.ExternalInteractableLoaded+=owner.OnExternalLoaded;
                car.ExternalInteractableAboutToBeUnloaded+=owner.OnExternalUnloading;
                car.InteriorLoaded+=owner.OnInteriorLoaded;
                car.OnAwakeFromPool+=owner.RefreshAudio;
                owner.ApplyExternal(car.loadedExternalInteractables);return owner;
            }
            catch{owner.Dispose();throw;}
        }
        private void Move(Transform part,Vector3 offset,List<Home> homes)
        {
            if(part==null||homes.Any(h=>h.Part==part))return;
            homes.Add(new Home(part));part.position+=car.transform.TransformVector(offset);
        }
        internal void FitParticles(Transform root)
        {
            var particles=root.Find("LocoS060_Particles")??throw new InvalidOperationException("Native S060 particle root missing.");
            foreach(var item in new[]{(name:"SteamSafetyRelease",delta:safety),(name:"DynamoSteam",delta:front),(name:"SteamSmoke",delta:front),(name:"Whistle",delta:Vector3.zero)})
            {
                var part=particles.Find(item.name)??throw new InvalidOperationException("Native S060 emitter missing: "+item.name);
                Move(part,item.delta,native);
            }
        }
        internal void FitAudio(Transform root)
        {
            var engine=root.Find("[sim] Engine");if(engine==null)return;
            Move(engine.Find("SteamSafetyRelease"),safety,native);
            Move(engine.Find("Dynamo"),front,native);
            // The chuffs leave the chimney, which stands forward with its smoke.
            Move(engine.Find("SteamChuff"),front,native);
            Move(engine.Find("Whistle"),Vector3.zero,native);
        }
        private void RefreshAudio()
        {
            if(disposed||car==null||car.interior==null)return;
            foreach(var audio in car.interior.GetComponentsInChildren<TrainAudio>(true))FitAudio(audio.transform);
        }
        private void InteriorLoaded(GameObject value){if(value!=null)RefreshAudio();}
        private readonly S060EventGuard events=new S060EventGuard("XV HTV fittings");
        private void OnExternalLoaded(GameObject value)=>events.Run(ApplyExternal,value,"loading external controls");
        private void OnExternalUnloading(GameObject value)=>events.Run(BeforeExternalUnload,value,"unloading external controls");
        private void OnInteriorLoaded(GameObject value)=>events.Run(InteriorLoaded,value,"loading the cab interior");
        private void ApplyExternal(GameObject value)
        {
            if(disposed||value==external)return;RestoreExternal();if(value==null)return;external=value;
            // The brake-compressor valve sits on the native air pipes at the
            // tank front; both now follow the front shift, as the dynamo does.
            foreach(string control in Controls)
            {
                Move(value.transform.Find("Interactables/"+control),front,externalHomes);
                Reanchor(value.transform.Find("Interactables/"+control));
            }
            var release=value.transform.Find(Release);
            if(release!=null){Move(release,Vector3.forward*S060XvHtvPlan.BrakeReleaseShift,externalHomes);ShiftButtons(car.transform,release,Vector3.forward*S060XvHtvPlan.BrakeReleaseShift);}
            foreach(string label in new[]{"Dynamo","AirPump"})Move(value.transform.Find("LocoS060_ExternalInteractables_Labels/"+label),front,externalHomes);
        }
        internal const string Release="Interactables/BrakeCylinderRelease";
        // An initialized native ButtonBase holds its handle on a sprung
        // ConfigurableJoint with a fixed connected anchor, so ResetParent cannot
        // re-anchor it: carry the anchor along by the same distance. A button
        // initialized later makes its joint at the moved pose by itself.
        internal static void ShiftButtons(Transform car,Transform part,Vector3 shift)
        {
            UnityEngine.Physics.SyncTransforms();
            var offset=car.TransformVector(shift);
            foreach(var joint in part.GetComponentsInChildren<ConfigurableJoint>(true))
            {
                if(joint.autoConfigureConnectedAnchor)continue;
                var body=joint.connectedBody;
                joint.connectedAnchor+=body==null?offset:body.transform.InverseTransformVector(offset);
            }
        }
        internal static readonly string[] Controls={"Dynamo","BrakeCompressor"};
        // An initialized native Rotary/Lever owns a Rigidbody whose HingeJoint
        // was anchored at its stock pose; moving its parent alone leaves the
        // joint pulling the valve back there. Re-run the control's own
        // ResetParent (connected body), then reassign the joint's unchanged
        // anchor: with the native auto-configured connected anchor, Unity then
        // recomputes it at the current pose. Reassigning the same connected
        // body alone is a no-op (measured in Unity 2019.4). Uninitialized
        // controls create their joint later from the moved pose.
        // Every hinge is first turned to its zero angle (S060HingeRest), so the
        // rewrite re-captures each rest frame at rest, not at the control's
        // current deflection (S282 253396bd, the ghost dynamo), then returned.
        internal static void Reanchor(Transform part)
        {
            if(part==null)return;
            UnityEngine.Physics.SyncTransforms();
            var hinges=part.GetComponentsInChildren<HingeJoint>(true);
            var rests=new S060HingeRest.Pose[hinges.Length];
            try
            {
                for(int i=0;i<hinges.Length;i++)rests[i]=S060HingeRest.TurnToRest(hinges[i]);
                UnityEngine.Physics.SyncTransforms();
                foreach(var control in part.GetComponentsInChildren<DV.CabControls.ControlImplBase>(true))control.ResetParent(false);
                foreach(var joint in part.GetComponentsInChildren<HingeJoint>(true))if(joint.autoConfigureConnectedAnchor)joint.anchor=joint.anchor;
            }
            finally{for(int i=rests.Length-1;i>=0;i--)rests[i].Return();}
        }
        private void BeforeExternalUnload(GameObject value){if(value==external)RestoreExternal();}
        private void RestoreExternal()
        {
            var release=external==null?null:external.transform.Find(Release);bool moved=release!=null&&externalHomes.Any(h=>h.Part==release);
            foreach(var home in externalHomes)home.Restore();
            if(moved)ShiftButtons(car.transform,release,Vector3.back*S060XvHtvPlan.BrakeReleaseShift);
            if(external!=null)foreach(string control in Controls)Reanchor(external.transform.Find("Interactables/"+control));
            externalHomes.Clear();external=null;
        }
        public void Dispose()
        {
            if(disposed)return;disposed=true;
            if(!ReferenceEquals(car,null))
            {
                car.ExternalInteractableLoaded-=OnExternalLoaded;car.ExternalInteractableAboutToBeUnloaded-=OnExternalUnloading;
                car.InteriorLoaded-=OnInteriorLoaded;car.OnAwakeFromPool-=RefreshAudio;
            }
            RestoreExternal();foreach(var home in native)home.Restore();native.Clear();
        }
    }
}
#endif
