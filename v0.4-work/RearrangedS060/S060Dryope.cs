#if B99_S060_ARTICULATED
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using DV.Simulation.Brake;
using DV.Wheels;
using LocoSim.Implementations.Wheels;
using UnityEngine;
using Object=UnityEngine.Object;
namespace RearrangedS060
{
    internal static class S060DryopeWheels
    {
        internal static void Bind(Transform root,Mesh near,Mesh far)
        {
            if(near==null||far==null)throw new InvalidOperationException("Native S060 middle driver LOD meshes are missing.");
            for(int lod=0;lod<2;lod++)
            {
                var moving=root.Find("LOD"+lod+"/Moving");
                for(int axle=0;axle<3;axle++)foreach(int side in new[]{-1,1})
                    moving.Find("Axle "+axle+"/Native S060 driver "+side).GetComponent<MeshFilter>().sharedMesh=lod==0?near:far;
            }
            root.GetComponent<LODGroup>().RecalculateBounds();
        }
    }
    internal static class S060DryopeAssets
    {
        private static AssetBundle bundle;
        internal static GameObject Resolve()
        {
            if(bundle==null)bundle=AssetBundle.LoadFromFile(Path.Combine(Main.ModPath,"assets","Dryope","dryope_machinery"));
            if(bundle==null)throw new InvalidOperationException("Dryope authored machinery bundle is missing.");
            var prefab=bundle.LoadAsset<GameObject>("assets/dryope/dryope.prefab")??throw new InvalidOperationException("Dryope prefab is missing.");
            S060NativeSteel.ApplyToPrefab(prefab); S060NativeSteel.ApplyToMachined(prefab); S060StereoShaders.Apply(prefab);
            return prefab;
        }
    }
    internal sealed class S060Dryope : S060Conversion
    {
        internal override string Name => "0-6-0T Dryope (S060 adaptation, 2:1 geared)";
        internal Transform Root => presentation?.Root;
        private S060CarChangerBodywork presentation;
        private S060ArticulatedSimulation simulation;
        private S060NativeQuartering quartering;
        private S060StockCocks stockCocks;
        private S060DryopeEffects effects;
        private BrakesOverheatingController brakeHeat;
        private Renderer[] brakeOriginal;
        private readonly List<(GameObject go,bool active)> hidden=new List<(GameObject,bool)>();
        private readonly List<(Renderer r,bool enabled)> hiddenRenderers=new List<(Renderer,bool)>();
        private readonly List<(Behaviour b,bool enabled)> readers=new List<(Behaviour,bool)>();
        private readonly List<(MeshFilter filter,Mesh original,Mesh copy)> shell=new List<(MeshFilter,Mesh,Mesh)>();
        private readonly List<GameObject> owned=new List<GameObject>();
        protected override void Apply()
        {
            simulation=S060ArticulatedSimulation.Ensure(Parts.Car);
            quartering=new S060NativeQuartering(Parts.MechanismLeft,Parts.MechanismRight);quartering.Retain();
            stockCocks=new S060StockCocks(Parts.Car);stockCocks.Mute();
            foreach(var mechanism in new[]{Parts.MechanismLeft,Parts.MechanismRight})Hide(mechanism.gameObject);
            for(int i=1;i<=3;i++)Hide(Parts.AxleFor(i).gameObject);
            foreach(var reader in Parts.Car.GetComponentsInChildren<PoweredWheelRotationViaAnimation>(true)){readers.Add((reader,reader.enabled));reader.enabled=false;}
            foreach(var r in Parts.Body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("s060_cylinder_",StringComparison.Ordinal)||r.name.Contains("caliper")||r.name.Contains("brake_shoes")))
            {hiddenRenderers.Add((r,r.enabled));r.enabled=false;}
            RelieveShell(Parts.Body);
            presentation=S060CarChangerBodywork.AttachPrefab(Parts.Car,Parts.Body,S060DryopeAssets.Resolve(),"Dryope machinery");
            RetireOilShelves();
            var nativeWheels=Parts.Body.GetComponentsInChildren<MeshFilter>(true);
            S060DryopeWheels.Bind(Root,
                nativeWheels.FirstOrDefault(f=>f.sharedMesh!=null&&f.sharedMesh.name=="s060_Wheels_02")?.sharedMesh,
                nativeWheels.FirstOrDefault(f=>f.sharedMesh!=null&&f.sharedMesh.name=="s060_Wheels_02_LOD1")?.sharedMesh);
            var high=Root.Find("LOD0/Moving");
            var powered=new List<PoweredWheel>();
            for(int i=0;i<3;i++)
            {
                var original=Parts.AxleFor(i+1);
                var go=Object.Instantiate(original.gameObject,original.parent);owned.Add(go);go.name="[axle] Dryope "+i;
                go.transform.position=Parts.Car.transform.TransformPoint(new Vector3(0,S060DryopeLayout.Radius,S060DryopeLayout.AxleZ(i)));
                foreach(var r in go.GetComponentsInChildren<Renderer>(true))r.enabled=false;
                var wheel=go.GetComponent<PoweredWheel>();wheel.wheelTransform=high.Find("Axle "+i);powered.Add(wheel);go.SetActive(true);
            }
            Physics.Apply(S060DryopeLayout.Radius,powered.ToArray(),3,1);
            Parts.FrontBogie.axles=Parts.RearBogie.axles=null;
            simulation.Select(S060EngineMode.Dryope);
            Root.gameObject.AddComponent<S060DryopeMotion>().Bind((S060DryopeEngine)simulation.Bank.Main.Selected,simulation.Bank.Main.GearedTurns);
            effects=S060DryopeEffects.Bind(Parts.Car,Root.gameObject);
            brakeHeat=Parts.Car.GetComponent<BrakesOverheatingController>();
            if(brakeHeat==null)throw new InvalidOperationException("Native brake heating controller is missing.");
            brakeOriginal=brakeHeat.brakeRenderers;
            brakeHeat.brakeRenderers=brakeOriginal.Concat(Root.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("Brake shoe ",StringComparison.Ordinal))).ToArray();
        }
        // Retire the original fixed low frame in the machinery bay. Preserve the
        // cab, boiler, native end beams and controls; own and restore each mesh copy.
        internal void RelieveShell(Transform body)
        {
            foreach(var f in body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="s060_body"&&f.sharedMesh!=null))
            {
                if(!f.sharedMesh.isReadable)throw new InvalidOperationException("Dryope requires the readable native S060 shell.");
                var original=f.sharedMesh;var copy=Object.Instantiate(original);copy.name="Dryope native frame relief";
                var matrix=body.worldToLocalMatrix*f.transform.localToWorldMatrix;var v=original.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
                for(int sub=0;sub<original.subMeshCount;sub++)
                {
                    var t=original.GetTriangles(sub);var keep=new List<int>();
                    for(int i=0;i<t.Length;i+=3)
                    {
                        bool lower=true;
                        for(int k=0;k<3;k++){var p=v[t[i+k]];lower&=p.y<1.60f&&p.z>-1.85f&&p.z<3.55f;}
                        if(!lower){keep.Add(t[i]);keep.Add(t[i+1]);keep.Add(t[i+2]);}
                    }
                    copy.SetTriangles(keep,sub);
                }
                shell.Add((f,original,copy));f.sharedMesh=copy;
            }
        }
        // The authored bundle still carries the fixed oil shelves above the drivers
        // (and their supports). Cups now ride the rods, so the shelves are switched off
        // in this instance; the bundle itself is unchanged.
        private void RetireOilShelves()
        {
            foreach(var t in Root.GetComponentsInChildren<Transform>(true))
                if(t!=null&&t.name.StartsWith("Oil shelf",StringComparison.Ordinal))t.gameObject.SetActive(false);
        }
        // Four cups a side, all upright and travelling with the motion: one on top of
        // each coupling-rod big end (the rod boss follows the wheel pin) and one on
        // the outer face of the crosshead. The boss and crosshead transforms are only
        // translated by S060DryopeMotion, so children keep the car's orientation.
        internal Dictionary<int,Transform> OilSeats()
        {
            var moving=Root.Find("LOD0/Moving");
            var result=new Dictionary<int,Transform>();
            foreach(bool left in new[]{true,false})
            {
                int side=left?-1:1;var circuits=S060OilingTopology.SideCircuits(S060Arrangement.Dryope,left);
                for(int axle=0;axle<3;axle++)
                {
                    var boss=moving.Find("Rod boss "+side+" "+axle);
                    var bounds=boss.GetComponent<MeshFilter>().sharedMesh.bounds;
                    result.Add(circuits[axle==0?0:axle==1?1:3],OilSeat(boss,"big end "+axle,new Vector3(bounds.center.x,bounds.max.y,0)));
                }
                // Outer face of the central block (CrossheadBlock: +/-.08 m in X), mid-height.
                result.Add(circuits[2],OilSeat(moving.Find("Crosshead "+side),"crosshead",new Vector3(side*.08f,0,.03f)));
            }
            return result;
        }
        private static Transform OilSeat(Transform parent,string name,Vector3 local)
        {
            var seat=parent.Find("[S060 oil seat] "+name);
            if(seat==null){seat=new GameObject("[S060 oil seat] "+name).transform;seat.SetParent(parent,false);}
            seat.localPosition=local;seat.localRotation=Quaternion.identity;return seat;
        }
        private void Hide(GameObject go){hidden.Add((go,go.activeSelf));go.SetActive(false);}
        protected override void Undo()
        {
            effects?.Dispose();effects=null;
            if(brakeHeat!=null&&brakeOriginal!=null){brakeHeat.brakeRenderers=brakeOriginal;brakeOriginal=null;}
            simulation?.Select(S060EngineMode.Simple);Physics.Restore();
            presentation?.Dispose();presentation=null;
            foreach(var item in owned)if(item!=null){item.SetActive(false);Destroy(item);}owned.Clear();
            RestoreShell();
            foreach(var h in hidden)if(h.go!=null)h.go.SetActive(h.active);hidden.Clear();
            foreach(var h in hiddenRenderers)if(h.r!=null)h.r.enabled=h.enabled;hiddenRenderers.Clear();
            foreach(var h in readers)if(h.b!=null)h.b.enabled=h.enabled;readers.Clear();
            quartering?.Dispose();quartering=null;stockCocks?.Dispose();stockCocks=null;
            Parts.FrontBogie.axles=Parts.RearBogie.axles=null;
        }
        internal void RestoreShell(){foreach(var p in shell){if(p.filter!=null)p.filter.sharedMesh=p.original;if(p.copy!=null)Destroy(p.copy);}shell.Clear();}
        protected override void ReleasePresentationMeshes(){presentation?.Dispose();RestoreShell();}
        private static void Destroy(Object o){if(Application.isPlaying)Object.Destroy(o);else Object.DestroyImmediate(o);}
    }
}
#endif
