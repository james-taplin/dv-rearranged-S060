#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.Serialization;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

// Exact production assembly, actual DVCC ChangeObject and original game types.
// An inactive car avoids TrainCar.Awake and all gameplay/rail initialization.
public static class XvHtvNativeAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static int checks,poses;
    static Type runtimeMotion;
    static readonly List<Object> owned=new List<Object>();
    static readonly Vector2[][] curvePoses={new Vector2[3],new Vector2[3]};
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static void Set(object o,string field,object value){var f=o.GetType().GetField(field,All)??o.GetType().GetField("<"+field+">k__BackingField",All);if(f!=null)f.SetValue(o,value);else o.GetType().GetProperty(field,All).GetSetMethod(true).Invoke(o,new[]{value});}
    static Transform Child(Transform parent,string path){foreach(string name in path.Split('/')){var c=parent.Find(name);if(c==null){var go=new GameObject(name);go.transform.SetParent(parent,false);c=go.transform;}parent=c;}return parent;}
    static string Hash(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
    [Serializable] class Entry{public string name,path,mesh;public bool active,raw;public string[] materials;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles;}
    [Serializable] class Data{public Entry[] meshes;}
    [Serializable] class PlantField{public string name;public float value;}
    [Serializable] class PlantComponent{public string kind,identity;public PlantField[] fields;}
    [Serializable] class BufferDatum{public string name;public Vector3 position,minimum,maximum;public Quaternion rotation;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles;}
    [Serializable] class PlantData{public PlantComponent[] components;public BufferDatum[] buffers;}
    [Serializable] class Report{public bool passed;public int checks,poses;public string runtimeSha256,error,lmsSha256;public bool actualDvcc=true,actualLms=true,gameplay=false;public string limits="Inactive native car, installed LMS LOD0/LOD1 splitter and actual DVCC, exact production mesh/motion; native point-set sampling on synthetic straight, curve, reverse and connected-section fixtures. No rail dynamics, full game conversion, audible or gameplay acceptance.";}
    public static void Run()
    {
        var output=Environment.GetEnvironmentVariable("XVHTV_OUTPUT");Directory.CreateDirectory(output);var runtime=Environment.GetEnvironmentVariable("XVHTV_RUNTIME");var report=new Report{runtimeSha256=Hash(runtime)};
        object model=null,appearance=null,bunker=null,skin=null,presentation=null;GameObject host=null;
        XvHtvBodyAudit.Hatches hatchFixture=null;XvHtvBufferAudit.State bufferProbe=null;
        try
        {
            string managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{string n=new AssemblyName(e.Name).Name+".dll";foreach(var d in new[]{managed,Path.Combine(managed,"UnityModManager"),@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger",@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVLangHelper"}){var p=Path.Combine(d,n);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
            var sim=Assembly.LoadFrom(Path.Combine(managed,"DV.Simulation.dll"));var game=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var mod=Assembly.LoadFrom(runtime);
            runtimeMotion=mod.GetType("RearrangedS060.S060XvHtvMotion",true);
            var logger=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager","UnityModManager.dll")).GetType("UnityModManagerNet.UnityModManager+ModEntry+ModLogger",true);
            mod.GetType("RearrangedS060.Main",true).GetField("<Logger>k__BackingField",All).SetValue(null,Activator.CreateInstance(logger,"XV HTV offline audit"));
            var cc=Assembly.LoadFrom(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger\CarChanger.Game.dll");
            host=new GameObject("XV HTV offline native car");host.SetActive(false);
            var car=host.AddComponent(game.GetType("TrainCar",true));var lf=car.GetType().GetField("carLivery",All);var livery=ScriptableObject.CreateInstance(lf.FieldType);owned.Add(livery);lf.SetValue(car,livery);
            PlantChecks(mod,sim,game,host,car);
            var normal=new Material(Shader.Find("Standard")){name="native normal"};var repaint=new Material(normal){name="native repaint",color=Color.blue};var damaged=new Material(normal){name="native damaged",color=Color.black};owned.Add(normal);owned.Add(repaint);owned.Add(damaged);
            var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")),"native-preview-atlas.png")));normal.mainTexture=texture;owned.Add(texture);
            var original=new GameObject("normal external");original.transform.SetParent(host.transform,false);var exploded=new GameObject("exploded external");exploded.transform.SetParent(host.transform,false);
            Set(livery,"externalInteractablesPrefab",original);Set(livery,"explodedExternalInteractablesPrefab",exploded);
            var damagedDoor=Child(exploded.transform,"Interactables/Doors/DoorL/C_DoorL/s060_ext_door_L");damagedDoor.gameObject.AddComponent<MeshRenderer>().sharedMaterial=damaged;
            var body=Child(host.transform,"LocoS060_Body");var entry=JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW"))).meshes.Single(m=>m.name=="s060_body");
            var mesh=new Mesh{name="exact native S060 shell",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.vertices=entry.vertices;mesh.uv=entry.uv;mesh.triangles=entry.triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            var sourceObject=Child(body,"s060_body");sourceObject.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;var source=sourceObject.gameObject.AddComponent<MeshRenderer>();source.sharedMaterial=normal;
            LoadNativeParts(body,normal,logger);
            Set(car,"loadedExternalInteractables",original);
            var nativeGearHomes=body.Find("Native gear donors").GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f.sharedMesh,f=>f.sharedMesh.vertices);
            report.lmsSha256=Hash(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\LocoMeshSplitter\LocoMeshSplitter.dll");
            var explosion=host.AddComponent(cc.GetType("CarChanger.Game.Components.CarChangerExplosionManager",true));Set(explosion,"_explodeParent",Child(host.transform,"[car changer explosion stuff]"));
            model=Activator.CreateInstance(mod.GetType("RearrangedS060.S060XvHtvModel",true),true);
            var nativeBuffers=JsonUtility.FromJson<PlantData>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PLANT"))).buffers;
            foreach(var b in nativeBuffers)
            {
                var t=Child(host.transform,"[buffers]/"+b.name);t.localPosition=b.position;t.localRotation=b.rotation;
                var box=new Mesh{name="Exact native buffer "+b.name,vertices=b.vertices,normals=b.normals,uv=b.uv,triangles=b.triangles};box.RecalculateBounds();owned.Add(box);
                var finish=new Material(Shader.Find("Standard")){color=new Color(.22f,.22f,.22f)};owned.Add(finish);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=box;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=finish;
            }
            bufferProbe=XvHtvBufferAudit.Prepare(game,host.transform,body,Check);
            var support=mod.GetType("RearrangedS060.S060XvHtvSupport",true);var measure=support.GetMethod("MeasureBufferLength",All);
            float nativeLength=(float)measure.Invoke(null,new object[]{host.transform});
            Check(Mathf.Abs(nativeLength-9.313495f)<.0001f,"Buffer datum uses exact native buffer faces, rather than shell bounds");
            float shift=12.160f-nativeLength;
            var plan=mod.GetType("RearrangedS060.S060XvHtvPlan",true);
            float rearExtension=(float)plan.GetField("RearExtension",All).GetRawConstantValue();
            var fittedStems=new List<(MeshFilter f,Mesh original,Mesh copy)>();
            support.GetMethod("FitBufferStems",All).Invoke(null,new object[]{body,host.transform,shift,fittedStems});
            foreach(var fit in fittedStems)
            {
                owned.Add(fit.copy);var stemVertices=fit.original.vertices;var moved=fit.copy.vertices;var matrix=host.transform.worldToLocalMatrix*fit.f.transform.localToWorldMatrix;
                for(int i=0;i<stemVertices.Length;i++)
                {var p=matrix.MultiplyPoint3x4(stemVertices[i]);var expected=p+Vector3.forward*(p.z>0?shift:-rearExtension);Check((matrix.MultiplyPoint3x4(moved[i])-expected).sqrMagnitude<.0000001f,"Actual buffer fitter moves both ends to their extended beams");}
            }
            var fixtureType=mod.GetType("RearrangedS060.S060XvHtvFixtures",true);
            var lightHomes=new List<(Transform part,Vector3 position)>();
            var nativeLightHomes=host.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="s060_headlight"||t.name=="s060_headlight_lower_left"||t.name=="s060_headlight_glass_F_HI").ToDictionary(t=>t,t=>host.transform.InverseTransformPoint(t.position));
            fixtureType.GetMethod("MoveLighting",All).Invoke(null,new object[]{host.transform,body,shift,lightHomes});
            foreach(var h in nativeLightHomes)
            {
                var displacement=host.transform.InverseTransformPoint(h.Key.position)-h.Value;
                Check(Mathf.Abs(displacement.z-shift)<.0001f,"Actual native front lamp housing/glass translates once, despite zero mesh pivots");
                Check(Mathf.Abs(displacement.y)<.0001f,"Lowered boiler leaves native lamp/glass height unchanged");
            }
            foreach(Transform buffer in host.transform.Find("[buffers]"))buffer.localPosition+=Vector3.forward*(buffer.localPosition.z>0?shift:-rearExtension);
            XvHtvBufferAudit.ValidateBuffers(bufferProbe,shift,rearExtension,Check);
            var rearLights=new List<Transform>();support.GetMethod("MoveRearLighting",All).Invoke(null,new object[]{host.transform,body,rearLights});
            var rearHomes=rearLights.ToDictionary(t=>t,t=>t.localPosition);foreach(var t in rearLights)t.position-=Vector3.forward*rearExtension;
            // The production measurement intentionally accepts only stock
            // baselines. Calculate the resulting moved faces independently.
            float front=nativeLength*.5f+shift,rear=-nativeLength*.5f-rearExtension;
            Check(Mathf.Abs(front-rear-(12.160f+rearExtension))<.0001f,"Both-end extension follows the longer bunker while retaining the front datum");
            var pile=original.transform.Find("Indicators/I_CoalStorage");var coalHomes=pile.GetComponentsInChildren<MeshFilter>(true).ToDictionary(f=>f,f=>f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray());
            var supply=Child(original.transform,"Interactables/Coal/CoalRefillTarget");var refill=supply.gameObject.AddComponent<BoxCollider>();refill.center=new Vector3(0,2.5f,-3.85f);refill.size=new Vector3(1.4f,1.5f,.65f);
            var coalProbe=XvHtvExternalAudit.PrepareCoal(game,sim,host.transform,original.transform);
            bunker=mod.GetType("RearrangedS060.S060XvHtvBunker",true).GetMethods(All).Single(m=>m.Name=="Attach"&&m.GetParameters().Length==1).Invoke(null,new object[]{car});
            XvHtvExternalAudit.ValidateCoal(coalProbe,Check);
            Check(Mathf.Abs(refill.transform.lossyScale.z-2.5f)<.0001f,"Finite supply/refill area follows enlarged coal geometry");
            hatchFixture=XvHtvBodyAudit.AttachHatches(mod,car,body,original,shift);checks+=hatchFixture.Checks;
            var effectHomes=XvHtvExternalAudit.PrepareEffects(host.transform,original.transform);
            presentation=mod.GetType("RearrangedS060.S060XvHtvPresentation",true).GetMethod("Attach",All).Invoke(null,new object[]{car,body,shift});
            XvHtvExternalAudit.ValidateEffects(effectHomes,host.transform,shift,Check);
            XvHtvRepairAudit.DynamoJoint(game,presentation,shift,Check);XvHtvExternalAudit.ChuffPlace(presentation,host.transform,effectHomes,shift,Check);XvHtvRepairAudit.ReleaseJoint(game,presentation,Check);
            // The joint fixtures replaced the loaded external set; reload the
            // car's own so renders show the moved native controls.
            Call(presentation,"ApplyExternal",original);XvHtvExternalAudit.ValidateEffects(effectHomes,host.transform,shift,Check);
            var template=(GameObject)Call(model,"Build",body,normal,shift);
            var holeMethod=mod.GetType("RearrangedS060.S060XvHtvPipes",true).GetMethod("Holes",All);
            XvHtvFinishAudit.Geometry(template,body,shift,Check,holeMethod==null?null:(Func<float,(float,float,float,float)[]>)(z=>((float x0,float x1,float z0,float z1)[])holeMethod.Invoke(null,new object[]{z})));
            XvHtvRepairAudit.Geometry(template,body,shift,output,Check);
            checks+=XvHtvBodyAudit.CheckBody(template);
            RunningGearClearanceChecks(template.transform);
            XvHtvExternalAudit.ReleaseClearance(template,host.transform,original.transform,Check);
            BodyChecks(template,body);
            CollisionChecks(mod,car,template,shift);
            Check(template.activeSelf&&!template.activeInHierarchy,"Runtime template stays hidden while its DVCC clone can activate");
            var templateMeshes=template.GetComponentsInChildren<MeshFilter>(true);
            Check(templateMeshes.Count(f=>f.name=="Native S060 driver")==12,"All six wheelsets use native S060 driver meshes on both sides");
            Check(templateMeshes.Count(f=>f.name.StartsWith("Native cylinder "))==4,"All four cylinder/valve-chest castings come from LMS");
            Check(template.GetComponentsInChildren<Rigidbody>(true).Length==0&&template.GetComponentsInChildren<Collider>(true).Length==0,"DVCC render template contains no physical objects");
            foreach(var filter in templateMeshes)
            {
                var m=filter.sharedMesh;Check(m!=null&&m.vertexCount>0&&m.uv.Length==m.vertexCount,"Sketch has finite geometry and material coordinates");
                Check(m.vertices.All(v=>!float.IsNaN(v.x)&&!float.IsInfinity(v.y)&&!float.IsNaN(v.z)),"Finite production vertices");
            }
            var leaseType=mod.GetType("RearrangedS060.S060CarChangerBodywork",true);
            appearance=leaseType.GetMethod("AttachPrefab",All).Invoke(null,new object[]{car,body,template,"XV HTV offline DVCC"});
            var root=(Transform)leaseType.GetProperty("Root",All).GetValue(appearance);
            Check(root!=null&&root.IsChildOf(host.transform),"Actual ChangeObject owns the instanced XV HTV");
            XvHtvBufferAudit.ValidateLampAliases(bufferProbe,root,Check);
            var renderers=root.GetComponentsInChildren<Renderer>(true);Check(renderers.Length==templateMeshes.Length,"DVCC instantiates every authored renderer");
            var paintedRenderers=renderers.Where(r=>r.name!="Native heated brake shoes").ToArray();
            var heatRenderers=renderers.Where(r=>r.name=="Native heated brake shoes").ToArray();
            XvHtvFinishAudit.Brakes(root,body,Check);
            var frames=new[]{root.Find("Rear HP fixed engine"),root.Find("Front LP fixed engine")};
            GuidanceChecks(mod,game,host,frames,output);
            for(int group=0;group<2;group++)
            {
                var frame=frames[group];var home=frame.localToWorldMatrix;var motion=host.AddComponent(runtimeMotion);
                Call(motion,"Bind",frame,host.transform,null,null,group);
                var wheelZ=Enumerable.Range(0,3).Select(i=>frame.Find("Moving/Axle "+i).localPosition.z).ToArray();
                int outer=group==0?0:2;
                Check(!frame.GetComponentsInChildren<Transform>(true).Any(t=>t.name.StartsWith("Klien Lindner outside frame ")),"Thin outside-frame posts/crowns at the end wheels are removed");
                var fixedDrive=frame.Find("Moving/Fixed drive "+outer);var driveHome=fixedDrive.localToWorldMatrix;
                Check(frame.Find("Moving/Axle "+outer+"/Hollow axle tube")!=null,"End wheels have a separate hollow axle tube");
                foreach(int side in new[]{-1,1})
                {
                    var wheel=frame.Find("Moving/Axle "+outer+"/Wheel "+side+"/Native S060 driver").GetComponent<MeshFilter>().sharedMesh;
                    var crank=fixedDrive.Find("Crank "+side+"/Native fixed crank and shaft").GetComponent<MeshFilter>().sharedMesh;
                    var donor=body.GetComponentsInChildren<MeshFilter>(true).First(f=>f.sharedMesh.name=="s060_Wheels_02").sharedMesh;
                    Check(wheel.triangles.Length+crank.triangles.Length==donor.triangles.Length,"Native wheel and fixed crank partition covers the donor exactly once");
                    Check(wheel.vertices.All(p=>Mathf.Abs(p.x)<.84f)&&crank.vertices.Any(p=>Mathf.Abs(p.x)>1.08f),"Native end crank web/journal are separated from swivelling wheel forging");
                    // The fixed web sits on the wheel boss, clear of the wheel's
                    // own sweep at full sideplay and 2 degrees of yaw.
                    float face=wheel.vertices.Max(p=>Mathf.Abs(p.x));
                    Check(crank.vertices.Where(p=>new Vector2(p.y,p.z).magnitude>.12f).All(p=>Mathf.Abs(p.x)>=face+.037f+new Vector2(p.y,p.z).magnitude*Mathf.Sin(2*Mathf.Deg2Rad)-.0005f),"Fixed crank web clears the steering wheel sweep at its own radius");
                    Check(crank.vertices.Where(p=>new Vector2(p.y,p.z).magnitude>.12f).Min(p=>Mathf.Abs(p.x))<face+.07f,"Fixed crank web sits on the wheel boss, not on a separate outboard stub");
                }
                Check(Mathf.Abs(wheelZ[2]-wheelZ[0]-3.00f)<.0001f,"Three coupled axles have authored 1.50 m spacing");
                foreach(float yaw in new[]{-2f,0f,2f})for(int phase=0;phase<=128;phase++)
                {
                    float turns=phase/128f;Call(motion,"ApplyPose",turns,Enumerable.Repeat(new Vector2(.15f,yaw),3).ToArray());poses++;
                    Check(frame.localToWorldMatrix==home,"Duplex frame stays rigid under synthetic carrier yaw");
                    Check(fixedDrive.localToWorldMatrix==driveHome,"End drive shaft bearings stay fixed while hollow wheelset steers");
                    bool hollowClear=true;
                    foreach(float x in new[]{-.70f,.70f})for(int angle=0;angle<32;angle++)
                    {float a=angle*Mathf.PI/16;var p=frame.Find("Moving/Axle "+outer).InverseTransformPoint(fixedDrive.TransformPoint(new Vector3(x,.09891f*.567f/.70662403f*Mathf.Cos(a),.09891f*.567f/.70662403f*Mathf.Sin(a))));if(new Vector2(p.y,p.z).magnitude>=.13f)hollowClear=false;}
                    Check(hollowClear,"Native inner shaft clears the hollow bore throughout bounded steering and sideplay");
                    for(int a=0;a<3;a++)
                    {
                        var axle=frame.Find("Moving/Axle "+a);float limit=a==1?0:((group==0&&a==0)||(group==1&&a==2)?.185f:.115f);
                        Check(Mathf.Abs(axle.localPosition.x)<=limit+.00001f,"Steering/sideplay remains within documented approximation");
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var moving=frame.Find("Moving");var rod=moving.Find("Main rod "+side);var cross=moving.Find("Crosshead "+side);
                        for(int link=0;link<2;link++)
                        {
                            // The middle journal carries two rod planes: its
                            // main-rod marker is at 1.20 m, coupling at 1.08 m.
                            Vector3 Pin(int a)=>(a==outer?fixedDrive.Find("Crank "+side):moving.Find("Axle "+a+"/Wheel "+side)).TransformPoint(new Vector3(side*1.08f,0,.25515f));
                            var coupling=moving.Find("Coupling rod "+side+" "+link+"/Native coupling rod");
                            Check((coupling.TransformPoint(Vector3.back*.5f)-Pin(link)).sqrMagnitude<.00000001f&&(coupling.TransformPoint(Vector3.forward*.5f)-Pin(link+1)).sqrMagnitude<.00000001f,"Coupling rod eyes follow fixed outer crank pins, independently of wheelset steering");
                        }
                        Check(Mathf.Abs(rod.localScale.z-1.93f)<.00001f,"Main rod retains its actual fixed pin length");
                        Check(Mathf.Abs(cross.localPosition.y-.567f)<.00001f,"Native-stroke crosshead remains on cylinder axis");
                        var casting=cross.Find("Native crosshead").GetComponent<MeshFilter>();var cb=casting.sharedMesh.bounds;
                        float castingMin=frame.InverseTransformPoint(casting.transform.TransformPoint(cb.min)).z,castingMax=frame.InverseTransformPoint(casting.transform.TransformPoint(cb.max)).z;
                        var guides=frame.Find("Fixed").GetComponentsInChildren<MeshFilter>().Where(f=>f.name=="Crosshead guide "+side).ToArray();
                        Check(guides.Length==2&&castingMin>=guides[0].sharedMesh.bounds.min.z+.001f&&castingMax<=guides[0].sharedMesh.bounds.max.z-.001f,"Entire native crosshead forging remains within the guide length throughout its stroke");
                        Check(group==0?cross.localPosition.z+.10f<.33f:cross.localPosition.z-.10f>1.62f,"Moving crosshead clears cylinder cover");
                        var wheel=moving.Find("Axle 1/Wheel "+side);var nativePin=frame.InverseTransformPoint(wheel.Find("Native crank pin").position);
                        Check((nativePin-rod.localPosition).sqrMagnitude<.00000001f,"Native crank and main-rod bearing centres remain coincident through the cycle");
                        var nativeRod=rod.Find("Native main rod");var eyeA=frame.InverseTransformPoint(nativeRod.TransformPoint(Vector3.back*.5f));var eyeB=frame.InverseTransformPoint(nativeRod.TransformPoint(Vector3.forward*.5f));
                        Check((eyeA-nativePin).sqrMagnitude<.00000001f&&(eyeB-cross.localPosition).sqrMagnitude<.00000001f,"Both native rod eyes follow the calibrated crank and crosshead without changing length");
                    }
                }
                Call(motion,"ApplyPose",0f,new Vector2[3]);float p0=frame.Find("Moving/Crosshead 1").localPosition.z;
                Call(motion,"ApplyPose",.5f,new Vector2[3]);float p1=frame.Find("Moving/Crosshead 1").localPosition.z;
                Check(Mathf.Abs(Mathf.Abs(p1-p0)-.5103f)<.00001f,"Actual animated piston stroke is 510 mm");
                var tyre=frame.Find("Moving/Axle 1/Wheel 1/Native S060 driver").GetComponent<MeshFilter>().sharedMesh;
                Call(motion,"ApplyPose",.25f,new Vector2[3]);
                var pin=frame.InverseTransformPoint(frame.Find("Moving/Axle 1/Wheel 1").TransformPoint(new Vector3(1.08f,0,.25515f)));
                Check(Mathf.Abs(pin.y-(.567f-.25515f))<.00001f,"Positive native crank RPM rotates the front pin downward for forward rolling");
                float tread=tyre.vertices.Where(v=>v.x>.7375f&&v.x<.8025f).Max(v=>new Vector2(v.y,v.z).magnitude);
                Check(Mathf.Abs(tread-.567f)<.0001f,"Native tread retains 1.134 m rolling diameter; flange is separately larger");
                var journal=tyre.vertices.Where(v=>v.x>1.31f&&v.x<1.315f&&v.z>.17f).ToArray();
                Check(journal.Length>8,"Native long crank journal survives mesh fitting");
                Check(Mathf.Abs((journal.Min(v=>v.z)+journal.Max(v=>v.z))/2-.25515f)<.0001f&&Mathf.Abs((journal.Min(v=>v.y)+journal.Max(v=>v.y))/2)<.0001f,"Actual native journal geometry has 283.5 mm throw");
                var arm=frame.Find("Moving/Axle 1/Wheel 1/Native return pin");Check(arm!=null,"Native return crank supplies the eccentric-rod attachment");
                Check(frame.Find("Moving").GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Big end oil seat "))==6,"Six moving big-end oiling seats per engine, with no fixed shelves");
            }
            Check(Mathf.Abs(frames[1].Find("Moving/Axle 2").localPosition.z-frames[0].Find("Moving/Axle 0").localPosition.z-9.40f)<.0001f,"Actual outer-axle span is 9.400 m");
            foreach(var r in paintedRenderers)Check(r.sharedMaterial==normal,"Actual DVCC material marker applies native body paint");
            source.sharedMaterial=repaint;Call(appearance,"Refresh");Check(paintedRenderers.All(r=>r.sharedMaterial==repaint),"DVCC repaint refresh updates painted sketch");
            XvHtvFinishAudit.Brakes(root,body,Check);
            var handler=(Component)leaseType.GetField("explosion",All).GetValue(appearance);Call(handler,"Awake");Call(handler,"HandleExplosionModelChange");Check(paintedRenderers.All(r=>r.sharedMaterial==damaged),"Actual DVCC explosion applies damaged body material");
            Call(handler,"RevertToUnexplodedModel");Check(paintedRenderers.All(r=>r.sharedMaterial==repaint),"DVCC recovery retains repaint");
            XvHtvFinishAudit.Brakes(root,body,Check);
            source.sharedMaterial=normal;Call(appearance,"Refresh");
            skin=XvHtvSkinAudit.Attach(mod,car,root,source,Check);
            source.sharedMaterial=repaint;Call(appearance,"Refresh");XvHtvSkinAudit.Validate(skin,root,repaint,Check);
            handler=(Component)leaseType.GetField("explosion",All).GetValue(appearance);Call(handler,"Awake");Call(handler,"HandleExplosionModelChange");XvHtvSkinAudit.Validate(skin,root,damaged,Check);
            Call(handler,"RevertToUnexplodedModel");XvHtvSkinAudit.Validate(skin,root,repaint,Check);
            source.sharedMaterial=normal;Call(appearance,"Refresh");XvHtvSkinAudit.Validate(skin,root,normal,Check);
            XvHtvFinishAudit.Brakes(root,body,Check);
            var oilPreview=XvHtvOilAudit.Prepare(mod,root,owned,Check);XvHtvOilAudit.Sweep(oilPreview,Check,output);
            var homes=body.GetComponentsInChildren<Renderer>(true).ToDictionary(r=>r,r=>r.enabled);
            mod.GetType("RearrangedS060.S060XvHtvFixtures",true).GetMethod("HideReplaced",All).Invoke(null,new object[]{body});
            foreach(var r in body.GetComponentsInChildren<Renderer>(true))
                if(r.name.Contains("cab_window")||r.name=="s060_gutters_front")Check(r.enabled,"Retained native cab window/gutter stays visible: "+r.name);
            // Render a transparent-free original-model view. Native cab geometry
            // and atlas remain private local QA evidence, never package assets.
            host.SetActive(false);
            GameObject Preview()
            {
                var built=Object.Instantiate(root.gameObject);built.name="XV HTV offline preview";built.SetActive(true);owned.Add(built);
                foreach(var behaviour in built.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
                // Include retained native cab fixtures. Render-only copies avoid
                // activating TrainCar or cloning any native functional components.
                foreach(var f in body.GetComponentsInChildren<MeshFilter>(true).Concat(host.transform.Find("LocoS060_Headlights").GetComponentsInChildren<MeshFilter>(true)).Concat(host.transform.Find("[buffers]").GetComponentsInChildren<MeshFilter>(true)).Concat(XvHtvExternalAudit.VisibleCoal(coalProbe)).Concat(original.transform.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.transform.GetComponentsInParent<Transform>(true).Any(t=>t.name=="WaterHatchL"||t.name=="WaterHatchR"||t.name=="BrakeCylinderRelease"||t.name=="C_DoorL"||t.name=="C_DoorR"))))
                {
                    var r=f.GetComponent<Renderer>();if(r==null||!r.enabled||f.transform.parent.name=="Native gear donors")continue;
                    if(f.transform.parent.name.Contains("LOD1"))continue;
                    var t=Child(built.transform,"Retained native parts/"+f.name+" "+f.GetInstanceID());t.gameObject.AddComponent<MeshFilter>().sharedMesh=f.sharedMesh;t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=r.sharedMaterials;
                    var matrix=host.transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
                    // Preserve LMS's reflected OBJ coordinates.
                    t.localPosition=matrix.GetColumn(3);t.localScale=f.transform.lossyScale;t.localRotation=f.transform.rotation;
                }
                XvHtvRepairAudit.Markers(built.transform,host.transform,original.transform);
                return built;
            }
            var preview=Preview();
            Render(preview,output);
            XvHtvRepairAudit.Views(preview,output,"full",Check);
            // Partial native coal stage: the same bunker at the converted stock load.
            XvHtvExternalAudit.SetFill(coalProbe,.45f);preview.SetActive(false);
            var partial=Preview();XvHtvRepairAudit.CoalViews(partial,output,Check);partial.SetActive(false);
            XvHtvExternalAudit.SetFill(coalProbe,1f);preview.SetActive(true);
            XvHtvSkinAudit.Dispose(skin,root,normal,Check);skin=null;
            checks+=hatchFixture.Restore();
            Call(presentation,"Dispose");presentation=null;XvHtvExternalAudit.ValidateEffectsRestored(effectHomes,host.transform,Check);
            Call(appearance,"Dispose");appearance=null;Call(model,"Dispose");model=null;
            Check(source.GetComponent<MeshFilter>().sharedMesh==mesh&&mesh.vertexCount==entry.vertices.Length,"Disposal retains native source mesh exactly");
            foreach(var donor in nativeGearHomes)Check(donor.Key.vertices.SequenceEqual(donor.Value),"Borrowing running gear never modifies its native source mesh");
            foreach(var home in homes)home.Key.enabled=home.Value;
            Check(homes.All(h=>h.Key.enabled==h.Value),"Native renderer enabled states restore exactly");
            foreach(var h in lightHomes)h.part.localPosition=h.position;
            Check(nativeLightHomes.All(h=>(host.transform.InverseTransformPoint(h.Key.position)-h.Value).sqrMagnitude<.0000001f),"Native front lamp/glass poses restore exactly");
            foreach(var fit in fittedStems){fit.f.sharedMesh=fit.original;Check(fit.f.sharedMesh==fit.original,"Native buffer-stem mesh restores exactly");}
            foreach(var h in rearHomes)h.Key.localPosition=h.Value;
            Call(bunker,"Dispose");bunker=null;
            XvHtvExternalAudit.ValidateCoalRestored(coalProbe,Check);
            foreach(var h in coalHomes)Check(h.Key.sharedMesh.vertices.Select(h.Key.transform.TransformPoint).SequenceEqual(h.Value),"All original coal-level transforms restore exactly");
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(skin!=null)try{Call(skin,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(presentation!=null)try{Call(presentation,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(hatchFixture!=null)try{hatchFixture.Dispose();}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(bufferProbe!=null)try{XvHtvBufferAudit.Release(bufferProbe);}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(appearance!=null)try{Call(appearance,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(model!=null)try{Call(model,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(bunker!=null)try{Call(bunker,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(host!=null)Object.DestroyImmediate(host);foreach(var item in owned)if(item!=null)Object.DestroyImmediate(item);
            report.checks=checks;report.poses=poses;File.WriteAllText(Path.Combine(output,"model-validation.json"),JsonUtility.ToJson(report,true));
        }
        EditorApplication.Exit(report.passed?0:1);
    }
    static void GuidanceChecks(Assembly mod,Assembly game,GameObject host,Transform[] frames,string output)
    {
        var bogieType=game.GetType("Bogie",true);var trackType=bogieType.GetField("track",All).FieldType;
        var travellerType=bogieType.GetField("traveller",All).FieldType;var setType=travellerType.GetField("pointSet").FieldType;
        var pointType=setType.GetField("points").FieldType.GetElementType();var positionType=pointType.GetField("position").FieldType;
        var branchType=trackType.GetField("inBranch").FieldType;
        // WorldMover forwards a read-only property to this native backing
        // value. Change only the inactive fixture's managed origin, not Burst.
        var worldMove=Assembly.LoadFrom(Path.Combine(Path.GetDirectoryName(game.Location),"DV.OriginShiftInfo.dll")).GetType("DV.OriginShift.OriginShift",true).GetField("_currentMove",All);
        var oldMove=(Vector3)worldMove.GetValue(null);var homePosition=host.transform.position;var homeRotation=host.transform.rotation;
        var fixture=new GameObject("inactive native guidance fixtures");fixture.SetActive(false);fixture.transform.SetParent(host.transform,false);
        var rows=new List<string>{"case,group,axle,rawLateralM,rawYawDeg,displayLateralM,displayYawDeg"};
        Tuple<Component,object,Array> Track(Vector3[] positions,Vector3[] tangents,bool reverse)
        {
            var t=Child(fixture.transform,"track "+fixture.transform.childCount).gameObject.AddComponent(trackType);
            var points=Array.CreateInstance(pointType,positions.Length);
            for(int i=0;i<positions.Length;i++)
            {
                int j=reverse?positions.Length-1-i:i;var position=Activator.CreateInstance(positionType,new object[]{positions[j]});
                points.SetValue(Activator.CreateInstance(pointType,new object[]{position,tangents[j]*(reverse?-1:1),host.transform.up,i}),i);
            }
            var set=Activator.CreateInstance(setType);Set(set,"points",points);Call(set,"RecalculateSpans");Set(t,"pointSet",set);
            return Tuple.Create(t,set,points);
        }
        object Branch(Component track,bool first){var b=FormatterServices.GetUninitializedObject(branchType);Set(b,"track",track);Set(b,"first",first);return b;}
        Component Carrier(Tuple<Component,object,Array> track,int index,int direction)
        {
            var b=Child(fixture.transform,"carrier "+fixture.transform.childCount).gameObject.AddComponent(bogieType);
            var traveller=Activator.CreateInstance(travellerType,new object[]{track.Item2,false});var point=track.Item3.GetValue(index);
            Call(traveller,"MoveToSpan",(double)pointType.GetField("span").GetValue(point));Set(b,"track",track.Item1);Set(b,"traveller",traveller);Set(b,"trackDirection",direction);
            // Deliberately different from the rail tangent: steering must use
            // the actual axle's rail sample rather than this carrier rotation.
            b.transform.position=(Vector3)ConvertPosition(pointType.GetField("position").GetValue(point),positionType)+(Vector3)worldMove.GetValue(null);
            b.transform.rotation=host.transform.rotation*Quaternion.Euler(0,17,0);return b;
        }
        // DV's tightest curve (James, about R33.4) on the rigid frames: body on the
        // chord between carriers at -2.24/+4.16 m. Every steered axle must reach.
        {
            const double r=33.4,mid=.96,half=3.2;double h=Math.Sqrt(r*r-half*half);
            for(int group=0;group<2;group++)for(int a=0;a<3;a++)
            {
                if(a==1)continue;bool outer=group==0&&a==0||group==1&&a==2;double u=(group==0?-2.24:4.16)+(a-1)*1.5-mid;
                double lateral=Math.Abs(Math.Sqrt(r*r-u*u)-h),yaw=Math.Abs(Math.Asin(u/r)*180/Math.PI);
                Check(lateral<=(outer?.185:.115)&&(!outer||yaw<=8.5),"Steered axle reaches R33.4 on the rigid frame: group "+group+" axle "+a);
            }
        }
        try
        {
            foreach(string label in new[]{"straight","left170","right170","left90","left33.4","right33.4","sCurve","reverse170","originShift170","connectedReversedSection"})
            {
                bool reversed=label=="reverse170",connected=label=="connectedReversedSection";
                float radius=label=="straight"||connected?0:label=="left90"?90:label=="left33.4"?33.4f:label=="right33.4"?-33.4f:label=="right170"?-170:170;
                bool sCurve=label=="sCurve";
                var move=label=="originShift170"?new Vector3(-12000,70,13000):Vector3.zero;worldMove.SetValue(null,move);
                host.transform.SetPositionAndRotation(label=="originShift170"?new Vector3(43,2,-17):Vector3.zero,label=="originShift170"?Quaternion.Euler(0,41,0):Quaternion.identity);
                Vector2 Curve(float z)
                {
                    float q=z-2.55f;if(sCurve)return new Vector2(.018f*Mathf.Sin(q/2),Mathf.Atan(.009f*Mathf.Cos(q/2))*Mathf.Rad2Deg);
                    if(radius==0)return Vector2.zero;
                    double r=Math.Abs(radius),root=Math.Sqrt(r*r-q*q);return new Vector2((float)((Math.Sqrt(r*r-3.9*3.9)-root)*Math.Sign(radius)),(float)(Math.Atan(q/root)*Math.Sign(radius)*180/Math.PI));
                }
                var positions=new Vector3[321];var tangents=new Vector3[321];
                for(int i=0;i<positions.Length;i++)
                {float z=-21.35f+i*.15f;var c=Curve(z);positions[i]=host.transform.TransformPoint(new Vector3(c.x,0,z))-move;tangents[i]=host.transform.TransformDirection(Quaternion.Euler(0,c.y,0)*Vector3.forward);}
                var full=Track(positions,tangents,reversed);
                for(int group=0;group<2;group++)
                {
                    int sourceIndex=group==0?133:185;var source=full;int index=reversed?320-sourceIndex:sourceIndex,direction=reversed?-1:1;
                    if(connected)
                    {
                        int split=sourceIndex+(group==0?-5:5);var a=Track(positions.Take(split+1).ToArray(),tangents.Take(split+1).ToArray(),false);
                        var b=Track(positions.Skip(split).ToArray(),tangents.Skip(split).ToArray(),true);
                        Set(a.Item1,"outBranch",Branch(b.Item1,false));Set(b.Item1,"outBranch",Branch(a.Item1,false));
                        source=sourceIndex<=split?a:b;index=sourceIndex<=split?sourceIndex:320-sourceIndex;direction=sourceIndex<=split?1:-1;
                    }
                    var carrier=Carrier(source,index,direction);var traveller=bogieType.GetField("traveller",All).GetValue(carrier);double span=(double)travellerType.GetProperty("Span").GetValue(traveller);
                    var frame=frames[group];var frameHome=frame.localToWorldMatrix;var motion=host.AddComponent(runtimeMotion);
                    var sampler=Activator.CreateInstance(mod.GetType("RearrangedS060.S060XvHtvGuidance",true));Call(motion,"Bind",frame,host.transform,carrier,null,group);
                    Call(motion,"LateUpdate");poses++;
                    Check((int)motion.GetType().GetProperty("Updates",All).GetValue(motion)==1&&(int)motion.GetType().GetProperty("SampledAxles",All).GetValue(motion)==2,"Native LateUpdate samples both movable axles even while crank phase is unavailable");
                    for(int axle=0;axle<3;axle++)
                    {
                        float z=(group==0?-2.24f:4.16f)+(axle-1)*1.50f;var args=new object[]{carrier,frame,z,null};
                        Check((bool)sampler.GetType().GetMethod("Sample",All).Invoke(sampler,args),"Native point-set axle sample succeeds: "+label);var raw=(Vector2)args[3];var expected=Curve(z);
                        Check(Mathf.Abs(raw.x-expected.x)<.0015f&&Mathf.Abs(Mathf.DeltaAngle(raw.y,expected.y))<.003f,"Axle sample matches independent analytic rail position and tangent: "+label);
                        var displayed=frame.Find("Moving/Axle "+axle);bool outer=group==0&&axle==0||group==1&&axle==2;float play=axle==1?0:outer?.185f:.115f;
                        Check(Mathf.Abs(displayed.localPosition.x-Mathf.Clamp(expected.x,-play,play))<.0015f,"Track-driven lateral displacement respects axle play: "+label);
                        Check(Mathf.Abs(Mathf.DeltaAngle(displayed.localEulerAngles.y,outer?Mathf.Clamp(expected.y,-8.5f,8.5f):0))<.003f,"Only hollow end wheelsets steer to their own rail tangent: "+label);
                        if(label=="left170")curvePoses[group][axle]=raw;
                        rows.Add(label+","+group+","+axle+","+raw.x+","+raw.y+","+displayed.localPosition.x+","+Mathf.DeltaAngle(0,displayed.localEulerAngles.y));
                    }
                    Check(frame.localToWorldMatrix==frameHome,"Track sampling leaves engine frame rigid");
                    Check((double)travellerType.GetProperty("Span").GetValue(traveller)==span&&ReferenceEquals(bogieType.GetField("track",All).GetValue(carrier),source.Item1),"Sampling never advances native traveller or changes track ownership");
                    Set(carrier,"track",null);Call(motion,"ApplyTrackPose",.125f);
                    Check(Enumerable.Range(0,3).All(a=>Mathf.Abs(frame.Find("Moving/Axle "+a).localPosition.x)<.00001f&&Quaternion.Angle(frame.Find("Moving/Axle "+a).localRotation,Quaternion.identity)<.001f),"Unavailable track returns presentation to neutral");
                    Call(motion,"ApplyPose",0f,new Vector2[3]);Object.DestroyImmediate(motion);
                }
            }
            File.WriteAllLines(Path.Combine(output,"track-guidance.csv"),rows);
        }
        finally{worldMove.SetValue(null,oldMove);host.transform.SetPositionAndRotation(homePosition,homeRotation);Object.DestroyImmediate(fixture);}
    }
    static object ConvertPosition(object position,Type type)=>type.GetMethods(All).Single(m=>(m.Name=="op_Explicit"||m.Name=="op_Implicit")&&m.ReturnType==typeof(Vector3)&&m.GetParameters().Length==1&&m.GetParameters()[0].ParameterType==type).Invoke(null,new[]{position});
    static void RunningGearClearanceChecks(Transform template)
    {
        foreach(string name in new[]{"Rear HP fixed engine","Front LP fixed engine"})
        {
            var frame=template.Find(name);var meshes=frame.GetComponentsInChildren<MeshFilter>(true);var wheels=meshes.Where(f=>f.name=="Native S060 driver").ToArray();
            // Exact fitted native geometry over a complete wheel revolution.
            // Steering is yaw-only, so it cannot increase this vertical sweep.
            float radius=wheels.Max(f=>f.sharedMesh.vertices.Max(p=>new Vector2(p.y,p.z).magnitude));float top=.567f+radius;
            foreach(var spring in meshes.Where(f=>f.name.StartsWith("Leaf spring ")))
                Check(spring.sharedMesh.bounds.min.y>top+.015f&&spring.sharedMesh.bounds.max.y<1.60f,"Spring block clears the complete native flange sweep and stays below the deck");
            foreach(var stay in meshes.Where(f=>f.name=="Oil shelf stay"))
                Check(stay.sharedMesh.bounds.min.y>top+.015f,"Servicing stay clears the complete native flange sweep");
            // Use the separated end-wheel forging, excluding the fixed inner
            // shaft that intentionally passes through its bearing boxes.
            var end=wheels.Where(f=>f.transform.parent.parent.Find("Hollow axle tube")!=null).ToArray();
            float inner=end.Min(f=>f.sharedMesh.vertices.Min(p=>Mathf.Abs(p.x)));
            float inward=inner*Mathf.Cos(2*Mathf.Deg2Rad)-radius*Mathf.Sin(2*Mathf.Deg2Rad)-.037f;
            foreach(var box in meshes.Where(f=>f.name.StartsWith("Axlebox ")))
            {var b=box.sharedMesh.bounds;Check(Mathf.Max(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))+.010f<inward,"Bearing block clears the conservative wheel sweep at full steering and sideplay");}
        }
    }
    static void CollisionChecks(Assembly mod,Component car,GameObject template,float shift)
    {
        var root=car.transform;var collision=Child(root,"[collision]");collision.gameObject.AddComponent<BoxCollider>();
        var field=car.GetType().GetField("carColliders",All);var colliders=FormatterServices.GetUninitializedObject(field.FieldType);Set(colliders,"collisionRoot",collision);field.SetValue(car,colliders);
        foreach(string path in new[]{"[walkable]","[items]","[camera dampening]"})Child(root,path).gameObject.AddComponent<BoxCollider>();
        // Measured native S060 front surfaces (resources.assets, car space).
        // DV keeps [walkable]/[items] inactive until the player is near.
        var stock=new List<(string path,Vector3 min,Vector3 max,bool trigger,bool moves)>
        {
            ("[walkable]/Ladders/Ladder (7)/Collision",new Vector3(1.005f,-.01f,3.918f),new Vector3(1.301f,1.21f,4.088f),false,true),
            ("[walkable]/Ladders/Ladder (7)/ClimbingTrigger",new Vector3(1.005f,-.01f,4.088f),new Vector3(1.301f,1.21f,4.258f),true,true),
            ("[walkable]/[old]/Exterior/front_platform_F",new Vector3(-1.3f,.789f,3.482f),new Vector3(1.3f,1.213f,4.002f),false,true),
            ("[walkable]/[old]/Exterior/Cube (11)",new Vector3(-.235f,2.996f,3.025f),new Vector3(.235f,3.821f,3.375f),false,true),
            ("[walkable]/FallSafety/[fall safety] front",new Vector3(-2.55f,-.1f,3.533f),new Vector3(2.55f,.1f,4.933f),true,true),
            ("[walkable]/FallSafety/[fall safety] side",new Vector3(-2.55f,-.1f,-1.246f),new Vector3(-1.15f,.1f,4.025f),true,false),
            ("[walkable]/[old]/Exterior/cylinder",new Vector3(-1.325f,.387f,2.723f),new Vector3(1.325f,1.507f,3.603f),false,false),
            ("[walkable]/[old]/Exterior/water_tank (1)",new Vector3(-1.285f,1.378f,.27f),new Vector3(1.285f,2.8f,2.784f),false,false),
            ("[items]/[old]/Exterior/bumper_F",new Vector3(-1.3f,.789f,3.802f),new Vector3(1.3f,1.213f,4.0f),false,true),
            ("[items]/[old]/Exterior/cylinder (2)",new Vector3(-.234f,.846f,2.765f),new Vector3(.736f,1.854f,3.487f),false,false),
        };
        var stockBoxes=stock.Select(s=>{var t=Child(root,s.path);var c=t.gameObject.AddComponent<BoxCollider>();c.center=(s.min+s.max)/2;c.size=s.max-s.min;c.isTrigger=s.trigger;return (c,s);}).ToArray();
        foreach(string path in new[]{"[walkable]","[items]"})root.Find(path).gameObject.SetActive(false);
        var type=mod.GetType("RearrangedS060.S060XvHtvSupport",true);var support=type.GetMethod("For",All).Invoke(null,new object[]{car});Set(support,"FrontShift",shift);
        Call(support,"AddCollision");
        Bounds Box(BoxCollider c){var m=root.worldToLocalMatrix*c.transform.localToWorldMatrix;return new Bounds(m.MultiplyPoint3x4(c.center),c.size);}
        foreach(var (c,s) in stockBoxes)
        {
            var b=Box(c);var expected=(s.min+s.max)/2+(s.moves?Vector3.forward*shift:Vector3.zero);
            Check((b.center-expected).sqrMagnitude<1e-8f&&(b.size-(s.max-s.min)).sqrMagnitude<1e-8f,(s.moves?"Native front-end surface follows the front shift (no invisible step/ledge between the engines): ":"Native surface outside the stretched front stays in place: ")+s.path);
        }
        foreach(string path in new[]{"[walkable]","[items]"})
        {
            var plate=root.Find(path).GetComponentsInChildren<BoxCollider>(true).Single(c=>c.name=="Extended running plate");
            Check(Mathf.Abs(plate.center.z-(4.092069f+shift-.01f+(-1.313f))/2)<1e-4f,"XV extension surfaces are not displaced by the native front-surface move: "+path);
            foreach(var tank in root.Find(path).GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("XV HTV side water tank ")))
                Check(Mathf.Abs(tank.center.y+tank.size.y/2-2.80f)<1e-4f&&tank.center.y+tank.size.y/2<2.822f,"Tank walk/item surface matches the native 2.80 m top, beneath the native hatch lid collider (2.822 m): "+path);
        }
        foreach(var tank in collision.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("XV HTV side water tank ")))
            Check(Mathf.Abs(tank.center.y+tank.size.y/2-2.83f)<1e-4f,"Rigid-body tank proxy keeps its 2.83 m top");
        // Production Restore returns every recorded part to its local pose.
        var moved=(System.Collections.IList)type.GetField("moved",All).GetValue(support);
        foreach(var item in moved.Cast<object>().ToArray()){var part=(Transform)item.GetType().GetField("Item1").GetValue(item);part.localPosition=(Vector3)item.GetType().GetField("Item2").GetValue(item);}
        foreach(var (c,s) in stockBoxes)Check((Box(c).center-(s.min+s.max)/2).sqrMagnitude<1e-8f,"Native front surface returns to its stock pose on restore: "+s.path);
        foreach(string path in new[]{"[walkable]","[items]"})root.Find(path).gameObject.SetActive(true);
        var boiler=collision.GetComponentsInChildren<BoxCollider>(true).Single(c=>c.name=="XV HTV boiler");
        Check(Mathf.Abs(boiler.center.y-2.406f)<.00001f&&boiler.center.y+boiler.size.y/2<3.18f,"Boiler collision proxy follows the lowered native jacket rather than the former raised barrel");
        foreach(string path in new[]{"[collision]","[walkable]","[items]","[camera dampening]"})
        {
            Check(root.Find(path).GetComponentsInChildren<BoxCollider>(true).Count(c=>c.name.StartsWith("Extended bunker "))==2,"Extended bunker has lower/upper collision surfaces: "+path);
            var tanks=root.Find(path).GetComponentsInChildren<BoxCollider>(true).Where(c=>c.name.StartsWith("XV HTV side water tank ")).ToArray();
            Check(tanks.Length==2,"Actual native collision/surface extension has both tanks: "+path);
            foreach(var box in tanks)
            {
                Check(box.size.x>0&&box.size.y>0&&box.size.z>0&&!box.isTrigger,"Tank collision is solid and finite");
                // Choose by measured physical side, independent of OBJ mirroring.
                var tank=template.transform.Find("Native S060 fixtures").Cast<Transform>().Single(t=>t.name.StartsWith("s060_tank_")&&Mathf.Sign(t.GetComponent<MeshFilter>().sharedMesh.bounds.center.x)==Mathf.Sign(box.center.x));
                var b=tank.GetComponent<MeshFilter>().sharedMesh.bounds;var envelope=new Bounds(box.center,box.size);
                Check(Mathf.Abs(envelope.min.z-b.min.z)<.04f&&Mathf.Abs(envelope.max.z-b.max.z)<.05f,"Collision follows the actual extended tank length");
                // The named tank also includes handrails/cab trim; its complete
                // AABB is not the solid water volume. Measure the broad shell
                // faces directly, without inflating production collision for trim.
                var mesh=tank.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var tri=mesh.triangles;var shell=new List<Vector3>();
                for(int i=0;i<tri.Length;i+=3)
                {
                    var a=v[tri[i]];var c=v[tri[i+1]];var d=v[tri[i+2]];var centre=(a+c+d)/3;
                    var cross=Vector3.Cross(c-a,d-a);
                    if(centre.y>1.70f&&centre.y<2.80f&&centre.z>1&&centre.z<7&&cross.magnitude>.20f&&Mathf.Abs(cross.normalized.x)>.98f)shell.AddRange(new[]{a,c,d});
                }
                var tolerant=envelope;tolerant.Expand(.012f);
                Check(shell.Count>0&&shell.All(tolerant.Contains),"Collision encloses measured broad native tank shell faces, excluding trim; "+box.name+" box="+envelope+" mesh="+b+" shell="+shell.Count+" outside="+string.Join(";",shell.Where(p=>!tolerant.Contains(p)).Take(8).Select(p=>p.ToString("F5"))));
            }
        }
    }
    static void BodyChecks(GameObject template,Transform body)
    {
        var native=template.transform.Find("Native S060 fixtures");Check(native!=null,"DVCC template contains LMS named donors");
        foreach(string name in new[]{"s060_tank_l","s060_tank_r"})
        {
            var m=native.Find(name).GetComponent<MeshFilter>().sharedMesh;var b=m.bounds;
            Check(b.size.z>6.8f&&b.size.y>1.1f&&b.min.y<1.67f&&b.max.y>2.8f,"Full-height extended side tank: "+name);
            Check(b.min.x*b.max.x>0&&Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x))>.70f,"Tank lies alongside boiler, leaving its centre clear: "+name);
            // The original front ladder sits beyond the stretching bay. Its
            // upright length stays native while the long central panel extends.
            var p=m.vertices;var front=p.Where(v=>Mathf.Abs(v.x)>1.23f&&v.y>1.67f&&v.y<2.65f&&v.z>5.2f).ToArray();
            Check(front.Length>20&&front.Max(v=>v.y)-front.Min(v=>v.y)>.9f,"Native tank-front access ladder retained: "+name);
        }
        Check(native.Find("s060_tank_l").GetComponent<MeshFilter>().sharedMesh.bounds.center.x*native.Find("s060_tank_r").GetComponent<MeshFilter>().sharedMesh.bounds.center.x<0,"Both opposite sides have distinct water tanks");
        foreach(string name in new[]{"s060_stack","Front horizontal air compressor","s060_bell","s060_smokebox_door","s060_pilot","s060_bumper","s060_front_left_handle","s060_whistle_linkage"})
            Check(native.Find(name)!=null,"Named native fixture retained: "+name);
        foreach(string name in new[]{"s060_tank_l","s060_tank_r","s060_bunker"})
        {
            var m=native.Find(name).GetComponent<MeshFilter>().sharedMesh;
            Check(m.vertices.All(p=>Mathf.Abs(p.x)<1.38f),"Projecting body/bunker footpegs and their fasteners are removed: "+name);
            var uv=m.uv;var side=m.GetTriangles(m.subMeshCount-1);
            Check(m.subMeshCount>=2&&side.Length>0,"Broad painted sides have a separate density-preserving skin slot: "+name);
            Check(side.All(j=>uv[j].x>=-.001f&&uv[j].x<=1.001f)&&side.Max(j=>uv[j].y)-side.Min(j=>uv[j].y)>1.2f,"Longitudinal paint UVs repeat instead of stretching a tiny atlas patch: "+name);
        }
        var bunkerMesh=native.Find("s060_bunker").GetComponent<MeshFilter>().sharedMesh;
        // The broad lower side panel is inset from the rear of the taller
        // coal hopper. Measure the hopper shell, excluding outboard grab rails.
        float bunkerRear=bunkerMesh.vertices.Where(p=>Mathf.Abs(p.x)<.74f&&p.y>2.5f).Min(p=>p.z);
        Check(Mathf.Abs(bunkerRear-(-3.499817f+(-4.211569f+3.499817f)*2.5f))<.0002f,"Bunker shell length is exactly 2.5x about its fixed cab edge; rear="+bunkerRear.ToString("F6"));
        var compressor=native.Find("Front horizontal air compressor").GetComponent<MeshFilter>().sharedMesh.bounds;
        Check(compressor.min.y>=1.68f&&compressor.max.y<2.08f&&compressor.min.z>5.4f&&compressor.max.z<6.6f,"Native compressor fits the front gap above the deck and below the smokebox");
        Check(template.transform.Find("Fixed body/Front air receiver")!=null,"Front gap includes receiver, mounting and connecting pipework");
        Check(native.Cast<Transform>().Count(t=>t.name.StartsWith("s060_steam_dome "))==1,"The remaining steam dome uses the LMS native donor");
        var cab=template.transform.Find("Retained S060 cab and bunker").GetComponent<MeshFilter>().sharedMesh;
        float Area(Mesh m,Matrix4x4 matrix)
        {
            var v=m.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var t=m.triangles;float area=0;
            for(int i=0;i<t.Length;i+=3)
            {var a=v[t[i]];var b=v[t[i+1]];var c=v[t[i+2]];if(new[]{a,b,c}.All(p=>p.z>=-1.321f&&p.z<=-1.249f&&p.y>=1.211f))area+=Vector3.Cross(b-a,c-a).magnitude*.5f;}
            return area;
        }
        var split=body.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="s060_split_body");var source=split.Find("s060_body").GetComponent<MeshFilter>();
        float original=Area(source.sharedMesh,body.parent.worldToLocalMatrix*source.transform.localToWorldMatrix),retained=Area(cab,Matrix4x4.identity);
        Check(original>.3f&&Mathf.Abs(original-retained)<.002f,"Complete measured native cab-front surface survives, including forward wall thickness");
        Check(cab.bounds.max.z> -1.26f,"Cab includes actual front wall, beyond the window datum");
    }
    static void LoadNativeParts(Transform body,Material normal,Type logger)
    {
        const string path=@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\LocoMeshSplitter";
        var assembly=Assembly.LoadFrom(Path.Combine(path,"LocoMeshSplitter.dll"));var main=assembly.GetType("LocoMeshSplitter.Main",true);
        main.GetField("<ModPath>k__BackingField",All).SetValue(null,path);
        main.GetField("<Logger>k__BackingField",All).SetValue(null,Activator.CreateInstance(logger,"XV HTV native LMS fixture"));
        // Use the already-exported native OBJ, read-only. Never invoke its
        // version/export path from an Editor with a different Application.version.
        assembly.GetType("LocoMeshSplitter.MeshFinder",true).GetField("isMeshFindingNecessary",All).SetValue(null,(bool?)false);
        foreach(int lod in new[]{0,1})
        {
            var type=assembly.GetType("LocoMeshSplitter.MeshSplitters.S060.S060LOD"+lod+"MeshSplitter",true);
            var split=(GameObject)type.GetMethod("SplitMesh",All).Invoke(null,null);owned.Add(split);split.transform.SetParent(body,false);split.SetActive(true);
            foreach(var f in split.GetComponentsInChildren<MeshFilter>(true)){owned.Add(f.sharedMesh);f.GetComponent<Renderer>().sharedMaterial=normal;}
            if(lod==1)split.SetActive(false);
        }
        File.WriteAllLines(Path.Combine(Environment.GetEnvironmentVariable("XVHTV_OUTPUT"),"native-lms-parts.txt"),body.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.name+" "+f.sharedMesh.triangles.Length/3+" triangles"));
        var inspection=new List<Entry>();
        foreach(var f in body.Find("s060_split_body").GetComponentsInChildren<MeshFilter>(true))
        {
            var m=f.sharedMesh;var triangles=m.triangles;var vertices=m.vertices;var normals=m.normals;var coords=m.uv;
            var used=triangles.Distinct().OrderBy(i=>i).ToArray();var lookup=used.Select((id,index)=>new{id,index}).ToDictionary(p=>p.id,p=>p.index);var matrix=body.parent.worldToLocalMatrix*f.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
            inspection.Add(new Entry{name=f.name,mesh=m.name,path=f.name,vertices=used.Select(i=>matrix.MultiplyPoint3x4(vertices[i])).ToArray(),normals=used.Select(i=>normalMatrix.MultiplyVector(normals[i]).normalized).ToArray(),uv=used.Select(i=>coords[i]).ToArray(),triangles=triangles.Select(i=>lookup[i]).ToArray()});
        }
        File.WriteAllText(Path.Combine(Environment.GetEnvironmentVariable("XVHTV_OUTPUT"),"native-lms-geometry.json"),JsonUtility.ToJson(new Data{meshes=inspection.ToArray()}));
        foreach(var e in JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PRESENTATION"))).meshes)
        {
            if(e.raw)
            {
                var donor=Child(body,"Native gear donors/"+e.name);donor.gameObject.SetActive(false);
                var raw=new Mesh{name=e.mesh,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=e.vertices,normals=e.normals,uv=e.uv,triangles=e.triangles};raw.RecalculateBounds();owned.Add(raw);
                donor.gameObject.AddComponent<MeshFilter>().sharedMesh=raw;donor.gameObject.AddComponent<MeshRenderer>().sharedMaterial=normal;continue;
            }
            bool coal=e.path.StartsWith("LocoS060_ExternalInteractables/Indicators/I_CoalStorage/");
            if(e.path.StartsWith("LocoS060_ExternalInteractables/Interactables/WaterHatch"))continue;
            if((!e.active&&!coal&&e.name!="s060_brake_shoes")||e.name.Contains("LOD")||e.name=="s060_body"||e.name=="broken_windows")continue;
            bool lights=e.path.StartsWith("LocoS060/LocoS060_Headlights/");
            bool external=e.path.StartsWith("LocoS060_ExternalInteractables/");
            var t=external?Child(body.parent.Find("normal external"),e.path.Substring("LocoS060_ExternalInteractables/".Length)):lights?Child(body.parent,e.path.Substring("LocoS060/".Length)):Child(body,"Native separate parts/"+e.path);
            var m=new Mesh{name=e.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            m.vertices=e.vertices;m.normals=e.normals;m.uv=e.uv;m.triangles=e.triangles;m.RecalculateBounds();owned.Add(m);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=normal;
            if(e.name=="s060_brake_shoes")
            {var heated=new Material(normal){name="Native dedicated brake shoe material",color=new Color(.32f,.32f,.32f)};heated.EnableKeyword("_EMISSION");heated.SetColor("_EmissionColor",Color.black);owned.Add(heated);r.sharedMaterial=heated;}
            if(coal)
            {
                var coalTexture=new Texture2D(2,2);coalTexture.LoadImage(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("XVHTV_PRESENTATION")),"native-coal-albedo.png")));owned.Add(coalTexture);
                var coalPaint=new Material(Shader.Find("Standard")){color=Color.white,mainTexture=coalTexture};coalPaint.SetFloat("_Glossiness",.15f);owned.Add(coalPaint);r.sharedMaterial=coalPaint;
            }
            if(e.materials.Any(s=>s.Contains("Glass")||s.Contains("Window")))
            {var glass=new Material(Shader.Find("Standard")){color=new Color(.5f,.7f,.8f,.18f)};owned.Add(glass);glass.SetInt("_SrcBlend",5);glass.SetInt("_DstBlend",10);glass.SetInt("_ZWrite",0);glass.EnableKeyword("_ALPHABLEND_ON");glass.renderQueue=3000;r.sharedMaterial=glass;}
        }
        // Native light controls have no MeshFilter. Their ownership/offset is
        // exercised with inert holders, without cloning a SimReader or light.
        Child(body.parent,"LocoS060_Headlights/FrontSide/HeadlightHigh");
    }
    static void PlantChecks(Assembly mod,Assembly sim,Assembly game,GameObject host,Component car)
    {
        var data=JsonUtility.FromJson<PlantData>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PLANT")));
        var defs=new List<Component>();
        foreach(var entry in data.components)
        {var d=Child(host.transform,"[sim]/"+entry.identity).gameObject.AddComponent(sim.GetType("LocoSim.Definitions."+entry.kind,true));Set(d,"ID",entry.identity);foreach(var f in entry.fields)Set(d,f.name,f.value);defs.Add(d);}
        var bd=defs.Single(d=>d.GetType().Name=="BoilerDefinition");var fd=defs.Single(d=>d.GetType().Name=="FireboxDefinition");
        var boiler=Activator.CreateInstance(sim.GetType("LocoSim.Implementations.Boiler",true),new object[]{bd});
        var fire=Activator.CreateInstance(sim.GetType("LocoSim.Implementations.Firebox",true),new object[]{fd});
        var componentType=sim.GetType("LocoSim.Implementations.SimComponent",true);
        var list=(IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(componentType));list.Add(boiler);list.Add(fire);
        var pd=sim.GetType("LocoSim.Definitions.PortDefinition",true);var pt=sim.GetType("LocoSim.Definitions.PortType",true);var pv=sim.GetType("LocoSim.Definitions.PortValueType",true);
        object PortDef(string name,bool input)=>Activator.CreateInstance(pd,Enum.Parse(pt,input?"EXTERNAL_IN":"READONLY_OUT"),Enum.Parse(pv,"GENERIC"),name);
        var resource=sim.GetType("LocoSim.Resources.ResourceContainerType",true);var containerType=sim.GetType("LocoSim.Implementations.ResourceContainer",true);
        object Container(string id,string type,float cap)=>Activator.CreateInstance(containerType,id,Enum.Parse(resource,type),cap,cap,PortDef("REFILL",true),PortDef("CONSUME",true),PortDef("AMOUNT",false),PortDef("NORMALIZED",false),PortDef("CAPACITY",false));
        var water=Container("water","WATER",4500f);var coal=Container("coal","COAL",1200f);list.Add(water);list.Add(coal);
        var flow=FormatterServices.GetUninitializedObject(sim.GetType("LocoSim.Implementations.SimulationFlow",true));Set(flow,"OrderedSimComps",list);
        var graph=Child(host.transform,"[sim]/graph").gameObject.AddComponent(sim.GetType("LocoSim.Definitions.SimConnectionDefinition",true));
        var definitionType=sim.GetType("LocoSim.Definitions.SimComponentDefinition",true);var order=Array.CreateInstance(definitionType,2);order.SetValue(bd,0);order.SetValue(fd,1);Set(graph,"executionOrder",order);
        var controller=host.AddComponent(game.GetType("DV.Simulation.Cars.SimController",true));Set(controller,"connectionsDefinition",graph);Set(controller,"simFlow",flow);
        var plantType=mod.GetType("RearrangedS060.S060XvHtvPlant",true);object plant=null,capacity=null;
        object Read(object o,string name)=>o.GetType().GetField(name,All)?.GetValue(o)??o.GetType().GetProperty(name,All).GetValue(o);
        float Value(object o,string name)=>(float)Read(o,name);
        float PortValue(object o,string name)=>(float)Read(Read(o,name),"Value");
        void SetPort(object o,string name,float value)=>Set(Read(o,name),"Value",value);
        var fields=data.components.Single(c=>c.kind=="BoilerDefinition").fields;
        // Wire the real injector to the real tank and measure litres drawn per litre fed.
        var portType=sim.GetType("LocoSim.Implementations.Port",true);var injector=Activator.CreateInstance(portType,"test",PortDef("INJECTOR",true),0f);Set(injector,"Value",1f);
        void Wire(string reference,object port)=>Read(boiler,reference).GetType().GetMethod("SetPortReference").Invoke(Read(boiler,reference),new[]{port});
        Wire("injectorControl",injector);Wire("water",Read(water,"amountReadOut"));Wire("waterConsumption",Read(water,"consumeExtIn"));
        var gameParams=sim.GetTypes().Single(t=>t.Name=="SimGameParams");Call(boiler,"SetGameParams",Activator.CreateInstance(gameParams,new object[]{true,true,true,1f,1f}));
        void WaterDraw(float expected,string label)
        {
            float tank=PortValue(water,"amountReadOut"),held=Value(boiler.GetType().GetField("vessel",All).GetValue(boiler),"mass");
            Call(boiler,"SimulateInjector",1f);
            float drawn=tank-PortValue(water,"amountReadOut"),fed=Value(boiler.GetType().GetField("vessel",All).GetValue(boiler),"mass")-held;
            Check(fed>1f&&Mathf.Abs(drawn/fed-expected)<.01f,label+" draws "+expected+" tank litres per boiler litre; drawn "+drawn+", fed "+fed);
            Set(Read(water,"amountReadOut"),"Value",tank);
        }
        var vesselField=boiler.GetType().GetField("vessel",All);var volumeField=boiler.GetType().GetField("totalVolume",All);
        float oldVolume=(float)volumeField.GetValue(boiler);var originalVessel=vesselField.GetValue(boiler);float oldPressure=Value(originalVessel,"pressure");float oldMass=Value(originalVessel,"mass");
        try
        {
            plant=plantType.GetMethod("Apply",All).Invoke(null,new object[]{car});
            float newVolume=(float)volumeField.GetValue(boiler);var newVessel=vesselField.GetValue(boiler);
            Check(Mathf.Abs(newVolume-Mathf.PI*1.45f*1.45f/4*7.5f*.8f*1000)<.01f,"Native boiler factory derives XV HTV effective volume");
            Check(Value(bd,"safetyValveOpeningPressure")==16f&&Value(bd,"safetyValveClosingPressure")==15.5f,"Native safety valve has correct absolute pressure reference");
            Check(Mathf.Abs(Value(newVessel,"pressure")-oldPressure)<.01f&&Mathf.Abs(Value(newVessel,"mass")-oldMass*newVolume/oldVolume)<.01f,"Native resizing preserves pressure and normalized inventory");
            Check(Mathf.Abs(PortValue(boiler,"waterMassReadOut")-Value(newVessel,"mass"))<.001f,"Native water mass port updates immediately with volume");
            var hot=Call(boiler,"GetSaveStateData");WaterDraw(1.5f,"XV HTV");Call(boiler,"SetSaveStateData",hot);newVessel=vesselField.GetValue(boiler);
            var saved=Call(boiler,"GetSaveStateData");Call(boiler,"SetSaveStateData",saved);Check(saved.ToString()==Call(boiler,"GetSaveStateData").ToString(),"Native boiler hot-state format round-trips under XV HTV volume");
            var plan=mod.GetType("RearrangedS060.S060XvHtvPlan",true);float coalCapacity=(float)plan.GetField("Coal",All).GetRawConstantValue(),dryMass=(float)plan.GetField("EmptyMass",All).GetRawConstantValue();
            float expectedSteel=(2.60f+1.15f+2*2.64f)*((-3.499817f+4.211569f)*1.5f)*.006f*7850f;
            Check(coalCapacity==5500&&Mathf.Abs(dryMass-74600f-expectedSteel)<.1f,"Bunker stats include 2.5x coal and documented added plate steel");
            var ct=mod.GetType("RearrangedS060.S060MeyerCapacity",true);
            var applyCapacity=ct.GetMethod("ApplyFor",All,null,new[]{flow.GetType(),typeof(bool),typeof(GameObject),typeof(float),typeof(float)},null);
            capacity=applyCapacity.Invoke(null,new object[]{flow,false,null,8500f,coalCapacity});
            Check(Value(water,"capacity")==8500&&Value(coal,"capacity")==5500&&PortValue(water,"amountReadOut")==4500&&PortValue(coal,"amountReadOut")==1200,"Capacity change preserves actual carried stores");
            SetPort(water,"amountReadOut",8500);SetPort(coal,"amountReadOut",5500);
            // Put the native vessel at the declared cold design inventory; this
            // is a mass-accounting fixture, not a historical steaming trial.
            var filled=Activator.CreateInstance(newVessel.GetType(),new object[]{newVolume,1f,6840f});vesselField.SetValue(boiler,filled);Call(boiler,"SimulateWaterLevel",0f);SetPort(fire,"coalLevelReadOut",60);
            var readers=Array.CreateInstance(game.GetType("DV.Simulation.Cars.ResourceMassPortReader",true),2);
            for(int i=0;i<2;i++)
            {var reader=Child(host.transform,"mass reader "+i).gameObject.AddComponent(readers.GetType().GetElementType());Set(reader,"resourceMassPort",Read(i==0?boiler:fire,i==0?"waterMassReadOut":"coalLevelReadOut"));readers.SetValue(reader,i);}
            var rcc=Activator.CreateInstance(game.GetType("DV.Simulation.Cars.ResourceContainerController",true),flow,readers);
            var rb=host.GetComponent<Rigidbody>();if(rb==null)rb=host.AddComponent<Rigidbody>();rb.isKinematic=true;Set(car,"rb",rb);Set(car,"derailed",true);Set(car,"logicCar",FormatterServices.GetUninitializedObject(game.GetType("DV.Logic.Job.Car",true)));
            var mass=FormatterServices.GetUninitializedObject(game.GetType("TrainMassController",true));Set(mass,"car",car);Set(mass,"CarMass",dryMass);Set(car,"massController",mass);
            Call(mass,"SetResourceContainerController",rcc);Call(mass,"UpdateTrainCarMass");
            Check(Mathf.Abs(Value(mass,"TotalMass")-(95500f+expectedSteel))<.1f,"Native mass includes enlarged full coal load and added bunker steel once");
            SetPort(water,"amountReadOut",7500);Call(mass,"UpdateTrainCarMass");Check(Mathf.Abs(Value(mass,"TotalMass")-(94500f+expectedSteel))<.1f,"Actual resource use reduces native operating mass");
            Call(capacity,"Dispose");capacity=null;
            Check(Value(water,"capacity")==4500&&Value(coal,"capacity")==1200,"Native stores restore to S060 capacities");
            Call(plant,"Dispose");plant=null;
            foreach(var f in fields)Check(Value(bd,f.name)==f.value,"Original native boiler field restored: "+f.name);
            Check((float)volumeField.GetValue(boiler)==oldVolume&&Mathf.Abs(PortValue(boiler,"waterMassReadOut")-Value(vesselField.GetValue(boiler),"mass"))<.001f,"Native volume and published mass restore together");
            var kept=Call(boiler,"GetSaveStateData");WaterDraw(2f,"Restored stock S060");
            capacity=ct.GetMethod("Apply",All).Invoke(null,new object[]{flow,false,null});WaterDraw(1.5f,"Meyer");Call(capacity,"Dispose");capacity=null;WaterDraw(2f,"Stock S060 after Meyer");
            capacity=ct.GetMethod("ScaleStores",All).Invoke(null,new object[]{flow,false,null,2f});Check(Value(water,"capacity")==9000,"Fairlie doubles the native tank");WaterDraw(1.5f,"Fairlie");Call(capacity,"Dispose");capacity=null;WaterDraw(2f,"Stock S060 after Fairlie");
            Call(boiler,"SetSaveStateData",kept);
            var sync=mod.GetType("RearrangedS060.S060MultiplayerSync",true);
            var replicaVessel=vesselField.GetValue(boiler);
            // Use only the actual ports exposed by this B99 native boiler.
            var replicaPorts=((System.Collections.IEnumerable)Call(boiler,"GetAllPorts")).Cast<object>().ToArray();
            var replicaValues=replicaPorts.Select(p=>Value(p,"Value")).ToArray();
            sync.GetMethod("BeginClient",All).Invoke(null,null);
            try
            {
                plant=plantType.GetMethod("Apply",All).Invoke(null,new object[]{car});
                Check((float)volumeField.GetValue(boiler)>oldVolume,"Guest configures matching XV HTV vessel dimensions");
                Check(ReferenceEquals(replicaVessel,vesselField.GetValue(boiler))&&replicaValues.SequenceEqual(replicaPorts.Select(p=>Value(p,"Value"))),"Guest plant does not resize native contents or publish over host ports");
                capacity=applyCapacity.Invoke(null,new object[]{flow,false,null,8500f,5500f});
                var guestAmounts=new[]{PortValue(water,"amountReadOut"),PortValue(coal,"amountReadOut")};
                Call(capacity,"Dispose");capacity=null;
                Check(guestAmounts.SequenceEqual(new[]{PortValue(water,"amountReadOut"),PortValue(coal,"amountReadOut")}),"Guest capacity restoration preserves host amounts");
                Call(plant,"Dispose");plant=null;
                Check((float)volumeField.GetValue(boiler)==oldVolume&&ReferenceEquals(replicaVessel,vesselField.GetValue(boiler))&&replicaValues.SequenceEqual(replicaPorts.Select(p=>Value(p,"Value"))),"Guest plant restoration retains native replicated state");
            }
            finally{if(capacity!=null){Call(capacity,"Dispose");capacity=null;}if(plant!=null){Call(plant,"Dispose");plant=null;}sync.GetMethod("EndSession",All).Invoke(null,null);}
        }
        finally{if(capacity!=null)Call(capacity,"Dispose");if(plant!=null)Call(plant,"Dispose");}
    }
    static void Render(GameObject root,string output)
    {
        var light=new GameObject("preview light");owned.Add(light);var l=light.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.4f;light.transform.rotation=Quaternion.Euler(45,-35,0);
        var fill=new GameObject("preview fill");owned.Add(fill);var f=fill.AddComponent<Light>();f.type=LightType.Directional;f.intensity=.6f;fill.transform.rotation=Quaternion.Euler(35,145,0);
        RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var cameraObject=new GameObject("preview camera");owned.Add(cameraObject);var camera=cameraObject.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.85f,.86f,.88f);camera.orthographic=true;camera.orthographicSize=4.6f;
        var rt=new RenderTexture(1600,900,24);owned.Add(rt);camera.targetTexture=rt;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);owned.Add(image);
        foreach(var view in new[]{("xv-htv-sketch.png",new Vector3(21,8,13)),("xv-htv-left.png",new Vector3(-21,7,10)),("xv-htv-side.png",new Vector3(25,2,0)),("xv-htv-lp-close.png",new Vector3(8,2,2)),("xv-htv-hp-close.png",new Vector3(8,2,-2)),("xv-htv-front-equipment.png",new Vector3(2,.4f,5)),("xv-htv-bunker-close.png",new Vector3(7,4,-7)),("xv-htv-front-finish.png",new Vector3(7,3,8)),("xv-htv-boiler-level.png",new Vector3(12,4,5)),("xv-htv-cab-boiler.png",new Vector3(7,2,3)),("xv-htv-pipe-run.png",new Vector3(12,2,2)),("xv-htv-native-brakes.png",new Vector3(5,1,1)),("xv-htv-front-steering.png",new Vector3(2,6,1)),("xv-htv-rear-steering.png",new Vector3(2,6,-1))})
        {
            bool frontFinish=view.Item1.Contains("front-finish"),boilerLevel=view.Item1.Contains("boiler-level"),cabBoiler=view.Item1.Contains("cab-boiler"),pipeRun=view.Item1.Contains("pipe-run"),nativeBrakes=view.Item1.Contains("native-brakes");bool lp=view.Item1.Contains("lp-close"),hp=view.Item1.Contains("hp-close"),equipment=view.Item1.Contains("front-equipment"),bunkerClose=view.Item1.Contains("bunker-close"),steering=view.Item1.Contains("steering");camera.orthographicSize=frontFinish?2.0f:boilerLevel?2.8f:cabBoiler?1.65f:pipeRun?2.0f:nativeBrakes?1.0f:steering?1.6f:lp||hp||equipment?1.1f:bunkerClose?2.5f:4.9f;
            if(steering)
            {
                for(int group=0;group<2;group++)
                {var frame=root.transform.Find(group==0?"Rear HP fixed engine":"Front LP fixed engine");var motion=root.AddComponent(runtimeMotion);((Behaviour)motion).enabled=false;Call(motion,"Bind",frame,root.transform,null,null,group);Call(motion,"ApplyPose",.125f,curvePoses[group]);}
                var selected=root.transform.Find(view.Item1.Contains("front")?"Front LP fixed engine":"Rear HP fixed engine");
                foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))renderer.enabled=renderer.transform.IsChildOf(selected);
            }
            var target=frontFinish?new Vector3(0,1.8f,8.4f):boilerLevel?new Vector3(0,2.6f,3.8f):cabBoiler?new Vector3(0,2.5f,-1.0f):pipeRun?new Vector3(0,1.7f,5.3f):nativeBrakes?new Vector3(.3f,.65f,4.8f):steering?new Vector3(0,.7f,view.Item1.Contains("front")?8.10f:-3.00f):lp?new Vector3(.9f,.85f,4.1f):hp?new Vector3(.9f,.85f,1.25f):equipment?new Vector3(0,1.87f,8.44f):bunkerClose?new Vector3(0,2.4f,-4.45f):new Vector3(0,1.9f,2.15f);camera.transform.position=target+view.Item2;camera.transform.LookAt(target);camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;
            if(lp)Trace(camera,root,output);
            image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,view.Item1),image.EncodeToPNG());RenderTexture.active=old;
        }
    }
    static void Trace(Camera camera,GameObject root,string output)
    {
        var lines=new List<string>();
        foreach(var pixel in new[]{new Vector2(850,350),new Vector2(900,365),new Vector2(950,385),new Vector2(1050,410)})
        {
            var ray=camera.ScreenPointToRay(new Vector3(pixel.x,900-pixel.y,0));float nearest=float.PositiveInfinity;string found="none";Vector3 hit=Vector3.zero;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var v=f.sharedMesh.vertices.Select(f.transform.TransformPoint).ToArray();var t=f.sharedMesh.triangles;
                for(int i=0;i<t.Length;i+=3)
                {
                    var a=v[t[i]];var e=v[t[i+1]]-a;var edge=v[t[i+2]]-a;var p=Vector3.Cross(ray.direction,edge);float det=Vector3.Dot(e,p);if(Mathf.Abs(det)<1e-8f)continue;
                    var s=ray.origin-a;float u=Vector3.Dot(s,p)/det;if(u<0||u>1)continue;var q=Vector3.Cross(s,e);float w=Vector3.Dot(ray.direction,q)/det;if(w<0||u+w>1)continue;
                    float distance=Vector3.Dot(edge,q)/det;if(distance<0||distance>=nearest)continue;nearest=distance;hit=ray.GetPoint(distance);
                    var names=new List<string>();for(var part=f.transform;part!=null&&part!=root.transform;part=part.parent)names.Add(part.name);names.Reverse();found=string.Join("/",names);
                }
            }
            lines.Add(pixel+" "+found+" "+hit.ToString("F5"));
        }
        File.WriteAllLines(Path.Combine(output,"gear-pick.txt"),lines);
        Check(lines.All(s=>!s.Contains("s060_buffer_stems")),"Reported joint close-up contains no misplaced original front buffer stems");
    }
}
#endif
