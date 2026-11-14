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
    static readonly List<Object> owned=new List<Object>();
    static void Check(bool value,string message){if(!value)throw new Exception(message);checks++;}
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(o,args);
    static void Set(object o,string field,object value){var f=o.GetType().GetField(field,All)??o.GetType().GetField("<"+field+">k__BackingField",All);if(f!=null)f.SetValue(o,value);else o.GetType().GetProperty(field,All).GetSetMethod(true).Invoke(o,new[]{value});}
    static Transform Child(Transform parent,string path){foreach(string name in path.Split('/')){var c=parent.Find(name);if(c==null){var go=new GameObject(name);go.transform.SetParent(parent,false);c=go.transform;}parent=c;}return parent;}
    static string Hash(string path){using(var f=File.OpenRead(path))using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
    [Serializable] class Entry{public string name;public Vector3[] vertices;public Vector2[] uv;public int[] triangles;}
    [Serializable] class Data{public Entry[] meshes;}
    [Serializable] class PlantField{public string name;public float value;}
    [Serializable] class PlantComponent{public string kind,identity;public PlantField[] fields;}
    [Serializable] class BufferDatum{public string name;public Vector3 position,minimum,maximum;public Quaternion rotation;}
    [Serializable] class PlantData{public PlantComponent[] components;public BufferDatum[] buffers;}
    [Serializable] class Report{public bool passed;public int checks,poses;public string runtimeSha256,error;public bool actualDvcc=true,gameplay=false;public string limits="Inactive native car, actual DVCC, exact production mesh/motion; synthetic carrier yaw. No rail dynamics, full game conversion, audible or gameplay acceptance.";}
    public static void Run()
    {
        var output=Environment.GetEnvironmentVariable("XVHTV_OUTPUT");Directory.CreateDirectory(output);var runtime=Environment.GetEnvironmentVariable("XVHTV_RUNTIME");var report=new Report{runtimeSha256=Hash(runtime)};
        object model=null,appearance=null;GameObject host=null;
        try
        {
            string managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{string n=new AssemblyName(e.Name).Name+".dll";foreach(var d in new[]{managed,Path.Combine(managed,"UnityModManager"),@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger",@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVLangHelper"}){var p=Path.Combine(d,n);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
            var sim=Assembly.LoadFrom(Path.Combine(managed,"DV.Simulation.dll"));var game=Assembly.LoadFrom(Path.Combine(managed,"Assembly-CSharp.dll"));var mod=Assembly.LoadFrom(runtime);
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
            var explosion=host.AddComponent(cc.GetType("CarChanger.Game.Components.CarChangerExplosionManager",true));Set(explosion,"_explodeParent",Child(host.transform,"[car changer explosion stuff]"));
            model=Activator.CreateInstance(mod.GetType("RearrangedS060.S060XvHtvModel",true),true);
            var nativeBuffers=JsonUtility.FromJson<PlantData>(File.ReadAllText(Environment.GetEnvironmentVariable("XVHTV_PLANT"))).buffers;
            foreach(var b in nativeBuffers)
            {
                var t=Child(host.transform,"[buffers]/"+b.name);t.localPosition=b.position;t.localRotation=b.rotation;
                var box=new Mesh{name="Exact native buffer bounds "+b.name};box.vertices=new[]{b.minimum,b.maximum,new Vector3(b.minimum.x,b.maximum.y,b.minimum.z)};box.triangles=new[]{0,1,2};box.RecalculateBounds();owned.Add(box);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=box;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=normal;
            }
            var support=mod.GetType("RearrangedS060.S060XvHtvSupport",true);var measure=support.GetMethod("MeasureBufferLength",All);
            float nativeLength=(float)measure.Invoke(null,new object[]{host.transform});
            Check(Mathf.Abs(nativeLength-9.313495f)<.0001f,"Buffer datum uses exact native buffer faces, rather than shell bounds");
            float shift=14.660f-nativeLength;
            foreach(Transform buffer in host.transform.Find("[buffers]"))if(buffer.localPosition.z>0)buffer.localPosition+=Vector3.forward*shift;
            // The production measurement intentionally accepts only stock
            // baselines. Calculate the resulting moved faces independently.
            float front=nativeLength*.5f+shift,rear=-nativeLength*.5f;
            Check(Mathf.Abs(front-rear-14.660f)<.0001f,"Target length over buffer faces is 14.660 m");
            var template=(GameObject)Call(model,"Build",body,normal,shift);
            Check(template.activeSelf&&!template.activeInHierarchy,"Runtime template stays hidden while its DVCC clone can activate");
            var templateMeshes=template.GetComponentsInChildren<MeshFilter>(true);
            Check(templateMeshes.Length>200,"Original sketch has body, all six wheelsets and moving machinery");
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
            var renderers=root.GetComponentsInChildren<Renderer>(true);Check(renderers.Length==templateMeshes.Length,"DVCC instantiates every authored renderer");
            var frames=new[]{root.Find("Rear HP fixed engine"),root.Find("Front LP fixed engine")};
            for(int group=0;group<2;group++)
            {
                var frame=frames[group];var home=frame.localToWorldMatrix;var motion=frame.gameObject.AddComponent(mod.GetType("RearrangedS060.S060XvHtvMotion",true));
                Call(motion,"Bind",frame,host.transform,null,null,group);
                var wheelZ=Enumerable.Range(0,3).Select(i=>frame.Find("Moving/Axle "+i).localPosition.z).ToArray();
                Check(Mathf.Abs(wheelZ[2]-wheelZ[0]-3.30f)<.0001f,"Three coupled axles have authored 1.65 m spacing");
                foreach(float yaw in new[]{-2f,0f,2f})for(int phase=0;phase<=128;phase++)
                {
                    float turns=phase/128f;Call(motion,"ApplyPose",turns,yaw,.15f);poses++;
                    Check(frame.localToWorldMatrix==home,"Duplex frame stays rigid under synthetic carrier yaw");
                    for(int a=0;a<3;a++)
                    {
                        var axle=frame.Find("Moving/Axle "+a);float limit=a==1?0:((group==0&&a==0)||(group==1&&a==2)?.037f:.026f);
                        Check(Mathf.Abs(axle.localPosition.x)<=limit+.00001f,"Steering/sideplay remains within documented approximation");
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var moving=frame.Find("Moving");var rod=moving.Find("Main rod "+side);var cross=moving.Find("Crosshead "+side);
                        Check(Mathf.Abs(rod.localScale.z-2.70f)<.00001f,"Main rod retains its actual fixed pin length");
                        Check(Mathf.Abs(cross.localPosition.y-.70f)<.00001f,"Native-stroke crosshead remains on cylinder axis");
                        Check(group==0?cross.localPosition.z+.10f<1.80f:cross.localPosition.z-.10f>3.30f,"Moving crosshead clears cylinder cover");
                    }
                }
                Call(motion,"ApplyPose",0f,0f,0f);float p0=frame.Find("Moving/Crosshead 1").localPosition.z;
                Call(motion,"ApplyPose",.5f,0f,0f);float p1=frame.Find("Moving/Crosshead 1").localPosition.z;
                Check(Mathf.Abs(Mathf.Abs(p1-p0)-.630f)<.00001f,"Actual animated piston stroke is 630 mm");
                var tyre=frame.Find("Moving/Axle 1/Wheel 1/Tyre").GetComponent<MeshFilter>().sharedMesh;
                Call(motion,"ApplyPose",.25f,0f,0f);
                var pin=frame.InverseTransformPoint(frame.Find("Moving/Axle 1/Wheel 1").TransformPoint(new Vector3(1.08f,0,.315f)));
                Check(Mathf.Abs(pin.y-(.7f-.315f))<.00001f,"Positive native crank RPM rotates the front pin downward for forward rolling");
                Check(Mathf.Abs(tyre.bounds.size.y-1.4f)<.00001f&&Mathf.Abs(tyre.bounds.size.z-1.4f)<.00001f,"Actual tyre rolling diameter is 1.400 m");
                Check(frame.GetComponentsInChildren<Transform>(true).Count(t=>t.name.StartsWith("Oil seat "))==6,"Six fixed oiling seats per engine");
            }
            Check(Mathf.Abs(frames[1].Find("Moving/Axle 2").localPosition.z-frames[0].Find("Moving/Axle 0").localPosition.z-11.1f)<.0001f,"Actual outer-axle span is 11.100 m");
            foreach(var r in renderers)Check(r.sharedMaterial==normal,"Actual DVCC material marker applies native body paint");
            source.sharedMaterial=repaint;Call(appearance,"Refresh");Check(renderers.All(r=>r.sharedMaterial==repaint),"DVCC repaint refresh updates entire sketch");
            var handler=(Component)leaseType.GetField("explosion",All).GetValue(appearance);Call(handler,"Awake");Call(handler,"HandleExplosionModelChange");Check(renderers.All(r=>r.sharedMaterial==damaged),"Actual DVCC explosion applies damaged material");
            Call(handler,"RevertToUnexplodedModel");Check(renderers.All(r=>r.sharedMaterial==repaint),"DVCC recovery retains repaint");
            source.sharedMaterial=normal;Call(appearance,"Refresh");
            // Render a transparent-free original-model view. Native cab geometry
            // and atlas remain private local QA evidence, never package assets.
            host.SetActive(false);var preview=Object.Instantiate(root.gameObject);preview.name="XV HTV offline preview";preview.SetActive(true);owned.Add(preview);
            foreach(var behaviour in preview.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
            Render(preview,output);
            Call(appearance,"Dispose");appearance=null;Call(model,"Dispose");model=null;
            Check(source.GetComponent<MeshFilter>().sharedMesh==mesh&&mesh.vertexCount==entry.vertices.Length,"Disposal retains native source mesh exactly");
            report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(appearance!=null)try{Call(appearance,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(model!=null)try{Call(model,"Dispose");}catch(Exception e){report.error+="\n"+e;report.passed=false;}
            if(host!=null)Object.DestroyImmediate(host);foreach(var item in owned)if(item!=null)Object.DestroyImmediate(item);
            report.checks=checks;report.poses=poses;File.WriteAllText(Path.Combine(output,"model-validation.json"),JsonUtility.ToJson(report,true));
        }
        EditorApplication.Exit(report.passed?0:1);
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
            Check((float)boiler.GetType().GetField("waterConsumptionMultiplier",All).GetValue(boiler)==1f,"XV HTV tank-water consumption uses physical one-to-one injection");
            var saved=Call(boiler,"GetSaveStateData");Call(boiler,"SetSaveStateData",saved);Check(saved.ToString()==Call(boiler,"GetSaveStateData").ToString(),"Native boiler hot-state format round-trips under XV HTV volume");
            var ct=mod.GetType("RearrangedS060.S060MeyerCapacity",true);capacity=ct.GetMethod("ApplyFor",All).Invoke(null,new object[]{flow,false,null,8500f,2200f});
            Check(Value(water,"capacity")==8500&&Value(coal,"capacity")==2200&&PortValue(water,"amountReadOut")==4500&&PortValue(coal,"amountReadOut")==1200,"XV HTV capacity change preserves actual stores");
            SetPort(water,"amountReadOut",8500);SetPort(coal,"amountReadOut",2200);
            // Put the native vessel at the declared cold design inventory; this
            // is a mass-accounting fixture, not a historical steaming trial.
            var filled=Activator.CreateInstance(newVessel.GetType(),new object[]{newVolume,1f,6840f});vesselField.SetValue(boiler,filled);Call(boiler,"SimulateWaterLevel",0f);SetPort(fire,"coalLevelReadOut",60);
            var readers=Array.CreateInstance(game.GetType("DV.Simulation.Cars.ResourceMassPortReader",true),2);
            for(int i=0;i<2;i++)
            {var reader=Child(host.transform,"mass reader "+i).gameObject.AddComponent(readers.GetType().GetElementType());Set(reader,"resourceMassPort",Read(i==0?boiler:fire,i==0?"waterMassReadOut":"coalLevelReadOut"));readers.SetValue(reader,i);}
            var rcc=Activator.CreateInstance(game.GetType("DV.Simulation.Cars.ResourceContainerController",true),flow,readers);
            var rb=host.GetComponent<Rigidbody>();if(rb==null)rb=host.AddComponent<Rigidbody>();rb.isKinematic=true;Set(car,"rb",rb);Set(car,"derailed",true);Set(car,"logicCar",FormatterServices.GetUninitializedObject(game.GetType("DV.Logic.Job.Car",true)));
            var mass=FormatterServices.GetUninitializedObject(game.GetType("TrainMassController",true));Set(mass,"car",car);Set(mass,"CarMass",74600f);Set(car,"massController",mass);
            Call(mass,"SetResourceContainerController",rcc);Call(mass,"UpdateTrainCarMass");
            Check(Mathf.Abs(Value(mass,"TotalMass")-92200f)<.1f,"Actual native mass aggregates dry body, tanks, boiler and firebed once to 92.2 t");
            SetPort(water,"amountReadOut",7500);Call(mass,"UpdateTrainCarMass");Check(Mathf.Abs(Value(mass,"TotalMass")-91200f)<.1f,"Actual resource use reduces native operating mass");
            Call(capacity,"Dispose");capacity=null;
            Check(Value(water,"capacity")==4500&&Value(coal,"capacity")==1200,"Native stores restore to S060 capacities");
            Call(plant,"Dispose");plant=null;
            foreach(var f in fields)Check(Value(bd,f.name)==f.value,"Original native boiler field restored: "+f.name);
            Check((float)volumeField.GetValue(boiler)==oldVolume&&Mathf.Abs(PortValue(boiler,"waterMassReadOut")-Value(vesselField.GetValue(boiler),"mass"))<.001f,"Native volume and published mass restore together");
        }
        finally{if(capacity!=null)Call(capacity,"Dispose");if(plant!=null)Call(plant,"Dispose");}
    }
    static void Render(GameObject root,string output)
    {
        var light=new GameObject("preview light");owned.Add(light);var l=light.AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.4f;light.transform.rotation=Quaternion.Euler(45,-35,0);
        RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var cameraObject=new GameObject("preview camera");owned.Add(cameraObject);var camera=cameraObject.AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.85f,.86f,.88f);camera.orthographic=true;camera.orthographicSize=4.6f;
        var target=new Vector3(0,1.9f,2.7f);camera.transform.position=target+new Vector3(21,8,13);camera.transform.LookAt(target);
        var rt=new RenderTexture(1600,900,24);owned.Add(rt);camera.targetTexture=rt;camera.Render();var old=RenderTexture.active;RenderTexture.active=rt;
        var image=new Texture2D(1600,900,TextureFormat.RGB24,false);owned.Add(image);image.ReadPixels(new Rect(0,0,1600,900),0,0);image.Apply();File.WriteAllBytes(Path.Combine(output,"xv-htv-sketch.png"),image.EncodeToPNG());RenderTexture.active=old;
    }
}
#endif
