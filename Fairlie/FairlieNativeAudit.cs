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
    // 17 Nov 2026 in-game report (James): checks record every failure, so an
    // older core run lists each unfixed issue instead of stopping at the first.
    public static readonly List<string> regressions=new List<string>();
    public static void Expect(bool value,string label){checks++;if(!value)regressions.Add(label);}
    static readonly Dictionary<string,Mesh> nativeWheels=new Dictionary<string,Mesh>();
    static bool ReturnCrank(Bounds b)=>
        (b.min.x>1.07f&&b.min.x<1.09f&&b.max.x>1.11f&&b.max.x<1.13f&&b.min.y>-.48f&&b.min.y<-.45f&&b.max.y>0&&b.max.y<.02f&&b.min.z>-.20f&&b.min.z<-.18f&&b.max.z>.12f&&b.max.z<.14f)||
        (b.min.x>1.06f&&b.min.x<1.08f&&b.max.x>1.16f&&b.max.x<1.19f&&b.min.y>-.06f&&b.max.y<0&&b.min.z>-.17f&&b.max.z<-.12f);
    static void ReturnCranksRetired(Assembly mod,Transform frame)
    {
        var islands=mod.GetType("RearrangedS060.S060MeyerClearance",true).GetMethod("Islands",All);int wheels=0;
        foreach(var f in frame.Cast<Transform>().Where(t=>t.name.StartsWith("[axle]")).SelectMany(a=>a.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh!=null))
        {
            var source=nativeWheels.Where(p=>f.sharedMesh.name.StartsWith(p.Key,StringComparison.Ordinal)).Select(p=>p.Value).FirstOrDefault();if(source==null)continue;wheels++;
            var tris=Enumerable.Range(0,source.subMeshCount).Select(source.GetTriangles).ToArray();var args=new object[]{source.vertices,tris,null};
            var ids=(int[])islands.Invoke(null,args);var crank=((Bounds[])args[2]).Select(ReturnCrank).ToArray();
            var current=f.sharedMesh.triangles;int crankTriangles=tris.SelectMany(t=>t).Count(i=>crank[ids[i]])/3;
            Expect(!current.Any(i=>crank[ids[i]]),"No orphan native return crank remains on Fairlie wheel "+f.name+" ("+source.name+")");
            Expect(current.Length/3==tris.Sum(t=>t.Length)/3-crankTriangles,"Only the return-crank islands leave Fairlie wheel "+f.name+"; native journal and crankpin stay");
        }
        Expect(wheels>=6,"All six visual Fairlie drivers per unit use measured native wheel meshes ("+wheels+")");
    }
    static string Hash(string path){using(var s=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(s)).Replace("-","");}
    static readonly List<Object> owned=new List<Object>();
    static readonly HashSet<Renderer> farOnly=new HashSet<Renderer>();
    [Serializable] class BodyTiming{public string runtimeSha256;public double milliseconds;public long allocatedBytes;public int generatedVertices,sourceVertices,gen0Collections;public bool actualLms=true,gameplay=false;}
    public static void MeasureBody(Assembly runtime,string output)
    {
        GameObject clone=null;object model=null;
        try
        {
            clone=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab"));
            SteamNativePreview.Apply(clone,owned);var body=clone.transform.Find("Model");var material=body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body").sharedMaterial;
            foreach(string name in new[]{"DrivingMechanism_L","DrivingMechanism_R"})if(body.Find(name)==null){var part=new GameObject(name);part.transform.SetParent(body,false);}
            FairlieNativeFixture.Apply(body,material,owned);
            model=Activator.CreateInstance(runtime.GetType("RearrangedS060.S060FairlieModel",true),true);
            var report=new BodyTiming{runtimeSha256=Hash(runtime.Location),sourceVertices=body.GetComponentsInChildren<MeshFilter>(true).Sum(f=>f.sharedMesh==null?0:f.sharedMesh.vertexCount)};
            var allocated=typeof(GC).GetMethod("GetAllocatedBytesForCurrentThread",BindingFlags.Public|BindingFlags.Static);
            GC.Collect();int before=GC.CollectionCount(0);long memory=allocated==null?0:(long)allocated.Invoke(null,null);
            var timer=System.Diagnostics.Stopwatch.StartNew();Call(model,"BuildBody",clone.transform,body,new Action<Transform>(p=>{}));timer.Stop();
            report.milliseconds=timer.Elapsed.TotalMilliseconds;report.allocatedBytes=allocated==null?-1:(long)allocated.Invoke(null,null)-memory;report.gen0Collections=GC.CollectionCount(0)-before;
            report.generatedVertices=((IEnumerable<Mesh>)model.GetType().GetField("Meshes",All).GetValue(model)).Sum(m=>m.vertexCount);
            File.WriteAllText(Path.Combine(output,"body-benchmark.json"),JsonUtility.ToJson(report,true));
        }
        finally{if(model!=null)Call(model,"Dispose");if(clone!=null)Object.DestroyImmediate(clone);foreach(var item in owned)if(item!=null)Object.DestroyImmediate(item);owned.Clear();}
    }
    [Serializable] class DetailData { public Detail[] meshes; }
    [Serializable] class Detail { public string name;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles; }
    [Serializable] class Report{public bool passed;public int checks;public string runtimeSha256;public string error;public int poses;public int triangleContactCases;public int bogieFrameContactCases;public string[] visualIssues;public string[] regressions=new string[0];public float maximumRearBufferErrorMetres;public string limits="Offline native mesh and exact production model/motion. No rail dynamics or gameplay acceptance.";}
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
            MeasureBody(mod,output);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_CCL_CARS/Rearranged S060 Meyer/RS060_Meyer_0440_template.prefab");
            Check(prefab!=null,"Existing native-alias Meyer donor is available");clone=Object.Instantiate(prefab);clone.name="Fairlie offline native preview";
            Check(SteamNativePreview.Apply(clone,owned),"Exact native body/wheel fixtures loaded");
            var body=clone.transform.Find("Model");Check(body!=null,"CCL body root");
            foreach(string name in new[]{"DrivingMechanism_L","DrivingMechanism_R"}) { var g=new GameObject(name);g.transform.SetParent(body,false); }
            var source=body.GetComponentsInChildren<MeshRenderer>(true).First(r=>r.name=="s060_body");
            FairlieNativeFixture.Apply(body,source.sharedMaterial,owned);
            foreach(var native in body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name.StartsWith("s060_cylinder_",StringComparison.Ordinal)||r.name.IndexOf("caliper",StringComparison.OrdinalIgnoreCase)>=0||r.name.IndexOf("brake_shoes",StringComparison.OrdinalIgnoreCase)>=0))native.enabled=false;
            var detail=JsonUtility.FromJson<DetailData>(File.ReadAllText(Environment.GetEnvironmentVariable("FAIRLIE_NATIVE_DETAILS"))).meshes.Single();
            var nativeDoor=new Mesh{name=detail.name,vertices=detail.vertices,normals=detail.normals,uv=detail.uv,triangles=detail.triangles};nativeDoor.RecalculateBounds();owned.Add(nativeDoor);
            var doorObject=new GameObject(detail.name);doorObject.transform.SetParent(body,false);doorObject.AddComponent<MeshFilter>().sharedMesh=nativeDoor;doorObject.AddComponent<MeshRenderer>().sharedMaterials=source.sharedMaterials;
            var modelType=mod.GetType("RearrangedS060.S060FairlieModel",true);model=Activator.CreateInstance(modelType,true);
            var motionType=mod.GetType("RearrangedS060.S060FairlieMotion",true);
            var frames=new[]{clone.transform.Find("BogieR/bogie_car"),clone.transform.Find("BogieF/bogie_car")};
            regressions.Clear();nativeWheels.Clear();
            foreach(var f in frames.SelectMany(t=>t.GetComponentsInChildren<MeshFilter>(true)).Where(f=>f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.sharedMesh.name.StartsWith("s060_Wheels",StringComparison.Ordinal)))
                nativeWheels[f.sharedMesh.name]=f.sharedMesh;
            Check(nativeWheels.Keys.Any(k=>k.StartsWith("s060_Wheels_01",StringComparison.Ordinal)),"Native01 wheel (with its return-crank islands) is present in the donor fixture");
            var motions=new Component[2];
            var contactLog=new List<string>();
            for(int i=0;i<2;i++)
            {
                // Parent pivot pose, not a rotation about the car origin.
                frames[i].parent.localPosition=new Vector3(0,0,i==0?-4.9498f:.1498f);frames[i].localPosition=Vector3.zero;frames[i].localRotation=Quaternion.Euler(0,i==0?180:0,0);
                var native=frames[i].Find("[Native S060 cylinders]");if(native!=null)foreach(Transform child in native.Cast<Transform>().ToArray())Object.DestroyImmediate(child.gameObject);
                foreach(var r in frames[i].GetComponentsInChildren<Renderer>(true).Where(r=>r.transform.parent!=null&&r.transform.parent.name.StartsWith("[Round cylinders")))r.enabled=true;
                Call(model,"RefitEngine",frames[i],source.sharedMaterials,body);
                ReturnCranksRetired(mod,frames[i]);
                var gear=frames[i].Find("[Fairlie three-axle frame]");
                Check(gear.GetComponentsInChildren<MeshFilter>(true).Count(f=>f.name.StartsWith("Native S060 cylinder "))==2,"Both complete cylinders/chests use native S060 castings.");
                Check(gear.GetComponentsInChildren<MeshFilter>(true).Count(f=>f.name.StartsWith("Native S060 brake caliper "))==6&&gear.Find("Native S060 brake shoes")!=null,"Native curved shoes and all six calipers replace rectangular brakes.");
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
            var nativeHomes=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null).Select(f=>new{filter=f,mesh=f.sharedMesh}).ToArray();
            var nativeLods=clone.GetComponentsInChildren<LODGroup>(true).Select(g=>new{group=g,levels=g.GetLODs()}).ToArray();
            Call(model,"BuildBody",clone.transform,body,new Action<Transform>(parent=>{
                var fixedBody=Object.Instantiate(fixedPrefab,parent);
                foreach(var r in fixedBody.GetComponentsInChildren<MeshRenderer>(true))r.sharedMaterials=source.sharedMaterials;
            }));
            Check(!windowMesh.isReadable,"Rear-boiler copying does not alter native window readability");windowRenderer.enabled=false;
            var rearBody=(GameObject)modelType.GetField("BodyRoot",All).GetValue(model);
            // The separate actual-DVCC fixture exercises and restores these
            // native moves. Apply the same runtime datum to this render/contact
            // fixture, which intentionally has no active TrainCar startup.
            // Runtime retires the native cab-end lamp housings; the rear end lamps
            // are the front lower lamps copied whole by BuildBody.
            foreach(var renderer in body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="s060_taillight_upper"||r.name=="s060_taillight_lower_left"||r.name=="s060_taillight_lower_right"))renderer.enabled=false;
            var plan=mod.GetType("RearrangedS060.S060FairliePlan",true);float rearCoupler=(float)plan.GetField("RearCouplerZ",All).GetRawConstantValue();
            Check(Mathf.Abs(rearCoupler-(-4.8f-4.57f))<.00001f,"Rear native coupler datum mirrors the original front anchor around the cab.");
            float rearOffset=rearCoupler+4.57f;NativeCouplingPreview.Apply(clone,owned,rearOffset,rearOffset,true);
            farOnly.Clear();
            foreach(var lod in clone.GetComponentsInChildren<LODGroup>(true))
            {
                var levels=lod.GetLODs();var near=levels[0].renderers;
                foreach(var renderer in levels.Skip(1).SelectMany(l=>l.renderers).Except(near))farOnly.Add(renderer);
                Check(levels.Skip(1).All(l=>!l.renderers.Intersect(near).Any()),"Native near/far LOD renderer ownership is disjoint.");
                Check(levels[0].renderers.Any(r=>r!=null&&r.transform.IsChildOf(rearBody.transform))&&levels[1].renderers.Any(r=>r!=null&&r.transform.IsChildOf(rearBody.transform)),"Both rear native LOD copies join the corresponding native selection levels.");
                lod.ForceLOD(0);
            }
            report.visualIssues=VisualAssembly(clone.transform,body,rearBody.transform,doorObject.GetComponent<MeshFilter>());
            var pocket=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null&&f.gameObject.activeInHierarchy&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&!farOnly.Contains(f.GetComponent<Renderer>())).ToArray();
            foreach(bool rear in new[]{false,true})foreach(float x in new[]{-1.30f,-1.0f})foreach(float z in new[]{-1.15f,-.60f,-.20f})
            {
                var p=new Vector3(x,3.31f,z);if(rear)p=new Vector3(-p.x,p.y,-4.8f-p.z);
                if(!float.IsInfinity(Surface(pocket,clone.transform,new Ray(p,Vector3.down),.90f)))report.visualIssues=report.visualIssues.Concat(new[]{"Native tank skin remains over bunker at "+p}).ToArray();checks++;
            }
            var plates=pocket.Where(f=>f.name.StartsWith("Coal bunker",StringComparison.Ordinal)).ToArray();Check(plates.Length==10,"Exactly two five-plate coal bunkers are present.");
            foreach(var part in plates)
            {
                var b=part.GetComponent<Renderer>().bounds;
                Check((b.max.x<0&&b.min.z> -1.313f)||(b.min.x>0&&b.max.z< -3.487f),"Bunker bodywork occupies front-left or rear-right fireman side, outside the cab.");
            }
            var enclosure=pocket.Where(f=>f.name.StartsWith("Firebox exterior enclosure ")).ToArray();Check(enclosure.Length==2,"Both stepped firebox exterior panels are present.");
            // Above the shoulder (y 1.60) the enclosure stops at the cab front
            // wall: inside the cab it stood beside the backhead as James's dark
            // slab (ledger #4, 10 Dec 2026), and the cab side wall closes that
            // sightline there. Below it, it still reaches z -1.95 under the floor.
            foreach(int side in new[]{-1,1})foreach(float y in new[]{1.30f,1.80f,2.30f})foreach(float z in new[]{-1.70f,-1.0f,-.20f})
                if(y<1.60f||z>-1.313f)Check(!float.IsInfinity(Surface(enclosure,clone.transform,new Ray(new Vector3(side*1.9f,y,z),Vector3.left*side),1.5f)),"Live firebox side sightline is closed by the exterior enclosure.");
            // James: bunkers extend over each side's native water hatch.
            // Native left lid z -.248..+.292; the tank skin must be open over
            // the whole hatch footprint at both ends, under bunker plates.
            // Probe to the plan's own floor: it moved from y 2.35 to 1.80 on
            // 9 Dec 2026, below the fixed depth used here before.
            float bunkerFloor=(float)plan.GetField("BunkerFloorY",All).GetRawConstantValue()+(float)plan.GetField("BunkerWall",All).GetRawConstantValue();
            foreach(bool rear in new[]{false,true})foreach(float x in new[]{-1.15f,-.95f})foreach(float z in new[]{-.24f,0f,.15f,.29f})
            {
                var p=new Vector3(x,3.31f,z);if(rear)p=new Vector3(-p.x,p.y,-4.8f-p.z);
                Expect(float.IsInfinity(Surface(pocket.Where(f=>!f.name.StartsWith("Coal bunker",StringComparison.Ordinal)),clone.transform,new Ray(p,Vector3.down),.90f)),"Native tank top and water-hatch opening are cut under the extended "+(rear?"rear-right":"front-left")+" bunker at "+p);
                Expect(Mathf.Abs(Surface(plates,clone.transform,new Ray(p,Vector3.down),p.y-bunkerFloor+.05f)-(p.y-bunkerFloor))<.005f,"Extended "+(rear?"rear-right":"front-left")+" bunker floor covers the water-hatch footprint at "+p);
            }
            // James: firebox fire/glow seen from beside the cab steps. The
            // native ember bed (y1.22-1.32, back z-1.828) hangs below the
            // interior shell; sightlines from the steps under the floor must
            // end on the enclosure, while the cab's firedoor view stays open.
            foreach(int side in new[]{-1,1})foreach(float y in new[]{1.20f,1.26f,1.31f})foreach(float z in new[]{-2.6f,-3.0f,-3.4f})foreach(float x in new[]{-.25f,0f,.25f})
            {
                var from=new Vector3(side*1.6f,y,z);var to=new Vector3(x,y,-1.80f);var ray=new Ray(from,(to-from).normalized);
                Expect(Surface(enclosure,clone.transform,ray,Vector3.Distance(from,to))<Vector3.Distance(from,to),"Ember bed sightline from beside the "+(side<0?"left":"right")+" cab steps is closed ("+from+" to "+to+")");
            }
            foreach(float x in new[]{-.2f,0f,.2f})foreach(float y in new[]{1.70f,1.90f,2.10f})
                Expect(float.IsInfinity(Surface(enclosure,clone.transform,new Ray(new Vector3(x,y,-3.0f),Vector3.forward),1.2f)),"Cab view of the native firedoor stays clear of the enclosure at "+x+","+y);
            Check(rearBody.GetComponentsInChildren<MonoBehaviour>(true).All(c=>c!=null&&c.GetType().Assembly.GetName().Name=="CarChanger.Common"),"Rear body/backhead contains only CC render markers, no controller, reader, fire or ignition script");
            var original=body.Find("s060_body").GetComponent<MeshFilter>();
            var staticFilters=body.GetComponentsInChildren<MeshFilter>(true).Concat(clone.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("Exact native QA "))).Where(f=>f.sharedMesh!=null&&f.gameObject.activeInHierarchy&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&!farOnly.Contains(f.GetComponent<Renderer>())).ToArray();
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
            // James: rear smokebox plate needs the front's steam-pipe opening.
            // Each moving chest collar (r .131 at plate height) must pass
            // through an opening in its fixed running plate at every sampled
            // articulation pose; the plate between the two legs remains.
            var runningPlates=rearBody.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="Front closed running plate"||f.name=="Rear running plate").ToArray();
            Check(runningPlates.Length==2,"Both authored running plates are present.");
            foreach(int i in new[]{0,1})
            {
                foreach(float yaw in new[]{-6f,-3f,0f,3f,6f})foreach(float pitch in new[]{-1f,1f})
                {
                    frames[i].parent.localRotation=Quaternion.Euler(pitch,yaw,0);
                    foreach(int side in new[]{-1,1})
                    {
                        var c=clone.transform.InverseTransformPoint(frames[i].Find("[Fairlie three-axle frame]/Native steam socket "+side).position);
                        foreach(var o in Enumerable.Range(0,8).Select(k=>new Vector3(Mathf.Cos(k*Mathf.PI/4),0,Mathf.Sin(k*Mathf.PI/4))*.135f).Concat(new[]{Vector3.zero}))
                            Expect(float.IsInfinity(Surface(runningPlates,clone.transform,new Ray(new Vector3(c.x+o.x,1.90f,c.z+o.z),Vector3.down),.40f)),"Steam leg "+side+" passes through an opening in the "+(i==0?"rear":"front")+" running plate at yaw "+yaw+" pitch "+pitch);
                    }
                }
                // Curved, not stepped: just beyond each round slot end the plate
                // remains at 45 degrees outward, where a square box cut it away.
                foreach(int side in new[]{-1,1})foreach(float end in new[]{-6f,6f})
                {
                    var socket=frames[i].Find("[Fairlie three-axle frame]/Native steam socket "+side);
                    frames[i].parent.localRotation=Quaternion.Euler(0,end,0);var tip=clone.transform.InverseTransformPoint(socket.position);
                    frames[i].parent.localRotation=Quaternion.Euler(0,end-Mathf.Sign(end)*.5f,0);var inner=clone.transform.InverseTransformPoint(socket.position);
                    var t=new Vector2(tip.x-inner.x,tip.z-inner.z).normalized;var n=new Vector2(-t.y,t.x);
                    foreach(int k in new[]{-1,1})
                    {
                        var d=(t+n*k).normalized*.23f;var p=new Vector3(tip.x+d.x,1.90f,tip.z+d.y);
                        if(Mathf.Abs(p.x)>1.27f)continue; // slot end runs off the plate edge
                        Expect(!float.IsInfinity(Surface(runningPlates,clone.transform,new Ray(p,Vector3.down),.40f)),"Curved steam-leg slot end in the "+(i==0?"rear":"front")+" plate keeps plate beyond its round end (side "+side+", yaw "+end+")");
                    }
                }
                frames[i].parent.localRotation=Quaternion.identity;
                var middle=clone.transform.InverseTransformPoint(frames[i].Find("[Fairlie three-axle frame]/Native steam socket 1").position);
                Expect(!float.IsInfinity(Surface(runningPlates,clone.transform,new Ray(new Vector3(0,1.90f,middle.z),Vector3.down),.40f)),"The "+(i==0?"rear":"front")+" running plate remains between its two steam legs");
            }
            var service=clone.AddComponent(mod.GetType("RearrangedS060.S060FairlieServices",true));Call(service,"Bind",model,clone.transform,frames[1],frames[0],source.sharedMaterials);
            Check(!rearBody.GetComponentsInChildren<Transform>(true).Any(t=>t.name.Contains("receiver trunk")||t.name.Contains("LP exhaust to")||t.name=="Swivel leg"||t.name=="Spherical steam union"),"Long external receiver/exhaust trunks and decorative tee pieces remain unmodelled as requested.");
            foreach(bool back in new[]{false,true})foreach(int side in new[]{-1,1})
            {
                var joint=rearBody.transform.Find("[Fairlie compound steam connections]/Swivel steam joint "+(back?"rear ":"front ")+side);
                foreach(string name in new[]{"Native boiler neck reducer","Native chest admission collar"})
                {
                    var pipe=joint.Find(name).GetComponent<MeshFilter>().sharedMesh;
                    Check(pipe.uv.All(p=>p.x>=1012f/2048f-.000001f&&p.x<=1134f/2048f+.000001f&&p.y>=1-1841f/2048f-.000001f&&p.y<=1-1709f/2048f+.000001f),"Short pipe unwrap stays inside the measured dark steel atlas island; no green tank/cab sampling.");
                    Check(pipe.tangents.Length==pipe.vertexCount,"Remapped pipe retains a recalculated tangent basis.");
                }
                var mesh=joint.Find("Native boiler neck reducer").GetComponent<MeshFilter>().sharedMesh;var points=mesh.vertices;int stride=points.Length/18;
                Check(points.Length%18==0,"Native wall-following sleeve retains its seven-ring hollow topology.");
                var section=(Vector3[])Call(model,"BoilerSection",side,2.11f,back);
                var profile=(Vector3[])mod.GetType("RearrangedS060.S060SteamSleeve",true).GetMethod("PipeProfile",All).Invoke(null,new object[]{section});
                foreach(var p in profile)
                {
                    float gap=float.PositiveInfinity;
                    for(int n=0;n<stride-1;n++)
                    {
                        var a=points[7*stride+n];var b=points[7*stride+n+1];var d=b-a;
                        var near=a+d*Mathf.Clamp01(Vector3.Dot(p-a,d)/d.sqrMagnitude);gap=Mathf.Min(gap,Vector3.Distance(p,near));
                    }
                    Check(gap<=.0011f,"Sleeve bore follows the actual connected native boiler wall within its specified insertion tolerance.");
                }
            }
            foreach(int i in new[]{0,1})foreach(float yaw in new[]{-6f,0f,6f})foreach(float pitch in new[]{-1f,1f})foreach(float roll in new[]{-1f,1f})
            {
                frames[i].parent.localRotation=Quaternion.Euler(pitch,yaw,roll);Call(service,"LateUpdate");
                foreach(int side in new[]{-1,1})
                {
                    var socket=frames[i].Find("[Fairlie three-axle frame]/Native steam socket "+side);
                    var joint=rearBody.transform.Find("[Fairlie compound steam connections]/Swivel steam joint "+(i==0?"rear ":"front ")+side);
                    var mesh=joint.Find("Moving chest leg").GetComponent<MeshFilter>().sharedMesh;var vertices=mesh.vertices;
                    var first=vertices.Take(24).Aggregate(Vector3.zero,(sum,p)=>sum+p)/24;
                    var last=vertices.Skip(24*24).Take(24).Aggregate(Vector3.zero,(sum,p)=>sum+p)/24;
                    var expected=clone.transform.InverseTransformPoint(socket.TransformPoint(Vector3.up*.110f));
                    Check(Vector3.Distance(first,expected)<.00001f,"Actual moving pipe mouth meets the native chest collar at articulation pose.");
                    var boiler=(Vector3)Call(model,"BoilerSocket",side,i==0)+Vector3.down*.110f;
                    Check(Vector3.Distance(last,boiler)<.00001f,"Actual upper pipe mouth remains seated at the measured native boiler neck.");
                }
                frames[i].parent.localRotation=Quaternion.identity;
            }
            Call(service,"LateUpdate");
            checks+=FairlieCarChangerAudit.Run(mod,output);
            // James: the rear end was see-through; whole-triangle copies of the
            // mirrored LMS parts were inside out.
            foreach(var f in clone.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Fairlie rear ",StringComparison.Ordinal)))
            {
                var m=f.sharedMesh;var v=m.vertices;var n=m.normals;var t=m.triangles;if(n.Length!=v.Length||t.Length==0)continue;int bad=0;
                for(int i=0;i<t.Length;i+=3)if(Vector3.Dot(Vector3.Cross(v[t[i+1]]-v[t[i]],v[t[i+2]]-v[t[i]]).normalized,(n[t[i]]+n[t[i+1]]+n[t[i+2]]).normalized)<-.2f)bad++;
                Expect(bad*20<t.Length/3,f.name+" is inside out: "+bad+" of "+t.Length/3+" triangles.");
            }
            RearEnd(mod,rearBody.transform,clone.transform,frames);
            UnderCab(mod,rearBody.transform,clone.transform,contactLog);
            CoalPreview(clone.transform,mod);
            // The coal hatches are cut from the real interior s060_cab, which this
            // offline fixture does not load; the runtime logs their triangle counts.
            Render(clone,Path.Combine(output,"Fairlie-side.png"),new Vector3(15,7,-16));
            Render(clone,Path.Combine(output,"Fairlie-rear.png"),new Vector3(-13,6,-19));
            RenderDetail(Path.Combine(output,"Review-front.png"),new Vector3(0,2.40f,3.80f),new Vector3(5,2,8),1.65f);
            RenderDetail(Path.Combine(output,"Review-rear.png"),new Vector3(0,2.40f,-8.60f),new Vector3(-5,2,-8),1.65f);
            RenderDetail(Path.Combine(output,"Review-undercab-side.png"),new Vector3(0,1.2f,-2.4f),new Vector3(-8,-.6f,0),1.3f);
            RenderDetail(Path.Combine(output,"Review-undercab-below.png"),new Vector3(0,1.4f,-2.4f),new Vector3(-3,-4,1.5f),1.5f);
            RenderDetail(Path.Combine(output,"Review-cab-rear-wall.png"),new Vector3(0,3.0f,-3.5f),new Vector3(2.5f,1.8f,-4f),.95f);
            RenderDetail(Path.Combine(output,"Review-cab-rear-wall-straight.png"),new Vector3(0,3.0f,-3.5f),new Vector3(0,.6f,-6f),.85f);
            RenderDetail(Path.Combine(output,"Review-cab-rear-wall-inside.png"),new Vector3(0,3.0f,-3.45f),new Vector3(0,-.1f,1.6f),.95f);
            RenderDetail(Path.Combine(output,"Review-cab-top.png"),new Vector3(0,2.8f,-2.4f),new Vector3(6,7,-2),2.60f);
            RenderDetail(Path.Combine(output,"Review-coal-bunker-front.png"),new Vector3(-.85f,2.75f,-1.0f),new Vector3(-6,4,3),1.85f);
            RenderDetail(Path.Combine(output,"Review-coal-bunker-rear.png"),new Vector3(.85f,2.75f,-3.85f),new Vector3(6,4,-3),1.85f);
            RenderDetail(Path.Combine(output,"Review-coal-bunkers-top.png"),new Vector3(0,2.75f,-2.4f),new Vector3(1,12,0),2.80f);
            RenderDetail(Path.Combine(output,"Review-native-cylinder.png"),new Vector3(-1.05f,1.45f,3.15f),new Vector3(-4,2.5f,4),1.0f);
            RenderDetail(Path.Combine(output,"Review-right.png"),new Vector3(0,1.8f,-2.4f),new Vector3(-14,5,9),7.0f);
            RenderDetail(Path.Combine(output,"Review-bogie.png"),new Vector3(0,.95f,.15f),new Vector3(8,2,3),3.10f);
            RenderDetail(Path.Combine(output,"Review-underside.png"),new Vector3(0,1,-2.4f),new Vector3(-12,-5,-8),7.0f);
            foreach(bool back in new[]{false,true})foreach(int side in new[]{-1,1})
            {
                var p=new Vector3(side*1.0f,1.64f,3.15f);if(back)p=new Vector3(-p.x,p.y,-4.8f-p.z);
                RenderDetail(Path.Combine(output,"Review-steam-plate-"+(back?"rear-":"front-")+(side<0?"left":"right")+".png"),p,new Vector3(.4f*side,6,.6f*(back?-1:1)),.55f);
            }
            // Contact failures are retained with rendered geometry, not hidden
            // by reducing the pose sweep or accepting an AABB-only pass.
            Expect(plates.Where(p=>p.GetComponent<Renderer>().bounds.center.x<0).Max(p=>p.GetComponent<Renderer>().bounds.max.z)>=.34f&&plates.Where(p=>p.GetComponent<Renderer>().bounds.center.x>0).Min(p=>p.GetComponent<Renderer>().bounds.min.z)<=-4.8f-.34f,"Both bunkers extend over their side's native water hatch (to +/-0.35 m beyond cab-relative z 0).");
            // James: rear buffers far behind the loco and detached.
            var game=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="Assembly-CSharp");
            checks+=FairlieRearCouplingAudit.Run(game,mod,Environment.GetEnvironmentVariable("S060_COUPLING_FIXTURE"),Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")),"meyer-lights-native.json"));
            regressions.AddRange(FairlieRearCouplingAudit.Failures.Distinct());report.maximumRearBufferErrorMetres=FairlieRearCouplingAudit.MaximumHeadError;
            report.regressions=regressions.Distinct().ToArray();
            Check(regressions.Count==0,"17 Nov in-game Fairlie repairs: "+string.Join("; ",regressions.Distinct().Take(12)));
            Check(report.triangleContactCases==0,"Moving rods/cylinders clear actual fixed native body at sampled poses; see contacts.txt");
            Check(report.bogieFrameContactCases==0,"Upper bogie frame/spring carriers clear the rotating native wheel crowns; see contacts.txt");
            Check(report.visualIssues.Length==0,"Visual assembly completeness/placement: "+string.Join("; ",report.visualIssues));
            Call(model,"Dispose");model=null;
            Check(nativeHomes.All(h=>h.filter!=null&&h.filter.sharedMesh==h.mesh),"All native source meshes restore after clearance, branch and bunker fitting.");
            Check(nativeLods.All(h=>h.group.GetLODs().SelectMany(l=>l.renderers).SequenceEqual(h.levels.SelectMany(l=>l.renderers))),"Native LOD membership restores exactly on removal.");
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            report.checks=checks;if(report.regressions.Length==0)report.regressions=regressions.Distinct().ToArray();File.WriteAllText(Path.Combine(output,"fairlie-model-validation.json"),JsonUtility.ToJson(report,true));
            if(model!=null)Call(model,"Dispose");if(clone!=null)Object.DestroyImmediate(clone);foreach(var o in owned)if(o!=null)Object.DestroyImmediate(o);
            EditorApplication.Exit(report.passed?0:1);
        }
    }
    // James, 1 Jan 2027: the rear beam's back, its frame and the lamps were cut
    // away, because the cylinder relief was measured from the bogies as they
    // stood when the loco loaded: turned, on a curve.
    static void RearEnd(Assembly mod,Transform fixedBody,Transform car,Transform[] frames)
    {
        var clearance=mod.GetType("RearrangedS060.S060FairlieClearance",true);
        Bounds[] Sweep()=>(Bounds[])clearance.GetMethod("CylinderSweep",All).Invoke(null,new object[]{car,frames});
        Vector2[] Slots()=>((Array)clearance.GetMethod("SteamLegSlots",All).Invoke(null,new object[]{car,frames})).Cast<object>().SelectMany(p=>(Vector2[])p.GetType().GetField("Outline",All).GetValue(p)).ToArray();
        var straight=Sweep();var slots=Slots();
        foreach(float yaw in new[]{-5f,3f})
        {
            foreach(var f in frames){f.parent.localRotation=Quaternion.Euler(.5f,yaw,.5f);f.parent.localPosition+=new Vector3(.03f,-.02f,.04f);}
            var turned=Sweep();var moved=Slots();
            Expect(straight.Zip(turned,(a,b)=>Mathf.Max((a.min-b.min).magnitude,(a.max-b.max).magnitude)).Max()<.0005f&&slots.Zip(moved,(a,b)=>(a-b).magnitude).Max()<.0005f,"Cylinder relief does not depend on how the bogies stood when the loco loaded.");
            foreach(var f in frames){f.parent.localPosition-=new Vector3(.03f,-.02f,.04f);f.parent.localRotation=Quaternion.identity;}
        }
        // Looking out from the loco: the beam's back is solid right across.
        var parts=fixedBody.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("Fairlie rear ",StringComparison.Ordinal)).ToArray();
        for(float x=-1.2f;x<=1.2f;x+=.1f)foreach(float y in new[]{.95f,1.05f,1.15f})
            Expect(Surface(parts,car,new Ray(new Vector3(x,y,-8.0f),Vector3.back),1.5f)<.85f,"Rear end beam has its back at "+x.ToString("F2")+","+y.ToString("F2"));
        // And the frame runs out to it from above the drivers, without a gap.
        var chassis=parts.Where(f=>f.name=="Fairlie rear chassis").ToArray();
        foreach(float y in new[]{1.0f,1.25f,1.45f})foreach(int side in new[]{-1,1})foreach(float z in new[]{-8.62f,-8.55f,-8.50f,-8.42f})
            Expect(Surface(chassis,car,new Ray(new Vector3(side*1.5f,y,z),Vector3.left*side),2f)<(z<-8.60f?.9f:1.13f),"Rear frame carries the end beam at y "+y.ToString("F2"));
    }
    // James, 1 Jan 2027: the sunken footwell showed through from below, and the
    // brake release hung low. Actual built pan, and the production release move.
    static void UnderCab(Assembly mod,Transform fixedBody,Transform car,List<string> contactLog)
    {
        var pan=fixedBody.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="Fairlie cab floor underside").ToArray();
        Expect(pan.Length==1,"Cab floor underside is built.");if(pan.Length!=1)return;
        for(float x=-.63f;x<=.63f;x+=.09f)for(float z=-2.42f;z<=-1.34f;z+=.06f)
            Expect(Surface(pan,car,new Ray(new Vector3(x,1.0f,z),Vector3.up),1f)<.392f,"Cab floor pan covers the sunken footwell (y 1.40) from below at "+x.ToString("F2")+","+z.ToString("F2"));
        foreach(var side in new[]{-1f,1f})for(float z=-2.42f;z<=-1.34f;z+=.06f)
            Expect(Surface(pan,car,new Ray(new Vector3(side*1.2f,1.42f,z),Vector3.left*side),1f)<.57f,"Cab floor pan closes the footwell side at z "+z.ToString("F2"));
        Expect(!contactLog.Any(l=>l.Contains("yaw=0 ")&&l.Contains("cab floor underside")),"Running gear clears the cab floor pan on straight track.");
        var shift=(Vector3)mod.GetType("RearrangedS060.S060FairliePlan",true).GetField("BrakeReleaseShift",All).GetValue(null);
        // Inner pipe end (.100 m square, x .227-.35) inside the stretcher; the
        // hanging wire (x 1.03, top y 1.324) reaches the plate (y 1.53).
        foreach(float x in new[]{.23f,.35f})foreach(float z in new[]{-2.516f,-2.416f})
        {
            var p=new Vector3(x,.992f,z)+shift;
            foreach(var d in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})Expect(Surface(pan,car,new Ray(p+d,-d),1.2f)<1f,"Brake release pipe end is hidden in the under-cab stretcher.");
            Expect(Surface(pan,car,new Ray(new Vector3(p.x,.9f,p.z),Vector3.up),1f)<.942f+shift.y-.9f,"Brake release pipe end is hidden from below.");
        }
        Expect(1.324f+shift.y>1.53f&&1.324f+shift.y<1.59f,"Brake release wire ends inside the cab floor plate.");
        var root=new GameObject("[brake release fixture]");
        try
        {
            var anchorBody=root.AddComponent<Rigidbody>();anchorBody.isKinematic=true;anchorBody.useGravity=false;
            var release=new GameObject("BrakeCylinderRelease").transform;var group=new GameObject("Interactables").transform;group.SetParent(root.transform,false);release.SetParent(group,false);release.localPosition=new Vector3(.227f,.992f,-2.466f);
            var handle=new GameObject("C brake_cylinder_release").transform;handle.SetParent(release,false);handle.localPosition=new Vector3(.857f,0,0);
            handle.gameObject.AddComponent<Rigidbody>().useGravity=false;var joint=handle.gameObject.AddComponent<ConfigurableJoint>();joint.connectedBody=anchorBody;joint.autoConfigureConnectedAnchor=false;Physics.SyncTransforms();
            Vector3 home=handle.position;Expect((joint.connectedAnchor-home).magnitude<1e-4f,"Fixture release joint starts at the handle.");
            var holder=new GameObject("cab");holder.transform.SetParent(root.transform,false);var cab=holder.AddComponent(mod.GetType("RearrangedS060.S060FairlieCab",true));
            Call(cab,"MoveRelease",root.transform,root.transform);
            Expect((handle.position-home-shift).magnitude<1e-4f&&(joint.connectedAnchor-handle.position).magnitude<1e-4f,"Brake release handle and its joint move together.");
            Call(cab,"RestoreRelease",root.transform);
            Expect((handle.position-home).magnitude<1e-4f&&(joint.connectedAnchor-home).magnitude<1e-4f,"Brake release handle and its joint restore.");
        }
        finally{Object.DestroyImmediate(root);}
    }
    static void CoalPreview(Transform car,Assembly mod)
    {
        var data=JsonUtility.FromJson<DetailData>(File.ReadAllText(Environment.GetEnvironmentVariable("FAIRLIE_NATIVE_COAL")));
        Check(data.meshes.Length==7,"Exact seven-layer native coal geometry is available for the preview.");
        var bounds=new Bounds(data.meshes[0].vertices[0],Vector3.zero);
        foreach(var layer in data.meshes)foreach(var p in layer.vertices)bounds.Encapsulate(p);
        var material=new Material(Shader.Find("Standard")){color=new Color(.08f,.075f,.07f)};material.SetFloat("_Glossiness",.15f);owned.Add(material);
        var piles=new Dictionary<bool,Bounds>();
        foreach(bool rear in new[]{false,true})foreach(var layer in data.meshes)
        {
            var layerBounds=new Bounds(layer.vertices[0],Vector3.zero);foreach(var p in layer.vertices)layerBounds.Encapsulate(p);
            var placement=(Matrix4x4)mod.GetType("RearrangedS060.S060FairlieCab",true).GetMethod("CoalPlacement",All,null,new[]{typeof(Bounds),typeof(Bounds),typeof(bool)},null).Invoke(null,new object[]{bounds,layerBounds,rear});
            var mesh=new Mesh{name=layer.name,vertices=layer.vertices.Select(placement.MultiplyPoint3x4).ToArray(),uv=layer.uv,triangles=layer.triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var go=new GameObject(layer.name+" (local native preview only)");go.transform.SetParent(car,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
            Check((rear?mesh.bounds.min.x>0&&mesh.bounds.max.z< -3.487f:mesh.bounds.max.x<0&&mesh.bounds.min.z> -1.313f)&&mesh.bounds.min.y>1.81f&&mesh.bounds.max.y<2.86f,"Native coal layer remains on its fireman side, outside the cab and between the bunker floor and rim.");
            Expect(rear?mesh.bounds.min.z>=-4.8f-.321f:mesh.bounds.max.z<=.321f,"Native coal layer stays inside the extended "+(rear?"rear":"front")+" bunker's outer end plate.");
            if(piles.TryGetValue(rear,out var pile)){pile.Encapsulate(mesh.bounds);piles[rear]=pile;}else piles[rear]=mesh.bounds;
        }
        // Lower native depletion layers taper, as on the stock S060; the
        // complete pile must span the extended bunker between its end plates.
        foreach(var pile in piles)
            Expect(pile.Value.size.z>=1.45f,"Native coal pile fills the extended "+(pile.Key?"rear":"front")+" bunker (z "+pile.Value.min.z.ToString("F2")+".."+pile.Value.max.z.ToString("F2")+").");
    }
    static string[] VisualAssembly(Transform car,Transform body,Transform rear,MeshFilter nativeDoor)
    {
        var issues=new List<string>();
        var source=body.GetComponentsInChildren<MeshFilter>(false).Where(f=>!f.transform.IsChildOf(rear)&&f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&!farOnly.Contains(f.GetComponent<Renderer>())).ToArray();
        var target=rear.GetComponentsInChildren<MeshFilter>(false).Where(f=>f.sharedMesh!=null&&f.sharedMesh.isReadable&&f.GetComponent<Renderer>()!=null&&f.GetComponent<Renderer>().enabled&&!farOnly.Contains(f.GetComponent<Renderer>())).ToArray();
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
        foreach(float x in new[]{-1f,0f,1f})foreach(float y in new[]{.90f,1.1f})
        {
            float expected=Surface(source,car,new Ray(new Vector3(x,y,4.6f),Vector3.back),1f);
            float actual=Surface(target,car,new Ray(new Vector3(-x,y,-9.4f),Vector3.forward),1f);
            if(!float.IsInfinity(expected)&&(float.IsInfinity(actual)||Mathf.Abs(expected-actual)>.001f))issues.Add("Rear native end support/pilot absent or mismatched at "+x+","+y+" distances "+expected+"/"+actual);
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
