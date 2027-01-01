#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using LocoSim.Implementations;
using CarChanger.Common;
using CarChanger.Common.Components;
using UnityEngine;
using Object = UnityEngine.Object;

namespace RearrangedS060
{
    // Same production geometry is used in the offline native-mesh preview.
    internal sealed class S060FairlieModel : IDisposable
    {
        internal readonly List<Mesh> Meshes = new List<Mesh>();
        internal readonly List<GameObject> Objects = new List<GameObject>();
        private readonly List<(MeshFilter filter, Mesh original)> replaced = new List<(MeshFilter, Mesh)>();
        internal readonly List<Renderer> BrakeRenderers = new List<Renderer>();
        private readonly List<(MeshRenderer renderer, MeshRenderer source)> paint = new List<(MeshRenderer, MeshRenderer)>();
        private readonly List<(LODGroup group,LOD[] levels,Vector3 point,float size)> lodHomes=new List<(LODGroup,LOD[],Vector3,float)>();
        private readonly List<Transform> engines=new List<Transform>();
        private readonly List<(Renderer renderer,bool enabled)> retired=new List<(Renderer,bool)>();
        private readonly List<(Transform part,Vector3 position)> raised=new List<(Transform,Vector3)>();
        internal GameObject BodyRoot;
        private S060BodyPipes nativeBranches;
        private Transform nativeBody,carRoot;
        internal Vector3 BoilerSocket(int side,bool rear)
        {
            var p=carRoot.InverseTransformPoint(nativeBody.TransformPoint(nativeBranches.BoilerSocket(side)));
            return rear?S060FairliePlan.RearPoint(p):p;
        }
        internal float BoilerSocketRadius(int side)=>nativeBranches.BoilerSocketRadius(side);
        internal Vector3[] BoilerSection(int side,float y,bool rear)=>nativeBranches.BoilerSection(side,y)
            .Select(p=>carRoot.InverseTransformPoint(nativeBody.TransformPoint(p))).Select(p=>rear?S060FairliePlan.RearPoint(p):p).ToArray();
        internal Action PaintRefresh;
        internal static GameObject Group(Transform parent, string name)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        internal MeshRenderer Draw(Transform parent, Mesh mesh, Material[] materials, string name = null)
        {
            Meshes.Add(mesh);
            var go = Group(parent, name ?? mesh.name); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = materials; return r;
        }
        private MeshRenderer NativePart(Transform parent,Mesh mesh,MeshRenderer source)
        {
            var copy=Draw(parent,mesh,source.sharedMaterials);paint.Add((copy,source));
            // Native S060 body-part slot zero uses its body atlas. Keep every
            // normal slot intact; only retain the existing damaged-body swap.
            var swap=copy.gameObject.AddComponent<SwapMaterialOnExplosion>();swap.DefaultMaterial=SourceMaterial.BodyExploded;swap.AffectedGameObjects=new[]{copy.gameObject};
            return copy;
        }
        internal void RefreshNativePaint()
        { foreach(var p in paint)if(p.renderer!=null&&p.source!=null)p.renderer.sharedMaterials=p.source.sharedMaterials; }
        private struct SectionVertex
        {
            internal int Original;
            internal Vector3 Position, Normal;
            internal Vector2 UV,UV2;
            internal Color Color;
            internal Vector4 Tangent;
            internal static SectionVertex Between(SectionVertex a, SectionVertex b, float t) => new SectionVertex
            {
                Original = -1, Position = Vector3.LerpUnclamped(a.Position,b.Position,t),
                Normal = Vector3.LerpUnclamped(a.Normal,b.Normal,t), UV = Vector2.LerpUnclamped(a.UV,b.UV,t),
                Tangent = Vector4.LerpUnclamped(a.Tangent,b.Tangent,t),
                UV2=Vector2.LerpUnclamped(a.UV2,b.UV2,t),Color=UnityEngine.Color.LerpUnclamped(a.Color,b.Color,t)
            };
        }
        internal static Mesh Section(MeshFilter source, Transform datum, float minimumZ, float minimumY, string name, bool coalPocket=false, bool sourceSpace=false,float maximumY=1000f)
        {
            var src = source.sharedMesh;
            if (src == null || !src.isReadable) throw new InvalidOperationException("Readable native mesh required: " + source.name);
            var matrix = datum.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var v = src.vertices;
            var n = src.normals; var uv = src.uv; var tangent = src.tangents;var uv2=src.uv2;var colors=src.colors;
            var normal = matrix.inverse.transpose;
            var cache=new Dictionary<int,SectionVertex>();
            SectionVertex Vertex(int i)
            {
                if(cache.TryGetValue(i,out var cached))return cached;
                var point=new SectionVertex{Original=i,Position=matrix.MultiplyPoint3x4(v[i]),
                Normal=n.Length==v.Length ? normal.MultiplyVector(n[i]).normalized : Vector3.up,
                UV=uv.Length==v.Length ? uv[i] : Vector2.zero,
                UV2=uv2.Length==v.Length?uv2[i]:Vector2.zero,Color=colors.Length==v.Length?colors[i]:Color.white,
                Tangent=tangent.Length==v.Length ? TransformTangent(tangent[i]) : Vector4.zero};
                cache.Add(i,point);return point;
            }
            Vector4 TransformTangent(Vector4 t)
            {var p=matrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;return new Vector4(p.x,p.y,p.z,t.w);}
            var outputVertices=new List<SectionVertex>();var originals=new Dictionary<int,int>();var tris=new List<int[]>();
            int Add(SectionVertex point)
            {
                if(point.Original>=0 && originals.TryGetValue(point.Original,out int found))return found;
                int id=outputVertices.Count;outputVertices.Add(point);
                if(point.Original>=0)originals.Add(point.Original,id);return id;
            }
            List<SectionVertex> Clip(List<SectionVertex> polygon,int axis,float minimum,bool above=true)
            {
                var result=new List<SectionVertex>();if(polygon.Count==0)return result;
                var previous=polygon[polygon.Count-1];float previousDistance=(previous.Position[axis]-minimum)*(above?1:-1);
                foreach(var current in polygon)
                {
                    float distance=(current.Position[axis]-minimum)*(above?1:-1);
                    if((distance>=0)!=(previousDistance>=0))result.Add(SectionVertex.Between(previous,current,previousDistance/(previousDistance-distance)));
                    if(distance>=0)result.Add(current);
                    previous=current;previousDistance=distance;
                }
                return result;
            }
            var pocketPlanes=new[]{(axis:0,edge:S060FairliePlan.SkinKeepX,above:true),(axis:0,edge:S060FairliePlan.BunkerInnerX,above:false),(axis:1,edge:S060FairliePlan.BunkerFloorY,above:true),(axis:1,edge:3.30f,above:false),(axis:2,edge:S060FairliePlan.BunkerOuterZ,above:false),(axis:2,edge:S060FairliePlan.CabFront,above:true)};
            bool reverse=!sourceSpace&&matrix.determinant<0;
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                var input = src.GetTriangles(sub); var output = new List<int>();
                for (int i = 0; i < input.Length; i += 3)
                {
                    var a=Vertex(input[i]);var b=Vertex(input[i+(reverse?2:1)]);var c=Vertex(input[i+(reverse?1:2)]);
                    var low=Vector3.Min(a.Position,Vector3.Min(b.Position,c.Position));var high=Vector3.Max(a.Position,Vector3.Max(b.Position,c.Position));
                    if(high.z<minimumZ||high.y<minimumY||low.y>maximumY)continue;
                    bool pocketOverlap=coalPocket&&low.x<=S060FairliePlan.BunkerInnerX&&high.y>=S060FairliePlan.BunkerFloorY&&low.y<=3.30f&&low.z<=S060FairliePlan.BunkerOuterZ&&high.z>=S060FairliePlan.CabFront;
                    if(low.z>=minimumZ&&low.y>=minimumY&&high.y<=maximumY&&!pocketOverlap)
                    {output.Add(Add(a));output.Add(Add(b));output.Add(Add(c));continue;}
                    // Clip only crossing faces. Transform only vertices actually
                    // referenced by this LMS part, not all unused donor vertices.
                    var polygon=new List<SectionVertex>{a,b,c};
                    polygon=Clip(Clip(polygon,2,minimumZ),1,minimumY);
                    if(high.y>maximumY)polygon=Clip(polygon,1,maximumY,false);
                    var pieces=new List<List<SectionVertex>>();
                    if(pocketOverlap)
                    {
                        // Reserve the fireman's (left) tank beside the cab.
                        // Mirroring this donor puts the rear bunker on the right.
                        // Keep the roof and all material/UV sections intact.
                        foreach(var plane in pocketPlanes)
                        {pieces.Add(Clip(polygon,plane.axis,plane.edge,!plane.above));polygon=Clip(polygon,plane.axis,plane.edge,plane.above);}
                    }
                    else pieces.Add(polygon);
                    foreach(var piece in pieces)for(int k=1;k+1<piece.Count;k++)
                    {output.Add(Add(piece[0]));output.Add(Add(piece[k]));output.Add(Add(piece[k+1]));}
                }
                tris.Add(output.ToArray());
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            var outputMatrix=sourceSpace?matrix.inverse:Matrix4x4.identity;
            var outputNormal=outputMatrix.inverse.transpose;
            mesh.vertices = outputVertices.Select(p=>outputMatrix.MultiplyPoint3x4(p.Position)).ToArray();
            mesh.normals = outputVertices.Select(p=>outputNormal.MultiplyVector(p.Normal).normalized).ToArray();
            mesh.uv = outputVertices.Select(p=>p.UV).ToArray();
            if(uv2.Length==v.Length)mesh.uv2=outputVertices.Select(p=>p.UV2).ToArray();
            if(colors.Length==v.Length)mesh.colors=outputVertices.Select(p=>p.Color).ToArray();
            if(tangent.Length==v.Length)mesh.tangents=outputVertices.Select(p=>{var t=p.Tangent;var d=outputMatrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized;return new Vector4(d.x,d.y,d.z,t.w<0?-1:1);}).ToArray();
            mesh.subMeshCount = tris.Count;
            for (int sub = 0; sub < tris.Count; sub++) mesh.SetTriangles(tris[sub],sub);
            mesh.RecalculateBounds(); return mesh;
        }
        // Whole triangles only (no clipping, so shells stay closed), in datum
        // space. keep receives the triangle's three datum-space positions.
        // Parts whose car-space bounds start at or ahead of this z are front-end fittings.
        internal const float FrontEndZoneZ = 2.0f;
        // LMS split parts keep the whole body's vertex buffer, so mesh bounds
        // span the loco; measure only the vertices the part's triangles use.
        internal static bool UsedBounds(MeshFilter f, Transform datum, out Vector3 low)
        {
            low=Vector3.positiveInfinity;
            if(!f.sharedMesh.isReadable)return false;
            var m=datum.worldToLocalMatrix*f.transform.localToWorldMatrix;var v=f.sharedMesh.vertices;
            foreach(int i in f.sharedMesh.triangles)low=Vector3.Min(low,m.MultiplyPoint3x4(v[i]));
            return low.z<float.PositiveInfinity;
        }
        internal static Mesh WholeTriangles(MeshFilter source, Transform datum, Func<Vector3,Vector3,Vector3,bool> keep, string name)
        {
            var src=source.sharedMesh;
            if(src==null||!src.isReadable)throw new InvalidOperationException("Readable native mesh required: "+source.name);
            var matrix=datum.worldToLocalMatrix*source.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
            var v=src.vertices;var n=src.normals;var uv=src.uv;var uv2=src.uv2;var colors=src.colors;var tangent=src.tangents;
            var p=v.Select(x=>matrix.MultiplyPoint3x4(x)).ToArray();
            // A mirrored source (most LMS parts) turns faces inside out once its
            // positions are baked into datum space: swap two corners, as Section does.
            bool mirrored=matrix.determinant<0;
            var map=new Dictionary<int,int>();var order=new List<int>();var tris=new List<int[]>();
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var t=src.GetTriangles(sub);var output=new List<int>();
                for(int i=0;i<t.Length;i+=3)
                {
                    if(!keep(p[t[i]],p[t[i+1]],p[t[i+2]]))continue;
                    for(int c=0;c<3;c++){int k=mirrored&&c>0?3-c:c;if(!map.TryGetValue(t[i+k],out int id)){id=order.Count;map.Add(t[i+k],id);order.Add(t[i+k]);}output.Add(id);}
                }
                tris.Add(output.ToArray());
            }
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=order.Select(i=>p[i]).ToArray();
            if(n.Length==v.Length)mesh.normals=order.Select(i=>normalMatrix.MultiplyVector(n[i]).normalized).ToArray();
            if(uv.Length==v.Length)mesh.uv=order.Select(i=>uv[i]).ToArray();
            if(uv2.Length==v.Length)mesh.uv2=order.Select(i=>uv2[i]).ToArray();
            if(colors.Length==v.Length)mesh.colors=order.Select(i=>colors[i]).ToArray();
            if(tangent.Length==v.Length)mesh.tangents=order.Select(i=>{var d=matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized;return new Vector4(d.x,d.y,d.z,tangent[i].w<0?-1:1);}).ToArray();
            mesh.subMeshCount=tris.Count;for(int sub=0;sub<tris.Count;sub++)mesh.SetTriangles(tris[sub],sub);
            mesh.RecalculateBounds();return mesh;
        }
        // The front lower-body rule, shared by the live front (kept) and its
        // rear copy: a triangle is retired only if all three corners are in the
        // retired underframe band.
        internal static bool FrontRetired(Vector3 p)=>p.y<1.65f&&p.z>-3.45f&&p.z<S060FairliePlan.NativeEndZ;
        // Native cab rear wall (inner face z -3.45). The real coal door is the
        // centre assembly: opening x +-.30, y 1.90-2.35, with its sliding shutter
        // raised in rails up to y 2.78 (measured from s060_cab, 10 Dec 2026).
        // The framed plate at x .81-1.14, y 2.09-2.39 that earlier commits
        // copied is a clipboard holder, not the coal door (James). Slice the
        // door assembly x +-.40, y 1.62-2.80 and place it, at one uniform scale
        // with its top at y 2.42 (James: "uniform at top"), centred x .975 on
        // each bunker's cab wall: turned onto the front wall at the front-left
        // bunker; on the native rear wall at the rear-right bunker, where it
        // stands 75 mm proud so it covers the native clipboard holder there.
        internal const float HatchScale = .5f;
        internal static Mesh CoalHatchSlice(MeshFilter source, Transform datum, bool front)
        {
            const float x0=-.40f,x1=.40f,y0=1.62f,y1=2.80f,zBack=-3.56f,zFront=-3.24f,scale=HatchScale,top=2.42f,cx=.975f,proud=.075f;
            var src=source.sharedMesh;
            if(src==null||!src.isReadable)throw new InvalidOperationException("Readable native cab mesh required for the coal hatch.");
            var matrix=datum.worldToLocalMatrix*source.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
            var v=src.vertices;var n=src.normals;var uv=src.uv;var uv2=src.uv2;var tangent=src.tangents;var colors=src.colors;
            SectionVertex Vertex(int i)=>new SectionVertex{Original=i,Position=matrix.MultiplyPoint3x4(v[i]),
                Normal=n.Length==v.Length?normalMatrix.MultiplyVector(n[i]).normalized:Vector3.back,
                UV=uv.Length==v.Length?uv[i]:Vector2.zero,UV2=uv2.Length==v.Length?uv2[i]:Vector2.zero,
                Color=colors.Length==v.Length?colors[i]:Color.white,
                Tangent=tangent.Length==v.Length?(Vector4)new Vector4(matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.x,matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.y,matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.z,tangent[i].w):Vector4.zero};
            List<SectionVertex> Clip(List<SectionVertex> polygon,int axis,float edge,bool above)
            {
                var result=new List<SectionVertex>();if(polygon.Count==0)return result;
                var previous=polygon[polygon.Count-1];float previousDistance=(previous.Position[axis]-edge)*(above?1:-1);
                foreach(var current in polygon)
                {
                    float distance=(current.Position[axis]-edge)*(above?1:-1);
                    if((distance>=0)!=(previousDistance>=0))result.Add(SectionVertex.Between(previous,current,previousDistance/(previousDistance-distance)));
                    if(distance>=0)result.Add(current);
                    previous=current;previousDistance=distance;
                }
                return result;
            }
            var vertices=new List<SectionVertex>();var triangles=new List<int[]>();
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var input=src.GetTriangles(sub);var output=new List<int>();
                for(int i=0;i<input.Length;i+=3)
                {
                    var a=Vertex(input[i]);var b=Vertex(input[i+(matrix.determinant<0?2:1)]);var c=Vertex(input[i+(matrix.determinant<0?1:2)]);
                    var low=Vector3.Min(a.Position,Vector3.Min(b.Position,c.Position));var high=Vector3.Max(a.Position,Vector3.Max(b.Position,c.Position));
                    if(low.z<zBack||high.z>zFront||high.x<x0||low.x>x1||high.y<y0||low.y>y1)continue;
                    if(a.Normal.z+b.Normal.z+c.Normal.z<-.9f)continue; // faces away from the cab
                    var polygon=new List<SectionVertex>{a,b,c};
                    polygon=Clip(Clip(Clip(Clip(polygon,0,x0,true),0,x1,false),1,y0,true),1,y1,false);
                    for(int k=1;k+1<polygon.Count;k++)
                    {output.Add(vertices.Count);vertices.Add(polygon[0]);output.Add(vertices.Count);vertices.Add(polygon[k]);output.Add(vertices.Count);vertices.Add(polygon[k+1]);}
                }
                triangles.Add(output.ToArray());
            }
            // Front: turned 180 degrees onto the front wall; rear: native facing.
            Vector3 Place(Vector3 p)=>front?new Vector3(-(cx+scale*p.x),top+scale*(p.y-y1),-1.35f-scale*(p.z+3.45f)-proud)
                :new Vector3(cx+scale*p.x,top+scale*(p.y-y1),-3.45f+scale*(p.z+3.45f)+proud);
            Vector3 Turn(Vector3 d)=>front?new Vector3(-d.x,d.y,-d.z):d;
            var mesh=new Mesh{name=front?"Fairlie front coal hatch":"Fairlie rear coal hatch",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=vertices.Select(p=>Place(p.Position)).ToArray();
            mesh.normals=vertices.Select(p=>Turn(p.Normal)).ToArray();
            mesh.uv=vertices.Select(p=>p.UV).ToArray();
            if(uv2.Length==v.Length)mesh.uv2=vertices.Select(p=>p.UV2).ToArray();
            if(colors.Length==v.Length)mesh.colors=vertices.Select(p=>p.Color).ToArray();
            if(tangent.Length==v.Length)mesh.tangents=vertices.Select(p=>{var t=Turn(new Vector3(p.Tangent.x,p.Tangent.y,p.Tangent.z));return new Vector4(t.x,t.y,t.z,p.Tangent.w<0?-1:1);}).ToArray();
            mesh.subMeshCount=triangles.Count;
            for(int sub=0;sub<triangles.Count;sub++)mesh.SetTriangles(triangles[sub],sub);
            mesh.RecalculateBounds();return mesh;
        }
        // Clip a native mesh to a car-space box, keep the triangles `keep`
        // accepts, and place them with `place` (normals and tangents through
        // `turn`). CoalHatchSlice is the same with its own rule.
        internal static Mesh BoxSlice(MeshFilter source, Transform datum, Bounds box, Func<Vector3,Vector3,Vector3,bool> keep, Func<Vector3,Vector3> place, Func<Vector3,Vector3> turn, string name)
        {
            float x0=box.min.x,x1=box.max.x,y0=box.min.y,y1=box.max.y,zBack=box.min.z,zFront=box.max.z;
            var src=source.sharedMesh;
            if(src==null||!src.isReadable)throw new InvalidOperationException("Readable native mesh required for "+name+".");
            var matrix=datum.worldToLocalMatrix*source.transform.localToWorldMatrix;var normalMatrix=matrix.inverse.transpose;
            var v=src.vertices;var n=src.normals;var uv=src.uv;var uv2=src.uv2;var tangent=src.tangents;var colors=src.colors;
            SectionVertex Vertex(int i)=>new SectionVertex{Original=i,Position=matrix.MultiplyPoint3x4(v[i]),
                Normal=n.Length==v.Length?normalMatrix.MultiplyVector(n[i]).normalized:Vector3.back,
                UV=uv.Length==v.Length?uv[i]:Vector2.zero,UV2=uv2.Length==v.Length?uv2[i]:Vector2.zero,
                Color=colors.Length==v.Length?colors[i]:Color.white,
                Tangent=tangent.Length==v.Length?(Vector4)new Vector4(matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.x,matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.y,matrix.MultiplyVector(new Vector3(tangent[i].x,tangent[i].y,tangent[i].z)).normalized.z,tangent[i].w):Vector4.zero};
            List<SectionVertex> Clip(List<SectionVertex> polygon,int axis,float edge,bool above)
            {
                var result=new List<SectionVertex>();if(polygon.Count==0)return result;
                var previous=polygon[polygon.Count-1];float previousDistance=(previous.Position[axis]-edge)*(above?1:-1);
                foreach(var current in polygon)
                {
                    float distance=(current.Position[axis]-edge)*(above?1:-1);
                    if((distance>=0)!=(previousDistance>=0))result.Add(SectionVertex.Between(previous,current,previousDistance/(previousDistance-distance)));
                    if(distance>=0)result.Add(current);
                    previous=current;previousDistance=distance;
                }
                return result;
            }
            var vertices=new List<SectionVertex>();var triangles=new List<int[]>();
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var input=src.GetTriangles(sub);var output=new List<int>();
                for(int i=0;i<input.Length;i+=3)
                {
                    var a=Vertex(input[i]);var b=Vertex(input[i+(matrix.determinant<0?2:1)]);var c=Vertex(input[i+(matrix.determinant<0?1:2)]);
                    var low=Vector3.Min(a.Position,Vector3.Min(b.Position,c.Position));var high=Vector3.Max(a.Position,Vector3.Max(b.Position,c.Position));
                    if(low.z<zBack||high.z>zFront||high.x<x0||low.x>x1||high.y<y0||low.y>y1)continue;
                    if(!keep(a.Position,b.Position,c.Position))continue;
                    var polygon=new List<SectionVertex>{a,b,c};
                    polygon=Clip(Clip(Clip(Clip(polygon,0,x0,true),0,x1,false),1,y0,true),1,y1,false);
                    for(int k=1;k+1<polygon.Count;k++)
                    {output.Add(vertices.Count);vertices.Add(polygon[0]);output.Add(vertices.Count);vertices.Add(polygon[k]);output.Add(vertices.Count);vertices.Add(polygon[k+1]);}
                }
                triangles.Add(output.ToArray());
            }
            Vector3 Place(Vector3 p)=>place(p);Vector3 Turn(Vector3 d)=>turn(d);
            var mesh=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=vertices.Select(p=>Place(p.Position)).ToArray();
            mesh.normals=vertices.Select(p=>Turn(p.Normal)).ToArray();
            mesh.uv=vertices.Select(p=>p.UV).ToArray();
            if(uv2.Length==v.Length)mesh.uv2=vertices.Select(p=>p.UV2).ToArray();
            if(colors.Length==v.Length)mesh.colors=vertices.Select(p=>p.Color).ToArray();
            if(tangent.Length==v.Length)mesh.tangents=vertices.Select(p=>{var t=Turn(new Vector3(p.Tangent.x,p.Tangent.y,p.Tangent.z));return new Vector4(t.x,t.y,t.z,p.Tangent.w<0?-1:1);}).ToArray();
            mesh.subMeshCount=triangles.Count;
            for(int sub=0;sub<triangles.Count;sub++)mesh.SetTriangles(triangles[sub],sub);
            mesh.RecalculateBounds();return mesh;
        }
        // Rear-window step 3 (James, 10 Dec 2026): each front window wall is
        // turned 180 degrees about the cab centre onto the rear wall, filling
        // RearWindowCuts. Inside: the s060_cab front wall face (z -1.35), frame,
        // wiper motor and the box under the window. The injector pipe, its bend
        // and downpipes and the gauge stand 10-15 cm proud and are plumbing, so
        // proud faces are left out except the motor (y > 3.35) and the box
        // (y < 2.58, |x| .78-1.12). Front right becomes rear left. The outside
        // needs nothing: the Fairlie's rear body is already the native front
        // turned about the cab (its front-wall windows included) and the native
        // rear wall is retired (z < CabRear), as the rear-wall renders show.
        private void BuildRearWindows(Transform car,MeshFilter[] filters,GameObject interior,MeshFilter cab)
        {
            Vector3 Turn(Vector3 d)=>new Vector3(-d.x,d.y,-d.z);
            // The headlight switch housing and its wires on the front-left wall
            // (x -.96..-.69, y 2.45..2.83, 0.2-7 cm proud) would be a dead copy;
            // James: leave it out. The box exception is the front-right box only.
            bool Switch(Vector3 p)=>p.x>-1.0f&&p.x<-.68f&&p.y>2.44f&&p.y<2.84f&&p.z<-1.352f;
            bool Kept(Vector3 p)=>!Switch(p)&&(p.z>=-1.37f||p.y>3.35f||(p.y<2.58f&&p.x>.78f&&p.x<1.12f));
            bool hasCab=cab!=null&&interior!=null&&cab.GetComponent<MeshRenderer>()!=null;
            if(!hasCab){const string missing="Fairlie rear window walls not built: native S060 interior cab is unavailable.";if(Main.Logger!=null)Main.Logger.Warning(missing);else Debug.LogWarning(missing);}
            foreach(int side in new[]{-1,1})
            {
                var inside=!hasCab?new Mesh():BoxSlice(cab,interior.transform,new Bounds(new Vector3(side*.975f,2.925f,-1.42f),new Vector3(.55f,1.05f,.26f)),
                    (a,b,c)=>Kept(a)&&Kept(b)&&Kept(c),S060FairliePlan.RearPoint,Turn,"Fairlie rear window wall "+(side<0?"right":"left"));
                if(hasCab&&inside.vertexCount==0){Object.DestroyImmediate(inside);throw new InvalidOperationException("Empty rear window slice.");}
                if(hasCab)NativePart(BodyRoot.transform,inside,cab.GetComponent<MeshRenderer>());else Object.DestroyImmediate(inside);
                var note=$"Fairlie rear window {(side<0?"right":"left")}: {(hasCab?inside.vertexCount/3:0)} interior wall triangles from the front.";
                if(Main.Logger!=null)Main.Logger.Log(note);else Debug.Log(note);
            }
        }
        // The rear tanks are the native tanks cut open at the cab, and native
        // skin is single sided, so from a cab window the open end showed the
        // grass through the back of the skin (James, rear left window). Add
        // reversed copies of the side skin and tank-top triangles within 1.2 m
        // of the cut, so their inner faces render in the same material.
        private static void AddInnerFaces(Mesh mesh)
        {
            var v=mesh.vertices;var n=mesh.normals;var uv=mesh.uv;var uv2=mesh.uv2;var colors=mesh.colors;var tangents=mesh.tangents;
            var nv=new List<Vector3>(v);var nn=new List<Vector3>(n);var nuv=new List<Vector2>(uv);var nuv2=new List<Vector2>(uv2);var nc=new List<Color>(colors);var nt=new List<Vector4>(tangents);
            var map=new Dictionary<int,int>();
            int Flip(int i)
            {
                if(map.TryGetValue(i,out int id))return id;
                id=nv.Count;map[i]=id;nv.Add(v[i]);nn.Add(n.Length==v.Length?-n[i]:Vector3.zero);
                if(uv.Length==v.Length)nuv.Add(uv[i]);if(uv2.Length==v.Length)nuv2.Add(uv2[i]);if(colors.Length==v.Length)nc.Add(colors[i]);if(tangents.Length==v.Length)nt.Add(tangents[i]);
                return id;
            }
            float limit=S060FairliePlan.CabFront+1.2f;
            var added=new List<List<int>>();
            for(int sub=0;sub<mesh.subMeshCount;sub++)
            {
                var t=mesh.GetTriangles(sub);var extra=new List<int>();
                for(int i=0;i<t.Length;i+=3)
                {
                    Vector3 a=v[t[i]],b=v[t[i+1]],c=v[t[i+2]];
                    if(Mathf.Max(a.z,Mathf.Max(b.z,c.z))>limit)continue;
                    var normal=(n.Length==v.Length)?(n[t[i]]+n[t[i+1]]+n[t[i+2]]).normalized:Vector3.zero;
                    float minX=Mathf.Min(Mathf.Abs(a.x),Mathf.Min(Mathf.Abs(b.x),Mathf.Abs(c.x))),minY=Mathf.Min(a.y,Mathf.Min(b.y,c.y)),maxY=Mathf.Max(a.y,Mathf.Max(b.y,c.y));
                    bool side=Mathf.Abs(normal.x)>.7f&&minX>1.15f&&minY>1.5f&&maxY<3.0f;
                    bool top=normal.y>.7f&&minX>.62f&&minY>2.6f&&maxY<2.95f;
                    if(!side&&!top)continue;
                    extra.Add(Flip(t[i]));extra.Add(Flip(t[i+2]));extra.Add(Flip(t[i+1]));
                }
                added.Add(extra);
            }
            if(nv.Count==v.Length)return;
            var originals=new List<int[]>();for(int sub=0;sub<mesh.subMeshCount;sub++)originals.Add(mesh.GetTriangles(sub));
            mesh.vertices=nv.ToArray();if(n.Length==v.Length)mesh.normals=nn.ToArray();if(uv.Length==v.Length)mesh.uv=nuv.ToArray();if(uv2.Length==v.Length)mesh.uv2=nuv2.ToArray();
            if(colors.Length==v.Length)mesh.colors=nc.ToArray();if(tangents.Length==v.Length)mesh.tangents=nt.ToArray();
            for(int sub=0;sub<originals.Count;sub++)mesh.SetTriangles(originals[sub].Concat(added[sub]).ToArray(),sub);
            mesh.RecalculateBounds();
        }
        internal void BuildBody(Transform car, Transform body, Action<Transform> attachFixedBody)
        {
            carRoot=car;nativeBody=body;
            // These separate LMS pieces belong to the original cab-end frame,
            // not either of the new articulated S060 front ends.
            foreach(var r in body.GetComponentsInChildren<Renderer>(true).Where(r=>r.name=="s060_bumper"||r.name=="s060_rear_subframe_left"||r.name=="s060_rear_subframe_right"||r.name=="s060_equalizer_pipe"))
            {retired.Add((r,r.enabled));r.enabled=false;}
            // Retain the native boiler neck and its measured open section;
            // replace only the lower branch with the proven articulated fit.
            nativeBranches=S060BodyPipes.Apply(body,Vector3.zero,true,false);
            BodyRoot = Group(body,"[Fairlie rigid rear boiler - decorative]"); Objects.Add(BodyRoot);
            var rear = Group(BodyRoot.transform,"Opposed native boiler and tanks").transform;
            rear.localPosition = new Vector3(0,0,2*S060FairliePlan.CabCentre); rear.localRotation = S060FairliePlan.Facing(true);
            var filters = body.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && !f.transform.IsChildOf(BodyRoot.transform)).ToArray();
            var source = filters.First(f => f.name == "s060_body").GetComponent<MeshRenderer>();
            foreach (var f in filters)
            {
                var renderer = f.GetComponent<MeshRenderer>();
                if (renderer == null || !renderer.enabled || !renderer.gameObject.activeInHierarchy ||
                    f.name.IndexOf("window",StringComparison.OrdinalIgnoreCase)>=0 ||
                    f.name.IndexOf("LOD",StringComparison.OrdinalIgnoreCase)>=0 ||
                    f.transform.IsChildOf(body.Find("DrivingMechanism_L")) || f.transform.IsChildOf(body.Find("DrivingMechanism_R"))) continue;
                var matrix = car.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                if (matrix.MultiplyPoint3x4(b.center).z + b.extents.magnitude < S060FairliePlan.CabFront) continue;
                // Front-end parts that reach below y 1.60 (lower lamps, handle,
                // air pump ...) are copied whole, never cut there, so the rear end
                // is complete. Others keep the proven section copy. The native cylinders are supplied by the Fairlie gear.
                if(f.name.IndexOf("cylinder",StringComparison.OrdinalIgnoreCase)>=0)continue;
                bool endPart=f.name!="s060_body"&&f.name!="s060_pilot"&&UsedBounds(f,car,out var low)&&low.z>=FrontEndZoneZ&&low.y<1.60f;
                Mesh copy;
                if(endPart)copy=WholeTriangles(f,car,(a,c,d)=>true,"Fairlie rear "+f.name);
                else
                {
                    float minimumY=f.name=="s060_pilot"?-1000f:1.60f;
                    copy = Section(f,car,S060FairliePlan.CabFront,minimumY,"Fairlie rear " + f.name,true);
                }
                if (copy.vertexCount == 0) { Object.DestroyImmediate(copy); continue; }
                if(f.name=="s060_body")AddInnerFaces(copy);
                NativePart(rear,copy,renderer);
                if(f.name=="s060_body")
                {
                    // The native front end (z >= NativeEndZ, below the plate) is kept
                    // as is at the front (see Retired below) and copied reversed
                    // onto the rear end.
                    // Whole triangles kept by the front's own rule below the
                    // plate in the end zone: closed shells, no cut faces.
                    var end=WholeTriangles(f,car,(a,c,d)=>!(FrontRetired(a)&&FrontRetired(c)&&FrontRetired(d))&&Mathf.Min(a.y,Mathf.Min(c.y,d.y))<1.60f&&Mathf.Max(a.z,Mathf.Max(c.z,d.z))>=S060FairliePlan.NativeEndZ,"Fairlie rear native end");
                    if(end.vertexCount==0)Object.DestroyImmediate(end);else NativePart(rear,end,renderer);
                }
            }
            // Coal hatch for the front-left bunker (James, 9 Dec 2026): only the
            // native cab's rear-wall hatch frame, turned to the front wall.
            // The native rear-wall coal hatch is in the cab interior prefab
            // (LocoS060_Interior/Static/s060_cab), not the LMS body: the same
            // readable donor and cab-local origin the 0-6-0 Tender uses. An empty
            // slice is an error, never skipped silently, but it must not abort
            // the rest of the body.
            var interior=car.GetComponent<TrainCar>()?.carLivery?.interiorPrefab;
            var cab=interior==null?null:interior.transform.Find("Static/s060_cab")?.GetComponent<MeshFilter>();
            foreach(bool front in new[]{true,false})
            {
                try
                {
                    if(cab==null||cab.GetComponent<MeshRenderer>()==null)throw new InvalidOperationException("Native S060 interior cab (Static/s060_cab) is unavailable.");
                    var hatch=CoalHatchSlice(cab,interior.transform,front);
                    if(hatch.vertexCount==0){Object.DestroyImmediate(hatch);throw new InvalidOperationException("Native coal hatch slice of s060_cab is empty.");}
                    NativePart(BodyRoot.transform,hatch,cab.GetComponent<MeshRenderer>());
                    var note=$"Fairlie {(front?"front":"rear")} coal hatch: {hatch.vertexCount/3} triangles from the interior s060_cab, scale {HatchScale:0.00}.";
                    if(Main.Logger!=null)Main.Logger.Log(note);else Debug.Log(note);
                }
                catch(Exception ex){if(Main.Logger!=null)Main.Logger.LogException("Fairlie "+(front?"front":"rear")+" coal hatch not built",ex);else Debug.LogWarning("Fairlie "+(front?"front":"rear")+" coal hatch not built: "+ex);}
            }
            if(S060FairliePlan.ReplaceRearWindows)
                try{BuildRearWindows(car,filters,interior,cab);}
                catch(Exception ex){if(Main.Logger!=null)Main.Logger.LogException("Fairlie rear windows not built",ex);else Debug.LogWarning("Fairlie rear windows not built: "+ex);}
            // Native LMS keeps both source LOD roots active. Copies must join
            // their source LOD levels, rather than rendering both at once.
            foreach(var group in car.GetComponentsInChildren<LODGroup>(true))
            {
                var levels=group.GetLODs();var changed=levels.ToArray();bool found=false;
                for(int i=0;i<changed.Length;i++)
                {
                    var additions=paint.Where(p=>p.renderer.transform.IsChildOf(BodyRoot.transform)&&levels[i].renderers.Contains(p.source)).Select(p=>(Renderer)p.renderer).ToArray();
                    if(additions.Length==0)continue;changed[i].renderers=levels[i].renderers.Concat(additions).ToArray();found=true;
                }
                if(found){lodHomes.Add((group,levels,group.localReferencePoint,group.size));group.SetLODs(changed);group.RecalculateBounds();}
            }
            attachFixedBody(BodyRoot.transform);
            // The native rear brake-release cable base (box and red lever) stays
            // at the native rear end, now mid-loco beside the rear engine's
            // first drivers, hanging below the frame. Lift it to the frame
            // underside (about y 1.40; James's screenshot, an estimate).
            foreach(var t in car.GetComponentsInChildren<Transform>(true))
            {
                if(t.name!="CableBase model"&&t.name!="CableBaseLever model")continue;
                var at=car.InverseTransformPoint(t.position);
                if(at.z<-5.8f||at.z>-3.0f||Mathf.Abs(at.x)>1f)continue;
                raised.Add((t,t.position));t.position+=car.TransformVector(new Vector3(0,.28f,0));
            }
            // Remove only fixed underframe and bunker geometry. Do not affect
            // live interior controls, cab windows, coal supply or fire effects.
            foreach(var f in filters.Where(f => f.name=="s060_body" || f.name=="s060_tank_l" || f.name.StartsWith("s060_bunker",StringComparison.Ordinal)))
            {
                if (!f.sharedMesh.isReadable) throw new InvalidOperationException("Native Fairlie shell is not readable.");
                var original=f.sharedMesh; var local=car.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var vertices=original.vertices; var copy=Object.Instantiate(original); copy.name="Fairlie local fixed-frame relief";
                bool Retired(Vector3 p) => f.name!="s060_tank_l"&&(FrontRetired(p) || (p.z < S060FairliePlan.CabRear-.005f));
                // The native cab-side ladders (rails and rungs, x +-1.15..1.45,
                // y .40..1.40, z -3.43..-2.77) are not underframe; keep them.
                bool Ladder(Vector3 p) => f.name=="s060_body"&&Mathf.Abs(p.x)>1.15f&&Mathf.Abs(p.x)<1.45f&&p.y>.40f&&p.y<1.40f&&p.z>-3.43f&&p.z<-2.77f;
                // James, 18 Dec: keep the native under-cab structure (floor plate
                // at y 1.62, main frames with their openings out to |x| .67,
                // inside the wheel backs): without it the cab had no floor from
                // below and the brake release at x .23 hung in mid-air.
                bool UnderCab(Vector3 p) => f.name=="s060_body"&&p.z>S060FairliePlan.CabRear-.12f&&p.z<S060FairliePlan.CabFront+.12f&&(p.y>=1.50f||Mathf.Abs(p.x)<=.67f);
                for(int sub=0;sub<original.subMeshCount;sub++)
                {var t=original.GetTriangles(sub);var output=new List<int>();for(int i=0;i<t.Length;i+=3) if(Enumerable.Range(0,3).All(k=>UnderCab(local.MultiplyPoint3x4(vertices[t[i+k]])))||Enumerable.Range(0,3).All(k=>Ladder(local.MultiplyPoint3x4(vertices[t[i+k]])))||!Enumerable.Range(0,3).All(k=>Retired(local.MultiplyPoint3x4(vertices[t[i+k]])))){output.Add(t[i]);output.Add(t[i+1]);output.Add(t[i+2]);}copy.SetTriangles(output,sub);}
                replaced.Add((f,original)); Meshes.Add(copy); f.sharedMesh=copy;
                if(f.name=="s060_body"||f.name=="s060_tank_l")
                {
                    // The live front shell needs the same open compartment;
                    // keep its mesh in the native filter's own coordinate space.
                    var cut=Section(f,car,-1000f,-1000f,"Fairlie front fireman coal relief",true,true);
                    Meshes.Add(cut);f.sharedMesh=cut;
                }
            }
            BuildFrontChassis(source);BuildRearChassis(source);
            var clearance=S060FairlieClearance.CylinderSweep(car,engines);
            if(clearance.Length>0)foreach(var filter in body.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=filter.GetComponent<Renderer>();
                if(renderer==null||!renderer.enabled||!renderer.gameObject.activeInHierarchy||filter.sharedMesh==null||!filter.sharedMesh.isReadable||filter.name=="s060_buffer_stems")continue;
                var trimmed=S060FairlieClearance.Trim(filter,car,clearance);if(trimmed==null)continue;
                if(!replaced.Any(h=>h.filter==filter))replaced.Add((filter,filter.sharedMesh));
                Meshes.Add(trimmed);filter.sharedMesh=trimmed;
            }
            // James: the rear smokebox plate needs the same steam-pipe opening
            // as the front. Relieve both authored plates around each swinging
            // chest collar with a curved slot following its swing path; no
            // other native or authored part is touched.
            var legs=S060FairlieClearance.SteamLegSlots(car,engines);
            foreach(var filter in BodyRoot.GetComponentsInChildren<MeshFilter>(true).Where(f=>f.name=="Front closed running plate"||f.name=="Rear running plate"))
            {
                if(filter.sharedMesh==null||!filter.sharedMesh.isReadable)continue;
                var trimmed=S060FairlieClearance.TrimPrisms(filter,car,legs);if(trimmed==null)continue;
                if(!replaced.Any(h=>h.filter==filter))replaced.Add((filter,filter.sharedMesh));
                Meshes.Add(trimmed);filter.sharedMesh=trimmed;
            }
        }
        // James: the front end showed daylight under the boiler. A fixed frame
        // as wide as the native S060 plates (x +/-.61) runs from the firebox
        // enclosure to the buffer beam, turning down behind it to carry the
        // front equipment. Full width stays above the swinging wheel crowns
        // (up to 1.50); the deeper part is a narrower web inside them, over the
        // bogie frame (top 1.34, ending at z 3.55, behind the downturn).
        private void BuildFrontChassis(MeshRenderer source)
        {
            const float half=.61f,rear=.16f,knee=3.60f,beam=3.84f,low=.96f,under=1.38f,flange=1.51f,top=1.62f,web=.38f;
            var b=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
            b.Box(new Vector3(-half,flange,rear),new Vector3(half,top,beam));
            b.Box(new Vector3(-web,under,rear),new Vector3(web,flange,beam));
            // Full width only as a plate against the beam: the swinging cylinders
            // reach in to x .385, and their relief cut a wider block open.
            const float plate=3.792f;
            b.Box(new Vector3(-web,low,knee),new Vector3(web,flange,plate));
            b.Box(new Vector3(-half,low,plate),new Vector3(half,flange,beam));
            NativePart(BodyRoot.transform,Finish(b,"Fairlie front chassis"),source);
        }
        // James: the rear half shows daylight between the bottom of the tank and
        // the drivers (red box on his screenshot, cab to the end beam). Same
        // section as the front chassis above, mirrored about the cab: a flange
        // x +/-.61 at y 1.51..1.62 over the wheel crowns, and a narrower web
        // x +/-.38 down to y 1.38 inside them. z runs from the cab's rear wall
        // to the end beam, where it turns down behind the beam as the front one
        // does: the beam is carried by this frame, not by the swinging cylinders
        // (James, 1 Jan 2027).
        private void BuildRearChassis(MeshRenderer source)
        {
            const float half=.61f,web=.38f,under=1.38f,flange=1.51f,top=1.62f,front=S060FairliePlan.CabRear,knee=-8.40f,plate=-8.592f,end=-8.64f,low=.96f;
            var b=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
            b.Box(new Vector3(-half,flange,end),new Vector3(half,top,front));
            b.Box(new Vector3(-web,under,end),new Vector3(web,flange,front));
            b.Box(new Vector3(-web,low,plate),new Vector3(web,flange,knee));
            b.Box(new Vector3(-half,low,end),new Vector3(half,flange,plate));
            NativePart(BodyRoot.transform,Finish(b,"Fairlie rear chassis"),source);
            // James, 18 Dec: no floor when looking up under the cab. The native
            // floor is the interior cab (top y 1.60-1.62), with no underside; this
            // closes it, above the driver flanges (about y 1.45).
            var floor=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
            floor.Box(new Vector3(-1.25f,1.53f,S060FairliePlan.CabRear),new Vector3(1.25f,1.59f,S060FairliePlan.CabFront));
            // The driver's footwell is sunk below that plate (x +/-.62, floor y
            // 1.40, z -2.40..-1.35) and the interior has no outside faces, so from
            // below its walls, damper and ash-dump rods showed through. A pan
            // closes it: just above the frame tops (1.31) where the bogies stay
            // under y 1.20, and only skinning the walls nearer the wheels.
            floor.Box(new Vector3(-.64f,1.315f,-2.72f),new Vector3(.64f,1.535f,-2.06f));
            floor.Box(new Vector3(-.64f,1.385f,-2.06f),new Vector3(.64f,1.535f,-1.316f));
            // Cross stretcher, hiding the inner end of the brake release pipe.
            floor.Box(new Vector3(-.40f,1.13f,-2.70f),new Vector3(.40f,1.32f,-2.57f));
            NativePart(BodyRoot.transform,Finish(floor,"Fairlie cab floor underside"),source);
        }
        // Authoring entry point: only original procedural geometry is exported.
        internal void BuildFixedBody(Transform root, Material[] dark)
        {
            // Rigid plate and end beam; the boiler/tanks above it never yaw.
            // Faces 5 mm inside y 1.62..1.66: the native tank floors have their
            // faces exactly there, and the plates z-fought under every tank.
            Box(root,"Rear running plate",new Vector3(-1.30f,1.625f,-8.72f),new Vector3(1.30f,1.655f,-3.47f),dark);
            Box(root,"Front closed running plate",new Vector3(-1.30f,1.625f,-1.313f),new Vector3(1.30f,1.655f,3.90f),dark);
            // Both end beams/pilots now use the native S060 front-end meshes.
            // One external bunker on each boiler's fireman's side: front left
            // and rear right. Both driver-side tanks retain their native tops.
            // Each runs forward over its side's native water hatch, which is
            // retired (front lid hidden; rear opening cut with the tank skin).
            const float outer=S060FairliePlan.BunkerOuterZ;
            foreach(bool rearBunker in new[]{false,true})
            {
                var bunker=Group(root,rearBunker?"Rear fireman bunker":"Front fireman bunker").transform;
                if(rearBunker){bunker.localPosition=new Vector3(0,0,2*S060FairliePlan.CabCentre);bunker.localRotation=S060FairliePlan.Facing(true);}
                const float x0=S060FairliePlan.BunkerOuterX,x1=S060FairliePlan.BunkerInnerX,y0=S060FairliePlan.BunkerFloorY,y1=y0+S060FairliePlan.BunkerWall,y2=S060FairliePlan.BunkerTopY,w=S060FairliePlan.BunkerWall;
                Box(bunker,"Coal bunker bottom",new Vector3(x0,y0,-1.30f),new Vector3(x1,y1,outer),dark);
                foreach(float x in new[]{x0,x1-w})Box(bunker,"Coal bunker side",new Vector3(x,y1,-1.30f),new Vector3(x+w,y2,outer),dark);
                foreach(float z in new[]{-1.30f,outer-w})Box(bunker,"Coal bunker end",new Vector3(x0,y1,z),new Vector3(x1,y2,z+w),dark);
            }
            // Same stepped exterior enclosure used by the native S060-derived
            // XV fit. Leave the rear firedoor open, but close side/bottom FX
            // sightlines above the wheel crowns and inside their inner faces.
            foreach(int side in new[]{-1,1})
            {
                const float back=-1.95f,front=.16f,bottom=1.16f,shoulder=1.60f,top=2.88f,lower=.44f,upper=.74f;
                // Only the part below the shoulder (the firebox and ashpan under the
                // cab floor) reaches back to z -1.95. The upper part starts at the
                // cab front wall: run to -1.95 it stood 0.64 m into the cab beside
                // the backhead, open at the back (James, 9 Dec 2026, red slab).
                const float upperBack=S060FairliePlan.CabFront;
                var shell=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
                shell.Quad(new Vector3(side*lower,bottom,back),new Vector3(side*lower,bottom,front),new Vector3(side*lower,shoulder,front),new Vector3(side*lower,shoulder,back),Vector3.right*side);
                shell.Quad(new Vector3(side*upper,shoulder,upperBack),new Vector3(side*upper,shoulder,front),new Vector3(side*upper,top,front),new Vector3(side*upper,top,upperBack),Vector3.right*side);
                shell.Quad(new Vector3(side*lower,shoulder,upperBack),new Vector3(side*lower,shoulder,front),new Vector3(side*upper,shoulder,front),new Vector3(side*upper,shoulder,upperBack),Vector3.down);
                shell.Quad(new Vector3(0,bottom,front),new Vector3(side*lower,bottom,front),new Vector3(side*lower,shoulder,front),new Vector3(0,shoulder,front),Vector3.forward);
                shell.Quad(new Vector3(0,shoulder,front),new Vector3(side*upper,shoulder,front),new Vector3(side*upper,top,front),new Vector3(0,top,front),Vector3.forward);
                shell.Quad(new Vector3(0,bottom,back),new Vector3(side*lower,bottom,back),new Vector3(side*lower,bottom,front),new Vector3(0,bottom,front),Vector3.down);
                // The native ember bed (LocoS060_firebox_coal, y1.22-1.32 to
                // z-1.828) hangs below the interior firebox shell (y1.328).
                // With the native cab underframe retired it showed through
                // this open back from beside the cab steps. Close the back
                // only below the cab floor pit, under the native firedoor.
                const float ashpanTop=1.34f;
                shell.Quad(new Vector3(0,bottom,back),new Vector3(side*lower,bottom,back),new Vector3(side*lower,ashpanTop,back),new Vector3(0,ashpanTop,back),Vector3.back);
                shell.Quad(new Vector3(0,top,upperBack),new Vector3(side*upper,top,upperBack),new Vector3(side*upper,top,front),new Vector3(0,top,front),Vector3.up);
                Draw(root,Finish(shell,"Firebox exterior enclosure "+side),dark);
            }
            var backhead=Group(root,"Rear backhead - no controls or simulation").transform;
            // This is an original static model, never a clone of the live Fire,
            // controller, ports, particles, controls or ignition components.
            var profile=new[]{new Vector2(-.66f,1.65f),new Vector2(.66f,1.65f),new Vector2(.66f,2.65f),new Vector2(.46f,3.01f),new Vector2(0,3.17f),new Vector2(-.46f,3.01f),new Vector2(-.66f,2.65f)};
            var builder=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)}; builder.PrismZ(-3.53f,-3.43f,profile);
            Draw(backhead,Finish(builder,"Decorative rear firebox backhead"),dark);
            Tube(backhead,"Cold firedoor rim",new[]{new Vector3(0,2.12f,-3.41f),new Vector3(0,2.12f,-3.37f)},.25f,dark);
            Box(backhead,"Closed cold firedoor",new Vector3(-.20f,1.94f,-3.38f),new Vector3(.20f,2.30f,-3.35f),dark);
            foreach(int side in new[]{-1,1})
            {
                Tube(backhead,"Decorative gauge " + side,new[]{new Vector3(side*.38f,2.72f,-3.41f),new Vector3(side*.38f,2.72f,-3.35f)},.09f,dark);
                Tube(backhead,"Blind gauge pipe " + side,new[]{new Vector3(side*.38f,2.64f,-3.38f),new Vector3(side*.38f,2.35f,-3.38f)},.014f,dark);
            }
        }
        internal void RefitEngine(Transform frame, Material[] bodyMaterials, Transform nativeBody=null)
        {
            if(!engines.Contains(frame))engines.Add(frame);
            foreach(var animator in frame.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            foreach(var reader in frame.GetComponentsInChildren<DV.Simulation.Ports.AnimatorPortReader>(true)) Object.DestroyImmediate(reader);
            var oldAxles=frame.Cast<Transform>().Where(t=>t.name.StartsWith("[axle]",StringComparison.Ordinal)).OrderBy(t=>t.localPosition.z).ToArray();
            if(oldAxles.Length!=2)throw new InvalidOperationException("Fairlie starts from a two-axle Meyer donor.");
            var middle=Object.Instantiate(oldAxles[0].gameObject,frame).transform; middle.name="[axle] Fairlie middle";
            var axles=new[]{oldAxles[0],middle,oldAxles[1]};
            for(int i=0;i<3;i++){var p=axles[i].localPosition;p.z=S060FairliePlan.Axles[i];axles[i].localPosition=p;}
            RemoveReturnCranks(axles);
            // Keep the donor's cylinder-cock effects, but retire its primitive
            // castings/motion. Both ends now alias complete native S060 gear.
            // "[S060 fitted effects 0.7]" is only an empty version marker; the
            // jets, drips and hiss live under the particle controller's object.
            foreach(var t in frame.Cast<Transform>().ToArray())
                if(!axles.Contains(t) && t.name!="[S060 fitted effects 0.7]" && t.name!=EngineEffects)
                    t.gameObject.SetActive(false);
            FitCockOutlets(frame);
            var root=Group(frame,"[Fairlie three-axle frame]").transform;
            var gear=new S060FairlieNativeGear(this,nativeBody);
            var b=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
            // James, 18 Dec: the spring rails stood too far out from the wheels
            // and too low (were x 1.20, y 1.22). Just outside the wheel faces,
            // above the coupling rods, under the tank floor.
            const float railX=.91f;
            foreach(int side in new[]{-1,1})
            {
                b.Box(new Vector3(side*.47f-.085f,1.14f,-2.12f),new Vector3(side*.47f+.085f,1.34f,3.40f));
                // Outer carrier connects spring seats and brake-hanger heads
                // to the inner frame through ties between the wheel crowns.
                b.Box(new Vector3(side*railX-.045f,1.34f,-2.08f),new Vector3(side*railX+.045f,1.375f,2.20f));
                foreach(float z in S060FairliePlan.Axles)
                {
                    b.Box(new Vector3(side*.60f-.055f,.65f,z-.20f),new Vector3(side*.60f+.055f,1.36f,z+.20f));
                    for(int leaf=0;leaf<5;leaf++)b.Box(new Vector3(side*railX-.045f,1.37f+leaf*.014f,z-.45f+leaf*.045f),new Vector3(side*railX+.045f,1.382f+leaf*.014f,z+.45f-leaf*.045f));
                    foreach(int end in new[]{-1,1})b.Box(new Vector3(side*railX-.06f,1.36f,z+end*.43f-.025f),new Vector3(side*railX+.06f,1.46f,z+end*.43f+.025f));
                }
            }
            foreach(float z in new[]{S060FairliePlan.InnerAxle*.5f,S060FairliePlan.OuterAxle*.5f})
                b.Box(new Vector3(-railX-.04f,1.34f,z-.045f),new Vector3(railX+.04f,1.375f,z+.045f));
            foreach(float z in new[]{-2.0f,.70f,2.70f})b.Box(new Vector3(-.58f,1.16f,z-.055f),new Vector3(.58f,1.29f,z+.055f));
            Draw(root,Finish(b,"Fairlie complete power-bogie frame"),bodyMaterials);
            gear.Fixed(root);
            foreach(int side in new[]{-1,1})gear.Moving(root,side);
            paint.AddRange(gear.Paint);
        }
        internal const string EngineEffects="[Meyer engine effects]";
        // Both donors were fitted to their own cylinders. Put every outlet on
        // the drain caps of the native cylinder this engine now carries: the
        // measured Meyer native-front values, moved to the Fairlie station.
        internal const float CockX=1.05f, CockY=.338f, CockSpread=.352f;
        internal static void FitCockOutlets(Transform frame)
        {
            var effects=frame.Find(EngineEffects);if(effects==null)return;
            foreach(var t in effects.GetComponentsInChildren<Transform>(true))
            {
                float end;
                if(t.name.StartsWith("Cock front ",StringComparison.Ordinal))end=CockSpread;
                else if(t.name.StartsWith("Cock rear ",StringComparison.Ordinal)||t.name.StartsWith("Water drip ",StringComparison.Ordinal))end=-CockSpread;
                else if(t.name.StartsWith("Cock audio ",StringComparison.Ordinal))end=0;
                else continue;
                float side=Mathf.Sign(frame.InverseTransformPoint(t.position).x);
                t.position=frame.TransformPoint(new Vector3(side*CockX,CockY,S060FairliePlan.CylinderZ+end));
            }
        }
        // Native s060_Wheels_01 carries two Walschaerts return-crank islands.
        // The Fairlie drives only native rods (no outside valve gear), so they
        // were left hanging on every wheel using that forging. These are the
        // same measured island bounds S060MeyerGearMounts removes for the
        // Meyer/Dockside main-rod wheels; the native journal/crankpin stays.
        internal static bool ReturnCrank(Bounds b) =>
            (b.min.x > 1.07f && b.min.x < 1.09f && b.max.x > 1.11f && b.max.x < 1.13f && b.min.y > -.48f && b.min.y < -.45f && b.max.y > 0 && b.max.y < .02f && b.min.z > -.20f && b.min.z < -.18f && b.max.z > .12f && b.max.z < .14f) ||
            (b.min.x > 1.06f && b.min.x < 1.08f && b.max.x > 1.16f && b.max.x < 1.19f && b.min.y > -.06f && b.max.y < 0 && b.min.z > -.17f && b.max.z < -.12f);
        private readonly Dictionary<Mesh,Mesh> cranklessWheels=new Dictionary<Mesh,Mesh>();
        private void RemoveReturnCranks(IEnumerable<Transform> axles)
        {
            foreach(var filter in axles.SelectMany(a=>a.GetComponentsInChildren<MeshFilter>(true)))
            {
                var source=filter.sharedMesh;if(source==null)continue;
                if(!cranklessWheels.TryGetValue(source,out var copy))
                {
                    copy=null;
                    if(source.isReadable)
                    {
                        var triangles=Enumerable.Range(0,source.subMeshCount).Select(source.GetTriangles).ToArray();
                        var ids=S060MeyerClearance.Islands(source.vertices,triangles,out var bounds);
                        var remove=bounds.Select(ReturnCrank).ToArray();int found=remove.Count(x=>x);
                        if(found!=0&&found!=2)throw new InvalidOperationException("Native Fairlie wheel has an incomplete return-crank pair: "+source.name);
                        if(found==2)
                        {
                            copy=Object.Instantiate(source);copy.name=source.name+" (Fairlie, no return crank)";Meshes.Add(copy);
                            for(int sub=0;sub<triangles.Length;sub++)copy.SetTriangles(Enumerable.Range(0,triangles[sub].Length/3).Where(i=>!remove[ids[triangles[sub][3*i]]]).SelectMany(i=>new[]{triangles[sub][3*i],triangles[sub][3*i+1],triangles[sub][3*i+2]}).ToArray(),sub);
                        }
                    }
                    else if(source.name.StartsWith("s060_Wheels_01",StringComparison.Ordinal))
                        throw new InvalidOperationException("Readable native01 wheel required to retire its unused return crank.");
                    cranklessWheels.Add(source,copy);
                }
                if(copy==null)continue;
                replaced.Add((filter,source));filter.sharedMesh=copy;
            }
        }
        internal MeshRenderer Box(Transform parent,string name,Vector3 lo,Vector3 hi,Material[] materials)
        {var b=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};b.Box(lo,hi);return Draw(parent,Finish(b,name),materials);}
        internal MeshRenderer Tube(Transform parent,string name,Vector3[] points,float radius,Material[] materials)
        {return Draw(parent,S060MeyerExhaustPipe.PathMesh(points,radius),materials,name);}
        private static Mesh Finish(S060MeyerBodywork.Builder b,string name)
        {var m=new Mesh{name=name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32,vertices=b.V.ToArray(),triangles=b.T.ToArray(),uv=b.UV.ToArray()};m.RecalculateNormals();m.RecalculateBounds();return m;}
        public void Dispose()
        {
            foreach(var h in lodHomes)if(h.group!=null){h.group.SetLODs(h.levels);h.group.localReferencePoint=h.point;h.group.size=h.size;}lodHomes.Clear();
            foreach(var h in raised)if(h.part!=null)h.part.position=h.position;raised.Clear();
            foreach(var h in retired)if(h.renderer!=null)h.renderer.enabled=h.enabled;retired.Clear();engines.Clear();
            foreach(var h in replaced)if(h.filter!=null)h.filter.sharedMesh=h.original;replaced.Clear();cranklessWheels.Clear();
            nativeBranches?.Dispose();nativeBranches=null;
            foreach(var go in Objects)if(go!=null){go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}Objects.Clear();
            foreach(var mesh in Meshes)if(mesh!=null)Object.DestroyImmediate(mesh);Meshes.Clear();paint.Clear();PaintRefresh=null;
        }
    }

    [DefaultExecutionOrder(100)]
    internal sealed class S060FairlieMotion : MonoBehaviour
    {
        private Transform frame; private Transform[] wheels; private Quaternion[] rotations; private Port phase; private bool reverse;
        private readonly Transform[] cranks=new Transform[2],coupling=new Transform[2],main=new Transform[2],crossheads=new Transform[2],pistons=new Transform[2];
        internal void Bind(Transform frame,Port phase,bool reverse=false)
        {
            this.frame=frame;this.phase=phase;this.reverse=reverse;
            wheels=frame.Cast<Transform>().Where(t=>t.name.StartsWith("[axle]",StringComparison.Ordinal)).SelectMany(a=>a.Cast<Transform>().Where(t=>t.name.Contains("driver L")||t.name.Contains("driver R"))).ToArray();rotations=wheels.Select(w=>w.localRotation).ToArray();
            var root=frame.Find("[Fairlie three-axle frame]");
            for(int i=0;i<2;i++){int side=i==0?-1:1;cranks[i]=wheels.Where(w=>w.name.Contains(side<0?"driver L":"driver R")).OrderBy(w=>frame.InverseTransformPoint(w.position).z).First();coupling[i]=root.Find("Coupling rod "+side);main[i]=root.Find("Main rod "+side);crossheads[i]=root.Find("Crosshead "+side);pistons[i]=root.Find("Piston rod "+side);}
            ApplyPose(phase.Value);
        }
        private void LateUpdate(){if(phase!=null)ApplyPose(phase.Value);}
        internal void ApplyPose(float value)
        {
            var rotation=Quaternion.AngleAxis((reverse?-360:360)*value,Vector3.right);
            for(int i=0;i<wheels.Length;i++)wheels[i].localRotation=rotation*rotations[i];
            for(int i=0;i<2;i++)
            {
                int side=i==0?-1:1;var wheel=cranks[i];
                Vector3 Pin(float x)=>frame.InverseTransformPoint(S060OilCupGeometry.Pin(frame,wheel,side*x));
                var first=Pin(S060OilCupGeometry.CouplingRodPlaneX);
                coupling[i].localPosition=first-new Vector3(0,0,S060FairliePlan.InnerAxle);
                var pin=Pin(S060OilCupGeometry.MainRodPlaneX);float dy=pin.y-S060FairliePlan.DriverRadius;
                var cross=new Vector3(pin.x,S060FairliePlan.DriverRadius,pin.z+Mathf.Sqrt(S060FairliePlan.MainRodLength*S060FairliePlan.MainRodLength-dy*dy));
                main[i].localPosition=pin;main[i].localRotation=Quaternion.FromToRotation(Vector3.forward,cross-pin);
                crossheads[i].localPosition=cross;
                var piston=pistons[i];var gland=new Vector3(side*S060FairlieNativeGear.PistonAxisX,S060FairliePlan.DriverRadius,2.68f);
                piston.localPosition=new Vector3(gland.x,cross.y,cross.z);piston.localRotation=Quaternion.identity;piston.localScale=new Vector3(1,1,gland.z-cross.z);
            }
        }
    }
}
#endif
