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
public static class DryopeAuthoring
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static readonly List<IDisposable> models=new List<IDisposable>();
    static string output;
    static int checks;
    [Serializable] class Report{public bool passed;public int checks,meshes;public string runtimeSha256,dryopeBundleSha256,meyerBundleSha256,error;}
    [Serializable] class Geometry {public string runtimeSha256,movingFrameHash;public Vector3 rearFrameCarPosition;public Part[] meshes;}
    [Serializable] class Part{public string name,role;public Vector3[] vertices,normals;public Vector2[] uv;public Vector4[] tangents;public int[] triangles;}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);checks++;}
    static string Hash(string p){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(File.ReadAllBytes(p))).Replace("-","");}
    public static Assembly Resolve(object sender,ResolveEventArgs args)
    {
        string file=new AssemblyName(args.Name).Name+".dll";
        string game=@"B:\SteamLibrary\steamapps\common\Derail Valley";
        foreach(string dir in new[]{"DerailValley_Data/Managed","DerailValley_Data/Managed/UnityModManager","Mods/DVCarChanger","Mods/DVLangHelper"})
        {var p=Path.Combine(game,dir,file);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;
    }
    public static void Run()
    {
        output=Environment.GetEnvironmentVariable("DRYOPE_OUTPUT");Directory.CreateDirectory(output);
        AppDomain.CurrentDomain.AssemblyResolve+=Resolve;
        string runtime=Environment.GetEnvironmentVariable("DRYOPE_RUNTIME");var report=new Report{runtimeSha256=Hash(runtime)};
        GameObject root=null;AssetBundle reopened=null;
        try
        {
            var mod=Assembly.LoadFrom(runtime);var modelType=mod.GetType("RearrangedS060.S060DryopeModel",true);
            const string folder="Assets/Dryope";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
            var placeholder=new Material(Shader.Find("Standard")){name="Dryope native iron placeholder"};Save(placeholder,folder+"/NativeIron.mat");
            // Reuse the Shay's actual original finish, including its generated oil/grime map.
            var finish=mod.GetType("RearrangedS060.S060ShayFinish",true);
            var steel=(Material)finish.GetMethod("Steel",All).Invoke(null,new object[]{placeholder});
            Save(steel.mainTexture,folder+"/OriginalShayGrime.asset");Save(steel,folder+"/ShaySteel.mat");
            root=new GameObject("Dryope machinery");var lods=new List<LOD>();
            for(int level=0;level<2;level++)
            {
                var model=Activator.CreateInstance(modelType,true);models.Add((IDisposable)model);
                var g=(GameObject)modelType.GetMethod("Build",All).Invoke(model,new object[]{root.transform,placeholder,level==0?24:12});g.name="LOD"+level;
                Combine(g.transform.Find("Fixed"),"Dryope fixed frame, cylinders and gearcase",f=>!f.name.StartsWith("Brake shoe "));
                var placeholders=g.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh==null).ToArray();
                Check(placeholders.Length==6&&placeholders.All(f=>f.name.StartsWith("Native S060 driver ")),"Six native wheel placeholders per LOD");
                foreach(var f in placeholders)Mark(f.gameObject);
                var filters=g.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null).ToArray();
                for(int i=0;i<filters.Length;i++)
                {
                    var f=filters[i];var mesh=Object.Instantiate(f.sharedMesh);mesh.name=f.name;Save(mesh,folder+"/L"+level+"_"+i.ToString("D3")+".asset");f.sharedMesh=mesh;
                    Check(mesh.vertexCount>0&&mesh.normals.Length==mesh.vertexCount&&mesh.tangents.Length==mesh.vertexCount,"Complete mesh attributes");
                    var v=mesh.vertices;var uv=mesh.uv;var triangles=mesh.triangles;
                    for(int t=0;t<triangles.Length;t+=3)
                    {
                        int a=triangles[t],b=triangles[t+1],c=triangles[t+2];if(Vector3.Cross(v[b]-v[a],v[c]-v[a]).sqrMagnitude<1e-14)continue;
                        var ab=uv[b]-uv[a];var ac=uv[c]-uv[a];Check(Math.Abs(ab.x*ac.y-ab.y*ac.x)>1e-12,"Nondegenerate native material UVs");
                    }
                    bool machined=f.transform.parent.name=="Moving"||f.name.StartsWith("Driven gear ");
                    if(machined)f.GetComponent<Renderer>().sharedMaterial=steel;
                    Mark(f.gameObject,!machined);report.meshes++;
                }
                lods.Add(new LOD(level==0?.10f:.015f,g.GetComponentsInChildren<Renderer>(true)));
            }
            root.AddComponent<LODGroup>().SetLODs(lods.ToArray());root.GetComponent<LODGroup>().RecalculateBounds();
            var motion=root.AddComponent(mod.GetType("RearrangedS060.S060DryopeMotion",true));motion.GetType().GetMethod("BindGeometry",All).Invoke(motion,null);
            // Export rest transforms, not runtime scripts; conversion installs the sole motion owner.
            Object.DestroyImmediate(motion);
            string prefab=folder+"/dryope.prefab";PrefabUtility.SaveAsPrefabAsset(root,prefab);AssetDatabase.SaveAssets();
            BuildPipeline.BuildAssetBundles(output,new[]{new AssetBundleBuild{assetBundleName="dryope_machinery",assetNames=new[]{prefab}}},BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.StandaloneWindows64);
            reopened=AssetBundle.LoadFromFile(Path.Combine(output,"dryope_machinery"));var loaded=reopened.LoadAsset<GameObject>("assets/dryope/dryope.prefab");
            Check(loaded.GetComponentsInChildren<MeshFilter>(true).Count(f=>f.sharedMesh!=null)==report.meshes,"Reopened original machinery meshes");
            Check(loaded.GetComponentsInChildren<MeshFilter>(true).Count(f=>f.sharedMesh==null&&f.name.StartsWith("Native S060 driver "))==12,"Native wheel geometry remains unbundled");
            Check(reopened.LoadAllAssets<Texture>().All(t=>t.name=="S060 Shay grime")&&reopened.LoadAllAssets<AudioClip>().Length==0,"Only the original generated Shay grime map; no game textures or audio");
            Check(loaded.GetComponentsInChildren<Rigidbody>(true).Length==0&&loaded.GetComponentsInChildren<Collider>(true).Length==0,"Native physical ownership retained");
            report.dryopeBundleSha256=Hash(Path.Combine(output,"dryope_machinery"));reopened.Unload(true);reopened=null;
            RepairMeyer();report.meyerBundleSha256=Hash(Path.Combine(output,"meyer_bodywork"));report.passed=true;
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(reopened!=null)reopened.Unload(true);if(root!=null)Object.DestroyImmediate(root);
            foreach(var m in models)m.Dispose();models.Clear();report.checks=checks;
            File.WriteAllText(Path.Combine(output,"authoring-validation.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.passed?0:1);
        }
    }
    static void Save(Object value,string path){if(AssetDatabase.LoadMainAssetAtPath(path)!=null)AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(value,path);}
    static void Mark(GameObject go,bool nativeBody=true)
    {
        var common=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="CarChanger.Common");
        var use=common.GetType("CarChanger.Common.Components.UseDefaultMaterial",true);var swap=common.GetType("CarChanger.Common.Components.SwapMaterialOnExplosion",true);var material=common.GetType("CarChanger.Common.SourceMaterial",true);
        if(nativeBody){var u=go.AddComponent(use);use.GetField("Material").SetValue(u,Enum.Parse(material,"Body"));}
        var x=go.AddComponent(swap);swap.GetField("DefaultMaterial").SetValue(x,Enum.Parse(material,"BodyExploded"));swap.GetField("AffectedGameObjects").SetValue(x,new[]{go});
    }
    static void Combine(Transform root,string name,Func<MeshFilter,bool> take)
    {
        var filters=root.GetComponentsInChildren<MeshFilter>(true).Where(take).ToArray();
        var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
        mesh.CombineMeshes(filters.Select(f=>new CombineInstance{mesh=f.sharedMesh,transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray(),true,true);
        var material=filters[0].GetComponent<Renderer>().sharedMaterial;
        foreach(var f in filters)Object.DestroyImmediate(f.gameObject);
        var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=material;
    }
    static void RepairMeyer()
    {
        var native=JsonUtility.FromJson<Geometry>(File.ReadAllText(Environment.GetEnvironmentVariable("S060_NATIVE_PREVIEW"))).meshes.Single(m=>m.name=="s060_body");
        var old=JsonUtility.FromJson<Geometry>(File.ReadAllText(Environment.GetEnvironmentVariable("MEYER_GEOMETRY")));
        var mod=Assembly.LoadFrom(Environment.GetEnvironmentVariable("DRYOPE_RUNTIME"));
        var host=new GameObject("Private Meyer authoring fixture");
        var body=new GameObject("s060_body");body.transform.SetParent(host.transform,false);
        var nativeMesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=native.vertices,uv=native.uv,triangles=native.triangles};
        nativeMesh.RecalculateNormals();body.AddComponent<MeshFilter>().sharedMesh=nativeMesh;
        var nativeMaterial=new Material(Shader.Find("Standard"));body.AddComponent<MeshRenderer>().sharedMaterial=nativeMaterial;
        var rear=new GameObject("Rear native frame fixture").transform;rear.SetParent(host.transform,false);rear.localPosition=old.rearFrameCarPosition;
        foreach(var name in new[]{"[Attached rear platform]","[Meyer rear pannier L]","[Meyer rear pannier R]","[Period rear chassis]"})new GameObject(name).transform.SetParent(rear,false);
        IDisposable owner=null;GameObject root=null;
        const string folder="Assets/MeyerBodyworkPrototype";Directory.CreateDirectory(folder);AssetDatabase.Refresh();
        var material=new Material(Shader.Find("Standard")){name="Meyer native body placeholder"};Save(material,folder+"/RepairNative.mat");
        var canvas=new Material(Shader.Find("Standard")){name="Meyer original canvas",color=new Color(.17f,.11f,.07f)};canvas.SetFloat("_Metallic",0);canvas.SetFloat("_Glossiness",.12f);Save(canvas,folder+"/RepairCanvas.mat");
        try
        {
            var type=mod.GetType("RearrangedS060.S060MeyerBodywork",true);
            owner=(IDisposable)type.GetMethod("BuildAuthored",All).Invoke(null,new object[]{host.transform,host.transform,rear});
            var source=(Transform)type.GetProperty("Root",All).GetValue(owner,null);
            var sources=source.GetComponentsInChildren<MeshFilter>(true).Concat(rear.GetComponentsInChildren<MeshFilter>(true)).ToArray();
            Check(sources.Length==10,"Exact 0.3.2 bodywork, rear frame and four drawgear meshes");
            root=new GameObject("Meyer DVCC bodywork and drawgear");
            var moving=new GameObject("Rear unit visuals").transform;moving.SetParent(root.transform,false);moving.localPosition=old.rearFrameCarPosition;
            var data=new Geometry{runtimeSha256=Hash(Environment.GetEnvironmentVariable("DRYOPE_RUNTIME")),rearFrameCarPosition=old.rearFrameCarPosition,meshes=new Part[sources.Length]};
            for(int i=0;i<sources.Length;i++)
            {
                var f=sources[i];var mesh=Object.Instantiate(f.sharedMesh);mesh.name=f.name;
                Save(mesh,folder+"/Merge032_"+i+".asset");
                bool isRear=f.transform.IsChildOf(rear), tarp=f.name=="Meyer R2 hopper tarpaulin";
                var go=new GameObject(f.name);go.transform.SetParent(isRear?moving:root.transform,false);
                var parent=isRear?rear:source;
                go.transform.localPosition=parent.InverseTransformPoint(f.transform.position);
                go.transform.localRotation=Quaternion.Inverse(parent.rotation)*f.transform.rotation;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=tarp?canvas:material;if(!tarp)Mark(go);
                data.meshes[i]=new Part{name=f.name,role=tarp?"canvas":isRear?"rear_native_body":"native_body",vertices=mesh.vertices,normals=mesh.normals,uv=mesh.uv,tangents=mesh.tangents,triangles=mesh.triangles};
                Check(mesh.uv.SequenceEqual(f.sharedMesh.uv)&&mesh.vertices.SequenceEqual(f.sharedMesh.vertices),"Exact 0.3.2 geometry and clean tank paint UVs: "+f.name);
            }
            data.movingFrameHash=(string)typeof(CarChangerBodyworkNativeAudit).GetMethod("MeshSignature",All).Invoke(null,new object[]{sources.Single(f=>f.name=="Meyer rear plate frame and spring saddles").sharedMesh});
            Check(root.GetComponentsInChildren<Renderer>().Length==10&&root.GetComponentsInChildren<Collider>().Length==0,"All ten visual parts retained under DVCC; no added physics");
            PrefabUtility.SaveAsPrefabAsset(root,folder+"/meyer_bodywork.prefab");AssetDatabase.SaveAssets();
            BuildPipeline.BuildAssetBundles(output,new[]{new AssetBundleBuild{assetBundleName="meyer_bodywork",assetNames=new[]{folder+"/meyer_bodywork.prefab"}}},BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.StandaloneWindows64);
            var json=JsonUtility.ToJson(data,true);File.WriteAllText(Path.Combine(output,"authored-geometry.json"),json);File.WriteAllText(Path.Combine(output,"source-geometry.json"),json);
            var reopened=AssetBundle.LoadFromFile(Path.Combine(output,"meyer_bodywork"));
            try{Check(reopened.LoadAllAssets<Texture>().Length==0,"Meyer bundle excludes native textures");Check(reopened.LoadAsset<GameObject>("assets/meyerbodyworkprototype/meyer_bodywork.prefab").GetComponentsInChildren<MeshFilter>(true).Length==10,"Reopened complete Meyer assembly");}finally{reopened.Unload(true);}
        }
        finally{if(root!=null)Object.DestroyImmediate(root);owner?.Dispose();Object.DestroyImmediate(host);Object.DestroyImmediate(nativeMesh);Object.DestroyImmediate(nativeMaterial);}
    }
}
#endif
