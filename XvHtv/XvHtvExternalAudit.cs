#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using UnityEngine;

// Actual native indicator/port-reader callbacks, using decoded S060 stage order
// and thresholds. No live simulation or gameplay is initialized.
public static class XvHtvExternalAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static object Get(object o,string name)=>o.GetType().GetField(name,All)?.GetValue(o)??o.GetType().GetProperty(name,All).GetValue(o);
    static void Set(object o,string name,object value){var f=o.GetType().GetField(name,All);if(f!=null)f.SetValue(o,value);else o.GetType().GetProperty(name,All).SetValue(o,value);}
    static Transform Child(Transform root,string path)
    {foreach(var name in path.Split('/')){var next=root.Find(name);if(next==null){var go=new GameObject(name);go.transform.SetParent(root,false);next=go.transform;}root=next;}return root;}
    public sealed class CoalProbe
    {
        internal Component Indicator,Reader;internal object Input,Capacity;internal GameObject[] Originals;internal Transform Car;
        internal Vector3[][][] Points;
    }
    public static CoalProbe PrepareCoal(Assembly game,Assembly sim,Transform car,Transform external)
    {
        var pile=external.Find("Indicators/I_CoalStorage");if(pile==null)throw new Exception("Native coal fixture hierarchy missing");
        var type=game.GetType("IndicatorModelChanger",true);var indicator=pile.GetComponent(type)??pile.gameObject.AddComponent(type);
        var stages=Enumerable.Range(0,7).Select(i=>pile.Find("LocoS060_coal"+(7-i))?.gameObject??throw new Exception("Native coal stage missing")).ToArray();
        Set(indicator,"indicatorModels",stages);Set(indicator,"switchPercentage",new[]{.10f,.25f,.40f,.55f,.70f,.85f});Set(indicator,"minValue",0f);Set(indicator,"maxValue",1f);Set(indicator,"value",0f);Call(indicator,"Awake");
        var readerType=game.GetType("DV.Simulation.Ports.IndicatorPortReader",true);var reader=pile.GetComponent(readerType)??pile.gameObject.AddComponent(readerType);
        Set(reader,"portId","coal.NORMALIZED");Set(reader,"indicatorRangeScalerPortId","coal.CAPACITY");Set(reader,"valueMultiplier",1f);
        var portType=sim.GetType("LocoSim.Implementations.Port",true);
        object Port(string id,float value)
        {var p=FormatterServices.GetUninitializedObject(portType);Set(p,"id",id);Set(p,"type",Enum.Parse(portType.GetField("type").FieldType,"OUT"));Set(p,"value",value);return p;}
        var input=Port("coal.NORMALIZED",.22f);var capacity=Port("coal.CAPACITY",5500);
        Call(reader,"Init",input,null,capacity);
        return new CoalProbe{Indicator=indicator,Reader=reader,Input=input,Capacity=capacity,Originals=stages,Car=car,
            Points=stages.Select(s=>s.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh.vertices.Select(v=>car.InverseTransformPoint(f.transform.TransformPoint(v))).ToArray()).ToArray()).ToArray()};
    }
    public static void ValidateCoal(CoalProbe probe,Action<bool,string> check)
    {
        var models=(GameObject[])Get(probe.Indicator,"indicatorModels");
        check(models.Length==7&&!ReferenceEquals(models,probe.Originals),"Native coal helper replaces all seven stages without changing native reader");
        check(probe.Originals.All(s=>!s.activeSelf),"Original native coal models are retired while their native indicator stays authoritative");
        for(int stage=0;stage<models.Length;stage++)
        {
            var filters=models[stage].GetComponentsInChildren<MeshFilter>(true);check(filters.Length==probe.Points[stage].Length,"Every native coal layer is retained in its corresponding stage");
            for(int f=0;f<filters.Length;f++)
            {
                var actual=filters[f].sharedMesh.vertices.Select(v=>probe.Car.InverseTransformPoint(filters[f].transform.TransformPoint(v))).ToArray();
                var source=probe.Points[stage][f];check(actual.Length==source.Length,"Native coal stage source vertex count retained");
                for(int i=0;i<actual.Length;i++)
                {var expected=source[i];expected.z=-3.499817f+(expected.z+3.499817f)*2.5f;check((actual[i]-expected).sqrMagnitude<.00000004f,"Actual helper-owned native coal vertices fit the extended bunker");}
            }
        }
        // XV stages switch on visible hopper height: native stages 7..5 sit
        // beneath the hopper frame (tops below 2.40 m), 4..1 fill it.
        var limits=(float[])Get(probe.Indicator,"switchPercentage");
        check(limits.SequenceEqual(new[]{.02f,.04f,.06f,.26f,.555f,.855f}),"XV coal stages switch on the visible hopper height they fill");
        Set(probe.Input,"Value",.40f);
        var shown=models.Where(m=>m.activeSelf).SelectMany(m=>m.GetComponentsInChildren<MeshFilter>(true)).SelectMany(f=>f.sharedMesh.vertices.Select(v=>probe.Car.InverseTransformPoint(f.transform.TransformPoint(v)))).ToArray();
        float top=shown.Length==0?0:shown.Max(v=>v.y);
        check(top>2.85f&&top<3.15f,"A converted full stock load (40%) shows coal about 40% up the visible hopper, not beneath its frame; top="+top.ToString("F3"));
        foreach(float fill in new[]{0f,.01f,.03f,.05f,.10f,.26f,.40f,.50f,.555f,.70f,.855f,1f})
        {
            Set(probe.Input,"Value",fill);int index=fill==0?-1:limits.Count(l=>fill>=l);
            for(int i=0;i<models.Length;i++)check(models[i].activeSelf==(i==index),"Actual native IndicatorPortReader selects the correct finite coal stage at fill "+fill);
        }
        Set(probe.Capacity,"Value",2500f);Set(probe.Input,"Value",.5f);check(Mathf.Abs((float)Get(probe.Indicator,"NormalizedValue")-.5f)<.0001f,"Native capacity-scaled coal indicator retains finite normalized level");
        Set(probe.Capacity,"Value",5500f);Set(probe.Input,"Value",1f);
    }
    public static void SetFill(CoalProbe probe,float fill)=>Set(probe.Input,"Value",fill);
    public static MeshFilter[] VisibleCoal(CoalProbe probe)=>((GameObject[])Get(probe.Indicator,"indicatorModels")).Where(s=>s.activeSelf).SelectMany(s=>s.GetComponentsInChildren<MeshFilter>(true)).ToArray();
    public static void ValidateCoalRestored(CoalProbe probe,Action<bool,string> check)
    {
        check(ReferenceEquals(Get(probe.Indicator,"indicatorModels"),probe.Originals),"Native coal stage array is restored exactly");
        Set(probe.Input,"Value",0f);check(probe.Originals.All(s=>!s.activeSelf),"Empty native coal state remains empty after stock restore");
        Set(probe.Input,"Value",1f);check(probe.Originals[6].activeSelf&&probe.Originals.Take(6).All(s=>!s.activeSelf),"Full native coal state returns after stock restore");
        Call(probe.Reader,"Deinit");
    }
    public static readonly Vector3 BrakeCompressorHome=new Vector3(-.8445f,2.5955f,3.1105f);
    public static Dictionary<Transform,Vector3> PrepareEffects(Transform car,Transform external)
    {
        var homes=new Dictionary<Transform,Vector3>();
        foreach(var item in new[]{(name:"SteamSafetyRelease",p:new Vector3(.1071f,3.9135f,.699f)),(name:"DynamoSteam",p:new Vector3(-.546f,3.309f,3.2906f)),(name:"SteamSmoke",p:new Vector3(0,3.6f,3.22f)),(name:"Whistle",p:new Vector3(.3f,3.48f,-.061f))})
        {var t=Child(car,"LocoS060_Particles/"+item.name);t.localPosition=item.p;homes.Add(t,item.p);}
        var dynamo=Child(external,"Interactables/Dynamo");dynamo.localPosition=new Vector3(-.5676674f,3.013545f,2.909274f);homes.Add(dynamo,car.InverseTransformPoint(dynamo.position));
        var label=Child(external,"LocoS060_ExternalInteractables_Labels/Dynamo");label.localPosition=new Vector3(-.479f,2.9221f,2.7849f);homes.Add(label,car.InverseTransformPoint(label.position));
        // Stock brake-compressor valve and its "AirPump" label (extracted bounds centres).
        var valve=Child(external,"Interactables/BrakeCompressor");valve.localPosition=BrakeCompressorHome;homes.Add(valve,car.InverseTransformPoint(valve.position));
        var pumpLabel=Child(external,"LocoS060_ExternalInteractables_Labels/AirPump");pumpLabel.localPosition=new Vector3(-.8955f,2.4415f,3.1105f);homes.Add(pumpLabel,car.InverseTransformPoint(pumpLabel.position));
        return homes;
    }
    public static void ValidateEffects(Dictionary<Transform,Vector3> homes,Transform car,float frontShift,Action<bool,string> check)
    {
        foreach(var entry in homes)
        {var delta=entry.Key.name=="SteamSafetyRelease"?new Vector3(0,(3.16f+(3.9135f-3.16f)*.75f)-3.9135f,1.5f-.702515f):entry.Key.name=="Whistle"?Vector3.zero:Vector3.forward*frontShift;check((car.InverseTransformPoint(entry.Key.position)-entry.Value-delta).sqrMagnitude<.000001f,"Native emitter/dynamo control follows its actual lowered fitting: "+entry.Key.name);}
    }
    public static void ValidateEffectsRestored(Dictionary<Transform,Vector3> homes,Transform car,Action<bool,string> check)
    {foreach(var entry in homes)check((car.InverseTransformPoint(entry.Key.position)-entry.Value).sqrMagnitude<.00000001f,"Native emitter/control original placement restores: "+entry.Key.name);}
}
#endif
