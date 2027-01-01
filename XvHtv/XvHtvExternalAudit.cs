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
        // Its native meshes are already in car space beneath this root.
        var release=external.Find("Interactables/BrakeCylinderRelease")??throw new Exception("Native brake release fixture missing");homes.Add(release,car.InverseTransformPoint(release.position));
        return homes;
    }
    // The chuff sound stands just behind the smoke in the stock audio prefab, and must follow it to the Saxon's own chimney.
    public static void ChuffPlace(object presentation,Transform car,Dictionary<Transform,Vector3> homes,float shift,Action<bool,string> check)
    {
        var chuff=Child(car,"LocoS060_Audio/[sim] Engine/SteamChuff");chuff.localPosition=new Vector3(0,3.6f,3.19f);var home=car.InverseTransformPoint(chuff.position);homes.Add(chuff,home);
        Call(presentation,"FitAudio",car.Find("LocoS060_Audio"));
        check(shift>.1f&&Vector3.Distance(car.InverseTransformPoint(chuff.position),home+Vector3.forward*shift)<.0001f,"Chuffs sound from the Saxon's own chimney");
        float smoke=car.InverseTransformPoint(car.Find("LocoS060_Particles/SteamSmoke").position).z;
        check(Mathf.Abs(car.InverseTransformPoint(chuff.position).z-smoke)<.05f,"Chuff sound and smoke leave the same chimney");
    }
    // Midway between the first two axles of the rear engine.
    public const float ReleaseShift=-2.990f+2.466f;
    // The hanging bracket and handle, at the moved position, against every part
    // of the built engine. The frame plate is what the pipe passes through.
    public static void ReleaseClearance(GameObject template,Transform car,Transform external,Action<bool,string> check)
    {
        var parts=external.Find("Interactables/BrakeCylinderRelease").GetComponentsInChildren<MeshFilter>(true).Where(f=>!f.name.Contains("LOD1")).ToArray();
        check(parts.Length==2,"Native brake release bracket and handle are both present: "+parts.Length);
        var boxes=parts.Select(f=>{var v=f.sharedMesh.vertices.Select(p=>car.InverseTransformPoint(f.transform.TransformPoint(p))).ToArray();var b=new Bounds(v[0],Vector3.zero);foreach(var p in v)b.Encapsulate(p);return b;}).ToArray();
        foreach(var b in boxes)check(Mathf.Abs(b.center.z+2.99f)<.01f,"Brake release hangs midway between the first two axles: "+b.center.z.ToString("F3"));
        float low=boxes.Min(b=>b.min.y);
        foreach(var f in template.GetComponentsInChildren<MeshFilter>(true))
        {
            if(f.sharedMesh==null)continue;var v=f.sharedMesh.vertices;var t=f.sharedMesh.triangles;var m=template.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;for(int i=0;i<v.Length;i++)v[i]=m.MultiplyPoint3x4(v[i]);
            if(f.name=="Native coupling rod"&&f.transform.parent.parent.parent.name.StartsWith("Rear"))
            {
                // Only the shank passes mid-gap: the eyes stay at least 0.49 m away.
                var r=f.sharedMesh.vertices;float mid=f.sharedMesh.bounds.center.z,shank=float.NegativeInfinity;
                for(int i=0;i<t.Length;i++)
                {
                    var p=r[t[i]];var q=r[t[i%3==2?i-2:i+1]];if(Mathf.Abs(p.z-mid)<=.40f)shank=Mathf.Max(shank,p.y);
                    foreach(float cut in new[]{mid-.40f,mid,mid+.40f})if((p.z-cut)*(q.z-cut)<0)shank=Mathf.Max(shank,Mathf.Lerp(p.y,q.y,(cut-p.z)/(q.z-p.z)));
                }
                float gap=low-(.567f+.25515f+shank);Debug.Log("Brake release above coupling rod shank: "+gap.ToString("F4")+" shank "+shank.ToString("F4"));
                check(shank>.02f&&gap>.010f,"Coupling rod at the top of its throw passes below the brake release: "+gap.ToString("F3"));
            }
            if(f.name.StartsWith("Main plate frame"))continue;
            foreach(var b in boxes)
            {
                bool hit=false;
                for(int i=0;i<t.Length&&!hit;i+=3)
                {var q=new Bounds(v[t[i]],Vector3.zero);q.Encapsulate(v[t[i+1]]);q.Encapsulate(v[t[i+2]]);hit=q.size.sqrMagnitude<.04f?q.Intersects(b):q.Intersects(b)&&Cuts(b,v[t[i]],v[t[i+1]],v[t[i+2]]);}
                // The bracket is let into the cab underside it hangs from, as in stock.
                if(f.name=="Retained S060 cab and bunker"&&b.max.y>1.30f){check(hit&&b.max.y<1.33f,"Brake release bracket reaches the cab underside");continue;}
                check(!hit,"Brake release stands clear of "+f.transform.parent.name+"/"+f.name);
            }
        }
        // Whole flange circles, both neighbouring axles, 20 mm margin.
        foreach(float axle in new[]{-3.74f,-2.24f})foreach(var b in boxes)
        {float z=Mathf.Max(0,Mathf.Abs(b.center.z-axle)-b.extents.z),y=Mathf.Max(0,b.min.y-.567f);check(Mathf.Sqrt(z*z+y*y)>.64f+.02f,"Brake release clears the complete wheel sweep");}
    }
    static bool Cuts(Bounds b,Vector3 p,Vector3 q,Vector3 r)
    {const int n=40;for(int i=0;i<=n;i++)for(int j=0;j<=n-i;j++)if(b.Contains(p+(q-p)*i/n+(r-p)*j/n))return true;return false;}
    public static void ValidateEffects(Dictionary<Transform,Vector3> homes,Transform car,float frontShift,Action<bool,string> check)
    {
        foreach(var entry in homes)
        {var delta=entry.Key.name=="SteamSafetyRelease"?new Vector3(0,(3.16f+(3.9135f-3.16f)*.75f)-3.9135f,1.5f-.702515f):entry.Key.name=="Whistle"?Vector3.zero:entry.Key.name=="BrakeCylinderRelease"?Vector3.forward*ReleaseShift:Vector3.forward*frontShift;check((car.InverseTransformPoint(entry.Key.position)-entry.Value-delta).sqrMagnitude<.000001f,"Native emitter/dynamo control follows its actual lowered fitting: "+entry.Key.name);}
    }
    public static void ValidateEffectsRestored(Dictionary<Transform,Vector3> homes,Transform car,Action<bool,string> check)
    {foreach(var entry in homes)check((car.InverseTransformPoint(entry.Key.position)-entry.Value).sqrMagnitude<.00000001f,"Native emitter/control original placement restores: "+entry.Key.name);}
}
#endif
