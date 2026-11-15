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

public static class FairlieCarChangerAuthoring
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    const string Folder="Assets/FairlieBodywork";
    [Serializable] class Report{public bool passed,nativeAssetsExcluded,geometryPreserved;public int meshes;public string error,runtimeSha256,bundleSha256;}
    public static string MeshHash(Mesh mesh)
    {
        using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
        {
            foreach(var p in mesh.vertices){writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);}
            foreach(var p in mesh.normals){writer.Write(p.x);writer.Write(p.y);writer.Write(p.z);}
            foreach(var p in mesh.uv){writer.Write(p.x);writer.Write(p.y);}
            foreach(int t in mesh.triangles)writer.Write(t);
            using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(stream.ToArray())).Replace("-","");
        }
    }
    static string Hash(string p){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(p))).Replace("-","");}
    public static void Run()
    {
        var output=Environment.GetEnvironmentVariable("FAIRLIE_CC_OUTPUT");Directory.CreateDirectory(output);
        var runtimePath=Environment.GetEnvironmentVariable("FAIRLIE_RUNTIME");var report=new Report{runtimeSha256=Hash(runtimePath)};
        GameObject source=null,root=null;object model=null;AssetBundle opened=null;
        try
        {
            var managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
            AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{string n=new AssemblyName(e.Name).Name+".dll";foreach(string dir in new[]{managed,Path.Combine(managed,"UnityModManager"),@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVCarChanger",@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\DVLangHelper"}){var p=Path.Combine(dir,n);if(File.Exists(p))return Assembly.LoadFrom(p);}return null;};
            var runtime=Assembly.LoadFrom(runtimePath);var type=runtime.GetType("RearrangedS060.S060FairlieModel",true);model=Activator.CreateInstance(type,true);
            source=new GameObject("Source fixed Fairlie geometry");var mat=new Material(Shader.Find("Standard"));
            type.GetMethod("BuildFixedBody",All).Invoke(model,new object[]{source.transform,new[]{mat}});
            var filters=source.GetComponentsInChildren<MeshFilter>(true);if(filters.Length!=23)throw new Exception("Expected twenty-three original fixed meshes.");
            Directory.CreateDirectory(Folder);AssetDatabase.Refresh();
            var placeholder=new Material(Shader.Find("Standard")){name="Fairlie native material placeholder",color=Color.gray};
            string materialPath=Folder+"/NativePlaceholder.mat";if(AssetDatabase.LoadAssetAtPath<Material>(materialPath)!=null)AssetDatabase.DeleteAsset(materialPath);AssetDatabase.CreateAsset(placeholder,materialPath);
            var common=AppDomain.CurrentDomain.GetAssemblies().Single(a=>a.GetName().Name=="CarChanger.Common");
            var use=common.GetType("CarChanger.Common.Components.UseDefaultMaterial",true);var swap=common.GetType("CarChanger.Common.Components.SwapMaterialOnExplosion",true);var material=common.GetType("CarChanger.Common.SourceMaterial",true);
            root=new GameObject("[Fairlie Car Changer fixed bodywork]");
            var hashes=new List<string>();
            for(int i=0;i<filters.Length;i++)
            {
                var src=filters[i];var mesh=Object.Instantiate(src.sharedMesh);var expected=MeshHash(src.sharedMesh);
                string path=Folder+"/Part"+i.ToString("D2")+".asset";if(AssetDatabase.LoadAssetAtPath<Mesh>(path)!=null)AssetDatabase.DeleteAsset(path);AssetDatabase.CreateAsset(mesh,path);
                var go=new GameObject(src.name);go.transform.SetParent(root.transform,false);go.transform.localPosition=source.transform.InverseTransformPoint(src.transform.position);go.transform.localRotation=Quaternion.Inverse(source.transform.rotation)*src.transform.rotation;go.transform.localScale=src.transform.lossyScale;
                go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=placeholder;
                var u=go.AddComponent(use);use.GetField("Material").SetValue(u,Enum.Parse(material,"Body"));
                var x=go.AddComponent(swap);swap.GetField("DefaultMaterial").SetValue(x,Enum.Parse(material,"BodyExploded"));swap.GetField("AffectedGameObjects").SetValue(x,new[]{go});
                if(MeshHash(mesh)!=expected)throw new Exception("Geometry changed on export: "+src.name);hashes.Add(expected);
            }
            var prefabPath=Folder+"/fairlie_bodywork.prefab";PrefabUtility.SaveAsPrefabAsset(root,prefabPath);AssetDatabase.SaveAssets();
            var manifest=BuildPipeline.BuildAssetBundles(output,new[]{new AssetBundleBuild{assetBundleName="fairlie_bodywork",assetNames=new[]{prefabPath}}},BuildAssetBundleOptions.ChunkBasedCompression,BuildTarget.StandaloneWindows64);
            if(manifest==null)throw new Exception("Fairlie export failed.");
            var pathBundle=Path.Combine(output,"fairlie_bodywork");opened=AssetBundle.LoadFromFile(pathBundle);
            var prefab=opened.LoadAsset<GameObject>("assets/fairliebodywork/fairlie_bodywork.prefab");var loaded=prefab.GetComponentsInChildren<MeshFilter>(true);
            if(!prefab.activeSelf||loaded.Length!=23||loaded.Where((f,i)=>MeshHash(f.sharedMesh)!=hashes[i]).Any())throw new Exception("Reopened geometry differs.");
            if(opened.LoadAllAssets<Texture>().Length!=0||opened.LoadAllAssets<AudioClip>().Length!=0||opened.LoadAllAssets<Mesh>().Any(m=>!hashes.Contains(MeshHash(m)))||prefab.GetComponentsInChildren<Collider>(true).Length!=0||prefab.GetComponentsInChildren<Rigidbody>(true).Length!=0)throw new Exception("Unexpected bundled native or physical asset.");
            report.passed=report.nativeAssetsExcluded=report.geometryPreserved=true;report.meshes=loaded.Length;report.bundleSha256=Hash(pathBundle);
            File.WriteAllLines(Path.Combine(output,"geometry-hashes.txt"),filters.Select((f,i)=>f.name+" "+hashes[i]));
            Object.DestroyImmediate(mat);
        }
        catch(Exception e){report.error=e.ToString();Debug.LogException(e);}
        finally
        {
            if(opened!=null)opened.Unload(true);if(root!=null)Object.DestroyImmediate(root);if(source!=null)Object.DestroyImmediate(source);if(model!=null)((IDisposable)model).Dispose();
            File.WriteAllText(Path.Combine(output,"authoring-validation.json"),JsonUtility.ToJson(report,true));EditorApplication.Exit(report.passed?0:1);
        }
    }
}
#endif
