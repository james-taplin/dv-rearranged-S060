#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using CarChanger.Common.Components;
using CarChanger.Common.Configs;
using CarChanger.Game;
using UnityEngine;

namespace RearrangedS060
{
    // CC replaces render/receiver fittings below retained native controls.
    // The finite supply, fire and simulation components are never cloned.
    internal sealed class S060FairlieCab : MonoBehaviour, IDisposable
    {
        private TrainCar car;
        private S060FairlieCarChanger appearance;
        private GameObject templates,external;
        private object coalReceiver,coalModels;
        private IndicatorModelChanger coalIndicator;
        private GameObject rearPickup;
        private ChangeObject coalPosition,coveredHatch,rearHatch;
        private readonly List<Collider> coveredHatchColliders=new List<Collider>();
        internal const string CoveredHatchPath="Interactables/WaterHatchL/C_WaterHatchL",RearHatchDonorPath="Interactables/WaterHatchR/C_WaterHatchR/model";
        private bool disposed;
        internal void Bind(TrainCar car,S060FairlieCarChanger appearance)
        {
            this.car=car;this.appearance=appearance;
            templates=new GameObject("[Fairlie CC cab templates]");templates.SetActive(false);
            // Fairlie retains the standard centre cab and native fitting poses.
            // Their native renderers already own the correct interior/body/glass
            // materials, rain windows, joints, paint and explosion lifecycle.
            car.ExternalInteractableLoaded+=OnExternalLoaded;
            car.InteriorLoaded+=OnInteriorLoaded;car.InteriorAboutToBeUnloaded+=OnInteriorUnloading;
            CutCabLod();ApplyInterior(car.loadedInterior);
            appearance.PresentationChanged+=Refresh;
            ApplyExternal(car.loadedExternalInteractables);
        }
        internal static GameObject ColliderTemplate(Transform source,Transform parent)
        {
            if(source==null)throw new InvalidOperationException("Native resource receiver donor missing.");
            var root=new GameObject("CC receiver "+source.name);root.transform.SetParent(parent,false);
            foreach(var c in source.GetComponentsInChildren<Collider>(true))
            {
                var go=new GameObject(c.name);go.transform.SetParent(root.transform,false);
                S060FairlieCarChanger.SetMatrix(go.transform,source.parent.worldToLocalMatrix*c.transform.localToWorldMatrix);
                Collider added;
                if(c is BoxCollider box){var copy=go.AddComponent<BoxCollider>();copy.center=box.center;copy.size=box.size;added=copy;}
                else if(c is SphereCollider sphere){var copy=go.AddComponent<SphereCollider>();copy.center=sphere.center;copy.radius=sphere.radius;added=copy;}
                else if(c is CapsuleCollider capsule){var copy=go.AddComponent<CapsuleCollider>();copy.center=capsule.center;copy.radius=capsule.radius;copy.height=capsule.height;copy.direction=capsule.direction;added=copy;}
                else if(c is MeshCollider mesh){var copy=go.AddComponent<MeshCollider>();copy.sharedMesh=mesh.sharedMesh;copy.convex=mesh.convex;added=copy;}
                else throw new InvalidOperationException("Unsupported native resource collider: "+c.GetType().Name);
                added.isTrigger=c.isTrigger;added.sharedMaterial=c.sharedMaterial;
            }
            if(root.GetComponentsInChildren<Collider>(true).Length==0)throw new InvalidOperationException("Empty native resource receiver: "+source.name);
            return root;
        }
        internal static Matrix4x4 CoalPlacement(Bounds bounds,bool rear)=>CoalPlacement(bounds,bounds,rear);
        // Height from the whole pile (so the seven levels keep their spacing
        // between the bunker floor and rim); length and width from this layer,
        // so the upper layers, which are narrower than the lowest, also fill
        // the bunker instead of showing as a short strip in its middle.
        internal static Matrix4x4 CoalPlacement(Bounds bounds,Bounds layer,bool rear)
        {
            // Fill the bunker between its end plates (inner faces z -1.27 and
            // BunkerOuterZ-.03), keeping the original .045 m end clearance.
            const float back=-1.27f,forward=S060FairliePlan.BunkerOuterZ-.03f,length=forward-back-.09f;
            // Between the bunker's walls and from just above its floor to just under its rim.
            float inner=S060FairliePlan.BunkerInnerX-S060FairliePlan.BunkerWall-.03f,outerX=S060FairliePlan.BunkerOuterX+S060FairliePlan.BunkerWall+.03f;
            float floor=S060FairliePlan.BunkerFloorY+S060FairliePlan.BunkerWall+.01f,rim=S060FairliePlan.BunkerTopY-.05f;
            var front=Matrix4x4.TRS(new Vector3((inner+outerX)/2,(floor+rim)/2,(back+forward)/2),Quaternion.Euler(0,90,0),
                new Vector3(length/layer.size.x,(rim-floor)/bounds.size.y,(inner-outerX)/layer.size.z))*Matrix4x4.Translate(-new Vector3(layer.center.x,bounds.center.y,layer.center.z));
            return rear?Matrix4x4.TRS(new Vector3(0,0,2*S060FairliePlan.CabCentre),S060FairliePlan.Facing(true),Vector3.one)*front:front;
        }
        // Car-space bounds of one native coal layer mesh.
        private static Bounds MeshBounds(MeshFilter f,Transform car)
        {
            var b=f.sharedMesh.bounds;var result=new Bounds();
            for(int i=0;i<8;i++)
            {
                var p=car.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
                if(i==0)result=new Bounds(p,Vector3.zero);else result.Encapsulate(p);
            }
            if(result.size.x<.1f||result.size.z<.1f)throw new InvalidOperationException("Native coal stage has no usable geometry.");
            return result;
        }
        private readonly S060EventGuard events=new S060EventGuard("Fairlie cab coal and fittings");
        private void OnExternalLoaded(GameObject value)=>events.Run(ApplyExternal,value,"loading external controls");
        private void ApplyExternal(GameObject value)
        {
            if(disposed||value==null||value==external)return;RestoreExternal();external=value;
            try
            {
                MoveRelease(car.transform,value.transform);
                var pile=value.transform.Find("Indicators/I_CoalStorage");var coal=value.transform.Find("Interactables/Coal");
                if(pile==null||coal==null)throw new InvalidOperationException("Native finite S060 coal supply missing.");
                var points=new List<Vector3>();
                foreach(var f in pile.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null))
                {var b=f.sharedMesh.bounds;for(int i=0;i<8;i++)points.Add(car.transform.InverseTransformPoint(f.transform.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)))));}
                if(points.Count==0)throw new InvalidOperationException("Native coal geometry missing.");
                var bounds=new Bounds(points[0],Vector3.zero);foreach(var p in points)bounds.Encapsulate(p);
                if(bounds.size.x<.1f||bounds.size.y<.1f||bounds.size.z<.1f)throw new InvalidOperationException("Invalid coal bounds.");
                var placement=CoalPlacement(bounds,false);
                coalIndicator=pile.GetComponent<IndicatorModelChanger>();
                if(coalIndicator==null)throw new InvalidOperationException("Native finite coal indicator missing.");
                var pairs=new List<GameObject>();
                try
                {
                    foreach(var stage in coalIndicator.indicatorModels)
                    {
                        // Only the native stage's render/collider hierarchy is
                        // copied. One original reader controls both bunkers.
                        if(stage.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>!(c is InteriorNonStandardLayer)))
                            throw new InvalidOperationException("Unexpected controller in native coal stage.");
                        var pair=new GameObject("Fairlie paired coal stage");pair.transform.SetParent(templates.transform,false);pairs.Add(pair);
                        foreach(bool rear in new[]{false,true})
                        {
                            var copy=UnityEngine.Object.Instantiate(stage,pair.transform);copy.SetActive(true);
                            S060FairlieCarChanger.SetMatrix(copy.transform,pile.worldToLocalMatrix*stage.transform.localToWorldMatrix);
                            // Each layer mesh is fitted by its own size: a low
                            // level is a narrow top layer over the wide base, and
                            // one shared fit left the top short in the bunker.
                            var from=stage.GetComponentsInChildren<MeshFilter>(true);var to=copy.GetComponentsInChildren<MeshFilter>(true);
                            for(int i=0;i<from.Length;i++)
                            {
                                if(from[i].sharedMesh==null)continue;
                                var place=CoalPlacement(bounds,MeshBounds(from[i],car.transform),rear);
                                var inPair=pile.worldToLocalMatrix*car.transform.localToWorldMatrix*place*car.transform.worldToLocalMatrix*from[i].transform.localToWorldMatrix;
                                var parent=pair.transform.worldToLocalMatrix*to[i].transform.parent.localToWorldMatrix;
                                S060FairlieCarChanger.SetMatrix(to[i].transform,parent.inverse*inPair);
                            }
                        }
                    }
                    coalModels=S060FairlieCarChanger.Native("IndicatorModelChangerHelper",coalIndicator,pairs.ToArray(),coalIndicator.switchPercentage);
                }
                finally{foreach(var pair in pairs)S060FairlieCarChanger.DestroyOwned(pair);}
                var markers=new GameObject("Fairlie native side coal positions");markers.transform.SetParent(templates.transform,false);
                S060FairlieCarChanger.Move(markers,value.transform,coal,coal.parent.worldToLocalMatrix*car.transform.localToWorldMatrix*placement*car.transform.worldToLocalMatrix*coal.localToWorldMatrix);
                coalPosition=new ChangeObject(value.transform,markers,Array.Empty<GameObject>(),false,appearance.Materials);
                S060FairlieCarChanger.EnsurePlacement(coalPosition,value.transform);
                S060FairlieCarChanger.DestroyOwned(markers);
                var opposed=CoalPlacement(bounds,true)*placement.inverse;
                var oppositeLocal=coal.worldToLocalMatrix*car.transform.localToWorldMatrix*opposed*car.transform.worldToLocalMatrix*coal.localToWorldMatrix;
                var pickup=coal.Find("coal pile trigger");
                if(pickup==null||pickup.GetComponent<ShovelCoalPile>()==null)throw new InvalidOperationException("Native finite shovel pickup missing.");
                rearPickup=UnityEngine.Object.Instantiate(pickup.gameObject,templates.transform);rearPickup.name="Fairlie rear finite coal pickup";rearPickup.SetActive(false);
                rearPickup.transform.SetParent(coal,false);
                S060FairlieCarChanger.SetMatrix(rearPickup.transform,oppositeLocal*Matrix4x4.TRS(pickup.localPosition,pickup.localRotation,pickup.localScale));
                rearPickup.SetActive(pickup.gameObject.activeSelf);
                var target=coal.Find("CoalRefillTarget");
                var receiver=target==null?null:target.GetComponent<LocoResourceReceiver>();
                if(receiver==null)throw new InvalidOperationException("Native coal refill receiver missing.");
                var prefab=ColliderTemplate(target,templates.transform);
                var rearArea=UnityEngine.Object.Instantiate(prefab,templates.transform);rearArea.transform.SetParent(prefab.transform,false);
                S060FairlieCarChanger.SetMatrix(rearArea.transform,oppositeLocal);
                coalReceiver=S060FairlieCarChanger.Native("LocoResourceReceiverHelper",receiver,prefab,null);
                S060FairlieCarChanger.DestroyOwned(prefab);
                ApplyHatches(value);
                TrimWater(value);
            }
            catch{RestoreExternal();throw;}
        }
        private Transform release;private Vector3 releaseHome;
        private void MoveRelease(Transform root,Transform value)
        {
            release=value.Find(S060XvHtvPresentation.Release);if(release==null)return;
            releaseHome=release.localPosition;release.position+=root.TransformVector(S060FairliePlan.BrakeReleaseShift);
            S060XvHtvPresentation.ShiftButtons(root,release,S060FairliePlan.BrakeReleaseShift);
        }
        private void RestoreRelease(Transform root)
        {
            if(release!=null){release.localPosition=releaseHome;S060XvHtvPresentation.ShiftButtons(root,release,-S060FairliePlan.BrakeReleaseShift);}
            release=null;
        }
        private void ApplyHatches(GameObject value)
        {
            // The extended front-left bunker covers the native left water
            // hatch. Hide only its lid model, as Car Changer's own S060
            // HideOriginalHatches path does. Its grab colliders are disabled
            // too so nothing invisible sits in the bunker; the closed-lid
            // refill blocker stays, so water is taken through the right hatch.
            var covered=value.transform.Find(CoveredHatchPath);var lid=covered==null?null:covered.Find("model");
            if(lid==null)throw new InvalidOperationException("Native left water hatch lid missing.");
            coveredHatch=new ChangeObject(covered,null,new[]{lid.gameObject},true,appearance.Materials);
            var blocker=covered.Find("WaterRefillBlockerL");
            foreach(var c in covered.GetComponentsInChildren<Collider>(true).Where(c=>c.enabled&&(blocker==null||!c.transform.IsChildOf(blocker))))
            {coveredHatchColliders.Add(c);c.enabled=false;}
            // The opposed rear tanks copy the native tank tops, including the
            // right hatch opening (now rear-left), but not the separate lid
            // interactable. Add a closed render-only copy of the native lid.
            var prefab=car.carLivery.externalInteractablesPrefab;
            var donor=prefab==null?null:prefab.transform.Find(RearHatchDonorPath);var filter=donor==null?null:donor.GetComponent<MeshFilter>();var source=donor==null?null:donor.GetComponent<MeshRenderer>();
            if(filter==null||filter.sharedMesh==null||source==null)throw new InvalidOperationException("Native right water hatch lid model missing.");
            var template=new GameObject("Fairlie rear decorative water hatch");template.transform.SetParent(templates.transform,false);
            try
            {
                var part=new GameObject(filter.sharedMesh.name);part.transform.SetParent(template.transform,false);
                var opposed=Matrix4x4.TRS(new Vector3(0,0,2*S060FairliePlan.CabCentre),S060FairliePlan.Facing(true),Vector3.one);
                S060FairlieCarChanger.SetMatrix(part.transform,value.transform.worldToLocalMatrix*car.transform.localToWorldMatrix*opposed*prefab.transform.worldToLocalMatrix*donor.localToWorldMatrix);
                part.AddComponent<MeshFilter>().sharedMesh=filter.sharedMesh;part.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
                S060FairlieCarChanger.BodyMarkers(template);
                rearHatch=new ChangeObject(value.transform,template,Array.Empty<GameObject>(),false,appearance.Materials);
            }
            finally{S060FairlieCarChanger.DestroyOwned(template);}
        }
        private void RestoreHatches()
        {
            foreach(var c in coveredHatchColliders)if(c!=null)c.enabled=true;coveredHatchColliders.Clear();
            S060FairlieCarChanger.Clear(coveredHatch);coveredHatch=null;
            S060FairlieCarChanger.Clear(rearHatch);rearHatch=null;
        }
        // The native left water-level plane (Indicators/I_WaterStorageL/scaler/
        // water, 0.52 x 4.01 m, z -1.25..2.76, rising to y 2.67 when full) runs
        // under the front-left coal bunker, so a full tank showed as blue water
        // flooding the coal box (James, 9 Dec 2026). Shorten it to start at the
        // bunker's outer end; the level reading and the right tank are untouched.
        private Transform trimmedWater;private Vector3 waterPosition,waterScale;
        private void TrimWater(GameObject value)
        {
            var water=value.transform.Find("Indicators/I_WaterStorageL/scaler/water");
            var filter=water==null?null:water.GetComponent<MeshFilter>();
            if(filter==null||filter.sharedMesh==null)throw new InvalidOperationException("Native left water-level plane missing.");
            var b=filter.sharedMesh.bounds;
            float Z(float local)=>car.transform.InverseTransformPoint(water.TransformPoint(new Vector3(b.center.x,b.center.y,local))).z;
            float lo=b.min.z,hi=b.max.z,zLo=Z(lo),zHi=Z(hi),cut=S060FairliePlan.BunkerOuterZ;
            if(Mathf.Min(zLo,zHi)>=cut)return;
            if(Mathf.Max(zLo,zHi)<=cut)throw new InvalidOperationException("Native left water-level plane lies wholly under the bunker.");
            // Local z at the cut, keeping the end that lies beyond the bunker.
            float t=Mathf.Lerp(lo,hi,(cut-zLo)/(zHi-zLo)),keep=zHi>zLo?hi:lo;
            trimmedWater=water;waterPosition=water.localPosition;waterScale=water.localScale;
            float factor=Mathf.Abs(keep-t)/(hi-lo);
            var shift=water.localRotation*Vector3.Scale(new Vector3(0,0,(t+keep)/2-b.center.z),water.localScale);
            water.localPosition=waterPosition+shift;
            water.localScale=new Vector3(waterScale.x,waterScale.y,waterScale.z*factor);
            // Scaling about the mesh centre: re-centre on the kept span.
            water.localPosition-=water.localRotation*Vector3.Scale(new Vector3(0,0,b.center.z),water.localScale)-water.localRotation*Vector3.Scale(new Vector3(0,0,b.center.z),waterScale);
        }
        private void RestoreWater()
        {
            if(trimmedWater!=null){trimmedWater.localPosition=waterPosition;trimmedWater.localScale=waterScale;}
            trimmedWater=null;
        }
        // Rear-window step 2: the same rear window openings in the live cab
        // interior and its car-mounted LOD, restored on unload and release.
        private GameObject interior;
        private readonly List<(MeshFilter filter,Mesh original,Mesh copy)> interiorCuts=new List<(MeshFilter,Mesh,Mesh)>(),lodCuts=new List<(MeshFilter,Mesh,Mesh)>();
        private void OnInteriorLoaded(GameObject value)=>events.Run(ApplyInterior,value,"loading the cab interior");
        private void OnInteriorUnloading(GameObject value)=>events.Run(RestoreInterior,value,"unloading the cab interior");
        private void Cut(MeshFilter filter,Mesh source,List<(MeshFilter,Mesh,Mesh)> owner)
        {
            if(filter==null||source==null||!source.isReadable)return;
            var copy=S060FairlieClearance.TrimBoxes(source,filter.transform,car.transform,S060FairliePlan.RearWindowCuts," (Fairlie rear window opening)");
            if(copy==null)return;owner.Add((filter,filter.sharedMesh,copy));filter.sharedMesh=copy;
        }
        private static void RestoreCuts(List<(MeshFilter filter,Mesh original,Mesh copy)> owner)
        {
            foreach(var (filter,original,copy) in owner){if(filter!=null&&filter.sharedMesh==copy)filter.sharedMesh=original;S060FairlieCarChanger.DestroyOwned(copy);}
            owner.Clear();
        }
        private void CutCabLod()
        {
            if(!S060FairliePlan.ReplaceRearWindows)return;
            // As S060TenderConversion: the car's cab LOD1 is unreadable in B99;
            // the readable interior donor shares its cab-local origin.
            var target=car.transform.Find("[interior LOD]")?.GetComponentsInChildren<MeshFilter>(true).FirstOrDefault(f=>f.name=="s060_cab_LOD1");
            var donor=car.carLivery?.interiorPrefab?.transform.Find("Static/s060_cab")?.GetComponent<MeshFilter>();
            if(target==null)return;
            Cut(target,target.sharedMesh!=null&&target.sharedMesh.isReadable?target.sharedMesh:donor?.sharedMesh,lodCuts);
        }
        private void ApplyInterior(GameObject value)
        {
            if(!S060FairliePlan.ReplaceRearWindows||disposed||value==null||value==interior)return;
            RestoreInterior(interior);interior=value;
            var root=value.transform.Find("Static");if(root==null)throw new InvalidOperationException("Native S060 interior Static root missing.");
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("s060_cab",StringComparison.Ordinal)))Cut(f,f.sharedMesh,interiorCuts);
        }
        private void RestoreInterior(GameObject value)
        {
            if(value!=interior)return;
            RestoreCuts(interiorCuts);interior=null;
        }
        private void RestoreExternal()
        {
            if(rearPickup!=null){rearPickup.SetActive(false);S060FairlieCarChanger.DestroyOwned(rearPickup);}rearPickup=null;
            if(coalReceiver!=null){S060FairlieCarChanger.ClearReceiver(coalReceiver);coalReceiver=null;}
            if(coalModels!=null)
            {
                if(coalIndicator!=null)foreach(var pair in coalIndicator.indicatorModels)
                {if(pair!=null)pair.SetActive(false);S060FairlieCarChanger.DestroyOwned(pair);}
                S060FairlieCarChanger.Invoke(coalModels,"Clear");coalModels=null;
            }
            coalIndicator=null;
            S060FairlieCarChanger.Clear(coalPosition);coalPosition=null;
            RestoreHatches();
            RestoreWater();
            if(release!=null&&car!=null)RestoreRelease(car.transform);release=null;
            external=null;
        }
        internal void Refresh()
        {
            var ext=external;RestoreExternal();ApplyExternal(ext);
        }
        public void Dispose()
        {
            if(disposed)return;
            if(!ReferenceEquals(car,null)){car.ExternalInteractableLoaded-=OnExternalLoaded;car.InteriorLoaded-=OnInteriorLoaded;car.InteriorAboutToBeUnloaded-=OnInteriorUnloading;}
            RestoreInterior(interior);RestoreCuts(lodCuts);
            if(appearance!=null)appearance.PresentationChanged-=Refresh;
            RestoreExternal();S060FairlieCarChanger.DestroyOwned(templates);
            disposed=true;enabled=false;
        }
        private void OnDestroy(){if(!disposed)Dispose();}
    }
}
#endif
