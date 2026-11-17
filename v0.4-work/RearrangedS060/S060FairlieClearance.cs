#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace RearrangedS060
{
    // Measured local relief around the retained native cylinder castings.
    // Source meshes remain immutable; the conversion owns any returned copy.
    internal static class S060FairlieClearance
    {
        internal static Bounds[] CylinderSweep(Transform car,IEnumerable<Transform> frames)
        {
            var result=new List<Bounds>();
            foreach(var frame in frames)
            {
                if(frame==null||frame.parent==null)throw new InvalidOperationException("Fairlie cylinder sweep requires its native bogie parent.");
                var root=frame.Find("[Fairlie three-axle frame]");
                var cylinders=root==null?Array.Empty<MeshFilter>():root.GetComponentsInChildren<MeshFilter>(true)
                    .Where(f=>f.name.StartsWith("Native S060 cylinder ",StringComparison.Ordinal)&&f.sharedMesh!=null).ToArray();
                if(cylinders.Length!=2)throw new InvalidOperationException("Two complete native Fairlie cylinder castings required per engine.");
                var parent=frame.parent;var home=parent.localRotation;
                try
                {
                    foreach(var filter in cylinders)
                    {
                        var mesh=filter.sharedMesh;if(!mesh.isReadable)throw new InvalidOperationException("Readable native cylinder required for measured Fairlie relief.");
                        var vertices=mesh.vertices;var points=mesh.triangles.Distinct().Select(i=>vertices[i]).ToArray();
                        if(points.Length==0)throw new InvalidOperationException("Native Fairlie casting has no referenced geometry.");
                        bool initialized=false;var bounds=new Bounds();
                        void Sample()
                        {
                            var matrix=car.worldToLocalMatrix*filter.transform.localToWorldMatrix;
                            foreach(var p in points)
                            {
                                var point=matrix.MultiplyPoint3x4(p);
                                if(!initialized){bounds=new Bounds(point,Vector3.zero);initialized=true;}else bounds.Encapsulate(point);
                            }
                        }
                        parent.localRotation=home;Sample();
                        foreach(float yaw in new[]{-6f,0f,6f})foreach(float pitch in new[]{-1f,1f})foreach(float roll in new[]{-1f,1f})
                        {parent.localRotation=home*Quaternion.Euler(pitch,yaw,roll);Sample();}
                        bounds.Expand(.016f);result.Add(bounds);
                    }
                }
                finally{parent.localRotation=home;}
            }
            return result.ToArray();
        }

        private struct Vertex
        {
            internal int Original;
            internal Vector3 Position,Normal;
            internal Vector2 UV,UV2;
            internal Color Color;
            internal Vector4 Tangent;
            internal static Vertex Between(Vertex a,Vertex b,float fraction)
            {
                var t=Vector4.LerpUnclamped(a.Tangent,b.Tangent,fraction);
                var direction=new Vector3(t.x,t.y,t.z).normalized;
                return new Vertex{Original=-1,Position=Vector3.LerpUnclamped(a.Position,b.Position,fraction),
                    Normal=Vector3.LerpUnclamped(a.Normal,b.Normal,fraction).normalized,
                    UV=Vector2.LerpUnclamped(a.UV,b.UV,fraction),UV2=Vector2.LerpUnclamped(a.UV2,b.UV2,fraction),
                    Color=UnityEngine.Color.LerpUnclamped(a.Color,b.Color,fraction),
                    Tangent=new Vector4(direction.x,direction.y,direction.z,t.w<0?-1:1)};
            }
        }
        private static List<Vertex> Clip(List<Vertex> polygon,int axis,float edge,bool above)
        {
            var output=new List<Vertex>();if(polygon.Count==0)return output;
            var previous=polygon[polygon.Count-1];float a=(previous.Position[axis]-edge)*(above?1:-1);
            foreach(var current in polygon)
            {
                float b=(current.Position[axis]-edge)*(above?1:-1);
                if((a>=0)!=(b>=0))output.Add(Vertex.Between(previous,current,a/(a-b)));
                if(b>=0)output.Add(current);
                previous=current;a=b;
            }
            return output;
        }
        private static bool HasArea(List<Vertex> polygon)
        {
            for(int i=1;i+1<polygon.Count;i++)
                if(Vector3.Cross(polygon[i].Position-polygon[0].Position,polygon[i+1].Position-polygon[0].Position).sqrMagnitude>1e-16f)return true;
            return false;
        }
        private static bool MayIntersect(List<Vertex> polygon,Bounds box)
        {
            if(polygon.Count==0)return false;
            var lo=polygon[0].Position;var hi=lo;
            foreach(var vertex in polygon){lo=Vector3.Min(lo,vertex.Position);hi=Vector3.Max(hi,vertex.Position);}
            return MayIntersect(lo,hi,box);
        }
        private static bool MayIntersect(Vector3 lo,Vector3 hi,Bounds box)=>
            lo.x<=box.max.x&&hi.x>=box.min.x&&lo.y<=box.max.y&&hi.y>=box.min.y&&lo.z<=box.max.z&&hi.z>=box.min.z;
        private static bool Intersects(List<Vertex> polygon,Bounds box)
        {
            if(!MayIntersect(polygon,box))return false;
            var inside=polygon;
            for(int axis=0;axis<3&&inside.Count>=3;axis++)
            {inside=Clip(inside,axis,box.min[axis],true);inside=Clip(inside,axis,box.max[axis],false);}
            return HasArea(inside);
        }
        private static IEnumerable<List<Vertex>> Subtract(List<Vertex> polygon,Bounds box)
        {
            var pending=polygon;
            for(int axis=0;axis<3&&pending.Count>=3;axis++)
            {
                var below=Clip(pending,axis,box.min[axis],false);if(HasArea(below))yield return below;
                pending=Clip(pending,axis,box.min[axis],true);
                var above=Clip(pending,axis,box.max[axis],true);if(HasArea(above))yield return above;
                pending=Clip(pending,axis,box.max[axis],false);
            }
        }
        internal static Mesh Trim(MeshFilter filter,Transform car,Bounds[] holes)
        {
            if(filter==null||filter.sharedMesh==null||holes==null||holes.Length==0)return null;
            var source=filter.sharedMesh;if(!source.isReadable)throw new InvalidOperationException("Readable native shell required for Fairlie cylinder relief: "+filter.name);
            var vertices=source.vertices;var normals=source.normals;var uv=source.uv;var uv2=source.uv2;var colors=source.colors;var tangents=source.tangents;
            bool hasNormals=normals.Length==vertices.Length,hasUV=uv.Length==vertices.Length,hasUV2=uv2.Length==vertices.Length,
                hasColors=colors.Length==vertices.Length,hasTangents=tangents.Length==vertices.Length;
            var matrix=car.worldToLocalMatrix*filter.transform.localToWorldMatrix;var toSource=matrix.inverse;
            var sections=Enumerable.Range(0,source.subMeshCount).Select(source.GetTriangles).ToArray();
            var referenced=sections.SelectMany(t=>t).Distinct().ToArray();if(referenced.Length==0)return null;
            // LMS bounds/vertex buffers include vertices belonging to other
            // split parts. Transform and test only the actual triangle owners.
            var input=new Dictionary<int,Vertex>(referenced.Length);
            foreach(int id in referenced)input.Add(id,new Vertex{Original=id,Position=matrix.MultiplyPoint3x4(vertices[id]),
                Normal=hasNormals?normals[id]:Vector3.zero,UV=hasUV?uv[id]:Vector2.zero,UV2=hasUV2?uv2[id]:Vector2.zero,
                Color=hasColors?colors[id]:Color.white,Tangent=hasTangents?tangents[id]:Vector4.zero});
            var footprint=new Bounds(input[referenced[0]].Position,Vector3.zero);foreach(var p in input.Values)footprint.Encapsulate(p.Position);
            if(!holes.Any(box=>footprint.Intersects(box)))return null;
            var output=new List<Vertex>();var lookup=new Dictionary<int,int>();var triangles=new List<int>[sections.Length];bool changed=false;
            int Add(Vertex vertex)
            {
                if(vertex.Original>=0&&lookup.TryGetValue(vertex.Original,out int found))return found;
                int index=output.Count;output.Add(vertex);if(vertex.Original>=0)lookup.Add(vertex.Original,index);return index;
            }
            for(int sub=0;sub<sections.Length;sub++)
            {
                var result=triangles[sub]=new List<int>();var indices=sections[sub];
                for(int i=0;i<indices.Length;i+=3)
                {
                    var a=input[indices[i]];var b=input[indices[i+1]];var c=input[indices[i+2]];
                    var lo=Vector3.Min(a.Position,Vector3.Min(b.Position,c.Position));var hi=Vector3.Max(a.Position,Vector3.Max(b.Position,c.Position));
                    bool possible=false;foreach(var box in holes)if(MayIntersect(lo,hi,box)){possible=true;break;}
                    // Most native faces lie nowhere near a cylinder. Preserve
                    // their original indices without polygon/list allocation.
                    if(!possible){result.Add(Add(a));result.Add(Add(b));result.Add(Add(c));continue;}
                    var original=new List<Vertex>{a,b,c};
                    var pieces=new List<List<Vertex>>{original};bool triangleChanged=false;
                    foreach(var box in holes)
                    {
                        if(!MayIntersect(lo,hi,box))continue;
                        var remaining=new List<List<Vertex>>();
                        foreach(var piece in pieces)
                        {
                            if(!Intersects(piece,box)){remaining.Add(piece);continue;}
                            changed=triangleChanged=true;remaining.AddRange(Subtract(piece,box));
                        }
                        pieces=remaining;if(pieces.Count==0)break;
                    }
                    if(!triangleChanged){result.Add(Add(a));result.Add(Add(b));result.Add(Add(c));continue;}
                    foreach(var piece in pieces)for(int k=1;k+1<piece.Count;k++)
                    {
                        if(Vector3.Cross(piece[k].Position-piece[0].Position,piece[k+1].Position-piece[0].Position).sqrMagnitude<=1e-16f)continue;
                        result.Add(Add(piece[0]));result.Add(Add(piece[k]));result.Add(Add(piece[k+1]));
                    }
                }
            }
            if(!changed)return null;
            var mesh=new Mesh{name=source.name+" (Fairlie native cylinder sweep relief)",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            mesh.vertices=output.Select(p=>p.Original>=0?vertices[p.Original]:toSource.MultiplyPoint3x4(p.Position)).ToArray();
            if(hasNormals)mesh.normals=output.Select(p=>p.Normal).ToArray();
            if(hasUV)mesh.uv=output.Select(p=>p.UV).ToArray();
            if(hasUV2)mesh.uv2=output.Select(p=>p.UV2).ToArray();
            if(hasColors)mesh.colors=output.Select(p=>p.Color).ToArray();
            if(hasTangents)mesh.tangents=output.Select(p=>p.Tangent).ToArray();
            mesh.subMeshCount=sections.Length;for(int sub=0;sub<sections.Length;sub++)mesh.SetTriangles(triangles[sub],sub);
            mesh.RecalculateBounds();return mesh;
        }
    }
}
#endif
