#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Native buffer Awake parenting and compression, plus original glass/housing
// geometry relationships. Inactive fixture only; no coupling scanner is started.
public static class XvHtvBufferAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static void Set(object o,string name,object value)=>o.GetType().GetField(name,All).SetValue(o,value);
    static Transform Child(Transform root,string name){var g=new GameObject(name);g.transform.SetParent(root,false);return g.transform;}
    static Bounds BoundsOf(IEnumerable<MeshFilter> filters,Transform datum)
    {
        bool first=true;var bounds=new Bounds();
        foreach(var filter in filters)
        {
            var m=filter.sharedMesh;var v=m.vertices;var matrix=datum.worldToLocalMatrix*filter.transform.localToWorldMatrix;
            foreach(int i in m.triangles.Distinct())
            {var p=matrix.MultiplyPoint3x4(v[i]);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
        }
        if(first)throw new Exception("Native lamp/mesh reference has no triangles");return bounds;
    }
    public sealed class State
    {
        internal Transform Car;internal readonly List<Rig> Rigs=new List<Rig>();internal readonly List<Lamp> Lamps=new List<Lamp>();
    }
    internal sealed class Rig
    {
        internal bool Front;internal Component Controller;internal Transform Root;internal Transform[] Anchors,Heads;
        internal Vector3[][] Vertices;internal Vector3[] HeadLocal;internal Quaternion[] HeadRotation;
    }
    internal sealed class Lamp
    {
        internal string GlassPath;internal string[] Housings;internal Vector3 NativeGlassToHousing;
    }
    public static State Prepare(Assembly game,Transform car,Transform body,Action<bool,string> check)
    {
        var state=new State{Car=car};var root=car.Find("[buffers]")??throw new Exception("Native buffer heads must be loaded first");
        var controllerType=game.GetType("TrainBufferController",true);var scannerType=controllerType.GetField("couplingScanner").FieldType;
        foreach(bool front in new[]{true,false})
        {
            var rig=Child(root,"BuffersAndChainRig");rig.localPosition=new Vector3(0,1.05f,front?4.3517475f:-4.3517475f);rig.localRotation=front?Quaternion.identity:Quaternion.Euler(0,180,0);
            var anchors=new[]{Child(rig,"buffer anchor left"),Child(rig,"buffer anchor right")};anchors[0].localPosition=new Vector3(-.86406314f,0,.30f);anchors[1].localPosition=new Vector3(.86406314f,0,.30f);
            // Native rear rig faces backwards: local left owns the positive-X
            // rear head. These names match the serialized native references.
            var heads=new[]{root.Find(front?"Buffer_FL":"Buffer_RR"),root.Find(front?"Buffer_FR":"Buffer_RL")};
            if(heads.Any(t=>t==null))throw new Exception("Native four-head geometry missing");
            var points=heads.Select(h=>h.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v=>car.InverseTransformPoint(h.TransformPoint(v))).ToArray()).ToArray();
            var controller=rig.gameObject.AddComponent(controllerType);var scanner=rig.gameObject.AddComponent(scannerType);
            Set(controller,"couplingScanner",scanner);Set(controller,"bufferAnchorLeft",anchors[0]);Set(controller,"bufferAnchorRight",anchors[1]);Set(controller,"bufferModelLeft",heads[0]);Set(controller,"bufferModelRight",heads[1]);
            Call(controller,"Awake");
            for(int i=0;i<2;i++)check(heads[i].parent==anchors[i],"Actual TrainBufferController.Awake reparents native buffer heads to their compression anchors");
            state.Rigs.Add(new Rig{Front=front,Root=rig,Controller=controller,Anchors=anchors,Heads=heads,Vertices=points,HeadLocal=heads.Select(h=>h.localPosition).ToArray(),HeadRotation=heads.Select(h=>h.localRotation).ToArray()});
        }
        foreach(var pair in new[]{
            (path:"LocoS060_Headlights/FrontSide/s060_headlight_glass_F_HI",parts:new[]{"s060_headlight"}),
            (path:"LocoS060_Headlights/FrontSide/s060_headlight_glass_F_LO",parts:new[]{"s060_headlight_lower_left","s060_headlight_lower_right"}),
            (path:"LocoS060_Headlights/RearSide/s060_headlight_glass_R_HI",parts:new[]{"s060_taillight_upper"}),
            (path:"LocoS060_Headlights/RearSide/s060_headlight_glass_R_LO",parts:new[]{"s060_taillight_lower_left","s060_taillight_lower_right"})})
        {
            var glass=car.Find(pair.path)?.GetComponent<MeshFilter>();if(glass==null)throw new Exception("Native controlled lamp glass must be loaded: "+pair.path);
            var housings=pair.parts.Select(n=>body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name==n).OrderByDescending(f=>f.sharedMesh.triangles.Length).First()).ToArray();
            state.Lamps.Add(new Lamp{GlassPath=pair.path,Housings=pair.parts,NativeGlassToHousing=BoundsOf(new[]{glass},car).center-BoundsOf(housings,car).center});
        }
        return state;
    }
    public static void ValidateBuffers(State state,float frontShift,float rearExtension,Action<bool,string> check)
    {
        foreach(var rig in state.Rigs)
        {
            var home=rig.Root.localToWorldMatrix;
            foreach(var compression in new[]{new Vector2(0,0),new Vector2(.5f,.2f),new Vector2(1,1),Vector2.zero})
            {
                Call(rig.Controller,"UpdateBufferCompression",compression.x,compression.y);
                check(rig.Root.localToWorldMatrix==home,"Native buffer compression leaves relocated rig fixed");
                for(int i=0;i<2;i++)
                {
                    float amount=i==0?compression.x:compression.y;float offset=(rig.Front?frontShift:-rearExtension)+(rig.Front?-1:1)*.30f*amount;
                    check(Mathf.Abs(rig.Anchors[i].localPosition.z-.30f*(1-amount))<.00001f,"Actual native buffer anchor compresses over its original travel");
                    check((rig.Heads[i].localPosition-rig.HeadLocal[i]).sqrMagnitude<.00000001f&&Quaternion.Angle(rig.Heads[i].localRotation,rig.HeadRotation[i])<.001f,"Native buffer head remains attached in its authored anchor pose");
                    var m=rig.Heads[i].GetComponent<MeshFilter>().sharedMesh;var v=m.vertices;
                    for(int j=0;j<v.Length;j++)check((state.Car.InverseTransformPoint(rig.Heads[i].TransformPoint(v[j]))-rig.Vertices[i][j]-Vector3.forward*offset).sqrMagnitude<.00000004f,"Actual native buffer geometry follows one end translation plus native compression");
                }
            }
        }
    }
    public static void ValidateLampAliases(State state,Transform model,Action<bool,string> check)
    {
        var filters=model.GetComponentsInChildren<MeshFilter>(true);
        foreach(var lamp in state.Lamps)
        {
            var nativeGlass=state.Car.Find(lamp.GlassPath).GetComponent<MeshFilter>();
            var aliases=lamp.Housings.Select(n=>filters.Single(f=>f.name==n)).ToArray();
            var delta=BoundsOf(new[]{nativeGlass},state.Car).center-BoundsOf(aliases,state.Car).center;
            check((delta-lamp.NativeGlassToHousing).sqrMagnitude<.000001f,"DVCC-owned lamp housings preserve the actual native controlled-glass relationship: "+lamp.GlassPath);
            check(aliases.All(f=>f.GetComponent<Renderer>().enabled),"Native lamp housings remain visible under the XV DVCC owner, independent of retired body LODs");
        }
    }
    public static void Release(State state)
    {foreach(var rig in state.Rigs)Call(rig.Controller,"OnDestroy");}
}
#endif
