#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using System.IO;
using UnityEngine;
using Object=UnityEngine.Object;

public static class XvHtvSkinAudit
{
    const BindingFlags All=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
    static object Call(object o,string method,params object[] args)=>o.GetType().GetMethods(All).Single(m=>m.Name==method&&m.GetParameters().Length==args.Length).Invoke(o,args);
    public static object Attach(Assembly mod,Component car,Transform root,Renderer source,Action<bool,string> check)
    {
        var type=mod.GetType("RearrangedS060.S060XvHtvSkin",true);var native=source.sharedMaterial.mainTexture as Texture2D;
        var before=native.GetPixels32();var owner=type.GetMethod("Attach",All).Invoke(null,new object[]{car,root,source});
        check(before.SequenceEqual(native.GetPixels32()),"Saxon skin generation never modifies the shared native texture");
        Validate(owner,root,source.sharedMaterial,check);
        var atlas=root.GetComponentsInChildren<Renderer>(true).First().sharedMaterial.mainTexture as Texture2D;
        var repaired=(Color32[])type.GetMethod("Read",All).Invoke(null,new object[]{atlas,false});
        int differences=0;for(int i=0;i<before.Length;i++)if(Math.Abs(before[i].r-repaired[i].r)>1||Math.Abs(before[i].g-repaired[i].g)>1||Math.Abs(before[i].b-repaired[i].b)>1||Math.Abs(before[i].a-repaired[i].a)>1)differences++;
        check(differences>0&&differences<before.Length*.02f,"Saxon atlas copy repairs small targeted step regions without changing the rest of the skin");
        foreach(bool linear in new[]{false,true})
        {
            var t=new Texture2D(16,16,TextureFormat.RGBA32,false,linear);var pixels=Enumerable.Repeat(new Color32(47,81,137,255),256).ToArray();t.SetPixels32(pixels);t.Apply(false,true);
            var actual=(Color32[])type.GetMethod("Read",All).Invoke(null,new object[]{t,linear});
            check(actual.All(p=>Math.Abs(p.r-47)<=1&&Math.Abs(p.g-81)<=1&&Math.Abs(p.b-137)<=1),"Unreadable native texture readback preserves "+(linear?"data-map":"albedo")+" colour space");Object.DestroyImmediate(t);
        }
        foreach(string name in new[]{"s060_tank_l","s060_tank_r","s060_bunker"})
        {
            var part=root.Find("Native S060 fixtures/"+name);var r=part.GetComponent<Renderer>();var m=part.GetComponent<MeshFilter>().sharedMesh;
            check(m.subMeshCount>=2&&r.sharedMaterials.Length==m.subMeshCount,"Native panel has an independent skin material slot: "+name);
            var crop=r.sharedMaterials.Last().mainTexture as Texture2D;
            check(crop!=null&&crop!=native&&crop.width<native.width&&crop.height<native.height&&crop.wrapModeU==TextureWrapMode.Clamp&&crop.wrapModeV==TextureWrapMode.Repeat,"Clean native panel crop repeats longitudinally without sampling other atlas parts: "+name);
            var ids=m.GetTriangles(m.subMeshCount-1);var uv=m.uv;
            check(ids.Length>0&&ids.All(i=>uv[i].x>-.001f&&uv[i].x<1.001f)&&ids.Max(i=>uv[i].y)-ids.Min(i=>uv[i].y)>1.2f,"Extended panel keeps native texture density instead of stretching a small patch: "+name);
            var pixels=(Color32[])type.GetMethod("Read",All).Invoke(null,new object[]{crop,false});var exported=new Texture2D(crop.width,crop.height,TextureFormat.RGBA32,false);exported.SetPixels32(pixels);exported.Apply();
            File.WriteAllBytes(Path.Combine(Environment.GetEnvironmentVariable("XVHTV_OUTPUT"),"saxon-skin-"+name+".png"),exported.EncodeToPNG());Object.DestroyImmediate(exported);
        }
        return owner;
    }
    public static void Validate(object owner,Transform root,Material expected,Action<bool,string> check)
    {
        Call(owner,"Refresh");
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true).Where(r=>r.name!="Native heated brake shoes"))
            foreach(var material in renderer.sharedMaterials)
                check(ReferenceEquals(Call(owner,"SourceOf",material),expected),"Saxon skin follows native paint/explosion ownership on every material slot");
    }
    public static void Dispose(object owner,Transform root,Material expected,Action<bool,string> check)
    {
        var scoped=root.GetComponentsInChildren<Renderer>(true).Where(r=>r.sharedMaterials.Any(m=>!ReferenceEquals(Call(owner,"SourceOf",m),m))).ToArray();
        Call(owner,"Dispose");check(scoped.All(r=>r.sharedMaterials.All(m=>m==expected)),"Saxon skin disposal restores native source material references without touching other renderer owners");
    }
}
#endif
