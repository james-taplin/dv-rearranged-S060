#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Runtime render aliases only. Keep native gauge, forging detail and atlas;
    // fit rolling radius, journals and span to the XV HTV's existing kinematics.
    internal sealed class S060XvHtvNativeGear
    {
        internal const float NativeThrow=.33535485f;
        internal const float NativeTreadRadius=.70662403f;
        // End wheels steer +/-2 deg with 37 mm sideplay. Their fixed crank sits
        // on the wheel boss, offset only by that sweep at the web's 0.41 m
        // radius (.037+.41*sin 2deg), not by a separate outboard stub.
        internal const float EndCrankOffset=.055f;
        private readonly Transform car;
        private readonly Dictionary<string,MeshFilter> sources;
        private readonly Dictionary<string,MeshFilter> parts;
        private readonly List<Mesh> owned;
        internal S060XvHtvNativeGear(Transform body,List<Mesh> owned)
        {
            car=body.parent;this.owned=owned;parts=S060XvHtvFixtures.NamedParts(body);
            sources=body.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.sharedMesh!=null)
                .GroupBy(f=>f.sharedMesh.name).ToDictionary(g=>g.Key,g=>g.First());
        }
        private MeshFilter Source(string name)=>sources.TryGetValue(name,out var f)?f:throw new InvalidOperationException("Native S060 gear donor missing: "+name);
        private void Draw(Transform parent,string name,Mesh mesh,MeshFilter source)
        {
            owned.Add(mesh);var t=S060XvHtvModel.Group(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<Renderer>().sharedMaterials;
        }
        internal void Brakes(Transform axle,int index)
        {
            float native=index==0?S060Parts.Driver1Z:index==1?S060Parts.Driver2Z:S060Parts.Driver3Z;
            float radial=S060XvHtvPlan.Radius/NativeTreadRadius;
            Matrix4x4 Local(MeshFilter source)=>Matrix4x4.Scale(new Vector3(1,radial,radial))*Matrix4x4.Translate(new Vector3(0,-S060Parts.DriverRadius,-native))*car.worldToLocalMatrix*source.transform.localToWorldMatrix;
            foreach(int side in new[]{-1,1})
            {
                var source=parts["s060_caliper_"+(side<0?"l":"r")+"_"+(3-index)];var matrix=Local(source);
                Draw(axle,"Native brake caliper "+side,Map(source.sharedMesh,j=>matrix,"XV HTV native brake caliper"),source);
            }
            var shoes=Source("s060_brake_shoes");var transform=car.worldToLocalMatrix*shoes.transform.localToWorldMatrix;
            var positions=shoes.sharedMesh.vertices.Select(transform.MultiplyPoint3x4).ToArray();
            var ids=S060MeyerClearance.Islands(positions,Enumerable.Range(0,shoes.sharedMesh.subMeshCount).Select(shoes.sharedMesh.GetTriangles).ToArray(),out var islands);
            bool Keep(int j){float z=islands[ids[j]].center.z;return (z<0?0:z<1.5f?1:2)==index;}
            var fit=Local(shoes);Draw(axle,"Native heated brake shoes",Map(shoes.sharedMesh,j=>fit,"XV HTV native heated shoes",include:Keep),shoes);
            var marker=axle.Find("Native heated brake shoes").gameObject.AddComponent<CarChanger.Common.Components.UseDefaultMaterial>();
            marker.Material=CarChanger.Common.SourceMaterial.FromPath;
            var paths=new List<string>();for(var t=shoes.transform;t!=car;t=t.parent)paths.Insert(0,t.name);
            marker.MaterialObjectPath=string.Join("/",paths);marker.UseForPaint=false;
        }
        internal void Wheel(Transform parent,int side,bool main,Transform fixedCrank=null)
        {
            var source=Source(main?"s060_Wheels_01":"s060_Wheels_02");var mesh=source.sharedMesh;
            var ids=S060MeyerClearance.Islands(mesh.vertices,Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetTriangles).ToArray(),out var bounds);
            float radial=S060XvHtvPlan.Radius/NativeTreadRadius,crank=S060XvHtvPlan.Crank/NativeThrow;
            var phase=Matrix4x4.Rotate(Quaternion.AngleAxis(-90,Vector3.right));
            var mirror=Matrix4x4.Scale(new Vector3(side,1,1));
            var maps=new Matrix4x4[bounds.Length];
            for(int i=0;i<bounds.Length;i++)
            {
                var b=bounds[i];var m=Matrix4x4.Scale(new Vector3(1,radial,radial));
                if(b.min.x>.89f&&b.min.y<-.25f&&b.max.y<-.25f)
                {
                    // Keep journal diameter; extend its axial shank through the
                    // outboard coupling/main-rod bearing planes.
                    float delta=fixedCrank!=null?.16f-EndCrankOffset:main?.18f:.16f,sx=(b.size.x+delta)/b.size.x;
                    m=Matrix4x4.TRS(new Vector3(b.min.x*(1-sx),NativeThrow-S060XvHtvPlan.Crank,0),Quaternion.identity,new Vector3(sx,1,1));
                }
                else if(b.min.x>1.06f)m=Matrix4x4.Translate(Vector3.right*.18f)*Matrix4x4.Scale(new Vector3(1,crank,crank));
                else if(b.min.x>.82f&&b.min.y<-.25f)m=Matrix4x4.Scale(new Vector3(1,crank,crank));
                if(fixedCrank!=null&&b.size.y<1f)
                {
                    // Seat the crank web on the boss just clear of the wheel's
                    // steering sweep; its journal still crosses the 1.08 m rod plane.
                    if(b.min.x<.1f)m=Matrix4x4.Scale(new Vector3((.90f+EndCrankOffset)/b.max.x,radial,radial));
                    else m=Matrix4x4.Translate(Vector3.right*EndCrankOffset)*m;
                }
                maps[i]=mirror*phase*m;
            }
            // The native forging is already split into wheel, crank web,
            // journals and shaft islands. Only the wheel rides the hollow axle.
            bool WheelIsland(int j)=>bounds[ids[j]].size.y>1f;
            Draw(parent,"Native S060 driver",Map(mesh,j=>maps[ids[j]],"XV HTV fitted "+mesh.name,include:fixedCrank==null?null:(Func<int,bool>)WheelIsland),source);
            if(fixedCrank!=null)Draw(fixedCrank,"Native fixed crank and shaft",Map(mesh,j=>maps[ids[j]],"XV HTV native fixed drive",include:j=>!WheelIsland(j)),source);
            var pin=S060XvHtvModel.Group(fixedCrank??parent,"Native crank pin");pin.localPosition=new Vector3(side*(main?S060XvHtvPlan.RodX:S060XvHtvPlan.CouplingX),0,S060XvHtvPlan.Crank);
            if(main)
            {
                // Centre of the measured native return-crank end journal.
                var end=S060XvHtvModel.Group(parent,"Native return pin");
                end.localPosition=mirror.MultiplyPoint3x4(phase.MultiplyPoint3x4(new Vector3(1.12313f+.18f,-.031205f*crank,-.141635f*crank)));
            }
        }
        internal void Cylinder(Transform parent,int group,int side,float a,float b)
        {
            // LMS's complete stock casting includes its valve chest and covers.
            var source=parts.Values.Where(f=>f.name=="s060_cylinder_left"||f.name=="s060_cylinder_right")
                .Single(f=>Mathf.Sign((car.worldToLocalMatrix*f.transform.localToWorldMatrix).MultiplyPoint3x4(f.sharedMesh.vertices[f.sharedMesh.triangles[0]]).x)==side);
            var toCar=car.worldToLocalMatrix*source.transform.localToWorldMatrix;var v=source.sharedMesh.vertices;
            var used=source.sharedMesh.triangles.Select(i=>toCar.MultiplyPoint3x4(v[i])).ToArray();
            float lo=used.Min(p=>p.z),hi=used.Max(p=>p.z),cx=(used.Min(p=>p.x)+used.Max(p=>p.x))/2;
            float scale=(group==0?.28f:.39f)/.277f,sz=(b-a)/(hi-lo)*(group==0?1:-1);
            var matrix=Matrix4x4.TRS(new Vector3(side*1.2f-cx*scale,S060XvHtvPlan.Radius-S060Parts.DriverRadius*scale,(group==0?a:b)-lo*sz),Quaternion.identity,new Vector3(scale,scale,sz))*toCar;
            // Fit the valve chest below the running plate while keeping the
            // barrel's HP/LP external proportions. Bore calibration is separate.
            var chest=Matrix4x4.TRS(Vector3.up*.5535f,Quaternion.identity,new Vector3(1,.5f,1));
            // The stock branch-pipe socket ring on the chest top is unused: the
            // XV passages are internal, so its open port is not drawn.
            var stock=v.Select(toCar.MultiplyPoint3x4).ToArray();
            var ids=S060MeyerClearance.Islands(stock,Enumerable.Range(0,source.sharedMesh.subMeshCount).Select(source.sharedMesh.GetTriangles).ToArray(),out var islands);
            bool Port(int j){var b=islands[ids[j]];return b.min.y>1.46f&&b.min.z>2.95f&&b.max.z<3.35f&&b.size.x>.25f;}
            Draw(parent,"Native cylinder "+side,Map(source.sharedMesh,j=>matrix.MultiplyPoint3x4(v[j]).y>1.107f?chest*matrix:matrix,"XV HTV native cylinder",include:j=>!Port(j)),source);
            var lip=source.sharedMesh.triangles.Distinct().Select(j=>new{p=toCar.MultiplyPoint3x4(v[j]),j})
                .Where(q=>Mathf.Abs(q.p.y-1.56729698f)<.00002f&&q.p.z>2.95f&&q.p.z<3.35f).Select(q=>(chest*matrix).MultiplyPoint3x4(v[q.j])).ToArray();
            if(lip.Length<16)throw new InvalidOperationException("Native XV HTV cylinder inlet lip missing.");
            var inlet=new Bounds(lip[0],Vector3.zero);foreach(var p in lip)inlet.Encapsulate(p);
            var socket=S060XvHtvModel.Group(parent,"Native cylinder inlet "+side);socket.localPosition=inlet.center;socket.localScale=inlet.size;
        }
        internal void Rod(Transform parent,string name,int side,bool coupling,float length)
        {
            var source=Source(coupling?"s060_mech_wheels_connect":"s060_mech_push_rod_to_connect");
            var mesh=S060RodMesh.NativeMeyer(source.sharedMesh,length,coupling,side);
            Draw(parent,name,mesh,source);parent.Find(name).localPosition=Vector3.forward*.5f;
            var points=mesh.vertices;
            for(int end=0;end<2;end++)
            {
                float eye=end==0?-.5f:.5f;
                var cap=points.Where(p=>Mathf.Abs(p.z-eye)*length<.015f).ToArray();
                if(cap.Length==0)throw new InvalidOperationException("Native rod eye has no measurable oiling surface.");
                var seat=S060XvHtvModel.Group(parent.Find(name),"Native big-end surface "+end);
                seat.localPosition=new Vector3(0,cap.Max(p=>p.y),eye);
            }
        }
        internal void Crosshead(Transform parent,int group,int side)
        {
            var source=Source("s060_mech_push_rod");var mesh=source.sharedMesh;var v=mesh.vertices;
            var ids=S060MeyerClearance.Islands(v,Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetTriangles).ToArray(),out var bounds);
            var facing=Matrix4x4.Rotate(Quaternion.Euler(0,group==0?0:180,0))*Matrix4x4.Scale(new Vector3(side,1,1));
            Matrix4x4 M(int j)
            {
                var b=bounds[ids[j]];
                // Preserve complete casting/bolt profiles; the original only-Z
                // squeeze made the tall native fork look like a thin triangle.
                // The transverse fork width is retained for the native rod.
                float radial=b.size.y<.15f&&b.min.y<0&&b.max.z<.10f?.84f:.60f;
                return facing*Matrix4x4.Scale(new Vector3(1,radial,radial));
            }
            Draw(parent,"Native crosshead",Map(mesh,M,"XV HTV native crosshead",include:j=>bounds[ids[j]].size.z<1f),source);
        }
        internal void Piston(Transform parent,int side)
        {
            var source=Source("s060_mech_push_rod");var mesh=source.sharedMesh;var v=mesh.vertices;
            var ids=S060MeyerClearance.Islands(v,Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetTriangles).ToArray(),out var bounds);
            var shaft=bounds.Single(b=>b.size.z>1f);
            var matrix=Matrix4x4.Scale(new Vector3(side,1,1/shaft.size.z))*Matrix4x4.Translate(Vector3.back*shaft.min.z);
            // Normalize only the separate straight native shank. Motion fits
            // it to the exposed span; it cannot poke through the blind cover.
            Draw(parent,"Native piston shank",Map(mesh,j=>matrix,"XV HTV native piston shank",include:j=>bounds[ids[j]].size.z>1f),source);
        }
        internal void ValveSpindle(Transform parent,int side)
        {
            Piston(parent,side);var shank=parent.Find("Native piston shank");shank.name="Native valve spindle";
            shank.localScale=new Vector3(.35f,.35f,1);
        }
        internal void Link(Transform parent,string name,float length)
        {
            var source=Source("s060_mech_connect_to_cutoff_rod");const float native=2.146531f,cap=.06f;
            var v=source.sharedMesh.vertices;
            Matrix4x4 M(int j)
            {
                float z=v[j].z,s=z<=cap||z>=native-cap?1:(length-2*cap)/(native-2*cap);
                float dz=z<=cap?0:z>=native-cap?length-native:cap*(1-s);
                return Matrix4x4.Scale(new Vector3(1,1,1/length))*Matrix4x4.TRS(Vector3.forward*dz,Quaternion.identity,new Vector3(1,1,s));
            }
            Draw(parent,name,Map(source.sharedMesh,M,"XV HTV native valve link"),source);
        }
        // Preserve referenced native vertices, material slots, UVs, hard normals
        // and reflected winding. Original/shared meshes are never edited.
        private static Mesh Map(Mesh source,Func<int,Matrix4x4> matrix,string name,Func<Vector3,Vector3> finish=null,Func<int,bool> include=null)
        {
            if(!source.isReadable)throw new InvalidOperationException("Readable native gear required: "+source.name);
            var v=source.vertices;var n=source.normals;var uv=source.uv;
            var indices=source.triangles.Where(j=>include==null||include(j)).Distinct().OrderBy(i=>i).ToArray();var lookup=new Dictionary<int,int>();
            var positions=new Vector3[indices.Length];var normals=new Vector3[indices.Length];var coords=new Vector2[indices.Length];
            for(int i=0;i<indices.Length;i++)
            {
                int j=indices[i];lookup.Add(j,i);var m=matrix(j);var p=m.MultiplyPoint3x4(v[j]);positions[i]=finish==null?p:finish(p);
                normals[i]=m.inverse.transpose.MultiplyVector(n[j]).normalized;coords[i]=uv[j];
            }
            var result=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=positions,normals=normals,uv=coords,subMeshCount=source.subMeshCount};
            for(int sub=0;sub<source.subMeshCount;sub++)
            {
                var all=source.GetTriangles(sub);var selected=new List<int>();
                for(int i=0;i<all.Length;i+=3)if(include==null||include(all[i])){selected.Add(all[i]);selected.Add(all[i+1]);selected.Add(all[i+2]);}
                var input=selected.ToArray();var output=input.Select(j=>lookup[j]).ToArray();
                for(int i=0;i<input.Length;i+=3)if(matrix(input[i]).determinant<0){int swap=output[i+1];output[i+1]=output[i+2];output[i+2]=swap;}
                result.SetTriangles(output,sub);
            }
            result.RecalculateBounds();result.RecalculateTangents();return result;
        }
    }
}
#endif
