#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

// Native source meshes and measured prefab TRS, actual hatch owner/DVCC, and
// bounded exterior sightlines. Does not activate native controls or gameplay.
public static class XvHtvBodyAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    [Serializable] class Entry{public string path,name;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles;}
    [Serializable] class Data{public Entry[] meshes;}
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static Transform Child(Transform parent,string name){var t=parent.Find(name);if(t!=null)return t;var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
    static void Check(bool condition,string message,ref int checks){if(!condition)throw new Exception(message);checks++;}
    public sealed class Hatches : IDisposable
    {
        internal object owner;internal readonly List<(Transform root,Vector3 position,Quaternion rotation,Vector3 scale,Component controller)> homes=new List<(Transform,Vector3,Quaternion,Vector3,Component)>();
        internal readonly List<Mesh> meshes=new List<Mesh>();public int Checks;
        public int Restore()
        {
            if(homes.Count==0)return 0;int restored=0;
            foreach(var h in homes)
            {Check(h.root.localPosition==h.position&&h.root.localRotation==h.rotation&&h.root.localScale==h.scale,"Native hatch assembly TRS restores exactly",ref restored);Check(h.controller!=null&&h.controller.transform.parent==h.root,"Native hatch controller identity survives resize and restoration",ref restored);}
            homes.Clear();return restored;
        }
        public void Dispose(){Restore();foreach(var mesh in meshes)if(mesh!=null)Object.DestroyImmediate(mesh);meshes.Clear();}
    }
    public static Hatches AttachHatches(Assembly mod,Component car,Transform body,GameObject external,float shift)
    {
        var lease=new Hatches();var data=JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PRESENTATION")));
        var leverType=Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName(car.GetType().Assembly.Location),"DV.CabControls.Spec.dll")).GetType("DV.CabControls.Spec.Lever",true);
        var material=body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body").sharedMaterial;
        foreach(string side in new[]{"L","R"})
        {
            string name="WaterHatch"+side;var root=Child(Child(external.transform,"Interactables"),name);root.localPosition=new Vector3(side=="L"?-.845005f:.845005f,2.82986164f,.021741152f);root.localRotation=Quaternion.Euler(0,side=="L"?180:0,0);root.localScale=Vector3.one;
            var control=Child(root,"C_"+name);var controller=control.gameObject.AddComponent(leverType);leverType.GetField("jointAxis").SetValue(controller,Vector3.forward);
            Child(root,"IA_"+name);var target=Child(root,"WaterRefillTarget"+side);target.localPosition=new Vector3(.163f,-.059f,0);var collider=target.gameObject.AddComponent<BoxCollider>();collider.size=new Vector3(.326f,.118f,.54f);
            var blocker=Child(control,"WaterRefillBlocker"+side);blocker.localPosition=new Vector3(.163f,0,0);blocker.gameObject.AddComponent<BoxCollider>().size=new Vector3(.326f,.1f,.54f);
            Child(control,"interaction_point").localPosition=new Vector3(.2792f,.047f,0);
            var e=data.meshes.Single(m=>m.path=="LocoS060_ExternalInteractables/Interactables/"+name+"/C_"+name+"/model");
            var model=Child(control,"model");var toLocal=model.worldToLocalMatrix*car.transform.localToWorldMatrix;var normal=toLocal.inverse.transpose;
            var mesh=new Mesh{name="exact native hatch "+side,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=e.vertices.Select(toLocal.MultiplyPoint3x4).ToArray(),normals=e.normals.Select(n=>normal.MultiplyVector(n).normalized).ToArray(),uv=e.uv,triangles=e.triangles};mesh.RecalculateBounds();lease.meshes.Add(mesh);
            model.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;model.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            lease.homes.Add((root,root.localPosition,root.localRotation,root.localScale,controller));
        }
        // 18 Nov: native hatch levers carry jointed Rigidbodies in game, so a
        // moved/scaled parent leaves the lid at its stock pose. The tank keeps
        // the filler opening at the native datum instead; nothing moves them.
        Check(mod.GetType("RearrangedS060.S060XvHtvHatches")==null,"No production owner relocates or scales the jointed native hatch levers",ref lease.Checks);
        var tankZ=mod.GetType("RearrangedS060.S060XvHtvFixtures",true).GetMethod("TankZ",All);
        foreach(var h in lease.homes)
        {
            var model=h.controller.transform.Find("model");var mesh=model.GetComponent<MeshFilter>().sharedMesh;
            var lid=mesh.vertices.Select(v=>car.transform.InverseTransformPoint(model.TransformPoint(v))).ToArray();
            float lo=lid.Min(v=>v.z)-.12f,hi=lid.Max(v=>v.z)+.12f;
            foreach(float z in Enumerable.Range(0,41).Select(i=>Mathf.Lerp(lo,hi,i/40f)))
                Check(Mathf.Abs((float)tankZ.Invoke(null,new object[]{z,shift})-z)<.00001f,"Tank filler opening and its rim stay at the native hatch lid datum: "+h.root.name+" z="+z,ref lease.Checks);
        }
        return lease;
    }
    public static int CheckBody(GameObject template)
    {
        int checks=0;var native=template.transform.Find("Native S060 fixtures");
        Check(template.transform.Find("Fixed body/Boiler barrel two shells")==null&&template.transform.Find("Fixed body/Smokebox")==null,"Faceted replacement boiler and smokebox are retired",ref checks);
        Check(native.Find("Native S060 smokebox and front castings").GetComponent<MeshFilter>().sharedMesh.triangles.Length>3000,"Detailed native smokebox and dynamo castings are reused",ref checks);
        foreach(string part in new[]{"s060_boiler_jacket_1","s060_boiler_jacket_2","s060_boiler_jacket_3","s060_boiler_band_1","s060_boiler_band_2"})
        {var m=native.Find(part).GetComponent<MeshFilter>().sharedMesh;Check(m.normals.Length==m.vertexCount&&m.uv.Length==m.vertexCount,"Native boiler profile retains source normals and UVs: "+part,ref checks);}
        Check(native.Cast<Transform>().Count(t=>t.name.StartsWith("s060_boiler_jacket_2"))>=2,"Long boiler uses clean native extension panels at near-stock texture density",ref checks);
        Check(!template.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Oil shelf")||t.name.StartsWith("Oil seat")),"Obsolete fixed oil shelves, stays and seats are absent",ref checks);
        var enclosure=template.transform.Find("Fixed body/Enclosed native firebox and ashpan").GetComponent<MeshFilter>().sharedMesh;
        var cab=template.transform.Find("Retained S060 cab and bunker").GetComponent<MeshFilter>().sharedMesh;
        Check(enclosure.vertices.Where(v=>v.y>1.601f).Min(v=>v.z)>=-1.2405f&&enclosure.vertices.Where(v=>v.z< -1.2405f).All(v=>Mathf.Abs(Mathf.Abs(v.x)-.533f)>.02f),"Enclosure stops at the cab front instead of duplicating the retained native ashpan and in-cab casing",ref checks);
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PRESENTATION")));
        foreach(var e in data.meshes.Where(m=>m.path=="LocoS060_Interior/Indicators/I_FireboxCoal/s060_firebox"||m.path.Contains("/firebox_coal_pivot/")))
            foreach(var point in e.vertices)
                foreach(var direction in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.down})
                {if(point.z<=-1.24f&&point.y>1.66f)continue; // inside the cab: visible through its native openings
                var ray=new Ray(point+direction*3,-direction);Check(HitsBefore(enclosure,ray,3-.0001f)||point.z<=-1.24f&&HitsBefore(cab,ray,3-.0001f),"Exterior enclosure (or, behind the cab front, the retained native cab/ashpan) blocks side/front/underbody sightlines to actual native firebox and coal geometry: "+point.ToString("F3")+" from "+direction,ref checks);}
        Check(!HitsBefore(enclosure,new Ray(new Vector3(0,1.9f,-4),Vector3.forward),2.4f),"Rear native firedoor sightline remains open",ref checks);
        return checks;
    }
    static bool HitsBefore(Mesh mesh,Ray ray,float limit)
    {
        var v=mesh.vertices;var triangles=mesh.triangles;
        for(int i=0;i<triangles.Length;i+=3)
        {
            var a=v[triangles[i]];var e=v[triangles[i+1]]-a;var edge=v[triangles[i+2]]-a;var p=Vector3.Cross(ray.direction,edge);float det=Vector3.Dot(e,p);if(Mathf.Abs(det)<1e-8f)continue;
            var s=ray.origin-a;float u=Vector3.Dot(s,p)/det;if(u<-.00001f||u>1.00001f)continue;var q=Vector3.Cross(s,e);float w=Vector3.Dot(ray.direction,q)/det;if(w<-.00001f||u+w>1.00001f)continue;
            float distance=Vector3.Dot(edge,q)/det;if(distance>=0&&distance<limit)return true;
        }
        return false;
    }
}
#endif
