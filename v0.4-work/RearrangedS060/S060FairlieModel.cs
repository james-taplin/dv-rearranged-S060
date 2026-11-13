#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using LocoSim.Implementations;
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
        internal GameObject BodyRoot;
        internal static GameObject Group(Transform parent, string name)
        { var go = new GameObject(name); go.transform.SetParent(parent, false); return go; }
        internal MeshRenderer Draw(Transform parent, Mesh mesh, Material[] materials, string name = null)
        {
            Meshes.Add(mesh);
            var go = Group(parent, name ?? mesh.name); go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = materials; return r;
        }
        internal void RefreshPaint()
        { foreach (var p in paint) if (p.renderer != null && p.source != null) p.renderer.sharedMaterials = p.source.sharedMaterials; }
        internal static Mesh Section(MeshFilter source, Transform datum, Func<Vector3, bool> select, string name)
        {
            var src = source.sharedMesh;
            if (src == null || !src.isReadable) throw new InvalidOperationException("Readable native mesh required: " + source.name);
            var matrix = datum.worldToLocalMatrix * source.transform.localToWorldMatrix;
            var v = src.vertices.Select(matrix.MultiplyPoint3x4).ToArray();
            var n = src.normals; var uv = src.uv; var tangent = src.tangents;
            var ids = new List<int>(); var tris = new List<int[]>(); var used = new HashSet<int>();
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                var input = src.GetTriangles(sub); var output = new List<int>();
                for (int i = 0; i < input.Length; i += 3)
                    if (select(v[input[i]]) && select(v[input[i+1]]) && select(v[input[i+2]]))
                        for (int k = 0; k < 3; k++) { output.Add(input[i+k]); used.Add(input[i+k]); }
                tris.Add(output.ToArray());
            }
            ids.AddRange(used); ids.Sort(); var map = ids.Select((id,i) => new {id,i}).ToDictionary(p => p.id,p => p.i);
            var normal = matrix.inverse.transpose;
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = ids.Select(i => v[i]).ToArray();
            mesh.normals = ids.Select(i => n.Length == src.vertexCount ? normal.MultiplyVector(n[i]).normalized : Vector3.up).ToArray();
            mesh.uv = ids.Select(i => uv.Length == src.vertexCount ? uv[i] : Vector2.zero).ToArray();
            if (tangent.Length == src.vertexCount) mesh.tangents = ids.Select(i => { var t=tangent[i]; var p=matrix.MultiplyVector(new Vector3(t.x,t.y,t.z)).normalized; return new Vector4(p.x,p.y,p.z,t.w); }).ToArray();
            mesh.subMeshCount = tris.Count;
            for (int sub = 0; sub < tris.Count; sub++) mesh.SetTriangles(tris[sub].Select(i => map[i]).ToArray(),sub);
            mesh.RecalculateBounds(); return mesh;
        }
        internal void BuildBody(Transform car, Transform body)
        {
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
                    f.name.IndexOf("LOD",StringComparison.OrdinalIgnoreCase)>=0 || f.name.IndexOf("smokebox_door",StringComparison.OrdinalIgnoreCase)>=0 ||
                    f.transform.IsChildOf(body.Find("DrivingMechanism_L")) || f.transform.IsChildOf(body.Find("DrivingMechanism_R"))) continue;
                var matrix = car.worldToLocalMatrix * f.transform.localToWorldMatrix;
                var b = f.sharedMesh.bounds;
                if (matrix.MultiplyPoint3x4(b.center).z + b.extents.magnitude < S060FairliePlan.CabFront) continue;
                var copy = Section(f,car,p => p.z >= S060FairliePlan.CabFront && p.y >= 1.60f,"Fairlie rear " + f.name);
                if (copy.vertexCount == 0) { Object.DestroyImmediate(copy); continue; }
                var r=Draw(rear,copy,renderer.sharedMaterials); paint.Add((r,renderer));
            }
            var dark=source.sharedMaterials;
            // Rigid plate and end beam; the boiler/tanks above it never yaw.
            Box(BodyRoot.transform,"Rear running plate",new Vector3(-1.30f,1.62f,-8.72f),new Vector3(1.30f,1.66f,-3.47f),dark);
            Box(BodyRoot.transform,"Front closed running plate",new Vector3(-1.30f,1.62f,-1.313f),new Vector3(1.30f,1.66f,3.90f),dark);
            Box(BodyRoot.transform,"Front rigid beam",new Vector3(-1.20f,.90f,3.82f),new Vector3(1.20f,1.24f,3.98f),dark);
            Box(BodyRoot.transform,"Rear end beam",new Vector3(-1.20f,.90f,-8.83f),new Vector3(1.20f,1.24f,-8.67f),dark);
            // Side bunker leaves the central firing aisle and right-hand entry
            // clear. The original finite coal pile/targets are fitted here.
            Box(BodyRoot.transform,"Coal bunker bottom",new Vector3(-1.42f,1.62f,-3.35f),new Vector3(-.86f,1.68f,-2.15f),dark);
            foreach(float x in new[]{-1.42f,-.89f})Box(BodyRoot.transform,"Coal bunker side",new Vector3(x,1.68f,-3.35f),new Vector3(x+.03f,2.25f,-2.15f),dark);
            foreach(float z in new[]{-3.35f,-2.18f})Box(BodyRoot.transform,"Coal bunker end",new Vector3(-1.42f,1.68f,z),new Vector3(-.86f,2.25f,z+.03f),dark);
            // Enclose the original live firebox bottom after its fixed frame is retired.
            foreach (int side in new[]{-1,1})
                Box(BodyRoot.transform,"Firebox lower cheek " + side,new Vector3(side*.42f-.02f,1.28f,-2.25f),new Vector3(side*.42f+.02f,1.72f,-.45f),dark);
            Tube(BodyRoot.transform,"Rear closed smokebox door",new[]{new Vector3(0,2.53f,-8.49f),new Vector3(0,2.53f,-8.57f)},.565f,dark);
            Tube(BodyRoot.transform,"Rear smokebox boss",new[]{new Vector3(0,2.53f,-8.57f),new Vector3(0,2.53f,-8.65f)},.105f,dark);
            foreach(int sign in new[]{-1,1})Tube(BodyRoot.transform,"Rear door handwheel spoke",new[]{new Vector3(sign*.16f,2.53f,-8.66f),new Vector3(0,2.53f,-8.66f)},.015f,dark);
            var backhead=Group(BodyRoot.transform,"Rear backhead - no controls or simulation").transform;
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
            // Remove only fixed underframe and bunker geometry. Do not affect
            // live interior controls, cab windows, coal supply or fire effects.
            foreach(var f in filters.Where(f => f.name=="s060_body" || f.name.StartsWith("s060_bunker",StringComparison.Ordinal)))
            {
                if (!f.sharedMesh.isReadable) throw new InvalidOperationException("Native Fairlie shell is not readable.");
                var original=f.sharedMesh; var local=car.worldToLocalMatrix*f.transform.localToWorldMatrix;
                var vertices=original.vertices; var copy=Object.Instantiate(original); copy.name="Fairlie local fixed-frame relief";
                bool Retired(Vector3 p) => (p.y<1.65f && p.z>-3.45f && p.z<3.85f) || (p.z < S060FairliePlan.CabRear-.005f);
                for(int sub=0;sub<original.subMeshCount;sub++)
                {var t=original.GetTriangles(sub);var output=new List<int>();for(int i=0;i<t.Length;i+=3) if(!Enumerable.Range(0,3).All(k=>Retired(local.MultiplyPoint3x4(vertices[t[i+k]])))){output.Add(t[i]);output.Add(t[i+1]);output.Add(t[i+2]);}copy.SetTriangles(output,sub);}
                replaced.Add((f,original)); Meshes.Add(copy); f.sharedMesh=copy;
            }
        }
        internal void RefitEngine(Transform frame, Material[] bodyMaterials)
        {
            foreach(var animator in frame.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            foreach(var reader in frame.GetComponentsInChildren<DV.Simulation.Ports.AnimatorPortReader>(true)) Object.DestroyImmediate(reader);
            var oldAxles=frame.Cast<Transform>().Where(t=>t.name.StartsWith("[axle]",StringComparison.Ordinal)).OrderBy(t=>t.localPosition.z).ToArray();
            if(oldAxles.Length!=2)throw new InvalidOperationException("Fairlie starts from a two-axle Meyer donor.");
            var middle=Object.Instantiate(oldAxles[0].gameObject,frame).transform; middle.name="[axle] Fairlie middle";
            var axles=new[]{oldAxles[0],middle,oldAxles[1]};
            for(int i=0;i<3;i++){var p=axles[i].localPosition;p.z=S060FairliePlan.Axles[i];axles[i].localPosition=p;}
            // Keep cylinders and native fitted effects. Their local datums move
            // together; old rods/guides/frame are replaced as one mechanism.
            foreach(var t in frame.Cast<Transform>().ToArray())
                if(!axles.Contains(t) && !(t.name.StartsWith("[Round cylinders",StringComparison.Ordinal)||t.name=="[Native S060 cylinders]"||t.name=="[S060 fitted effects 0.7]"))
                    t.gameObject.SetActive(false);
            foreach(var t in frame.Cast<Transform>().Where(t=>t.name.StartsWith("[Round cylinders",StringComparison.Ordinal)||t.name=="[Native S060 cylinders]"||t.name=="[S060 fitted effects 0.7]"))
                t.localPosition+=Vector3.forward*(S060FairliePlan.CylinderZ-MeyerPlan.CylinderZ);
            var root=Group(frame,"[Fairlie three-axle frame]").transform;
            var b=new S060MeyerBodywork.Builder{Paint=new Vector2(.6868f,.8948f)};
            foreach(int side in new[]{-1,1})
            {
                b.Box(new Vector3(side*.47f-.065f,1.14f,-2.12f),new Vector3(side*.47f+.065f,1.34f,3.40f));
                foreach(float z in S060FairliePlan.Axles)
                {
                    b.Box(new Vector3(side*.60f-.055f,.65f,z-.20f),new Vector3(side*.60f+.055f,1.22f,z+.20f));
                    for(int leaf=0;leaf<5;leaf++)b.Box(new Vector3(side*1.20f-.05f,1.25f+leaf*.014f,z-.45f+leaf*.045f),new Vector3(side*1.20f+.05f,1.262f+leaf*.014f,z+.45f-leaf*.045f));
                }
            }
            foreach(float z in new[]{-2.0f,.70f,2.70f})b.Box(new Vector3(-.58f,1.16f,z-.055f),new Vector3(.58f,1.29f,z+.055f));
            Draw(root,Finish(b,"Fairlie complete power-bogie frame"),bodyMaterials);
            // Native boiler-height main-rod geometry and three-pin coupling rod.
            foreach(int side in new[]{-1,1})
            {
                var rod=Draw(root,S060RodMesh.Build("Fairlie three-pin coupling rod",S060FairliePlan.Axles.Select(z=>new Vector2(0,z)).ToArray(),.114063f,.0595f),bodyMaterials).transform;
                rod.name="Coupling rod " + side;
                var main=Draw(root,S060RodMesh.Build("Fairlie main rod",new[]{Vector2.zero,new Vector2(0,S060FairliePlan.MainRodLength)},.135675f,.065f),bodyMaterials).transform;
                main.name="Main rod " + side;
                Box(root,"Crosshead " + side, new Vector3(-.07f,-.065f,-.08f),new Vector3(.07f,.065f,.08f),bodyMaterials);
                Tube(root,"Piston rod " + side,new[]{Vector3.zero,Vector3.forward},.022f,bodyMaterials);
                foreach(int edge in new[]{-1,1})Box(root,"Crosshead guide " + side + " " + edge,new Vector3(side*S060OilCupGeometry.MainRodPlaneX-.035f,S060FairliePlan.DriverRadius+edge*.105f-.02f,1.15f),new Vector3(side*S060OilCupGeometry.MainRodPlaneX+.035f,S060FairliePlan.DriverRadius+edge*.105f+.02f,2.02f),bodyMaterials);
                foreach(float z in S060FairliePlan.Axles)
                {
                    var shoe=Box(root,"Fairlie brake shoe " + side + " " + z,new Vector3(side*.76f-.075f,.30f,z+.58f),new Vector3(side*.76f+.075f,.63f,z+.72f),bodyMaterials);
                    BrakeRenderers.Add(shoe);
                    Tube(root,"Brake hanger",new[]{new Vector3(side*1.20f,1.24f,z+.60f),new Vector3(side*1.20f,.48f,z+.65f),new Vector3(side*.76f,.48f,z+.65f)},.022f,bodyMaterials);
                }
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
            foreach(var h in replaced)if(h.filter!=null)h.filter.sharedMesh=h.original;replaced.Clear();
            foreach(var go in Objects)if(go!=null){go.SetActive(false);if(Application.isPlaying)Object.Destroy(go);else Object.DestroyImmediate(go);}Objects.Clear();
            foreach(var mesh in Meshes)if(mesh!=null)Object.DestroyImmediate(mesh);Meshes.Clear();paint.Clear();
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
                var piston=pistons[i];var gland=new Vector3(side*S060OilCupGeometry.PistonAxisX,S060FairliePlan.DriverRadius,2.68f);
                piston.localPosition=new Vector3(gland.x,cross.y,cross.z);piston.localRotation=Quaternion.identity;piston.localScale=new Vector3(1,1,gland.z-cross.z);
            }
        }
    }
}
#endif
