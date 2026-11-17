#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object=UnityEngine.Object;

// Actual installed LMS parts plus exact private native gear. These transient
// objects belong to the audit only; nothing is saved to Assets or a bundle.
public static class FairlieNativeFixture
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    [Serializable] class Section {public int[] indices;}
    [Serializable] class Entry
    {
        public string name;public bool readable;public string[] materials;
        public Vector3[] vertices,normals;public Vector2[] uv,uv2;public Vector4[] tangents;public Color[] colors;public Section[] submeshes;
    }
    [Serializable] class Data {public string source,sourceSha256;public Entry[] meshes;}
    public static void Apply(Transform body,Material bodyMaterial,List<Object> owned)
    {
        const string path=@"B:\SteamLibrary\steamapps\common\Derail Valley\Mods\LocoMeshSplitter";
        const string managed=@"B:\SteamLibrary\steamapps\common\Derail Valley\DerailValley_Data\Managed";
        var logger=Assembly.LoadFrom(Path.Combine(managed,"UnityModManager","UnityModManager.dll"))
            .GetType("UnityModManagerNet.UnityModManager+ModEntry+ModLogger",true);
        var assembly=Assembly.LoadFrom(Path.Combine(path,"LocoMeshSplitter.dll"));
        var main=assembly.GetType("LocoMeshSplitter.Main",true);
        main.GetField("<ModPath>k__BackingField",All).SetValue(null,path);
        main.GetField("<Logger>k__BackingField",All).SetValue(null,Activator.CreateInstance(logger,"Fairlie native LMS fixture"));
        // Use LMS's existing native OBJ cache read-only. In particular, do not
        // run its version/export branch under the authoring Editor's version.
        assembly.GetType("LocoMeshSplitter.MeshFinder",true).GetField("isMeshFindingNecessary",All).SetValue(null,(bool?)false);
        foreach(var renderer in body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="s060_body"))renderer.enabled=false;
        var levels=new LOD[2];
        for(int lod=0;lod<2;lod++)
        {
            var type=assembly.GetType("LocoMeshSplitter.MeshSplitters.S060.S060LOD"+lod+"MeshSplitter",true);
            var root=(GameObject)type.GetMethod("SplitMesh",All).Invoke(null,null);owned.Add(root);root.transform.SetParent(body,false);root.SetActive(true);
            var renderers=new List<Renderer>();
            foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if(filter.sharedMesh==null)throw new InvalidOperationException("Installed LMS returned an empty native part.");
                owned.Add(filter.sharedMesh);var renderer=filter.GetComponent<Renderer>();
                renderer.sharedMaterials=Enumerable.Repeat(bodyMaterial,filter.sharedMesh.subMeshCount).ToArray();renderers.Add(renderer);
            }
            levels[lod]=new LOD(lod==0?.2f:.01f,renderers.ToArray());
        }
        // Both source roots remain active, exactly as in a native LOD hierarchy.
        // LOD membership owns visibility; disabling the far root would hide the
        // production defect in which copied near/far meshes render together.
        var group=body.GetComponent<LODGroup>();if(group==null)group=body.gameObject.AddComponent<LODGroup>();group.SetLODs(levels);group.RecalculateBounds();
        var data=JsonUtility.FromJson<Data>(File.ReadAllText(Environment.GetEnvironmentVariable("FAIRLIE_NATIVE_GEAR")));
        var expected=new[]{"s060_mech_wheels_connect","s060_mech_push_rod_to_connect","s060_mech_push_rod","s060_brake_shoes"};
        if(data.meshes.Length!=4||expected.Any(name=>data.meshes.Count(e=>e.name==name)!=1))throw new InvalidOperationException("Exact four native gear donors required.");
        var donors=new GameObject("Native gear donors");owned.Add(donors);donors.transform.SetParent(body,false);donors.SetActive(false);
        foreach(var entry in data.meshes)
        {
            if(!entry.readable||entry.vertices.Length!=entry.normals.Length||entry.vertices.Length!=entry.uv.Length)
                throw new InvalidOperationException("Invalid exact native gear channels: "+entry.name);
            var mesh=new Mesh{name=entry.name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=entry.vertices,normals=entry.normals,uv=entry.uv};owned.Add(mesh);
            if(entry.uv2!=null&&entry.uv2.Length==entry.vertices.Length)mesh.uv2=entry.uv2;
            if(entry.tangents!=null&&entry.tangents.Length==entry.vertices.Length)mesh.tangents=entry.tangents;
            if(entry.colors!=null&&entry.colors.Length==entry.vertices.Length)mesh.colors=entry.colors;
            mesh.subMeshCount=entry.submeshes.Length;
            for(int sub=0;sub<entry.submeshes.Length;sub++)mesh.SetTriangles(entry.submeshes[sub].indices,sub);
            mesh.RecalculateBounds();var go=new GameObject(entry.name);go.transform.SetParent(donors.transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            if(entry.materials.Length!=entry.submeshes.Length||entry.materials.Any(name=>name!="LocoS060Green_Body"))
                throw new InvalidOperationException("Unrepresented native gear material slot: "+entry.name);
            // All four installed native donors reference this same body atlas.
            // Keep the exact slot count and shared material object, not a new
            // generic shader/material per copy. Their distinct UVs/colors stay.
            go.AddComponent<MeshRenderer>().sharedMaterials=entry.materials.Select(name=>bodyMaterial).ToArray();
        }
        var output=Environment.GetEnvironmentVariable("FAIRLIE_OUTPUT");
        if(!string.IsNullOrEmpty(output))File.WriteAllLines(Path.Combine(output,"native-lms-parts.txt"),levels.SelectMany(l=>l.renderers)
            .Select(r=>r.transform.parent.name+"/"+r.name+" "+r.GetComponent<MeshFilter>().sharedMesh.triangles.Length/3+" triangles"));
    }
}
#endif
