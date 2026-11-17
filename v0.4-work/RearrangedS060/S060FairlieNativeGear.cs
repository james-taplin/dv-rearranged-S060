#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Per-car aliases of the stock three-axle S060 running gear. Its wheelbase,
    // rod length and cylinder sizes already suit the Fairlie's existing motion.
    internal sealed class S060FairlieNativeGear
    {
        internal const float PistonAxisX=1.05092862f;
        private const float NativeMiddle=.1498f, GuideShift=S060FairliePlan.CylinderZ-S060PipeGeometry.NativeCylinderCentreZ;
        private readonly S060FairlieModel owner;
        private readonly Transform car;
        private readonly MeshFilter[] sources;
        private readonly Dictionary<string,MeshFilter> parts;
        internal readonly List<(MeshRenderer renderer,MeshRenderer source)> Paint=new List<(MeshRenderer,MeshRenderer)>();
        internal S060FairlieNativeGear(S060FairlieModel owner,Transform body)
        {
            if(body==null)throw new InvalidOperationException("Original native S060 body required for Fairlie running gear.");
            this.owner=owner;car=body.parent;sources=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null).ToArray();
            parts=S060XvHtvFixtures.NamedParts(body);
        }
        private MeshFilter Source(string mesh)=>sources.Where(f=>f.sharedMesh.name==mesh)
            .OrderBy(f=>f.name.IndexOf("LOD",StringComparison.OrdinalIgnoreCase)>=0).FirstOrDefault()
            ??throw new InvalidOperationException("Native Fairlie gear source missing: "+mesh);
        private MeshRenderer Draw(Transform parent,string name,Mesh mesh,MeshFilter source)
        {
            var original=source.GetComponent<MeshRenderer>()??throw new InvalidOperationException("Native gear material source missing: "+source.name);
            var copy=owner.Draw(parent,mesh,original.sharedMaterials,name);Paint.Add((copy,original));return copy;
        }
        private Matrix4x4 ToCar(MeshFilter source)=>car.worldToLocalMatrix*source.transform.localToWorldMatrix;
        internal void Fixed(Transform root)
        {
            foreach(int side in new[]{-1,1})
            {
                var source=parts[side<0?"s060_cylinder_left":"s060_cylinder_right"];
                var toCar=ToCar(source);var fit=Matrix4x4.Translate(Vector3.forward*GuideShift)*toCar;
                Draw(root,"Native S060 cylinder "+side,Map(source.sharedMesh,j=>fit,"Fairlie native complete cylinder "+side),source);
                // Actual referenced upper admission lip, not the old guessed
                // chest marker buried at y=1.20. Retain its native flange bore.
                var v=source.sharedMesh.vertices;var lip=source.sharedMesh.triangles.Distinct().Select(j=>toCar.MultiplyPoint3x4(v[j]))
                    .Where(p=>Mathf.Abs(p.y-1.56729698f)<.00001f&&p.z>2.95f&&p.z<3.35f).ToArray();
                if(lip.Length<16)throw new InvalidOperationException("Native cylinder admission lip missing.");
                var bounds=new Bounds(lip[0],Vector3.zero);foreach(var p in lip)bounds.Encapsulate(p);
                var socket=S060FairlieModel.Group(root,"Native steam socket "+side).transform;
                socket.localPosition=bounds.center+Vector3.forward*GuideShift;
                foreach(int axle in new[]{1,2,3})
                {
                    var caliper=parts["s060_caliper_"+(side<0?"l":"r")+"_"+axle];
                    var placement=Matrix4x4.Translate(Vector3.back*NativeMiddle)*ToCar(caliper);
                    Draw(root,"Native S060 brake caliper "+side+" "+axle,Map(caliper.sharedMesh,j=>placement,"Fairlie native brake caliper"),caliper);
                }
            }
            var shoes=Source("s060_brake_shoes");var shoePlacement=Matrix4x4.Translate(Vector3.back*NativeMiddle)*ToCar(shoes);
            var shoe=Draw(root,"Native S060 brake shoes",Map(shoes.sharedMesh,j=>shoePlacement,"Fairlie native brake shoes"),shoes);
            owner.BrakeRenderers.Add(shoe);
            var shell=parts["s060_body"];var mesh=shell.sharedMesh;var matrix=ToCar(shell);
            var positions=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            var ids=S060MeyerClearance.Islands(positions,Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetTriangles).ToArray(),out var islands);
            bool Guide(Bounds b)=>
                (Mathf.Abs(b.center.x)>1.04f&&Mathf.Abs(b.center.x)<1.07f&&b.size.x<.04f&&b.min.z>1.10f&&b.min.z<1.12f&&b.max.z>2.72f&&b.max.z<2.75f&&
                 ((b.min.y>.85f&&b.min.y<.88f&&b.max.y>.94f&&b.max.y<.96f)||(b.min.y>1.01f&&b.min.y<1.03f&&b.max.y>1.09f&&b.max.y<1.12f)))||
                (Mathf.Abs(b.center.x)>1.02f&&Mathf.Abs(b.center.x)<1.04f&&b.min.z>1.11f&&b.max.z<1.18f&&b.min.y>.88f&&b.max.y<1.12f)||
                (Mathf.Abs(b.center.x)>1.14f&&Mathf.Abs(b.center.x)<1.15f&&b.min.z>.75f&&b.max.z<.82f&&b.min.y>1.12f&&b.max.y<1.19f);
            var guideIslands=islands.Select(Guide).ToArray();
            if(guideIslands.Count(x=>x)<4)throw new InvalidOperationException("Native S060 slide-bar islands missing.");
            var guides=Matrix4x4.Translate(Vector3.forward*GuideShift)*matrix;
            Draw(root,"Native S060 crosshead guides and fittings",Map(mesh,j=>guides,"Fairlie native slide bars",j=>guideIslands[ids[j]]),shell);
        }
        internal void Moving(Transform root,int side)
        {
            var coupling=Source("s060_mech_wheels_connect");var cv=coupling.sharedMesh.vertices;
            Matrix4x4 Coupling(int j)
            {
                float z=cv[j].z,scale=1,offset=0;const float cap=.120851f,mid=1.55f,last=3.1f;
                float targetMid=-S060FairliePlan.InnerAxle,targetLast=S060FairliePlan.OuterAxle-S060FairliePlan.InnerAxle;
                if(z>=last-cap)offset=targetLast-last;
                else if(z>=mid-cap&&z<=mid+cap)offset=targetMid-mid;
                else if(z>cap&&z<mid-cap){scale=(targetMid-2*cap)/(mid-2*cap);offset=cap*(1-scale);}
                else if(z>mid+cap){scale=(targetLast-targetMid-2*cap)/(last-mid-2*cap);offset=targetMid+cap-(mid+cap)*scale;}
                return Matrix4x4.TRS(Vector3.forward*(S060FairliePlan.InnerAxle+offset),Quaternion.identity,new Vector3(side,1,scale));
            }
            Draw(root,"Coupling rod "+side,Map(coupling.sharedMesh,Coupling,"Fairlie native three-eye coupling rod"),coupling);
            var main=Source("s060_mech_push_rod_to_connect");var mirror=Matrix4x4.Scale(new Vector3(side,1,1));
            Draw(root,"Main rod "+side,Map(main.sharedMesh,j=>mirror,"Fairlie native main rod"),main);
            var crosshead=Source("s060_mech_push_rod");var source=crosshead.sharedMesh;
            var ids=S060MeyerClearance.Islands(source.vertices,Enumerable.Range(0,source.subMeshCount).Select(source.GetTriangles).ToArray(),out var islands);
            var shaft=islands.Single(b=>b.size.z>1f);
            var blockFit=Matrix4x4.Translate(Vector3.right*(side*(1.05021012f-S060OilCupGeometry.MainRodPlaneX)))*mirror;
            Draw(root,"Crosshead "+side,Map(source,j=>blockFit,"Fairlie native crosshead casting",j=>islands[ids[j]].size.z<1f),crosshead);
            var shaftFit=Matrix4x4.Scale(new Vector3(side,1,1/shaft.size.z))*Matrix4x4.Translate(new Vector3(-shaft.center.x,-shaft.center.y,-shaft.min.z));
            Draw(root,"Piston rod "+side,Map(source,j=>shaftFit,"Fairlie native piston shank",j=>islands[ids[j]].size.z>1f),crosshead);
        }
        // Whole native faces retain their original material slot, UVs, normals,
        // tangents and reflected winding. Shared/native geometry is never edited.
        private static Mesh Map(Mesh source,Func<int,Matrix4x4> matrix,string name,Func<int,bool> include=null)
        {
            if(source==null||!source.isReadable)throw new InvalidOperationException("Readable native Fairlie gear required: "+name);
            var v=source.vertices;var n=source.normals;var uv=source.uv;var uv2=source.uv2;var colors=source.colors;var tangent=source.tangents;
            var sections=new List<int[]>();var referenced=new HashSet<int>();
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                var input=source.GetTriangles(sub);var kept=new List<int>();
                for(int i=0;i<input.Length;i+=3)if(include==null||include(input[i]))for(int k=0;k<3;k++){kept.Add(input[i+k]);referenced.Add(input[i+k]);}
                sections.Add(kept.ToArray());
            }
            var ids=referenced.OrderBy(i=>i).ToArray();if(ids.Length==0)throw new InvalidOperationException("Native Fairlie section is empty: "+name);
            var lookup=ids.Select((id,index)=>new{id,index}).ToDictionary(p=>p.id,p=>p.index);
            var result=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,subMeshCount=source.subMeshCount};
            result.vertices=ids.Select(j=>matrix(j).MultiplyPoint3x4(v[j])).ToArray();
            result.normals=ids.Select(j=>matrix(j).inverse.transpose.MultiplyVector(n[j]).normalized).ToArray();
            result.uv=ids.Select(j=>uv[j]).ToArray();
            if(uv2.Length==v.Length)result.uv2=ids.Select(j=>uv2[j]).ToArray();
            if(colors.Length==v.Length)result.colors=ids.Select(j=>colors[j]).ToArray();
            if(tangent.Length==v.Length)result.tangents=ids.Select(j=>{var m=matrix(j);var t=tangent[j];var d=m.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;return new Vector4(d.x,d.y,d.z,t.w*(m.determinant<0?-1:1));}).ToArray();
            for(int sub=0;sub<sections.Count;sub++)
            {
                var input=sections[sub];var output=input.Select(j=>lookup[j]).ToArray();
                for(int i=0;i<input.Length;i+=3)if(matrix(input[i]).determinant<0){int swap=output[i+1];output[i+1]=output[i+2];output[i+2]=swap;}
                result.SetTriangles(output,sub);
            }
            result.RecalculateBounds();return result;
        }
    }
}
#endif
