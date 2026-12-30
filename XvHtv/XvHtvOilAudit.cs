#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using UnityEngine;
using Object=UnityEngine.Object;

// Render-only native cup geometry and production marker/circuit checks.
// Functional ManualOilingPoints/controller/lid startup is deliberately not
// represented by these preview copies or reported as runtime acceptance.
public static class XvHtvOilAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    [Serializable] sealed class Data{public Entry[] meshes;}
    [Serializable] sealed class Entry{public string name;public Vector3[] vertices;public Vector2[] uv;public int[] triangles;}
    internal sealed class Mount
    {
        internal int Circuit;internal Transform Seat,Cup,Body,Frame,Surface;internal Mesh Mesh;internal Vector3 Foot;
    }
    public sealed class State
    {
        internal readonly List<Mount> Mounts=new List<Mount>();internal MonoBehaviour[] Motion;internal Type Geometry;internal Transform Root;
        internal int Poses;internal float MaxFootError,MaxRadiusError,MinimumDeckGap=float.PositiveInfinity;
    }
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==name&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static Transform Draw(Transform parent,string name,Mesh mesh,Material material)
    {var go=new GameObject(name);go.transform.SetParent(parent,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;return go.transform;}
    public static State Prepare(Assembly mod,Transform root,List<Object> owned,Action<bool,string> check)
    {
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")),"native-oilcups.json")));
        Mesh Mesh(string name)
        {var entry=data.meshes.Single(item=>item.name==name);var mesh=new Mesh{name=name,vertices=entry.vertices,uv=entry.uv,triangles=entry.triangles};mesh.RecalculateBounds();mesh.RecalculateNormals();owned.Add(mesh);return mesh;}
        var simple=Mesh("OilCup01_LOD0");var bent=Mesh("OilCup02_LOD0");var cap=Mesh("OilCupCap_LOD0");
        var material=new Material(Shader.Find("Standard")){name="Offline native oil cup brass",color=new Color(.48f,.30f,.09f)};material.SetFloat("_Metallic",.65f);material.SetFloat("_Glossiness",.3f);owned.Add(material);
        var state=new State{Root=root,Geometry=mod.GetType("RearrangedS060.S060OilCupGeometry",true)};
        var frames=new[]{root.Find("Rear HP fixed engine"),root.Find("Front LP fixed engine")};
        var motionType=mod.GetType("RearrangedS060.S060XvHtvMotion",true);var frameField=motionType.GetField("frame",All);
        // Production motion components live on the native car so an inactive
        // DVCC render hierarchy cannot freeze them. Resolve by bound frame.
        var owners=root.root.GetComponentsInChildren(motionType,true).Cast<MonoBehaviour>().ToArray();
        state.Motion=frames.Select(f=>owners.Single(m=>(Transform)frameField.GetValue(m)==f)).ToArray();
        check(state.Motion.All(m=>m!=null),"Oil preview uses both actual production XV motion owners");
        // Invoke the conversion's real mapping, without running a conversion or
        // inventing another set of circuit IDs for the fixture.
        var xvType=mod.GetType("RearrangedS060.S060XvHtv",true);var xv=FormatterServices.GetUninitializedObject(xvType);var motions=Array.CreateInstance(motionType,2);
        for(int i=0;i<2;i++)motions.SetValue(state.Motion[i],i);xvType.GetField("motions",All).SetValue(xv,motions);
        xvType.GetField("<Frames>k__BackingField",All).SetValue(xv,frames);
        var seats=(IDictionary)Call(xv,"OilSeats");var ids=seats.Keys.Cast<int>().OrderBy(i=>i).ToArray();
        check(ids.Length==12&&ids.SequenceEqual(Enumerable.Range(0,12)),"Production Saxon mapping provides exactly twelve unique existing active oil circuits");
        check(seats.Values.Cast<Transform>().Distinct().Count()==12,"Each production oil circuit has its own moving big-end marker");
        foreach(DictionaryEntry pair in seats)
        {
            int circuit=(int)pair.Key;var seat=(Transform)pair.Value;int group=seat.IsChildOf(frames[0])?0:1;
            var words=seat.name.Split(' ');int side=int.Parse(words[words.Length-2]),axle=int.Parse(words[words.Length-1]);
            var surfaces=(Array)motionType.GetField("oilSurfaces",All).GetValue(state.Motion[group]);var surface=(Transform)surfaces.GetValue(axle,side<0?0:1);
            check(surface!=null&&surface.parent.GetComponent<MeshFilter>()!=null,"Cup marker resolves to the actual native rod big-end mesh");
            var holder=new GameObject("[QA native oil cup circuit "+circuit+"]").transform;holder.SetParent(root,false);
            bool bentCup=circuit==1||circuit==4;var mesh=bentCup?bent:simple;var body=Draw(holder,"OilCup_LOD0",mesh,material);
            if(circuit==4)body.localRotation=Quaternion.Euler(0,180,0);
            var lid=Draw(holder,"OilCupCap_LOD0",cap,material);lid.localPosition=new Vector3(0,.0402875133f,circuit==4?.0303003509f:-.0296996534f);
            if(circuit==4)lid.localRotation=Quaternion.Euler(0,180,0);
            var low=mesh.vertices.Where(p=>p.y<=mesh.bounds.min.y+.001f).ToArray();var bounds=new Bounds(low[0],Vector3.zero);foreach(var p in low)bounds.Encapsulate(p);
            var nativeFoot=(Vector3)state.Geometry.GetMethod("NativeThreadFoot",All).Invoke(null,new object[]{mesh.name,mesh.bounds});
            check((bounds.center-nativeFoot).magnitude<.00002f,"Production thread datum matches actual lowest native cup vertices: "+mesh.name);
            var foot=body.localRotation*nativeFoot;
            state.Mounts.Add(new Mount{Circuit=circuit,Seat=seat,Cup=holder,Body=body,Frame=frames[group],Surface=surface,Mesh=mesh,Foot=foot});
        }
        Update(state,check);return state;
    }
    public static void Update(State state,Action<bool,string> check)
    {
        var seated=state.Geometry.GetMethod("SeatedOrigin",All,null,new[]{typeof(Transform),typeof(Vector3),typeof(Vector3),typeof(Quaternion)},null);
        foreach(var m in state.Mounts)
        {
            var orientation=m.Seat.rotation;var origin=(Vector3)seated.Invoke(null,new object[]{m.Seat,m.Seat.position,m.Foot,orientation});m.Cup.SetPositionAndRotation(origin,orientation);
            // Check the rendered mesh's measured thread, not its object pivot.
            var thread=m.Cup.TransformPoint(m.Foot)+m.Seat.up*.006f;float error=Vector3.Distance(thread,m.Seat.position);state.MaxFootError=Mathf.Max(state.MaxFootError,error);
            check(error<.00003f,"Actual native cup thread is seated at its production big-end marker");
            check(Vector3.Dot(m.Cup.up,m.Frame.up)>.99999f,"Native oil cup remains upright while its rod and crank move");
            var centre=m.Surface.parent.TransformPoint(new Vector3(0,0,m.Surface.localPosition.z));var delta=thread-centre;
            float expectedRadius=m.Surface.localPosition.y*Mathf.Abs(m.Frame.lossyScale.y);float radiusError=Mathf.Abs(delta.magnitude-expectedRadius);state.MaxRadiusError=Mathf.Max(state.MaxRadiusError,radiusError);
            check(radiusError<.0001f&&Mathf.Abs(Vector3.Dot(delta,m.Surface.parent.right))<.0001f&&Vector3.Dot(delta,m.Frame.up)>0,"Native cup thread lies on the upper big-end cap footprint rather than a platform or guide");
            float top=m.Mesh.vertices.Max(p=>m.Frame.InverseTransformPoint(m.Body.TransformPoint(p)).y);state.MinimumDeckGap=Mathf.Min(state.MinimumDeckGap,1.60f-top);
            check(top<1.585f,"Actual native oil cup mesh clears the Saxon running plate");
        }
    }
    public static void Sweep(State state,Action<bool,string> check,string output)
    {
        var transforms=state.Root.GetComponentsInChildren<Transform>(true).Where(t=>!t.name.StartsWith("[QA native oil cup",StringComparison.Ordinal)&&!state.Mounts.Any(m=>t==m.Cup||t.IsChildOf(m.Cup))).ToDictionary(t=>t,t=>(p:t.localPosition,r:t.localRotation,s:t.localScale));
        var last=state.Motion.Select(m=>(float)m.GetType().GetProperty("LastTurns",All).GetValue(m)).ToArray();
        try
        {
            foreach(float yaw in new[]{-2f,0f,2f})for(int sample=0;sample<=64;sample++)
            {
                var poses=Enumerable.Repeat(new Vector2(yaw==0?0:Mathf.Sign(yaw)*.037f,yaw),3).ToArray();
                foreach(var motion in state.Motion)Call(motion,"ApplyPose",sample/64f,poses);
                Update(state,check);state.Poses++;
            }
        }
        finally
        {
            foreach(var item in transforms){item.Key.localPosition=item.Value.p;item.Key.localRotation=item.Value.r;item.Key.localScale=item.Value.s;}
            for(int i=0;i<state.Motion.Length;i++)state.Motion[i].GetType().GetField("<LastTurns>k__BackingField",All).SetValue(state.Motion[i],last[i]);
            Update(state,check);
        }
        File.WriteAllText(Path.Combine(output,"oilcup-marker-validation.json"),"{\"passed\":true,\"nativeCupMeshes\":true,\"actualProductionCircuitMapping\":true,\"cups\":12,\"poses\":"+state.Poses+",\"functionalControlsRuntimeTested\":false,\"nativeMeshesPackaged\":false,\"maxThreadErrorM\":"+state.MaxFootError.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",\"maxCapRadiusErrorM\":"+state.MaxRadiusError.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+",\"minimumDeckGapM\":"+state.MinimumDeckGap.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+"}");
    }
}
#endif
