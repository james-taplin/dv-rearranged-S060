#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace RearrangedS060
{
    // Original sketch geometry. The retained cab is a per-car native alias;
    // it is never exported. DVCC instantiates and processes this whole template.
    internal sealed class S060XvHtvModel : IDisposable
    {
        internal GameObject Template;
        private GameObject prototypeRoot;
        internal readonly List<Mesh> Meshes=new List<Mesh>();
        internal float FrontShift {get;private set;}
        private Material surface;
        private Vector2 bodyPaint=new Vector2(.05f,.05f),beamPaint=new Vector2(.05f,.05f);
        internal static Transform Group(Transform parent,string name)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        internal GameObject Build(Transform body,Material material,float frontShift)
        {
            surface=material;FrontShift=frontShift;
            prototypeRoot=new GameObject("[XV HTV inactive runtime template]");prototypeRoot.SetActive(false);
            Template=Group(prototypeRoot.transform,"XV HTV DVCC template").gameObject;Template.SetActive(false);
            var root=Template.transform;
            // Native cab, doors, backhead and bunker stay at their original datum.
            var source=S060XvHtvFixtures.NamedParts(body)["s060_body"];
            SamplePaint(source,body.parent);
            Cab(source,body.parent,root);
            S060XvHtvFixtures.Build(body,root,frontShift,Meshes);
            float end=4.092069f+frontShift;
            var fixedBody=Group(root,"Fixed body");
            Box(fixedBody,"Continuous running plate",new Vector3(-1.25f,1.60f,S060XvHtvPlan.CabFront),new Vector3(1.25f,1.66f,end-.01f));
            Box(fixedBody,"Firebox lower cladding",new Vector3(-.74f,1.60f,-1.32f),new Vector3(.74f,2.85f,-.45f));
            Tube(fixedBody,"Boiler barrel two shells",new Vector3(0,S060XvHtvPlan.BoilerY,-1.30f),new Vector3(0,S060XvHtvPlan.BoilerY,end-1.75f),.725f);
            Tube(fixedBody,"Smokebox",new Vector3(0,S060XvHtvPlan.BoilerY,end-1.75f),new Vector3(0,S060XvHtvPlan.BoilerY,end-.17f),.770f);
            Tube(fixedBody,"Front air receiver",new Vector3(.38f,1.87f,end-1.60f),new Vector3(.38f,1.87f,end-.50f),.16f);
            foreach(float z in new[]{end-1.40f,end-.70f})
            {
                Box(fixedBody,"Compressor mounting foot",new Vector3(-.61f,1.66f,z-.045f),new Vector3(-.15f,1.72f,z+.045f));
                Box(fixedBody,"Air receiver cradle",new Vector3(.18f,1.66f,z-.035f),new Vector3(.58f,1.73f,z+.035f));
            }
            Tube(fixedBody,"Compressor delivery header",new Vector3(-.18f,1.96f,end-.62f),new Vector3(.38f,1.96f,end-.62f),.025f,12);
            Tube(fixedBody,"Brake air delivery",new Vector3(.38f,1.87f,end-1.55f),new Vector3(.63f,1.50f,end-2.2f),.022f,12);
            Tube(fixedBody,"Receiver drain",new Vector3(.38f,1.72f,end-.80f),new Vector3(.38f,1.64f,end-.80f),.018f,12);
            Tube(fixedBody,"Compressor steam feed",new Vector3(-.38f,2.12f,end-.68f),new Vector3(-.38f,1.98f,end-.68f),.023f,12);
            Box(fixedBody,"Extended bunker floor",new Vector3(-1.30f,1.20f,S060XvHtvPlan.NativeBunkerRear-S060XvHtvPlan.RearExtension),new Vector3(1.30f,1.24f,S060XvHtvPlan.BunkerFront));
            foreach(int side in new[]{-1,1})
            {
                Box(fixedBody,"Main plate frame "+side,new Vector3(side*.56f-.014f,.63f,-3.4f),new Vector3(side*.56f+.014f,1.34f,end-.75f));
                Tube(fixedBody,"Long HP admission "+side,new Vector3(side*.77f,2.60f,1.3f),new Vector3(side*.77f,2.60f,2.45f),.045f);
                Tube(fixedBody,"Admission downpipe "+side,new Vector3(side*.77f,2.60f,2.45f),new Vector3(side*1.20f,1.18f,2.45f),.045f);
                Tube(fixedBody,"LP exhaust trunk "+side,new Vector3(side*1.24f,1.48f,2.90f),new Vector3(side*1.24f,1.48f,end-1.37f),.07f);
                Tube(fixedBody,"Exhaust to chimney "+side,new Vector3(side*1.24f,1.48f,end-1.37f),new Vector3(0,2.40f,end-1.37f),.07f);
            }
            var gear=new S060XvHtvNativeGear(body,Meshes);
            for(int group=0;group<2;group++)BuildEngine(root,group,gear);
            S060FairlieCarChanger.BodyMarkers(Template);
            Template.SetActive(true);
            return Template;
        }
        private void BuildEngine(Transform root,int group,S060XvHtvNativeGear gear)
        {
            var frame=Group(root,group==0?"Rear HP fixed engine":"Front LP fixed engine");
            var fixedParts=Group(frame,"Fixed");var moving=Group(frame,"Moving");
            float cylinderA=group==0?1.80f:2.55f,cylinderB=group==0?2.55f:3.30f;
            foreach(int side in new[]{-1,1})
            {
                float x=side*1.2f;
                gear.Cylinder(fixedParts,group,side,cylinderA,cylinderB);
                // Short rigid receiver connection between adjacent HP and LP.
                Tube(fixedParts,"Central receiver "+side,new Vector3(x,1.20f,2.43f),new Vector3(x,1.20f,2.68f),.065f);
                float centre=S060XvHtvPlan.Centre(group);
                float guide=centre+(group==0?S060XvHtvPlan.RodLength:-S060XvHtvPlan.RodLength);
                foreach(float y in new[]{.55f,.85f})Box(fixedParts,"Crosshead guide "+side,new Vector3(x-.085f,y-.022f,guide-.40f),new Vector3(x+.085f,y+.022f,guide+.40f));
                for(int end=0;end<2;end++)
                {
                    var cock=Group(fixedParts,"Cock "+(side>0?0:1)+" "+end);
                    cock.localPosition=new Vector3(x,.29f,end==0?cylinderA+.08f:cylinderB-.08f);cock.localRotation=Quaternion.Euler(90,0,0);
                }
                gear.Rod(Group(moving,"Main rod "+side),"Native main rod",side,false,S060XvHtvPlan.RodLength);
                Group(moving,"Piston rod "+side); // Native piston is part of the crosshead alias.
                gear.Crosshead(Group(moving,"Crosshead "+side),group,side);
                for(int link=0;link<2;link++)gear.Rod(Group(moving,"Coupling rod "+side+" "+link),"Native coupling rod",side,true,S060XvHtvPlan.Pitch);
                gear.Link(Group(moving,"Eccentric rod "+side),"Native eccentric rod",2.3f);
                Beam(moving,"Radius rod "+side,.018f,.018f);
                Beam(moving,"Combination lever "+side,.018f,.018f);
                Beam(moving,"Valve spindle "+side,.016f,.016f);
                for(int axle=0;axle<3;axle++)
                {
                    float z=S060XvHtvPlan.AxleZ(group,axle);
                    Box(fixedParts,"Axlebox "+side+" "+axle,new Vector3(side*.52f-.09f,.56f,z-.13f),new Vector3(side*.52f+.09f,.84f,z+.13f));
                    Box(fixedParts,"Leaf spring "+side+" "+axle,new Vector3(side*.56f-.065f,1.50f,z-.39f),new Vector3(side*.56f+.065f,1.58f,z+.39f));
                    if(axle!=1)Box(fixedParts,"Brake shoe "+side+" "+axle,new Vector3(side*.79f-.05f,.48f,z-.81f),new Vector3(side*.79f+.05f,.86f,z-.735f));
                    float seatX=side*1.36f;
                    Box(fixedParts,"Oil shelf "+side+" "+axle,new Vector3(seatX-.09f,1.68f,z-.08f),new Vector3(seatX+.09f,1.72f,z+.08f));
                    Tube(fixedParts,"Oil shelf stay",new Vector3(side*.56f,1.53f,z),new Vector3(seatX,1.68f,z),.022f,8);
                    var seat=Group(fixedParts,"Oil seat "+side+" "+axle);seat.localPosition=new Vector3(seatX,1.72f,z);
                }
                int outer=group==0?0:2;float oz=S060XvHtvPlan.AxleZ(group,outer);
                // Open frame window clears the stock crank/journal sweep,
                // including the bounded outer-axle guidance offsets.
                foreach(float dz in new[]{-.47f,.47f})Box(fixedParts,"Klien Lindner outside frame post "+side,new Vector3(side*.98f-.010f,.48f,oz+dz-.01f),new Vector3(side*.98f+.010f,1.18f,oz+dz+.01f));
                Box(fixedParts,"Klien Lindner outside frame crown "+side,new Vector3(side*.98f-.010f,1.12f,oz-.48f),new Vector3(side*.98f+.010f,1.18f,oz+.48f));
            }
            for(int axle=0;axle<3;axle++)
            {
                var steering=Group(moving,"Axle "+axle);steering.localPosition=new Vector3(0,.70f,S060XvHtvPlan.AxleZ(group,axle));
                bool outer=(group==0&&axle==0)||(group==1&&axle==2);Transform drive=null;
                if(outer)
                {
                    drive=Group(moving,"Fixed drive "+axle);drive.localPosition=steering.localPosition;
                    // Hollow wheel-carrying tube around the native inner shaft.
                    Ring(steering,"Hollow axle tube",0,1.40f,.130f,.150f);
                }
                foreach(int side in new[]{-1,1})
                {
                    var wheel=Group(steering,"Wheel "+side);
                    gear.Wheel(wheel,side,axle==1,drive==null?null:Group(drive,"Crank "+side));
                }
            }
        }
        private void Beam(Transform p,string name,float halfWidth,float halfHeight)=>Box(p,name,new Vector3(-halfWidth,-halfHeight,0),new Vector3(halfWidth,halfHeight,1));
        private void Box(Transform p,string name,Vector3 lo,Vector3 hi){var b=new S060MeyerBodywork.Builder();b.Box(lo,hi);Draw(p,name,b);}
        private void Ring(Transform p,string name,float x,float width,float inner,float outer)
        {
            var b=new S060MeyerBodywork.Builder();const int n=32;
            Vector3 P(float xx,float r,int i)=>new Vector3(xx,r*Mathf.Sin(i*2*Mathf.PI/n),r*Mathf.Cos(i*2*Mathf.PI/n));
            float a=x-width/2,c=x+width/2;
            for(int i=0;i<n;i++)
            {
                var norm=new Vector3(0,Mathf.Sin((i+.5f)*2*Mathf.PI/n),Mathf.Cos((i+.5f)*2*Mathf.PI/n));
                b.Quad(P(a,outer,i),P(c,outer,i),P(c,outer,i+1),P(a,outer,i+1),norm);
                b.Quad(P(a,inner,i+1),P(c,inner,i+1),P(c,inner,i),P(a,inner,i),-norm);
                b.Quad(P(a,inner,i),P(a,outer,i),P(a,outer,i+1),P(a,inner,i+1),Vector3.left);
                b.Quad(P(c,inner,i+1),P(c,outer,i+1),P(c,outer,i),P(c,inner,i),Vector3.right);
            }
            Draw(p,name,b);
        }
        private void Tube(Transform p,string name,Vector3 a,Vector3 c,float r,int n=24)
        {
            var b=new S060MeyerBodywork.Builder();var axis=(c-a).normalized;
            var u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.9f?Vector3.forward:Vector3.up).normalized;var v=Vector3.Cross(axis,u);
            for(int i=0;i<n;i++)
            {
                var q=(u*Mathf.Cos(i*2*Mathf.PI/n)+v*Mathf.Sin(i*2*Mathf.PI/n))*r;
                var t=(u*Mathf.Cos((i+1)*2*Mathf.PI/n)+v*Mathf.Sin((i+1)*2*Mathf.PI/n))*r;
                b.Quad(a+q,a+t,c+t,c+q,q+t);b.Tri(a,a+t,a+q,-axis);b.Tri(c,c+q,c+t,axis);
            }
            Draw(p,name,b);
        }
        private void Draw(Transform parent,string name,S060MeyerBodywork.Builder b)
        {
            // Sample a neutral native atlas patch; no new texture dependency.
            var m=new Mesh{name="XV HTV "+name,indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
            bool painted=name.StartsWith("Boiler")||name.StartsWith("Water tank")||name.StartsWith("Steam dome")||name.StartsWith("Sand box");
            var color=name.Contains("buffer beam")?beamPaint:painted?bodyPaint:new Vector2(.6868f,.8948f);
            m.SetVertices(b.V);m.SetTriangles(b.T,0);m.uv=Enumerable.Repeat(color,b.V.Count).ToArray();m.RecalculateNormals();m.RecalculateBounds();Meshes.Add(m);
            var go=Group(parent,name);go.gameObject.AddComponent<MeshFilter>().sharedMesh=m;go.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
        }
        private void SamplePaint(MeshFilter source,Transform car)
        {
            var mesh=source.sharedMesh;if(mesh==null||!mesh.isReadable)return;
            var matrix=car.worldToLocalMatrix*source.transform.localToWorldMatrix;var p=mesh.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var uv=mesh.uv;var tri=mesh.triangles;
            Vector2 Sample(Func<Vector3,Vector3,bool> match)
            {
                float biggest=0;var found=new Vector2(.6868f,.8948f);
                for(int i=0;i<tri.Length;i+=3)
                {int a=tri[i],b=tri[i+1],c=tri[i+2];var n=Vector3.Cross(p[b]-p[a],p[c]-p[a]);float area=n.magnitude;
                    if(area>biggest&&match((p[a]+p[b]+p[c])/3,n.normalized)){biggest=area;found=(uv[a]+uv[b]+uv[c])/3;}}
                return found;
            }
            bodyPaint=Sample((p,n)=>Mathf.Abs(n.x)>.9f&&p.x < -1.1f&&p.y>1.8f&&p.y<2.5f);
            beamPaint=Sample((p,n)=>Mathf.Abs(n.z)>.9f&&p.z>3.85f&&p.y>.8f&&p.y<1.3f);
        }
        private void Cab(MeshFilter source,Transform car,Transform root)
        {
            if(source.sharedMesh==null||!source.sharedMesh.isReadable)throw new InvalidOperationException("Readable split native S060 shell required.");
            var src=source.sharedMesh;var matrix=car.worldToLocalMatrix*source.transform.localToWorldMatrix;
            var p=src.vertices.Select(matrix.MultiplyPoint3x4).ToArray();var uv=src.uv;
            var positions=new List<Vector3>();var tex=new List<Vector2>();var sections=new List<int[]>();
            for(int sub=0;sub<src.subMeshCount;sub++)
            {
                var output=new List<int>();var tri=src.GetTriangles(sub);
                for(int i=0;i<tri.Length;i+=3)
                {
                    var polygon=new List<(Vector3 p,Vector2 uv)>();
                    for(int k=0;k<3;k++){int j=tri[i+(matrix.determinant<0?(k==0?0:3-k):k)];polygon.Add((p[j],uv.Length==p.Length?uv[j]:Vector2.zero));}
                    var clipped=new List<(Vector3 p,Vector2 uv)>();var last=polygon[2];
                    foreach(var next in polygon)
                    {
                        // Measured native cab wall reaches z=-1.250, beyond
                        // the window plane (-1.313). Retain the entire wall.
                        float a=-1.24f-last.p.z,b=-1.24f-next.p.z;
                        if((a>=0)!=(b>=0)){float t=a/(a-b);clipped.Add((Vector3.Lerp(last.p,next.p,t),Vector2.Lerp(last.uv,next.uv,t)));}
                        if(b>=0)clipped.Add(next);last=next;
                    }
                    // Retain cab/bunker above the plate, retiring the old fixed
                    // axle/brake frame. The rear beam is authored separately.
                    var upper=new List<(Vector3 p,Vector2 uv)>();
                    if(clipped.Count>0)
                    {
                        var previous=clipped[clipped.Count-1];
                        foreach(var next in clipped)
                        {float a=previous.p.y-1.21f,b=next.p.y-1.21f;
                            if((a>=0)!=(b>=0)){float t=a/(a-b);upper.Add((Vector3.Lerp(previous.p,next.p,t),Vector2.Lerp(previous.uv,next.uv,t)));}
                            if(b>=0)upper.Add(next);previous=next;}
                    }
                    for(int k=1;k+1<upper.Count;k++)foreach(var vertex in new[]{upper[0],upper[k],upper[k+1]})
                    {output.Add(positions.Count);positions.Add(vertex.p);tex.Add(vertex.uv);}
                }
                sections.Add(output.ToArray());
            }
            var mesh=new Mesh{name="XV HTV retained native cab",indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};mesh.SetVertices(positions);mesh.SetUVs(0,tex);mesh.subMeshCount=sections.Count;
            for(int i=0;i<sections.Count;i++)mesh.SetTriangles(sections[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();Meshes.Add(mesh);
            var go=Group(root,"Retained S060 cab and bunker");go.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;go.gameObject.AddComponent<MeshRenderer>().sharedMaterials=source.GetComponent<Renderer>().sharedMaterials;
        }
        public void Dispose()
        {if(prototypeRoot!=null)S060FairlieCarChanger.DestroyOwned(prototypeRoot);prototypeRoot=null;Template=null;foreach(var m in Meshes)if(m!=null)S060FairlieCarChanger.DestroyOwned(m);Meshes.Clear();}
    }
}
#endif
