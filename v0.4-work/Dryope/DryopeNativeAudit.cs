#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;
public static class DryopeNativeAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    [Serializable] class Part{public string name;public Vector3[] vertices,normals;public Vector2[] uv;public int[] triangles;}
    [Serializable] class Native{public Part[] meshes;}
    [Serializable] class Report{public bool passed;public int checks,phases,contacts;public string error,runtimeSha256,bundleSha256;public string limits="Inactive native-car CC lifecycle; actual authored mesh and motion sweeps. No loaded rail scene, live servicing or gameplay acceptance.";}
    static int checks;static readonly List<string> issues=new List<string>();
    static object Call(object o,string m,params object[] a)=>o.GetType().GetMethod(m,All).Invoke(o,a);
    static object Static(Type t,string m,params object[] a)=>t.GetMethod(m,All).Invoke(null,a);
    static void Check(bool ok,string text){if(!ok)throw new Exception(text);checks++;}
    static string Hash(string p){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-","");}
    public static void Run()
    {
        string output=Environment.GetEnvironmentVariable("DRYOPE_OUTPUT"),runtime=Environment.GetEnvironmentVariable("DRYOPE_RUNTIME"),stage=Environment.GetEnvironmentVariable("DRYOPE_STAGE");Directory.CreateDirectory(output);
        var report=new Report{runtimeSha256=Hash(runtime),bundleSha256=Hash(Path.Combine(stage,"assets/Dryope/dryope_machinery"))};
        GameObject host=null,view=null,bodyView=null;object lease=null,conversion=null;
        AppDomain.CurrentDomain.AssemblyResolve+=DryopeAuthoring.Resolve;
        try
        {
            File.WriteAllText(Path.Combine(output,"progress.txt"),"Loading actual assemblies");
            var mod=Assembly.LoadFrom(runtime);var game=Assembly.LoadFrom(@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed\Assembly-CSharp.dll");var cc=Assembly.LoadFrom(@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger\CarChanger.Game.dll");
            mod.GetType("RearrangedS060.Main",true).GetProperty("ModPath",All).GetSetMethod(true).Invoke(null,new object[]{stage});
            host=new GameObject("Dryope inactive native fixture");host.SetActive(false);var car=host.AddComponent(game.GetType("TrainCar",true));
            var body=new GameObject("LocoS060_Body");body.transform.SetParent(host.transform,false);
            var data=JsonUtility.FromJson<Native>(File.ReadAllText(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW"))).meshes.Single(m=>m.name=="s060_body");
            var mesh=new Mesh{name="Exact native S060 body, local QA only",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=data.vertices,uv=data.uv,triangles=data.triangles};mesh.RecalculateNormals();mesh.RecalculateBounds();
            var sourceObject=new GameObject("s060_body");sourceObject.transform.SetParent(body.transform,false);sourceObject.AddComponent<MeshFilter>().sharedMesh=mesh;var source=sourceObject.AddComponent<MeshRenderer>();
            var normal=new Material(Shader.Find("Standard"));var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")),"native-preview-atlas.png")));normal.mainTexture=texture;normal.SetFloat("_Metallic",.35f);normal.SetFloat("_Glossiness",.25f);source.sharedMaterial=normal;
            var alternative=new Material(normal){color=new Color(.7f,.85f,1)};var damaged=new Material(normal){color=Color.black};
            var helper=typeof(CarChangerBodyworkNativeAudit);helper.GetField("cc",All).SetValue(null,cc);
            Static(helper,"SetupLivery",car,damaged);Static(helper,"PrepareNativeExplosionManager",host);
            var prefab=(GameObject)Static(mod.GetType("RearrangedS060.S060DryopeAssets",true),"Resolve");
            var adapter=mod.GetType("RearrangedS060.S060CarChangerBodywork",true);
            File.WriteAllText(Path.Combine(output,"progress.txt"),"Attaching CC machinery");
            lease=Static(adapter,"AttachPrefab",car,body.transform,prefab,"Dryope machinery");
            File.WriteAllText(Path.Combine(output,"progress.txt"),"Testing native lifecycle");
            var root=(Transform)adapter.GetProperty("Root",All).GetValue(lease,null);var renderers=root.GetComponentsInChildren<MeshRenderer>(true);
            var wheelData=JsonUtility.FromJson<Native>(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW")),"dryope-native-wheels.json"))).meshes;
            Mesh NativeWheel(string name)
            {
                var part=wheelData.Single(p=>p.name==name);
                var result=new Mesh{name=name,vertices=part.vertices,normals=part.normals,uv=part.uv,triangles=part.triangles};result.RecalculateBounds();result.RecalculateTangents();return result;
            }
            var nearWheel=NativeWheel("s060_Wheels_02");var farWheel=NativeWheel("s060_Wheels_02_LOD1");
            var wheelBinder=mod.GetType("RearrangedS060.S060DryopeWheels",true);
            Static(wheelBinder,"Bind",root,nearWheel,farWheel);
            float radialScale=.60f/.712128f;
            for(int lod=0;lod<2;lod++)
            {
                var filters=root.Find("LOD"+lod).GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name.StartsWith("Native S060 driver ")).ToArray();
                Check(filters.Length==6&&filters.All(f=>f.sharedMesh==(lod==0?nearWheel:farWheel)),"Both LODs alias exact native wheel meshes and UVs");
                Check(filters.All(f=>Math.Abs(Math.Abs(f.transform.localScale.x)-1)<.00001&&Math.Abs(f.transform.localScale.y-radialScale)<.00001&&Math.Abs(f.transform.localScale.z-radialScale)<.00001),"Native wheel width/gauge retained with radial-only scaling");
            }
            var steel=renderers.Where(r=>r.transform.parent.name=="Moving"||r.name.StartsWith("Driven gear ")).ToArray();var painted=renderers.Except(steel).ToArray();
            Check(renderers.Length==72&&painted.All(r=>r.sharedMaterial==normal),"Actual CC material processor assigns the body finish including native wheels");
            Check(steel.Length==46&&steel.All(r=>r.sharedMaterial.mainTexture!=null&&Math.Abs(r.sharedMaterial.color.r-.34f)<.001&&Math.Abs(r.sharedMaterial.GetFloat("_Metallic")-.75f)<.001&&Math.Abs(r.sharedMaterial.GetFloat("_Glossiness")-.42f)<.001),"Detailed moving gear uses the actual lighter Shay steel finish in both LODs");
            var steelMaterial=steel[0].sharedMaterial;
            source.sharedMaterial=alternative;Call(lease,"Refresh");Check(painted.All(r=>r.sharedMaterial==alternative)&&steel.All(r=>r.sharedMaterial==steelMaterial),"Repaint retains lighter machined gear");
            var explosion=adapter.GetField("explosion",All).GetValue(lease);Call(explosion,"Awake");Call(explosion,"HandleExplosionModelChange");Check(renderers.All(r=>r.sharedMaterial==damaged),"Native explosion updates machinery");Call(explosion,"RevertToUnexplodedModel");Check(painted.All(r=>r.sharedMaterial==alternative)&&steel.All(r=>r.sharedMaterial==steelMaterial),"Native recovery restores both body and Shay steel");
            source.sharedMaterial=normal;Call(lease,"Refresh");
            Check(host.GetComponentsInChildren(cc.GetType("CarChanger.Game.Components.AppliedChange",true),true).Length==0,"No second vehicle selection or save authority");
            Check(root.GetComponentsInChildren<Rigidbody>(true).Length==0,"Authored presentation adds no physical owner");
            File.WriteAllText(Path.Combine(output,"progress.txt"),"Preparing native body and render clone");
            conversion=Activator.CreateInstance(mod.GetType("RearrangedS060.S060Dryope",true),true);Call(conversion,"RelieveShell",body.transform);
            // The preview mesh is the native combined shell; LMS separates cylinders/brakes at runtime.
            var relieved=sourceObject.GetComponent<MeshFilter>().sharedMesh;var vv=relieved.vertices;
            bool Split(Vector3 p)=>Mathf.Abs(p.x)>=.77f&&p.y<=1.57f&&p.z>=2.55f&&p.z<=3.7f;
            var tris=relieved.triangles;var keep=new List<int>();for(int i=0;i<tris.Length;i+=3)if(!Enumerable.Range(0,3).All(k=>Split(vv[tris[i+k]]))){keep.Add(tris[i]);keep.Add(tris[i+1]);keep.Add(tris[i+2]);}
            var preview=Object.Instantiate(relieved);preview.triangles=keep.ToArray();
            bodyView=new GameObject("Native body preview, not shipped");bodyView.AddComponent<MeshFilter>().sharedMesh=preview;bodyView.AddComponent<MeshRenderer>().sharedMaterial=normal;
            view=Object.Instantiate(root.gameObject);view.name="Dryope actual authored machinery preview";view.SetActive(true);view.GetComponent<LODGroup>().ForceLOD(0);
            // Preview clone uses final processed native materials, without running duplicated CC handlers.
            foreach(var script in view.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(script);
            var motion=view.AddComponent(mod.GetType("RearrangedS060.S060DryopeMotion",true));Call(motion,"BindGeometry");
            File.WriteAllText(Path.Combine(output,"progress.txt"),"Testing actual linkage");
            var frame=view.transform.Find("LOD0/Moving");
            Call(motion,"ApplyPose",.5);
            Check(Vector3.Distance(frame.Find("Axle 0").localRotation*Vector3.up,Quaternion.AngleAxis(90,Vector3.right)*Vector3.up)<.00001,"Wheel direction matches the native S060 convention");
            Call(motion,"ApplyPose",0);
            var axis=Enumerable.Range(0,3).Select(i=>frame.Find("Axle "+i)).ToArray();
            foreach(int side in new[]{-1,1})
            {
                double phase=side<0?.75:0;Call(motion,"ApplyPose",phase);
                float forward=frame.Find("Crosshead "+side).localPosition.z;
                Call(motion,"ApplyPose",phase+.5);
                Check(Math.Abs(forward-frame.Find("Crosshead "+side).localPosition.z-.3556f)<.00001,"Actual piston travel matches the 14-inch simulated stroke");
            }
            Call(motion,"ApplyPose",0);
            Check(Math.Abs(axis[2].position.z-axis[0].position.z-2.70f)<.00001,"Coupled wheelbase accommodates larger drivers and brake shoes");
            Check(axis.All(t=>Math.Abs(t.position.y-.60f)<.00001),"Three driver axes at calibrated radius");
            foreach(var axle in axis)
            {
                var wheel=axle.Find("Native S060 driver 1");
                Check(Math.Abs(wheel.TransformVector(Vector3.up*.712128f).magnitude-.60f)<.00001,"Native calibrated rolling diameter is scaled to 1.2 m");
            }
            var fixedFilter=view.transform.Find("LOD0/Fixed/Dryope fixed frame, cylinders and gearcase").GetComponent<MeshFilter>();
            // The rods occupy outboard lanes. Reject fixed faces wholly outside
            // those lanes before exact triangle tests; assert the bounds below.
            var rodRegions=new[]{new Bounds(new Vector3(-1.20f,1f,1f),new Vector3(.70f,4f,8f)),new Bounds(new Vector3(1.20f,1f,1f),new Vector3(.70f,4f,8f))};
            var fixedShells=rodRegions.Select(r=>new SteamMeshContact.Shell(fixedFilter,view.transform,r)).ToArray();
            var shoes=view.transform.Find("LOD0/Fixed").GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith("Brake shoe ")).ToArray();
            Check(view.transform.Find("LOD0/Fixed").Cast<Transform>().Count(t=>t.name.StartsWith("Oil seat "))==6,"Six accessible native circuit seats");
            var region=new Bounds(new Vector3(0,1.05f,.70f),new Vector3(2.6f,1.4f,4.8f));
            var bodyShell=new SteamMeshContact.Shell(bodyView.GetComponent<MeshFilter>(),view.transform,region);
            foreach(double turn in Enumerable.Range(0,65).Select(i=>i/32.0).Concat(Enumerable.Range(0,65).Select(i=>-i/32.0)))
            {
                Call(motion,"ApplyPose",turn);report.phases++;
                Check(Vector3.Distance(frame.Find("Crankshaft").localRotation*Vector3.forward,Quaternion.AngleAxis((float)(-turn*360),Vector3.right)*Vector3.forward)<.00001,"Detailed shaft couplings rotate with the crank, opposite the reduced axle");
                Check(Quaternion.Angle(frame.Find("Crank pinion 24 teeth").localRotation,frame.Find("Crankshaft").localRotation)<.001,"Visible pinion follows crankshaft in both directions");
                if(report.phases%16==0)File.WriteAllText(Path.Combine(output,"progress.txt"),"phase "+report.phases);
                foreach(int side in new[]{-1,1})
                {
                    var frontBoss=new SteamMeshContact.Shell(frame.Find("Rod boss "+side+" 2").GetComponent<MeshFilter>(),view.transform);
                    var shaftShell=new SteamMeshContact.Shell(frame.Find("Crankshaft").GetComponent<MeshFilter>(),view.transform);
                    if(frontBoss.Intersects(shaftShell,out string shaftContact))issues.Add("native pin/shaft phase="+turn+" "+shaftContact);
                    var frontWheel=new SteamMeshContact.Shell(axis[2].Find("Native S060 driver "+side).GetComponent<MeshFilter>(),view.transform);
                    if(frontWheel.Intersects(shaftShell,out shaftContact))issues.Add("native wheel/shaft phase="+turn+" "+shaftContact);
                    checks++;
                    var rod=frame.Find("Main rod "+side);var head=frame.Find("Crosshead "+side);
                    Check(Vector3.Distance(rod.TransformPoint(Vector3.up),head.position)<.00001,"Actual main rod reaches crosshead");
                    Check(Math.Abs(Vector3.Distance(rod.position,head.position)-.4f)<.00001,"Actual connecting rod maintains length");
                    Check(Math.Abs(head.localPosition.y-1.05f)<.00001,"Crosshead stays on enlarged cylinder axis");
                    Check(Vector3.Distance(frame.Find("Main bearing "+side).position,rod.position)<.00001,"Circular big-end bearing follows its crank pin without stretch");
                    var coupling=frame.Find("Coupling rod "+side);
                    for(int i=0;i<3;i++)
                    {
                        // Native middle-wheel pin centre; rod sits on its native coupling plane.
                        var nativeWheel=axis[i].Find("Native S060 driver "+side);
                        var pin=nativeWheel.TransformPoint(new Vector3(.94f,-.33535485f,0));
                        var expected=Vector3.Lerp(coupling.position,coupling.TransformPoint(Vector3.up),i/2f);
                        Check(Vector3.Distance(pin,expected)<.00001,"Each wheel pin lies on the actual coupled rod");
                    }
                    foreach(string name in new[]{"Main rod "+side,"Coupling rod "+side,"Crank web "+side,"Main bearing "+side})
                    {
                        var filter=frame.Find(name).GetComponent<MeshFilter>();var movingShell=new SteamMeshContact.Shell(filter,view.transform);
                        int lane=side<0?0:1;
                        Check(rodRegions[lane].Contains(movingShell.Bounds.min)&&rodRegions[lane].Contains(movingShell.Bounds.max),"Exact rod sweep remains inside fixed-face rejection region");
                        if(movingShell.Intersects(bodyShell,out string contact))issues.Add("phase="+turn+" "+contact);
                        if(movingShell.Intersects(fixedShells[lane],out contact))issues.Add("phase="+turn+" "+contact);
                    }
                }
            }
            for(int pose=0;pose<32;pose++)
            {
                Call(motion,"ApplyPose",pose/16.0);
                for(int i=0;i<3;i++)foreach(var shoe in shoes)
                {
                    foreach(var nativeWheel in axis[i].GetComponentsInChildren<MeshFilter>())
                    {
                        var wheelShell=new SteamMeshContact.Shell(nativeWheel,view.transform);
                        if(wheelShell.Intersects(new SteamMeshContact.Shell(shoe,view.transform),out string contact))issues.Add("wheel/brake phase="+pose+" "+contact);
                        checks++;
                    }
                }
            }
            // A complete tooth-mesh period at fine sub-tooth increments, in both
            // authored LODs. The complete meshes are tested, not schematic circles.
            for(int lod=0;lod<2;lod++)for(int pose=0;pose<=48;pose++)
            {
                Call(motion,"ApplyPose",pose/(48.0*24));
                var moving=view.transform.Find("LOD"+lod+"/Moving");
                var pinion=new SteamMeshContact.Shell(moving.Find("Crank pinion 24 teeth").GetComponent<MeshFilter>(),view.transform);
                var gear=new SteamMeshContact.Shell(moving.Find("Axle 2/Driven gear 48 teeth").GetComponent<MeshFilter>(),view.transform);
                if(gear.Intersects(pinion,out string contact))issues.Add("gear mesh LOD="+lod+" phase="+pose+" "+contact);
                checks++;
            }
            issues.AddRange(CrankClearance(view,motion,output));
            report.contacts=issues.Count;File.WriteAllLines(Path.Combine(output,"contacts.txt"),issues);
            Call(motion,"ApplyPose",.17);
            Render(Path.Combine(output,"side.png"),new Vector3(12,2,.0f),new Vector3(0,1.8f,0),4.65f);
            Render(Path.Combine(output,"front-quarter.png"),new Vector3(9,5,10),new Vector3(0,1.8f,.5f),4.65f);
            Render(Path.Combine(output,"mechanism.png"),new Vector3(6,2.1f,5),new Vector3(0,.75f,1),2.5f);
            bodyView.SetActive(false);Render(Path.Combine(output,"mechanism-only.png"),new Vector3(7,3,6),new Vector3(0,.75f,1),2.5f);bodyView.SetActive(true);
            Call(lease,"Dispose");lease=null;Check(root==null,"CC removal destroys the owned machinery");
            Call(conversion,"RestoreShell");Check(sourceObject.GetComponent<MeshFilter>().sharedMesh==mesh,"Switch-away restores exact original shell mesh");
            lease=Static(adapter,"AttachPrefab",car,body.transform,prefab,"Dryope machinery");Static(wheelBinder,"Bind",(Transform)adapter.GetProperty("Root",All).GetValue(lease,null),nearWheel,farWheel);Call(lease,"Refresh");Call(lease,"Dispose");lease=null;
            Check(nearWheel!=null&&farWheel!=null,"Switch-away leaves shared native wheel assets intact");
            Check(host.GetComponentsInChildren(adapter,true).Length==0,"Repeated attach/remove leaves no presentation lease");
            Check(report.contacts==0,"No sampled main/coupling/crank rod contact with retained native shell");report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(lease!=null)((IDisposable)lease).Dispose();if(conversion!=null)Call(conversion,"RestoreShell");
            if(view!=null)Object.DestroyImmediate(view);if(bodyView!=null)Object.DestroyImmediate(bodyView);if(host!=null)Object.DestroyImmediate(host);
            report.checks=checks;File.WriteAllText(Path.Combine(output,"dryope-validation.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.passed?0:1);
        }
    }
    static List<string> CrankClearance(GameObject view,Component motion,string output)
    {
        var contacts=new List<string>();int samples=0;
        for(int lod=0;lod<2;lod++)for(int pose=0;pose<=128;pose++)
        {
            double turn=(pose-64)/32.0;Call(motion,"ApplyPose",turn);
            var moving=view.transform.Find("LOD"+lod+"/Moving");
            foreach(int side in new[]{-1,1})
            {
                var rod=new SteamMeshContact.Shell(moving.Find("Main rod "+side).GetComponent<MeshFilter>(),view.transform);
                foreach(string name in new[]{"Crank web "+side,"Crankshaft","Crank pinion 24 teeth"})
                {
                    var other=new SteamMeshContact.Shell(moving.Find(name).GetComponent<MeshFilter>(),view.transform);
                    if(rod.Intersects(other,out string hit))contacts.Add("crank clearance LOD="+lod+" phase="+turn+" "+hit);
                    samples++;
                }
            }
        }
        checks+=samples;
        File.WriteAllLines(Path.Combine(output,"crank-clearance-contacts.txt"),contacts);
        File.WriteAllText(Path.Combine(output,"crank-clearance.txt"),"Samples="+samples+"; contacts="+contacts.Count);
        return contacts;
    }
    public static void PreviewMotion()
    {
        string output=Environment.GetEnvironmentVariable("DRYOPE_OUTPUT");Directory.CreateDirectory(output);
        AppDomain.CurrentDomain.AssemblyResolve+=DryopeAuthoring.Resolve;
        GameObject view=null;
        try
        {
            var mod=Assembly.LoadFrom(Environment.GetEnvironmentVariable("DRYOPE_RUNTIME"));
            mod.GetType("RearrangedS060.Main",true).GetProperty("ModPath",All).GetSetMethod(true).Invoke(null,new object[]{Environment.GetEnvironmentVariable("DRYOPE_STAGE")});
            var prefab=(GameObject)Static(mod.GetType("RearrangedS060.S060DryopeAssets",true),"Resolve");
            view=Object.Instantiate(prefab);view.SetActive(true);view.GetComponent<LODGroup>().ForceLOD(0);
            string qa=Path.GetDirectoryName(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW"));
            var parts=JsonUtility.FromJson<Native>(File.ReadAllText(Path.Combine(qa,"dryope-native-wheels.json"))).meshes;
            Mesh Wheel(string name){var p=parts.Single(part=>part.name==name);var m=new Mesh{name=name,vertices=p.vertices,normals=p.normals,uv=p.uv,triangles=p.triangles};m.RecalculateBounds();return m;}
            Static(mod.GetType("RearrangedS060.S060DryopeWheels",true),"Bind",view.transform,Wheel("s060_Wheels_02"),Wheel("s060_Wheels_02_LOD1"));
            var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(Path.Combine(qa,"native-preview-atlas.png")));
            var native=new Material(Shader.Find("Standard"));native.mainTexture=texture;native.SetFloat("_Metallic",.35f);native.SetFloat("_Glossiness",.25f);
            foreach(var r in view.GetComponentsInChildren<MeshRenderer>(true))if(r.transform.parent.name!="Moving"&&!r.name.StartsWith("Driven gear "))r.sharedMaterial=native;
            foreach(var script in view.GetComponentsInChildren<MonoBehaviour>(true))Object.DestroyImmediate(script);
            var motion=view.AddComponent(mod.GetType("RearrangedS060.S060DryopeMotion",true));Call(motion,"BindGeometry");
            if(Environment.GetEnvironmentVariable("DRYOPE_CRANK_ONLY")=="1")
            {var contacts=CrankClearance(view,motion,output);EditorApplication.Exit(contacts.Count==0?0:1);return;}
            // 0.4 tooth pitch per frame avoids a whole-tooth stroboscopic freeze.
            for(int i=0;i<120;i++)
            {
                Call(motion,"ApplyPose",i/60.0);
                Render(Path.Combine(output,"motion-"+i.ToString("D3")+".png"),new Vector3(8,2.1f,4.5f),new Vector3(0,1f,1.9f),1.13f,700,500);
            }
            File.WriteAllText(Path.Combine(output,"motion-preview.txt"),"Actual staged meshes and production motion; two crank turns / one wheel turn. 120 frames; display at 20 fps, about 0.45x the 5 km/h reference. Not gameplay.");
            EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        finally{if(view!=null)Object.DestroyImmediate(view);}
    }
    static void Render(string path,Vector3 eye,Vector3 target,float size,int width=1800,int height=1000)
    {
        var cameraGo=new GameObject("Preview camera");var lightGo=new GameObject("Preview key");var fillGo=new GameObject("Preview fill");
        var camera=cameraGo.AddComponent<Camera>();camera.transform.position=eye;camera.transform.LookAt(target);camera.orthographic=true;camera.orthographicSize=size;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.12f,.14f,.17f);
        var key=lightGo.AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.25f;key.transform.rotation=Quaternion.Euler(45,-45,0);
        var fill=fillGo.AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.7f;fill.transform.rotation=Quaternion.Euler(25,140,0);RenderSettings.ambientLight=new Color(.55f,.55f,.55f);
        var rt=new RenderTexture(width,height,24);camera.targetTexture=rt;camera.Render();var previous=RenderTexture.active;RenderTexture.active=rt;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(path,image.EncodeToPNG());RenderTexture.active=previous;camera.targetTexture=null;
        Object.DestroyImmediate(image);Object.DestroyImmediate(rt);Object.DestroyImmediate(cameraGo);Object.DestroyImmediate(lightGo);Object.DestroyImmediate(fillGo);
    }
}
#endif
