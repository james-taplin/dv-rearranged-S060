#if B99_S060_ARTICULATED
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using CarChanger.Common;
using CarChanger.Common.Components;
using CarChanger.Common.Configs;
using CarChanger.Game;
using DV.Customization.Paint;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Presentation below the existing arrangement. No AppliedChange is created:
    // the six-axle conversion and its save remain owned by S060Conversion.
    internal sealed class S060FairlieCarChanger : MonoBehaviour, IDisposable
    {
        internal const string PrefabAddress = "assets/fairliebodywork/fairlie_bodywork.prefab";
        private const BindingFlags All = BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        private static AssetBundle bundle;
        private static GameObject prefab;
        private TrainCar car;
        private Renderer source;
        private S060FairlieModel model;
        private Material last;
        private bool exploded, pending, disposed;
        private TrainCarPaint exterior, interior;
        private ExplosionModelHandler explosion;
        private readonly List<ChangeObject> changes = new List<ChangeObject>();
        private readonly List<GameObject> templates = new List<GameObject>();
        private readonly List<GameObject> markerRoots = new List<GameObject>();
        private object frontLight, rearLight;
        internal MaterialHolder Materials {get;private set;}
        internal Action PresentationChanged;
        internal static MeshRenderer BodyMaterialSource(Transform body)
        {
            bool Far(Transform part){for(var t=part;t!=null&&t!=body;t=t.parent)if(t.name.IndexOf("LOD1",StringComparison.OrdinalIgnoreCase)>=0)return true;return false;}
            return body.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="s060_body").OrderByDescending(r=>r.enabled&&r.gameObject.activeInHierarchy).ThenBy(r=>Far(r.transform)).First();
        }
        internal static Type NativeType(string name) => typeof(ChangeObject).Assembly.GetType("CarChanger.Game."+name,true);
        internal static object Native(string name, params object[] args) => Activator.CreateInstance(NativeType(name),args);
        internal static object Invoke(object owner,string method,params object[] args) => owner.GetType().GetMethod(method,All).Invoke(owner,args);
        internal static void DestroyOwned(Object item)
        {if(item==null)return;if(Application.isPlaying)Object.Destroy(item);else Object.DestroyImmediate(item);}
        internal static void Clear(ChangeObject change)
        {
            if(change==null)return;
            var root=change.Instanced;
            if(root!=null)
            {
                // CC restores transforms only in OnDestroy. Restore now so a
                // same-frame arrangement switch cannot receive a late rollback.
                foreach(var move in root.GetComponentsInChildren<MoveTransformsOnChange>(true))
                {typeof(MoveTransformsOnChange).GetMethod("OnDestroy",All).Invoke(move,null);((IList)typeof(MoveTransformsOnChange).GetField("_transforms",All).GetValue(move)).Clear();}
                root.SetActive(false);
                if(!Application.isPlaying)Object.DestroyImmediate(root);
            }
            change.Clear();
        }
        internal static void EnsurePlacement(ChangeObject change,Transform root)
        {
            foreach(var move in change.Instanced.GetComponentsInChildren<MoveTransformsOnChange>(true))
                if(((IList)typeof(MoveTransformsOnChange).GetField("_transforms",All).GetValue(move)).Count==0)move.Apply(root);
        }
        internal static void ClearReceiver(object receiver)
        {
            var field=receiver.GetType().GetField("_newReceiver",All);var root=(GameObject)field.GetValue(receiver);
            var original=(Object)receiver.GetType().GetField("_original",All).GetValue(receiver);
            if(original==null){if(root!=null){root.SetActive(false);DestroyOwned(root);}return;}
            if(root!=null){root.SetActive(false);if(!Application.isPlaying){Object.DestroyImmediate(root);field.SetValue(receiver,null);}}
            Invoke(receiver,"Clear");
        }
        internal static void UnapplyFittings(object owner,GameObject root)
        {
            // Native helper fields own their ChangeObjects. Clear the leases
            // synchronously before native Unapply restores originals/events.
            foreach(var field in owner.GetType().GetFields(All))
            {
                var value=field.GetValue(owner);
                if(value is ChangeObject change){Clear(change);field.SetValue(owner,null);}
                else if(value!=null&&field.FieldType.FullName=="CarChanger.Game.LocoResourceReceiverHelper")
                {ClearReceiver(value);field.SetValue(owner,null);}
            }
            Invoke(owner,"Unapply",root);
        }
        internal void Bind(TrainCar car,Transform body)
        {
            this.car=car;
            source=BodyMaterialSource(body);
            Materials=new MaterialHolder(car){Body=source.sharedMaterial,BodyExploded=ExplodedBody(car)};
            exterior=car.PaintExterior;interior=car.PaintInterior;
            if(exterior!=null)exterior.OnThemeChanged+=PaintChanged;
            if(interior!=null)interior.OnThemeChanged+=PaintChanged;
        }
        internal static Material ExplodedBody(TrainCar car)
        {
            var door=car.carLivery.explodedExternalInteractablesPrefab.transform.Find("Interactables/Doors/DoorL/C_DoorL/s060_ext_door_L");
            if(door==null)throw new InvalidOperationException("Native exploded S060 body material missing.");
            return door.GetComponent<Renderer>().sharedMaterial;
        }
        internal static GameObject LoadFixedPrefab()
        {
            if(prefab!=null)return prefab;
            var path=Path.Combine(Main.ModPath,"assets","Fairlie","fairlie_bodywork");
            bundle=AssetBundle.LoadFromFile(path);
            if(bundle==null)throw new InvalidOperationException("Fairlie Car Changer bodywork bundle missing: "+path);
            try
            {
                prefab=bundle.LoadAsset<GameObject>(PrefabAddress);
                if(prefab==null||!prefab.activeSelf||prefab.GetComponentsInChildren<MeshFilter>(true).Length!=21||
                   prefab.GetComponentsInChildren<Collider>(true).Length!=0||prefab.GetComponentsInChildren<Rigidbody>(true).Length!=0)
                    throw new InvalidOperationException("Fairlie bodywork must contain only its twenty-one original fixed meshes.");
                if(prefab.GetComponentsInChildren<MonoBehaviour>(true).Any(c=>!(c is UseDefaultMaterial)&&!(c is SwapMaterialOnExplosion)))
                    throw new InvalidOperationException("Unexpected script in decorative Fairlie bodywork.");
                S060NativeSteel.ApplyToPrefab(prefab); S060StereoShaders.Apply(prefab);
                return prefab;
            }
            catch{prefab=null;bundle.Unload(true);bundle=null;throw;}
        }
        internal void AttachFixed(Transform parent) => changes.Add(new ChangeObject(parent,LoadFixedPrefab(),Array.Empty<GameObject>(),false,Materials));
        internal static void BodyMarkers(GameObject root)
        {
            foreach(var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if(r.GetComponent<UseDefaultMaterial>()==null)r.gameObject.AddComponent<UseDefaultMaterial>().Material=SourceMaterial.Body;
                if(r.GetComponent<SwapMaterialOnExplosion>()==null)
                {var marker=r.gameObject.AddComponent<SwapMaterialOnExplosion>();marker.DefaultMaterial=SourceMaterial.BodyExploded;marker.AffectedGameObjects=new[]{r.gameObject};}
            }
        }
        internal void FinishBody(S060FairlieModel model)
        {
            // Authored fixed meshes already carry DVCC material markers. Native
            // copies retain the source renderer's complete material-slot array.
            this.model=model;model.PaintRefresh=RefreshIfNeeded;Refresh();
        }
        private void PaintChanged(TrainCarPaint _) => pending=true;
        private void LateUpdate() => RefreshIfNeeded();
        internal void RefreshIfNeeded()
        {if(!disposed&&car!=null&&model!=null&&(pending||last!=source.sharedMaterial||exploded!=car.isExploded))Refresh();}
        internal void Refresh()
        {
            RemoveExplosion();Materials.Body=source.sharedMaterial;Materials.BodyExploded=ExplodedBody(car);
            NativeType("ComponentProcessor").GetMethod("ProcessComponentsMinimal",All).Invoke(null,new object[]{model.BodyRoot,Materials});
            model.RefreshNativePaint();
            explosion=(ExplosionModelHandler)NativeType("Components.CarChangerExplosionManager").GetMethod("PrepareExplosionHandler",All).Invoke(null,new object[]{model.BodyRoot,Materials});
            last=source.sharedMaterial;exploded=car.isExploded;pending=false;
            PresentationChanged?.Invoke();
        }
        private void RemoveExplosion()
        {
            if(explosion==null)return;var handler=explosion;explosion=null;
            if((bool)typeof(ExplosionModelHandler).GetField("usingExplodedModel",All).GetValue(handler))handler.RevertToUnexplodedModel();
            handler.gameObject.SetActive(false);DestroyOwned(handler.gameObject);
        }
        // All templates contain render geometry only. Original native controls,
        // simulation readers and resource managers are never cloned.
        internal static GameObject RenderTemplate(Transform source,Transform datum,Transform parent,string name,MaterialHolder materials=null,bool damaged=false)
        {
            if(source==null)throw new InvalidOperationException("Native render donor missing: "+name);
            var root=new GameObject(name);root.transform.SetParent(parent,false);
            foreach(var f in source.GetComponentsInChildren<MeshFilter>(true))
            {
                var r=f.GetComponent<MeshRenderer>();if(r==null||f.sharedMesh==null)continue;
                var go=new GameObject(f.name);go.transform.SetParent(root.transform,false);
                SetMatrix(go.transform,datum.worldToLocalMatrix*f.transform.localToWorldMatrix);
                go.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;var copy=go.AddComponent<MeshRenderer>();copy.sharedMaterials=r.sharedMaterials;
                if(materials!=null)
                {
                    bool glass=f.name.IndexOf("glass",StringComparison.OrdinalIgnoreCase)>=0;
                    var kind=glass?(damaged?SourceMaterial.BrokenWindows:SourceMaterial.Windows):(damaged?SourceMaterial.BodyExploded:SourceMaterial.Body);
                    if(glass&&damaged&&materials.WindowsBroken==null)materials.WindowsBroken=r.sharedMaterial;
                    if(glass&&!damaged&&materials.Windows==null)materials.Windows=r.sharedMaterial;
                    go.AddComponent<UseDefaultMaterial>().Material=kind;
                    if(glass)
                    {var window=go.AddComponent<WindowSetup>();window.Renderers=new[]{copy};var b=r.bounds;window.Size=new Vector2(Mathf.Max(.1f,b.size.x,b.size.z),Mathf.Max(.1f,b.size.y));}
                }
            }
            return root;
        }
        internal static void SetMatrix(Transform t,Matrix4x4 m)
        {t.localPosition=m.GetColumn(3);t.localRotation=Quaternion.LookRotation(m.GetColumn(2),m.GetColumn(1));t.localScale=m.lossyScale;}
        internal static string PathFrom(Transform root,Transform part)
        {var names=new List<string>();for(var t=part;t!=root;t=t.parent){if(t==null)throw new InvalidOperationException("Transform outside CC root.");names.Add(t.name);}names.Reverse();return string.Join("/",names);}
        internal static void Move(GameObject markers,Transform root,Transform part,Matrix4x4 local)
        {
            var marker=markers.AddComponent<MoveTransformsOnChange>();marker.TransformPaths=new[]{PathFrom(root,part)};
            marker.Position=local.GetColumn(3);marker.Rotation=Quaternion.LookRotation(local.GetColumn(2),local.GetColumn(1)).eulerAngles;marker.Scale=local.lossyScale;
        }
        private static Bounds CarBounds(MeshFilter filter,Transform car)
        {
            var b=filter.sharedMesh.bounds;var m=car.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            var result=new Bounds(m.MultiplyPoint3x4(b.center),Vector3.zero);
            for(int i=0;i<8;i++)result.Encapsulate(m.MultiplyPoint3x4(b.center+Vector3.Scale(b.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
            return result;
        }
        internal void BindLights(Transform body)
        {
            var parent=new GameObject("[Fairlie CC light templates]");parent.SetActive(false);templates.Add(parent);
            var markers=new GameObject("Rear lamp positions");markers.transform.SetParent(parent.transform,false);
            // The Fairlie's rear end is the front end turned about the cab
            // (S060FairlieModel copies the front lower lamps whole), so each rear
            // glass goes to the mirror of its front glass, as the high lamp did.
            // The native cab-end lamp housings are retired below, not shifted.
            var rear=car.transform.Find("LocoS060_Headlights/RearSide");var front=car.transform.Find("LocoS060_Headlights/FrontSide");
            float Ratio(float a,float b)=>a>.00001f&&b>.00001f?a/b:1f;
            void Mirror(string frontName,string rearName)
            {
                var frontGlass=front.Find(frontName);var rearGlass=rear.Find(rearName);
                if(frontGlass==null||rearGlass==null)throw new InvalidOperationException("Native lamp glass missing: "+frontName+"/"+rearName);
                var frontBounds=CarBounds(frontGlass.GetComponent<MeshFilter>(),car.transform);var rearBounds=CarBounds(rearGlass.GetComponent<MeshFilter>(),car.transform);
                var scale=new Vector3(Ratio(frontBounds.size.x,rearBounds.size.x),Ratio(frontBounds.size.y,rearBounds.size.y),Ratio(frontBounds.size.z,rearBounds.size.z));
                var desired=Matrix4x4.Translate(S060FairliePlan.RearPoint(frontBounds.center))*Matrix4x4.Scale(scale)*Matrix4x4.Translate(-rearBounds.center)*car.transform.worldToLocalMatrix*rearGlass.localToWorldMatrix;
                Move(markers,car.transform,rearGlass,rearGlass.parent.worldToLocalMatrix*car.transform.localToWorldMatrix*desired);
            }
            Mirror("s060_headlight_glass_F_LO","s060_headlight_glass_R_LO");
            Mirror("s060_headlight_glass_F_HI","s060_headlight_glass_R_HI");
            var container=new GameObject("[Fairlie CC lamp positions]");container.transform.SetParent(car.transform,false);markerRoots.Add(container);
            var positions=new ChangeObject(container.transform,markers,Array.Empty<GameObject>(),false,Materials);changes.Add(positions);EnsurePlacement(positions,car.transform);
            // LMS supplies near and distant copies with the same part name.
            // Retire and restore both through the existing DVCC visual lease.
            var oldHousings=body.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="s060_taillight_upper"||t.name=="s060_taillight_lower_left"||t.name=="s060_taillight_lower_right").Select(t=>t.gameObject).ToArray();
            if(!oldHousings.Any(h=>h.name=="s060_taillight_upper")||!oldHousings.Any(h=>h.name=="s060_taillight_lower_left"))throw new InvalidOperationException("Native split rear lamp housings are missing.");
            changes.Add(new ChangeObject(car.transform,null,oldHousings,true,Materials));
            var cfg=ScriptableObject.CreateInstance<LocoS060440Config>();templatesConfig=cfg;
            cfg.RearSettings.TopGlarePosition=S060FairliePlan.RearPoint(cfg.FrontSettings.TopGlarePosition);
            cfg.RearSettings.LeftGlarePosition=S060FairliePlan.RearPoint(cfg.FrontSettings.LeftGlarePosition);cfg.RearSettings.RightGlarePosition=S060FairliePlan.RearPoint(cfg.FrontSettings.RightGlarePosition);
            // 1.5.4 writes HighBeamMesh to the low filter. Keep its mesh slots
            // null and retain the actual native controlled glass renderer.
            frontLight=Native("HeadlightChanges.LocoS060440HeadlightChanger",cfg,car,Enum.Parse(NativeType("HeadlightChanges.HeadlightDirection"),"Front"));Invoke(frontLight,"Apply");
            rearLight=Native("HeadlightChanges.LocoS060440HeadlightChanger",cfg,car,Enum.Parse(NativeType("HeadlightChanges.HeadlightDirection"),"Rear"));Invoke(rearLight,"Apply");
        }
        private LocoS060440Config templatesConfig;
        // Step 2 of the rear-window replacement: retire the native rear glass
        // and rear wipers through the same DVCC lease as the lamp housings.
        internal void BindRearWindows()
        {
            if(!S060FairliePlan.ReplaceRearWindows)return;
            var glass=car.transform.Find("LocoS060_Body/windows");var wipers=car.transform.Find("StuffThatCanBeDisabledWhenNotClose/Wipers");
            var rain=car.transform.Find("StuffThatCanBeDisabledWhenNotClose/Windows");
            // The native rear rain windows (DV.Rain.Window) leave the rain
            // manager cleanly in OnDisable and rejoin in OnEnable on restore.
            var retired=new[]{glass?.Find("s060_cab_window_RL"),glass?.Find("s060_cab_window_RR"),wipers?.Find("WiperDriver_RL"),wipers?.Find("WiperDriver_RR"),rain?.Find("WindowRL"),rain?.Find("WindowRR")};
            if(retired.Any(t=>t==null))throw new InvalidOperationException("Native rear cab glass or wipers missing.");
            changes.Add(new ChangeObject(car.transform,null,retired.Select(t=>t.gameObject).ToArray(),true,Materials));
            // Step 3: the front glass, turned 180 degrees about the cab centre,
            // in the native windows root so it keeps its glass material, its
            // LocoWindowMesh and the native broken-window hide.
            var turn=Matrix4x4.TRS(new Vector3(0,0,2*S060FairliePlan.CabCentre),Quaternion.Euler(0,180,0),Vector3.one);
            void Turned(Transform copy,Transform parent,Transform donor)=>SetMatrix(copy,parent.worldToLocalMatrix*car.transform.localToWorldMatrix*turn*car.transform.worldToLocalMatrix*donor.localToWorldMatrix);
            // Step 4 builds pristine copies from the car prefab (wiper arms at
            // rest, rain-window edges intact) in an inactive holder, wires them,
            // then moves them under the live car, where they wake.
            var prefab=car.carLivery?.prefab;
            var holder=new GameObject("[Fairlie rear wiper templates]");holder.SetActive(false);templates.Add(holder);
            foreach(string side in new[]{"FL","FR"})
            {
                var donor=glass.Find("s060_cab_window_"+side);if(donor==null)throw new InvalidOperationException("Native front cab glass missing: "+side);
                var copy=Object.Instantiate(donor.gameObject,glass,false);copy.name="Fairlie rear glass from "+side;markerRoots.Add(copy);
                Turned(copy.transform,glass,donor);
                // Step 4: the front wiper, turned onto the rear glass and slaved
                // to the live front driver (WiperDriver.master copies its
                // position, speed, direction and droplet flags every tick, so it
                // follows the native wiper switch without joining the
                // WiperController, which rejects slaved drivers).
                try{BindRearWiper(side,copy,prefab,holder.transform,wipers,rain,Turned);}
                catch(Exception ex){if(Main.Logger!=null)Main.Logger.LogException("Fairlie rear wiper from "+side+" not built",ex);else Debug.LogWarning("Fairlie rear wiper from "+side+" not built: "+ex);}
            }
            var order=new GameObject("[Fairlie glass draw order]");order.transform.SetParent(car.transform,false);markerRoots.Add(order);
            order.AddComponent<S060FairlieGlassOrder>().Bind(glass,car.GetComponentInChildren<DV.VFX.WindowDropletsGrabPass>(true));
        }
        private void BindRearWiper(string side,GameObject rearGlass,GameObject prefab,Transform holder,Transform wipers,Transform rain,Action<Transform,Transform,Transform> turned)
        {
            var liveDriver=wipers?.Find("WiperDriver_"+side)?.GetComponent<DV.Rain.WiperDriver>();
            var liveWindow=rain?.Find("Window"+side)?.GetComponent<DV.Rain.Window>();
            var prefabDriver=prefab?.transform.Find("StuffThatCanBeDisabledWhenNotClose/Wipers/WiperDriver_"+side);
            var prefabWindow=prefab?.transform.Find("StuffThatCanBeDisabledWhenNotClose/Windows/Window"+side);
            if(liveDriver==null||prefabDriver==null)throw new InvalidOperationException("Native front wiper driver missing: "+side);
            var driverObject=Object.Instantiate(prefabDriver.gameObject,holder,false);driverObject.name="Fairlie rear wiper from "+side;
            var driver=driverObject.GetComponent<DV.Rain.WiperDriver>();
            if(driver==null||driver.wiper==null||!driver.wiper.transform.IsChildOf(driverObject.transform))
                throw new InvalidOperationException("Native front wiper "+side+" does not own its Wiper.");
            driver.master=liveDriver;driver.wiper.windows=new List<DV.Rain.Window>();
            GameObject windowObject=null;
            if(prefabWindow!=null&&liveWindow!=null&&prefabWindow.GetComponent<DV.Rain.Window>()!=null)
            {
                windowObject=Object.Instantiate(prefabWindow.gameObject,holder,false);windowObject.name="Fairlie rear rain window from "+side;
                var window=windowObject.GetComponent<DV.Rain.Window>();
                window.wipers=new[]{driver.wiper};window.visuals=rearGlass.GetComponentsInChildren<MeshRenderer>(true);
                window.duplicates=new DV.Rain.Window[0];window.dropletRenderingTexture=null;window.rb=liveWindow.rb;
                if(window.windowEdges==null)window.windowEdges=new Transform[0];
            }
            // Wake both under the live car; the window last, so it can add itself
            // to the rear wiper (Window.Awake) after the driver has bound its Wiper.
            // Pose each copy while it is still asleep in the holder (a root at
            // the world origin), then reparent keeping that pose: Window.Awake
            // sets up its simulation from the pose it wakes in.
            turned(driverObject.transform,holder,liveDriver.transform);driverObject.transform.SetParent(wipers,true);markerRoots.Add(driverObject);
            if(windowObject!=null){turned(windowObject.transform,holder,liveWindow.transform);windowObject.transform.SetParent(rain,true);markerRoots.Add(windowObject);}
            var note=$"Fairlie rear wiper from {side}: slaved to the front driver{(windowObject!=null?", with its own rain window":", no rain window")}.";
            if(Main.Logger!=null)Main.Logger.Log(note);else Debug.Log(note);
        }
        public void Dispose()
        {
            if(disposed)return;
            if(!ReferenceEquals(exterior,null))exterior.OnThemeChanged-=PaintChanged;
            if(!ReferenceEquals(interior,null))interior.OnThemeChanged-=PaintChanged;
            RemoveExplosion();
            if(rearLight!=null){Invoke(rearLight,"Unapply");rearLight=null;}
            if(frontLight!=null){Invoke(frontLight,"Unapply");frontLight=null;}
            foreach(var change in changes)Clear(change);changes.Clear();
            foreach(var root in markerRoots)DestroyOwned(root);markerRoots.Clear();
            foreach(var template in templates)DestroyOwned(template);templates.Clear();DestroyOwned(templatesConfig);
            if(model!=null)model.PaintRefresh=null;disposed=true;enabled=false;
        }
        private void OnDestroy(){if(!disposed)Dispose();}
    }

    // James, 18 Dec: the Fairlie's windows showed through steam. The rain glass
    // shader grabs the scene once, early, and a pane drawn after some steam paints
    // that stale picture over it. Seen from outside, draw the panes just before
    // the transparent effects instead. Inside the cab the game uses its second
    // grab, so the stock material is put back.
    internal sealed class S060FairlieGlassOrder : MonoBehaviour
    {
        private MeshRenderer[] panes=new MeshRenderer[0];
        private DV.VFX.WindowDropletsGrabPass grab;
        private readonly Dictionary<Material,Material> early=new Dictionary<Material,Material>();
        private readonly Dictionary<Material,Material> stock=new Dictionary<Material,Material>();
        internal void Bind(Transform glass,DV.VFX.WindowDropletsGrabPass pass)
        {panes=glass.GetComponentsInChildren<MeshRenderer>(true);grab=pass;}
        private void LateUpdate()
        {
            bool inside=grab!=null&&grab.grabPassHackRenderer!=null&&grab.grabPassHackRenderer.activeSelf;
            foreach(var pane in panes)
            {
                if(pane==null)continue;var now=pane.sharedMaterial;if(now==null)continue;
                if(stock.TryGetValue(now,out var original)){if(inside)pane.sharedMaterial=original;continue;}
                if(inside||now.shader==null||now.shader.name.IndexOf("NewWindowDroplets",StringComparison.Ordinal)<0)continue;
                if(!early.TryGetValue(now,out var copy))
                {copy=new Material(now){name=now.name+" (Fairlie, before effects)",renderQueue=2999};early.Add(now,copy);stock.Add(copy,now);}
                pane.sharedMaterial=copy;
            }
        }
        private void OnDestroy()
        {
            foreach(var pane in panes)if(pane!=null&&pane.sharedMaterial!=null&&stock.TryGetValue(pane.sharedMaterial,out var original))pane.sharedMaterial=original;
            foreach(var copy in early.Values)S060FairlieCarChanger.DestroyOwned(copy);
        }
    }
}
#endif
