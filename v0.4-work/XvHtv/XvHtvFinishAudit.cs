#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;

public static class XvHtvFinishAudit
{
    public static void Geometry(GameObject template,Transform body,float shift,Action<bool,string> check)
    {
        var native=template.transform.Find("Native S060 fixtures");
        var donors=body.Find("s060_split_body");
        foreach(string name in new[]{"s060_boiler_jacket_1","s060_boiler_jacket_2","s060_boiler_jacket_3"})
        {
            var donor=donors.Find(name).GetComponent<MeshFilter>();var original=donor.sharedMesh.vertices;
            var source=donor.sharedMesh.triangles.Distinct().Select(i=>body.parent.InverseTransformPoint(donor.transform.TransformPoint(original[i]))).ToArray();
            foreach(var f in native.GetComponentsInChildren<MeshFilter>().Where(f=>f.name.StartsWith(name)))
            {
                var p=f.sharedMesh.vertices;
                check(Mathf.Abs(p.Max(v=>v.y)-source.Max(v=>v.y))<.00001f&&Mathf.Abs(p.Min(v=>v.y)-source.Min(v=>v.y))<.00001f,"Every boiler bay retains stock cab-end height, without forward lift or rear shear: "+f.name);
                check(Mathf.Abs(p.Max(v=>v.x)-source.Max(v=>v.x))<.00001f,"Native boiler diameter is retained: "+f.name);
            }
        }
        var all=template.GetComponentsInChildren<MeshFilter>(true);
        var shell=donors.Find("s060_body").GetComponent<MeshFilter>();var sv=shell.sharedMesh.vertices;var sn=shell.sharedMesh.normals;
        string Key(Vector3 p)=>Mathf.Round(p.x*10000)+","+Mathf.Round(p.y*10000)+","+Mathf.Round(p.z*10000);
        var normalMatrix=(body.parent.worldToLocalMatrix*shell.transform.localToWorldMatrix).inverse.transpose;
        var expected=shell.sharedMesh.triangles.Distinct().GroupBy(i=>Key(body.parent.InverseTransformPoint(shell.transform.TransformPoint(sv[i]))+Vector3.forward*shift))
            .ToDictionary(g=>g.Key,g=>g.Select(i=>normalMatrix.MultiplyVector(sn[i]).normalized).ToArray());
        var smokebox=native.Find("Native S060 smokebox and front castings").GetComponent<MeshFilter>().sharedMesh;var actualNormals=smokebox.normals;int matched=0;
        for(int i=0;i<smokebox.vertexCount;i++)if(smokebox.vertices[i].y>2.35f&&expected.TryGetValue(Key(smokebox.vertices[i]),out var normals))
        {check(normals.Any(n=>Vector3.Dot(n,actualNormals[i])>.9999f),"Native smokebox smoothing survives pipe-neck clipping");matched++;}
        check(matched>1000,"Normal comparison covers the actual native smokebox and front castings");
        check(all.Count(f=>f.name=="Native heated brake shoes")==4&&all.Count(f=>f.name.StartsWith("Native brake caliper "))==8,"Four inner axle carriers have native shoes and eight calipers");
        foreach(string path in new[]{"Rear HP fixed engine/Moving/Axle 0","Front LP fixed engine/Moving/Axle 2"})
            check(!template.transform.Find(path).GetComponentsInChildren<MeshFilter>(true).Any(f=>f.name.Contains("brake")),"Frontmost/rearmost brake shoes and calipers are absent: "+path);
        check(!all.Any(f=>f.name.StartsWith("Brake shoe ")),"Box-shaped brake substitutes are removed");
        foreach(int side in new[]{-1,1})
        {
            var f=template.transform.Find("Fixed body/Swept HP admission "+side).GetComponent<MeshFilter>();var mesh=f.sharedMesh;var v=mesh.vertices;const int sides=32;
            int rings=(v.Length-2)/sides;check(rings>15&&mesh.normals.Length==v.Length,"HP admission uses a smooth connected sweep");
            Vector3 Centre(int ring){var sum=Vector3.zero;for(int i=0;i<sides;i++)sum+=v[ring*sides+i];return sum/sides;}
            var start=Centre(0);var end=Centre(rings-1);
            check(Mathf.Abs(Vector3.Distance(v[0],start)-.13f)<.0001f,"Smokebox end has a substantial 260 mm connection");
            var middle=Centre(rings/2);check(Mathf.Abs(Vector3.Distance(v[rings/2*sides],middle)-.11f)<.0001f,"Admission tapers gently to the 220 mm main run");
            var hp=template.transform.Find("Fixed body/HP pipe seat "+side).localPosition;
            check(Vector3.Distance(end,hp)<.009f,"Continuous admission finishes inside the actual native HP casting socket");
            for(int i=0;i<rings;i++)
            {
                var centre=Centre(i);
                if(centre.z>hp.z+.50f&&centre.z<shift+2.85f)
                    check(Mathf.Abs(Mathf.Abs(centre.x)-1.18f)<.002f&&Mathf.Abs(centre.y-1.43f)<.002f,"Main admission hugs the body beneath the tank");
            }
            var collar=template.transform.Find("Fixed body/Native fitted smokebox collar "+side).GetComponent<MeshFilter>().sharedMesh;
            check(collar.triangles.Length>500&&collar.uv.All(uv=>uv.x>=.6839f&&uv.x<=.6891f&&uv.y>=.8919f&&uv.y<=.8971f),"Native-profile tapered collar has continuous walls and bounded steel UVs");
            foreach(string name in new[]{"Swept HP admission ","Swept LP exhaust "})
            {
                var pipe=template.transform.Find("Fixed body/"+name+side).GetComponent<MeshFilter>().sharedMesh;
                var clipped=pipe.vertices.Where(p=>p.y>1.6005f&&p.y<1.6595f&&Mathf.Abs(p.x)<1.2495f&&p.z>-1.313f&&p.z<4.082069f+shift)
                    .Where(p=>!(p.z>2.98f+shift&&p.z<3.56f+shift&&((Mathf.Abs(p.x)>.30f&&Mathf.Abs(p.x)<.65f)||(Mathf.Abs(p.x)>.70f&&Mathf.Abs(p.x)<1.08f)))).ToArray();
                check(clipped.Length==0,"Swept pipe clears solid running plate outside its actual apertures: "+name+side+" contacts="+clipped.Length+(clipped.Length>0?" first="+clipped[0].ToString("F5"):""));
            }
        }
    }
    public static void Brakes(Transform root,Transform body,Action<bool,string> check)
    {
        var source=body.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="s060_brake_shoes");
        var shoes=root.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.name=="Native heated brake shoes").ToArray();
        check(shoes.Length==4,"Four native heated-shoe renderers available to the native heat controller");
        check(shoes.All(r=>r.sharedMaterial==source.sharedMaterial),"DVCC FromPath retains the dedicated native brake material through repaint/explosion/recovery");
        check(shoes.All(r=>r.sharedMaterial.IsKeywordEnabled("_EMISSION")),"Dedicated native heated material remains emissive");
        var original=source.GetComponent<MeshFilter>().sharedMesh;
        var v=original.vertices;var t=original.triangles;int middle=0;
        for(int i=0;i<t.Length;i+=3){float z=body.parent.InverseTransformPoint(source.transform.TransformPoint((v[t[i]]+v[t[i+1]]+v[t[i+2]])/3)).z;if(z>=0&&z<1.5f)middle+=3;}
        check(shoes.Sum(r=>r.GetComponent<MeshFilter>().sharedMesh.triangles.Length)==original.triangles.Length+middle,"Inner axles retain complete native shoe sections; only the two outer sections are omitted");
        check(shoes.All(r=>r.transform.parent.name.StartsWith("Axle ")),"Brake carriers follow yaw/sideplay without rotating with the wheel tread");
    }
}
#endif
