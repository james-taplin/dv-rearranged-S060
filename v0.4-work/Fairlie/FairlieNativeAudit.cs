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
    [Serializable] class Report{public bool passed;public int checks;public string runtimeSha256;public string error;public int poses;public int triangleContactCases;public string limits="Offline native mesh and exact production model/motion. No rail dynamics or gameplay acceptance.";}
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("FAIRLIE_OUTPUT"),runtime=Environment.GetEnvironmentVariable("FAIRLIE_RUNTIME");Directory.CreateDirectory(output);
        string managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
        AppDomain.CurrentDomain.AssemblyResolve+=(sender,args)=>{string n=new AssemblyName(args.Name).Name+".dll";foreach(var p in new[]{Path.Combine(managed,n),Path.Combine(managed,"UnityModManager",n)})if(File.Exists(p))return Assembly.LoadFrom(p);return null;};
        var report=new Report{runtimeSha256=Hash(runtime)};GameObject clone=null;object model=null;
        try
        {
            var simulation=Assembly.LoadFrom(Path.Combine(managed,"DV.Simulation.dll"));Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var mod=Assembly.LoadFrom(runtime);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab");
            Check(prefab!=null,"Existing native-alias Meyer donor is available");clone=Object.Instantiate(prefab);clone.name="Fairlie offline native preview";
            Check(SteamNativePreview.Apply(clone,owned),"Exact native body/wheel fixtures loaded");
            var body=clone.transform.Find("Model");Check(body!=null,"CCL body root");
            foreach(string name in new[]{"DrivingMechanism_L","DrivingMechanism_R"}) { var g=new GameObject(name);g.transform.SetParent(body,false); }
            var source=body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body");
            var modelType=mod.GetType("RearrangedS060.S060FairlieModel",true);model=Activator.CreateInstance(modelType,true);
            var motionType=mod.GetType("RearrangedS060.S060FairlieMotion",true);
            var frames=new[]{clone.transform.Find("BogieR/bogie_car"),clone.transform.Find("BogieF/bogie_car")};
            var motions=new Component[2];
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
                for(int phase=0;phase<64;phase++)
                {
                    Call(motions[i],"ApplyPose",phase/64f);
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
            Call(model,"BuildBody",clone.transform,body);
            Check(!windowMesh.isReadable,"Rear-boiler copying does not alter native window readability");windowRenderer.enabled=false;
            var rearBody=(GameObject)modelType.GetField("BodyRoot",All).GetValue(model);
            Check(rearBody.GetComponentsInChildren<MonoBehaviour>(true).Length==0,"Rear body/backhead contains no controller, reader, fire or ignition script");
            var original=body.Find("s060_body").GetComponent<MeshFilter>();
            var staticFilters=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.gameObject.activeInHierarchy&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).ToArray();
            File.WriteAllLines(Path.Combine(output,"active-meshes.txt"),clone.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled).Select(f=>f.name+" parent="+f.transform.parent.name+" p="+f.transform.position));
            var contactLog=new List<string>();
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
            ValidateCab(mod,gameAssembly:Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll")));
            Render(clone,Path.Combine(output,"Fairlie-side.png"),new Vector3(15,7,-16));
            Render(clone,Path.Combine(output,"Fairlie-rear.png"),new Vector3(-13,6,-19));
            // Contact failures are retained with rendered geometry, not hidden
            // by reducing the pose sweep or accepting an AABB-only pass.
            Check(report.triangleContactCases==0,"Moving rods/cylinders clear actual fixed native body at sampled poses; see contacts.txt");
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
    static void ValidateCab(Assembly mod,Assembly gameAssembly)
    {
        var host=new GameObject("inactive native Fairlie cab fixture");host.SetActive(false);
        var car=host.AddComponent(gameAssembly.GetType("TrainCar",true));
        var external=new GameObject("native external interactables fixture");external.transform.SetParent(host.transform,false);
        var indicator=new GameObject("Indicators");indicator.transform.SetParent(external.transform,false);
        var pile=new GameObject("I_CoalStorage");pile.transform.SetParent(indicator.transform,false);
        var coal=GameObject.CreatePrimitive(PrimitiveType.Cube);coal.transform.SetParent(pile.transform,false);coal.transform.localPosition=new Vector3(0,2.8f,-3.8f);coal.transform.localScale=new Vector3(1.2f,1f,.7f);
        var interact=new GameObject("Interactables");interact.transform.SetParent(external.transform,false);
        var target=new GameObject("Coal");target.transform.SetParent(interact.transform,false);target.transform.localPosition=new Vector3(0,2.8f,-3.8f);
        var field=car.GetType().GetField("<loadedExternalInteractables>k__BackingField",All);Check(field!=null,"Native external-interactable ownership field exists");field.SetValue(car,external);
        var originalPile=pile.transform.localPosition;var originalTarget=target.transform.localPosition;
        var component=host.AddComponent(mod.GetType("RearrangedS060.S060FairlieCab",true));Call(component,"Bind",car);
        Check(pile.transform.parent==target.transform.parent&&pile.transform.parent.name=="[Fairlie native side coal supply]","Existing indicator and target share one side-bunker transform");
        Check((target.transform.position-new Vector3(-1.14f,1.98f,-2.75f)).sqrMagnitude<.000001f,"Native coal pickup is centred in the accessible side bunker");
        var b=coal.GetComponent<Renderer>().bounds;Check(b.min.x> -1.42f-.001f&&b.max.x<-.86f+.001f&&b.min.z> -3.35f-.001f&&b.max.z< -2.15f+.001f,"Transformed native pile fits the authored bunker bounds");
        Call(component,"Dispose");Check(pile.transform.parent==indicator.transform&&target.transform.parent==interact.transform&&pile.transform.localPosition==originalPile&&target.transform.localPosition==originalTarget,"Native coal geometry and targets restore exactly");
        Object.DestroyImmediate(host);
    }
    static void Render(GameObject root,string path,Vector3 offset)
    {
        var cameraGo=new GameObject("Fairlie preview camera");var lightGo=new GameObject("Fairlie preview light");var light2Go=new GameObject("Fairlie preview fill");
        var camera=cameraGo.AddComponent<Camera>();camera.transform.position=new Vector3(0,2,-2.4f)+offset;camera.transform.LookAt(new Vector3(0,1.8f,-2.4f));camera.orthographic=true;camera.orthographicSize=7.4f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.14f,.17f);
        var key=lightGo.AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.25f;key.transform.rotation=Quaternion.Euler(45,-45,0);
        var fill=light2Go.AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(25,140,0);RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var rt=new RenderTexture(2000,1000,24);camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(2000,1000,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,2000,1000),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
        Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Object.DestroyImmediate(cameraGo);Object.DestroyImmediate(lightGo);Object.DestroyImmediate(light2Go);
    }
}
#endif
