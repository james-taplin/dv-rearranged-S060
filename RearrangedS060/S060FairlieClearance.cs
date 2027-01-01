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
        // Designed car-space pose of an engine's bogie on straight level track.
        // Never use the live bogie here: a loco that loads on a curve has its
        // bogies already turned, and the sweep then reached the end beam and cut
        // away its back plate, frame and lamps (James, 1 Jan 2027).
        private static Matrix4x4 Designed(Transform frame,Quaternion swing)
        {
            bool rear=(frame.localRotation*Vector3.forward).z<0;
            return Matrix4x4.TRS(new Vector3(0,0,S060FairliePlan.Centre(rear)),swing,Vector3.one)
                *Matrix4x4.TRS(frame.localPosition,frame.localRotation,frame.localScale)*frame.worldToLocalMatrix;
        }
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
                foreach(var filter in cylinders)
                {
                    var mesh=filter.sharedMesh;if(!mesh.isReadable)throw new InvalidOperationException("Readable native cylinder required for measured Fairlie relief.");
                    var vertices=mesh.vertices;var points=mesh.triangles.Distinct().Select(i=>vertices[i]).ToArray();
                    if(points.Length==0)throw new InvalidOperationException("Native Fairlie casting has no referenced geometry.");
                    bool initialized=false;var bounds=new Bounds();
                    void Sample(Quaternion swing)
                    {
                        var matrix=Designed(frame,swing)*filter.transform.localToWorldMatrix;
                        foreach(var p in points)
                        {
                            var point=matrix.MultiplyPoint3x4(p);
                            if(!initialized){bounds=new Bounds(point,Vector3.zero);initialized=true;}else bounds.Encapsulate(point);
                        }
                    }
                    Sample(Quaternion.identity);
                    foreach(float yaw in new[]{-6f,0f,6f})foreach(float pitch in new[]{-1f,1f})foreach(float roll in new[]{-1f,1f})Sample(Quaternion.Euler(pitch,yaw,roll));
                    bounds.Expand(.016f);result.Add(bounds);
                }
            }
            return result.ToArray();
        }

        // Plate-height relief for each moving chest admission collar. The leg
        // rides on the power bogie while the running plate is fixed. The
        // collar's centre is sampled along its actual articulation path every
        // half degree of yaw (-6..+6); the opening is that path widened by the
        // relief radius, built from adjacent convex segments with round ends.
        // The radius covers the collar (r .131 at plate height), clearance and
        // the +/-1 degree pitch/roll offsets of the sampled contact sweep.
        internal const float SteamLegRadius=.18f,PlateLow=1.56f,PlateHigh=1.72f,SlotStepDegrees=.5f,SlotYawDegrees=6f;
        internal sealed class Prism
        {
            internal Vector2[] Outline; // convex, car-space (x,z)
            internal float Low,High;
        }
        internal static Prism[] SteamLegSlots(Transform car,IEnumerable<Transform> frames)
        {
            var result=new List<Prism>();
            foreach(var frame in frames)
            {
                if(frame==null||frame.parent==null)throw new InvalidOperationException("Fairlie steam-leg sweep requires its native bogie parent.");
                foreach(int side in new[]{-1,1})
                {
                    var socket=frame.Find("[Fairlie three-axle frame]/Native steam socket "+side)??throw new InvalidOperationException("Native cylinder admission socket missing.");
                    var path=new List<Vector2>();
                    int steps=Mathf.RoundToInt(2*SlotYawDegrees/SlotStepDegrees);
                    for(int k=0;k<=steps;k++)
                    {var p=Designed(frame,Quaternion.Euler(0,-SlotYawDegrees+k*SlotStepDegrees,0)).MultiplyPoint3x4(socket.position);path.Add(new Vector2(p.x,p.z));}
                    result.AddRange(Slot(path,SteamLegRadius));
                }
            }
            return result.ToArray();
        }
        private static IEnumerable<Prism> Slot(List<Vector2> path,float radius)
        {
            Vector2 Normal(int i)
            {
                var t=path[Math.Min(i+1,path.Count-1)]-path[Math.Max(i-1,0)];return new Vector2(-t.y,t.x).normalized;
            }
            for(int i=0;i+1<path.Count;i++)
            {
                Vector2 a=Normal(i)*radius,b=Normal(i+1)*radius;
                yield return new Prism{Outline=new[]{path[i]+a,path[i+1]+b,path[i+1]-b,path[i]-a},Low=PlateLow,High=PlateHigh};
            }
            // Round ends: a 32-gon circumscribing the relief circle.
            foreach(var c in new[]{path[0],path[path.Count-1]})
                yield return new Prism{Outline=Enumerable.Range(0,32).Select(k=>c+new Vector2(Mathf.Cos(k*Mathf.PI/16),Mathf.Sin(k*Mathf.PI/16))*(radius/Mathf.Cos(Mathf.PI/32))).ToArray(),Low=PlateLow,High=PlateHigh};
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
        private interface IHole
        {
            Bounds Box{get;}
            bool Intersects(List<Vertex> polygon);
            IEnumerable<List<Vertex>> Subtract(List<Vertex> polygon);
        }
        private sealed class BoxHole:IHole
        {
            private readonly Bounds box;internal BoxHole(Bounds box){this.box=box;}
            public Bounds Box=>box;
            public bool Intersects(List<Vertex> polygon)=>S060FairlieClearance.Intersects(polygon,box);
            public IEnumerable<List<Vertex>> Subtract(List<Vertex> polygon)=>S060FairlieClearance.Subtract(polygon,box);
        }
        // Convex prism: inside where dot(n,p)<=d for every plane.
        private sealed class PrismHole:IHole
        {
            private readonly (Vector3 n,float d)[] planes;private readonly Bounds box;
            internal PrismHole(Prism prism)
            {
                var o=prism.Outline;var centre=Vector2.zero;foreach(var p in o)centre+=p;centre/=o.Length;
                var list=new List<(Vector3,float)>{(Vector3.down,-prism.Low),(Vector3.up,prism.High)};
                for(int i=0;i<o.Length;i++)
                {
                    var a=o[i];var b=o[(i+1)%o.Length];var e=b-a;if(e.sqrMagnitude<1e-12f)continue;
                    var n=new Vector2(-e.y,e.x).normalized;if(Vector2.Dot(n,centre-a)>0)n=-n;
                    list.Add((new Vector3(n.x,0,n.y),Vector2.Dot(n,a)));
                }
                planes=list.ToArray();
                box=new Bounds(new Vector3(o[0].x,prism.Low,o[0].y),Vector3.zero);
                foreach(var p in o){box.Encapsulate(new Vector3(p.x,prism.Low,p.y));box.Encapsulate(new Vector3(p.x,prism.High,p.y));}
            }
            public Bounds Box=>box;
            public bool Intersects(List<Vertex> polygon)
            {
                var inside=polygon;
                foreach(var plane in planes){if(inside.Count<3)return false;inside=ClipPlane(inside,plane.n,plane.d,true);}
                return HasArea(inside);
            }
            public IEnumerable<List<Vertex>> Subtract(List<Vertex> polygon)
            {
                var pending=polygon;
                foreach(var plane in planes)
                {
                    if(pending.Count<3)yield break;
                    var outside=ClipPlane(pending,plane.n,plane.d,false);if(HasArea(outside))yield return outside;
                    pending=ClipPlane(pending,plane.n,plane.d,true);
                }
            }
        }
        private static List<Vertex> ClipPlane(List<Vertex> polygon,Vector3 n,float d,bool inside)
        {
            var output=new List<Vertex>();if(polygon.Count==0)return output;
            float Side(Vertex v)=>(d-Vector3.Dot(n,v.Position))*(inside?1:-1);
            var previous=polygon[polygon.Count-1];float a=Side(previous);
            foreach(var current in polygon)
            {
                float b=Side(current);
                if((a>=0)!=(b>=0))output.Add(Vertex.Between(previous,current,a/(a-b)));
                if(b>=0)output.Add(current);
                previous=current;a=b;
            }
            return output;
        }
        internal static Mesh Trim(MeshFilter filter,Transform car,Bounds[] holes)=>
            filter == null ? null : TrimBoxes(filter.sharedMesh, filter.transform, car, holes, " (Fairlie native cylinder sweep relief)");
        internal static Mesh TrimBoxes(Mesh source, Transform owner, Transform car, Bounds[] holes, string suffix) =>
            holes == null ? null : Trim(source, owner, car, holes.Select(b => (IHole)new BoxHole(b)).ToArray(), suffix);
        internal static Mesh TrimPrisms(MeshFilter filter,Transform car,Prism[] holes)=>
            filter==null||holes==null?null:Trim(filter.sharedMesh,filter.transform,car,holes.Select(p=>(IHole)new PrismHole(p)).ToArray()," (Fairlie curved steam-leg opening)");
        private static Mesh Trim(Mesh source,Transform owner,Transform car,IHole[] holes,string suffix)
        {
            if(source==null||holes==null||holes.Length==0)return null;
            if(!source.isReadable)throw new InvalidOperationException("Readable native mesh required for trimming: "+source.name);
            var vertices=source.vertices;var normals=source.normals;var uv=source.uv;var uv2=source.uv2;var colors=source.colors;var tangents=source.tangents;
            bool hasNormals=normals.Length==vertices.Length,hasUV=uv.Length==vertices.Length,hasUV2=uv2.Length==vertices.Length,
                hasColors=colors.Length==vertices.Length,hasTangents=tangents.Length==vertices.Length;
            var matrix=car.worldToLocalMatrix*owner.localToWorldMatrix;var toSource=matrix.inverse;
            var sections=Enumerable.Range(0,source.subMeshCount).Select(source.GetTriangles).ToArray();
            var referenced=sections.SelectMany(t=>t).Distinct().ToArray();if(referenced.Length==0)return null;
            // LMS bounds/vertex buffers include vertices belonging to other
            // split parts. Transform and test only the actual triangle owners.
            var input=new Dictionary<int,Vertex>(referenced.Length);
            foreach(int id in referenced)input.Add(id,new Vertex{Original=id,Position=matrix.MultiplyPoint3x4(vertices[id]),
                Normal=hasNormals?normals[id]:Vector3.zero,UV=hasUV?uv[id]:Vector2.zero,UV2=hasUV2?uv2[id]:Vector2.zero,
                Color=hasColors?colors[id]:Color.white,Tangent=hasTangents?tangents[id]:Vector4.zero});
            var footprint=new Bounds(input[referenced[0]].Position,Vector3.zero);foreach(var p in input.Values)footprint.Encapsulate(p.Position);
            if(!holes.Any(hole=>footprint.Intersects(hole.Box)))return null;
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
                    bool possible=false;foreach(var hole in holes)if(MayIntersect(lo,hi,hole.Box)){possible=true;break;}
                    // Most native faces lie nowhere near a cylinder. Preserve
                    // their original indices without polygon/list allocation.
                    if(!possible){result.Add(Add(a));result.Add(Add(b));result.Add(Add(c));continue;}
                    var original=new List<Vertex>{a,b,c};
                    var pieces=new List<List<Vertex>>{original};bool triangleChanged=false;
                    foreach(var hole in holes)
                    {
                        if(!MayIntersect(lo,hi,hole.Box))continue;
                        var remaining=new List<List<Vertex>>();
                        foreach(var piece in pieces)
                        {
                            if(!MayIntersect(piece,hole.Box)||!hole.Intersects(piece)){remaining.Add(piece);continue;}
                            changed=triangleChanged=true;remaining.AddRange(hole.Subtract(piece));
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
            var mesh=new Mesh{name=source.name+suffix,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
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
