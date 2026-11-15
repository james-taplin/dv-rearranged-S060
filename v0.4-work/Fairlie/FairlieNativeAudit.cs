#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

public static class FairlieNativeAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static int checks;
    static object Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,All).Invoke(o,args);
    static void Check(bool value,string label){if(!value)throw new Exception(label);checks++;}
    static string Hash(string path){using(var s=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
    static readonly List<Object> owned=new List<Object>();
    [Serializable] class DetailData { public Detail[] meshes; }
    [Serializable] class Detail { public string name;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles; }
    [Serializable] class Report{public bool passed;public int checks;public string runtimeSha256;public string error;public int poses;public int triangleContactCases;public int bogieFrameContactCases;public string[] visualIssues;public string limits="Offline native mesh and exact production model/motion. No rail dynamics or gameplay acceptance.";}
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("FAIRLIE_OUTPUT"),runtime=Environment.GetEnvironmentVariable("FAIRLIE_RUNTIME");Directory.CreateDirectory(output);
        string managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{string n=new AssemblyName(args.Name).Name+".dll";foreach(var p in new[]{Path.Combine(managed,n),Path.Combine(managed,"UnityModManager",n),Path.Combine(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger",n),Path.Combine(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVLangHelper",n)})if(File.Exists(p))return Assembly.LoadFrom(p);return null;};
        var report=new Report{runtimeSha256=Hash(runtime)};GameObject clone=null;object model=null;
        try
        {
            var simulation=Assembly.LoadFrom(Path.Combine(managed,"DV.Simulation.dll"));Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var mod=Assembly.LoadFrom(runtime);
            mod.GetType("RearrangedS060.Main",true).GetProperty("ModPath",All).GetSetMethod(true).Invoke(null,new object[]{Environment.GetEnvironmentVariable("FAIRLIE_STAGE")});
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab");
            Check(prefab!=null,"Existing native-alias Meyer donor is available");clone=Object.Instantiate(prefab);clone.name="Fairlie offline native preview";
            Check(SteamNativePreview.Apply(clone,owned),"Exact native body/wheel fixtures loaded");
            var body=clone.transform.Find("Model");Check(body!=null,"CCL body root");
            foreach(string name in new[]{"DrivingMechanism_L","DrivingMechanism_R"}) { var g=new GameObject(name);g.transform.SetParent(body,false); }
            var source=body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body");
            var detail=JsonUtility.FromJson<DetailData>(File.ReadAllText(Environment.GetEnvironmentVariable("FAIRLIE_NATIVE_DETAILS"))).meshes.Single();
            var nativeDoor=new Mesh{name=detail.name,vertices=detail.vertices,normals=detail.normals,uv=detail.uv,triangles=detail.triangles};nativeDoor.RecalculateBounds();owned.Add(nativeDoor);
            var doorObject=new GameObject(detail.name);doorObject.transform.SetParent(body,false);doorObject.AddComponent<MeshFilter>().sharedMesh=nativeDoor;doorObject.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
            var modelType=mod.GetType("RearrangedS060.S060FairlieModel",true);model=Activator.CreateInstance(modelType,true);
            var motionType=mod.GetType("RearrangedS060.S060FairlieMotion",true);
            var frames=new[]{clone.transform.Find("BogieR/bogie_car"),clone.transform.Find("BogieF/bogie_car")};
            var motions=new Component[2];
            var contactLog=new List<string>();
            for(int i=0;i<2;i++)
            {
                // Parent pivot pose, not a rotation about the car origin.
                frames[i].parent.localPosition=new Vector3(0,0,i==0?-4.9498f:.1498f);frames[i].localPosition=Vector3.zero;frames[i].localRotation=Quaternion.Euler(0,i==0?180:0,0);
                var native=frames[i].Find("[Native S060 cylinders]");if(native!=null)foreach(Transform child in native.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                foreach(var r in frames[i].GetComponentsInChildren<Renderer>(true).Where(r=>r.transform.parent!=null&&r.transform.parent.name.StartsWith("[Round cylinders")))r.enabled=true;
                Call(model,"RefitEngine",frames[i],source.sharedMaterials);
                Check(frames[i].Cast<Transform>().Count(t=>t.name.StartsWith("[axle]"))==3,"Three actual visual axles per power bogie");
                var portDefinition=Activator.CreateInstance(simulation.GetType("LocoSim.Definitions.PortDefinition"),new object[]{Enum.ToObject(simulation.GetType("LocoSim.Definitions.PortType"),0),Enum.ToObject(simulation.GetType("LocoSim.Definitions.PortValueType"),0),"PHASE"});
                var port=Activator.CreateInstance(simulation.GetType("LocoSim.Implementations.Port"),new object[]{"fairlie",portDefinition,0f});
                motions[i]=frames[i].gameObject.AddComponent(motionType);Call(motions[i],"Bind",frames[i],port,i==0);
                var bogieFrame=frames[i].Find("[Fairlie three-axle frame]/Fairlie complete power-bogie frame").GetComponent<MeshFilter>();
                var drivers=frames[i].GetComponentsInChildren<MeshFilter>(false).Where(f=>f.name.Contains("driver L")||f.name.Contains("driver R")).ToArray();
                for(int phase=0;phase<64;phase++)
                {
                    Call(motions[i],"ApplyPose",phase/64f);
                    foreach(var driver in drivers)
                    {
                        // Native driver meshes include the half axle through
                        // the intended bearing seat (~y .61-.81). Check the
                        // upper frame/spring-carrier region, not that joint.
                        var bounds=driver.GetComponent<Renderer>().bounds;
                        var crown=new Bounds(frames[i].InverseTransformPoint(bounds.center),Vector3.one*4);
                        crown.SetMinMax(new Vector3(-2,1.14f,-3),new Vector3(2,1.50f,3));
                        var wheel=new SteamMeshContact.Shell(driver,frames[i],crown);var support=new SteamMeshContact.Shell(bogieFrame,frames[i],crown);
                        if(wheel.Intersects(support,out string contact)){contactLog.Add("unit="+i+" phase="+phase+" "+contact);report.bogieFrameContactCases++;}
                        checks++;
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var root=frames[i].Find("[Fairlie three-axle frame]");var main=root.Find("Main rod "+side);var cross=root.Find("Crosshead "+side);
                        Check(Vector3.Distance(main.TransformPoint(new Vector3(0,0,3.117108f)),cross.position)<.00001f,"Actual posed main rod meets crosshead");
                        Check(cross.localPosition.z>1.10f&&cross.localPosition.z<2.04f,"Crosshead stays on its guides");
                        Check(root.Find("Piston rod "+side).localScale.z>.40f,"Piston rod stays engaged");
                    }
                }
            }
            foreach(var renderer in clone.GetComponentsInChildren<Renderer>(true)) if(!renderer.transform.IsChildOf(body)&&!frames.Any(f=>renderer.transform.IsChildOf(f))) renderer.enabled=false;
            // Installed native S060 has an unreadable broken_windows mesh.
            // It stays in the centre cab and must never enter boiler copying.
            var windowObject=new GameObject("broken_windows");windowObject.transform.SetParent(body,false);
            var windowMesh=new Mesh{name="unreadable native-window fixture",vertices=new[]{new Vector3(-1,2,-1.30f),new Vector3(1,2,-1.30f),new Vector3(0,3,-1.30f)},triangles=new[]{0,1,2}};
            windowMesh.RecalculateBounds();windowMesh.UploadMeshData(true);owned.Add(windowMesh);
            windowObject.AddComponent<MeshFilter>().sharedMesh=windowMesh;var windowRenderer=windowObject.AddComponent<MeshRenderer>();windowRenderer.sharedMaterials=source.sharedMaterials;
            Check(!windowMesh.isReadable,"Window donor fixture reproduces installed CPU-readability limitation");
            var fixedPrefab=(GameObject)mod.GetType("RearrangedS060.S060FairlieCarChanger",true).GetMethod("LoadFixedPrefab",All).Invoke(null,null);
            Call(model,"BuildBody",clone.transform,body,new Action<Transform>(parent=>{
                var fixedBody=Object.Instantiate(fixedPrefab,parent);
                foreach(var r in fixedBody.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterials=source.sharedMaterials;
            }));
            Check(!windowMesh.isReadable,"Rear-boiler copying does not alter native window readability");windowRenderer.enabled=false;
            var rearBody=(GameObject)modelType.GetField("BodyRoot",All).GetValue(model);
            report.visualIssues=VisualAssembly(clone.transform,body,rearBody.transform,doorObject.GetComponent<MeshFilter>());
            var pocket=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.gameObject.activeInHierarchy&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
            foreach(bool rear in new[]{false,true})foreach(float x in new[]{-1.30f,-1.0f})foreach(float z in new[]{-1.15f,-.60f,-.20f})
            {
                var p=new Vector3(x,3.31f,z);if(rear)p=new Vector3(-p.x,p.y,-4.8f-p.z);
                Check(float.IsInfinity(Surface(pocket,clone.transform,new Ray(p,Vector3.down),.90f)),"Each fireman-side bunker has an open top with no native tank skin over its coal.");
            }
            var plates=pocket.Where(f=>f.name.StartsWith("Coal bunker",StringComparison.Ordinal)).ToArray();Check(plates.Length==10,"Exactly two five-plate coal bunkers are present.");
            foreach(var part in plates)
            {
                var b=part.GetComponent<Renderer>().bounds;
                Check((b.max.x<0&&b.min.z> -1.313f)||(b.min.x>0&&b.max.z< -3.487f),"Bunker bodywork occupies front-left or rear-right fireman side, outside the cab.");
            }
            Check(rearBody.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null&&c.GetType().Assembly.GetName().Name=="CarChanger.Common"),"Rear body/backhead contains only CC render markers, no controller, reader, fire or ignition script");
            var original=body.Find("s060_body").GetComponent<MeshFilter>();
            var staticFilters=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.gameObject.activeInHierarchy&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
            File.WriteAllLines(Path.Combine(output,"active-meshes.txt"),clone.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).Select(f=>f.name+" parent="+f.transform.parent.name+" p="+f.transform.position));
            foreach(int i in new[]{0,1})foreach(float yaw in new[]{-6f,0f,6f})foreach(float pitch in new[]{-1f,1f})foreach(float roll in new[]{-1f,1f})
            {
                frames[i].parent.localRotation=Quaternion.Euler(pitch,yaw,roll);
                Call(motions[i],"ApplyPose",.173f+i*.217f);report.poses++;
                var moving=frames[i].GetComponentsInChildren<MeshFilter>(false).Where(f=>f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&f.sharedMesh!=null&&(f.name.Contains("cylinder")||f.name.Contains("Cylinder")||f.name.StartsWith("Main rod")||f.name.StartsWith("Coupling rod")||f.name.Contains("driver L")||f.name.Contains("driver R"))).ToArray();
                foreach(var m in moving)
                {
                    var shell=new SteamMeshContact.Shell(m,clone.transform);
                    foreach(var fixedPart in staticFilters)
                    {
                        var other=new SteamMeshContact.Shell(fixedPart,clone.transform,shell.Bounds);
                        if(shell.Intersects(other,out string contact)){contactLog.Add("unit="+i+" yaw="+yaw+" "+contact);report.triangleContactCases++;}
                        checks++;
                    }
                }
            }
            File.WriteAllLines(Path.Combine(output,"contacts.txt"),contactLog);
            foreach(var f in frames){f.parent.localRotation=Quaternion.identity;Call(motions[Array.IndexOf(frames,f)],"ApplyPose",.13f);}
            var service=clone.AddComponent(mod.GetType("RearrangedS060.S060FairlieServices",true));Call(service,"Bind",model,clone.transform,frames[1],frames[0],source.sharedMaterials);
            checks+=FairlieCarChangerAudit.Run(mod,output);
            CoalPreview(clone.transform,mod);
            Render(clone,Path.Combine(output,"Fairlie-side.png"),new Vector3(15,7,-16));
            Render(clone,Path.Combine(output,"Fairlie-rear.png"),new Vector3(-13,6,-19));
            RenderDetail(Path.Combine(output,"Review-front.png"),new Vector3(0,2.40f,3.80f),new Vector3(5,2,8),1.65f);
            RenderDetail(Path.Combine(output,"Review-rear.png"),new Vector3(0,2.40f,-8.60f),new Vector3(-5,2,-8),1.65f);
            RenderDetail(Path.Combine(output,"Review-cab-top.png"),new Vector3(0,2.8f,-2.4f),new Vector3(6,7,-2),2.60f);
            RenderDetail(Path.Combine(output,"Review-coal-bunker-front.png"),new Vector3(-.85f,2.75f,-1.0f),new Vector3(-6,4,3),1.85f);
            RenderDetail(Path.Combine(output,"Review-coal-bunker-rear.png"),new Vector3(.85f,2.75f,-3.85f),new Vector3(6,4,-3),1.85f);
            RenderDetail(Path.Combine(output,"Review-coal-bunkers-top.png"),new Vector3(0,2.75f,-2.4f),new Vector3(1,12,0),2.80f);
            RenderDetail(Path.Combine(output,"Review-right.png"),new Vector3(0,1.8f,-2.4f),new Vector3(-14,5,9),7.0f);
            RenderDetail(Path.Combine(output,"Review-bogie.png"),new Vector3(0,.95f,.15f),new Vector3(8,2,3),3.10f);
            RenderDetail(Path.Combine(output,"Review-underside.png"),new Vector3(0,1,-2.4f),new Vector3(-12,-5,-8),7.0f);
            // Contact failures are retained with rendered geometry, not hidden
            // by reducing the pose sweep or accepting an AABB-only pass.
            Check(report.triangleContactCases==0,"Moving rods/cylinders clear actual fixed native body at sampled poses; see contacts.txt");
            Check(report.bogieFrameContactCases==0,"Upper bogie frame/spring carriers clear the rotating native wheel crowns; see contacts.txt");
            Check(report.visualIssues.Length==0,"Visual assembly completeness/placement: "+string.Join("; ",report.visualIssues));
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            report.checks=checks;File.WriteAllText(Path.Combine(output,"fairlie-model-validation.json"),JsonUtility.ToJson(report,true));
            if(model!=null)Call(model,"Dispose");if(clone!=null)Object.DestroyImmediate(clone);foreach(var o in owned)if(o!=null)Object.DestroyImmediate(o);
            EditorApplication.Exit(report.passed?0:1);
        }
    }
    static void CoalPreview(Transform car,Assembly mod)
    {
        var data=JsonUtility.FromJson<DetailData>(File.ReadAllText(Environment.GetEnvironmentVariable("FAIRLIE_NATIVE_COAL")));
        Check(data.meshes.Length==7,"Exact seven-layer native coal geometry is available for the preview.");
        var bounds=new Bounds(data.meshes[0].vertices[0],Vector3.zero);
        foreach(var layer in data.meshes)foreach(var p in layer.vertices)bounds.Encapsulate(p);
        var material=new Material(Shader.Find("Standard")){color=new Color(.08f,.075f,.07f)};material.SetFloat("_Glossiness",.15f);owned.Add(material);
        foreach(bool rear in new[]{false,true})foreach(var layer in data.meshes)
        {
            var placement=(Matrix4x4)mod.GetType("RearrangedS060.S060FairlieCab",true).GetMethod("CoalPlacement",All).Invoke(null,new object[]{bounds,rear});
            var mesh=new Mesh{name=layer.name,vertices=layer.vertices.Select(placement.MultiplyPoint3x4).ToArray(),uv=layer.uv,triangles=layer.triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject(layer.name+" (local native preview only)");go.transform.SetParent(car,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            Check((rear?mesh.bounds.min.x>0&&mesh.bounds.max.z< -3.487f:mesh.bounds.max.x<0&&mesh.bounds.min.z> -1.313f)&&mesh.bounds.min.y>2.38f&&mesh.bounds.max.y<3.05f,"Native coal layer remains on its fireman side, outside the cab and between the bunker floor and rim.");
        }
    }
    static string[] VisualAssembly(Transform car,Transform body,Transform rear,MeshFilter nativeDoor)
    {
        var issues=new List<string>();
        var source=body.GetComponentsInChildren<MeshFilter>(false).Where(f=>!f.transform.IsChildOf(rear)&&f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
        var target=rear.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
        foreach(float z in new[]{-1.25f,-1.1f,-.8f,-.5f,-.25f})foreach(float x in new[]{-.30f,-.10f,.10f,.30f})
        {
            float expected=Surface(source,car,new Ray(new Vector3(x,3.7f,z),Vector3.down),1f);
            float actual=Surface(target,car,new Ray(new Vector3(-x,3.7f,-4.8f-z),Vector3.down),1f);
            if(float.IsInfinity(expected)||float.IsInfinity(actual)||Mathf.Abs(expected-actual)>.001f)issues.Add("Firebox cover absent/mismatched at native x="+x+" z="+z+"; ray distances "+expected+" / "+actual);
            checks++;
        }
        foreach(var p in new[]{new Vector2(.16f,2.40f),new Vector2(-.30f,2.60f),new Vector2(.30f,2.25f)})
        {
            float expected=Surface(new[]{nativeDoor},car,new Ray(new Vector3(p.x,p.y,4.6f),Vector3.back),1f);
            float actual=Surface(target,car,new Ray(new Vector3(-p.x,p.y,-9.4f),Vector3.forward),1f);
            if(float.IsInfinity(actual)||Mathf.Abs(expected-actual)>.001f)issues.Add("Rear door not seated at native face; ray distances "+expected+" / "+actual);
            checks++;
        }
        return issues.ToArray();
    }
    static float Surface(IEnumerable<MeshFilter> filters,Transform space,Ray ray,float max)
    {
        float nearest=float.PositiveInfinity;
        foreach(var f in filters)
        {
            var m=space.worldToLocalMatrix*f.transform.localToWorldMatrix;var mesh=f.sharedMesh;var p=mesh.vertices.Select(m.MultiplyPoint3x4).ToArray();var tris=mesh.triangles;
            for(int i=0;i<tris.Length;i+=3)
            {
                var a=p[tris[i]];var b=p[tris[i+1]];var c=p[tris[i+2]];var e=b-a;var edge=c-a;var h=Vector3.Cross(ray.direction,edge);float det=Vector3.Dot(e,h);if(Mathf.Abs(det)<1e-9f)continue;
                var s=ray.origin-a;float u=Vector3.Dot(s,h)/det;if(u<-.00001f||u>1.00001f)continue;var q=Vector3.Cross(s,e);float v=Vector3.Dot(ray.direction,q)/det;if(v<-.00001f||u+v>1.00001f)continue;float t=Vector3.Dot(edge,q)/det;if(t>=0&&t<=max)nearest=Mathf.Min(nearest,t);
            }
        }
        return nearest;
    }
    static void Render(GameObject root,string path,Vector3 offset)
    {RenderDetail(path,new Vector3(0,1.8f,-2.4f),offset+new Vector3(0,.2f,0),7.4f);}
    static void RenderDetail(string path,Vector3 target,Vector3 offset,float size)
    {
        var cameraGo=new GameObject("Fairlie preview camera");var lightGo=new GameObject("Fairlie preview light");var light2Go=new GameObject("Fairlie preview fill");
        var camera=cameraGo.AddComponent<Camera>();camera.transform.position=target+offset;camera.transform.LookAt(target);camera.orthographic=true;camera.orthographicSize=size;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.14f,.17f);
        var key=lightGo.AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.25f;key.transform.rotation=Quaternion.Euler(45,-45,0);
        var fill=light2Go.AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(25,140,0);RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var rt=new RenderTexture(2000,1000,24);camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(2000,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2000,1000),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
        Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Object.DestroyImmediate(cameraGo);Object.DestroyImmediate(lightGo);Object.DestroyImmediate(light2Go);
    }
}
#endif
