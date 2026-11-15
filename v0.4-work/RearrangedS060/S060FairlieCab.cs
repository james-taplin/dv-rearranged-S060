#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using CarChanger.Common;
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
        private LocoS060440Config config;
        private GameObject templates,external,inside;
        private object fittings,cab,coalReceiver,coalModels;
        private IndicatorModelChanger coalIndicator;
        private GameObject rearPickup;
        private ChangeObject coalPosition;
        private bool disposed;
        internal void Bind(TrainCar car,S060FairlieCarChanger appearance)
        {
            this.car=car;this.appearance=appearance;
            templates=new GameObject("[Fairlie CC cab templates]");templates.SetActive(false);
            config=ScriptableObject.CreateInstance<LocoS060440Config>();
            var normal=car.carLivery.externalInteractablesPrefab.transform;
            var damaged=car.carLivery.explodedExternalInteractablesPrefab.transform;
            GameObject Fitting(Transform source,string path,string name) => S060FairlieCarChanger.RenderTemplate(source.Find(path),source.Find(path),templates.transform,name,appearance.Materials,source==damaged);
            const string dl="Interactables/Doors/DoorL/C_DoorL",dr="Interactables/Doors/DoorR/C_DoorR";
            const string wl="Interactables/Windows/WindowSlideL/WindowSlideL_pivot/C_WindowSlideL",wr="Interactables/Windows/WindowSlideR/WindowSlideR_pivot/C_WindowSlideR";
            const string roof="Interactables/Sunroof/Sunroof_pivot/C_Sunroof",hl="Interactables/WaterHatchL/C_WaterHatchL",hr="Interactables/WaterHatchR/C_WaterHatchR";
            config.DoorLeft=Fitting(normal,dl,"Fairlie native left door");config.DoorRight=Fitting(normal,dr,"Fairlie native right door");
            config.DoorLeftExploded=Fitting(damaged,dl,"Fairlie damaged left door");config.DoorRightExploded=Fitting(damaged,dr,"Fairlie damaged right door");
            config.WindowLeft=Fitting(normal,wl,"Fairlie native left window");config.WindowRight=Fitting(normal,wr,"Fairlie native right window");
            config.WindowLeftExploded=Fitting(damaged,wl,"Fairlie damaged left window");config.WindowRightExploded=Fitting(damaged,wr,"Fairlie damaged right window");
            config.Sunroof=Fitting(normal,roof,"Fairlie native roof hatch");config.SunroofExploded=Fitting(damaged,roof,"Fairlie damaged roof hatch");
            config.WaterHatchLeft=Fitting(normal,hl,"Fairlie native left water hatch");config.WaterHatchRight=Fitting(normal,hr,"Fairlie native right water hatch");
            config.WaterHatchLeftExploded=Fitting(damaged,hl,"Fairlie damaged left water hatch");config.WaterHatchRightExploded=Fitting(damaged,hr,"Fairlie damaged right water hatch");
            config.HideOriginalDoors=config.HideOriginalWindows=config.HideOriginalSunroof=config.HideOriginalHatches=true;
            config.WaterAreaCollidersLeft=ColliderTemplate(normal.Find("Interactables/WaterHatchL/WaterRefillTargetL"),templates.transform);
            config.WaterAreaCollidersRight=ColliderTemplate(normal.Find("Interactables/WaterHatchR/WaterRefillTargetR"),templates.transform);
            config.InteriorPrefab=InteriorTemplate(car.carLivery.interiorPrefab.transform,"Fairlie retained centre cab");
            config.InteriorPrefabExploded=InteriorTemplate(car.carLivery.explodedInteriorPrefab.transform,"Fairlie damaged centre cab");
            appearance.Materials.InteriorExploded=car.carLivery.explodedInteriorPrefab.transform.Find("Static/s060_cab").GetComponent<Renderer>().sharedMaterial;
            config.HideOriginalInterior=true;
            fittings=S060FairlieCarChanger.Native("InteractablesChanges.LocoS060440InteractablesChanger",config,appearance.Materials);
            cab=S060FairlieCarChanger.Native("InteriorChanges.BasicInteriorChanger",config,appearance.Materials,new[]{"Static/s060_cab","Static/s060_cab_extras"});
            car.ExternalInteractableLoaded+=ApplyExternal;car.InteriorLoaded+=ApplyInterior;
            appearance.PresentationChanged+=Refresh;
            ApplyExternal(car.loadedExternalInteractables);ApplyInterior(car.loadedInterior);
        }
        private GameObject InteriorTemplate(Transform source,string name)
        {
            var root=new GameObject(name);root.transform.SetParent(templates.transform,false);
            foreach(string path in new[]{"Static/s060_cab","Static/s060_cab_extras"})
            {
                var part=S060FairlieCarChanger.RenderTemplate(source.Find(path),source,root.transform,path);
                foreach(var renderer in part.GetComponentsInChildren<MeshRenderer>(true))renderer.gameObject.AddComponent<UseDefaultMaterial>().Material=source==car.carLivery.explodedInteriorPrefab.transform?SourceMaterial.InteriorExploded:SourceMaterial.Interior;
            }
            return root;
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
        private void ApplyInterior(GameObject value)
        {
            if(disposed||value==null||value==inside)return;RestoreInterior();inside=value;
            appearance.Materials.Interior=value.transform.Find("Static/s060_cab").GetComponent<Renderer>().sharedMaterial;
            S060FairlieCarChanger.Invoke(cab,"Apply",value);
        }
        internal static Matrix4x4 CoalPlacement(Bounds bounds,bool rear)
        {
            var front=Matrix4x4.TRS(new Vector3(-1.14f,2.74f,-.675f),Quaternion.Euler(0,90,0),
                new Vector3(1.10f/bounds.size.x,.52f/bounds.size.y,.48f/bounds.size.z))*Matrix4x4.Translate(-bounds.center);
            return rear?Matrix4x4.TRS(new Vector3(0,0,2*S060FairliePlan.CabCentre),S060FairliePlan.Facing(true),Vector3.one)*front:front;
        }
        private void ApplyExternal(GameObject value)
        {
            if(disposed||value==null||value==external)return;RestoreExternal();external=value;
            try
            {
                S060FairlieCarChanger.Invoke(fittings,"Apply",value);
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
                            S060FairlieCarChanger.SetMatrix(copy.transform,pile.worldToLocalMatrix*car.transform.localToWorldMatrix*CoalPlacement(bounds,rear)*car.transform.worldToLocalMatrix*stage.transform.localToWorldMatrix);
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
            }
            catch{RestoreExternal();throw;}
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
            if(fittings!=null&&external!=null)S060FairlieCarChanger.UnapplyFittings(fittings,external);external=null;
        }
        private void RestoreInterior()
        {if(cab!=null&&inside!=null)S060FairlieCarChanger.UnapplyFittings(cab,inside);inside=null;}
        internal void Refresh()
        {
            var ext=external;var room=inside;RestoreExternal();RestoreInterior();ApplyExternal(ext);ApplyInterior(room);
        }
        public void Dispose()
        {
            if(disposed)return;
            if(!ReferenceEquals(car,null)){car.ExternalInteractableLoaded-=ApplyExternal;car.InteriorLoaded-=ApplyInterior;}
            if(appearance!=null)appearance.PresentationChanged-=Refresh;
            RestoreExternal();RestoreInterior();S060FairlieCarChanger.DestroyOwned(templates);S060FairlieCarChanger.DestroyOwned(config);
            disposed=true;enabled=false;
        }
        private void OnDestroy(){if(!disposed)Dispose();}
    }
}
#endif
