#if B99_S060_ARTICULATED
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;
namespace RearrangedS060
{
    // Metres in native car space. Wheelbase/stroke use the reported catalogue targets.
    // James requested larger machinery and about 150 kN at 5 km/h; dimensions are an S060 adaptation.
    // Remaining layout dimensions are explicit engineering choices for this S060 adaptation.
    internal static class S060DryopeLayout
    {
        internal const float Radius = S060Selection.DryopeRollingRadius, Wheelbase = 2.70f, CentreZ = .1498f;
        // Place the transverse shaft ahead of the driver's swept rim/spokes.
        // The shorter rod retains the original crosshead travel and cylinder position.
        internal const float CrankY = 1.05f, CrankZ = 2.15f, CrankRadius = .1778f, RodLength = .40f;
        internal const float CylinderZ = 3.20f, CylinderHalfLength = .28f, RodX = 1.08f, WheelRodX = .94f;
        internal const float CrankWebX=.96f;
        internal const float WheelScale = Radius / S060Parts.DriverRadius;
        internal const float WheelThrow = .33535485f * WheelScale;
        internal const int PinionTeeth=24,DrivenTeeth=48;
        internal const float GearX=.85f,GearWidth=.03f;
        internal static float AxleZ(int i) => CentreZ + (i - 1) * Wheelbase / 2;
        internal static Vector3 CrankPin(double turns, int side)
        {
            // One external spur mesh reverses shaft rotation. Cylinder index 0 is right.
            double a = turns * 2 * Math.PI + (side < 0 ? Math.PI / 2 : 0);
            return new Vector3(side * RodX, CrankY + CrankRadius * (float)Math.Sin(a), CrankZ + CrankRadius * (float)Math.Cos(a));
        }
        internal static Vector3 Crosshead(double turns, int side)
        {
            var pin = CrankPin(turns, side); float dy = pin.y - CrankY;
            return new Vector3(pin.x, CrankY, pin.z + Mathf.Sqrt(RodLength * RodLength - dy * dy));
        }
        internal static Vector3 WheelPin(double turns, int side, int axle)
        {
            double a = -turns / 2 * 2 * Math.PI + (side < 0 ? Math.PI / 2 : 0);
            return new Vector3(side * WheelRodX, Radius + WheelThrow * (float)Math.Sin(a), AxleZ(axle) + WheelThrow * (float)Math.Cos(a));
        }
    }

    internal sealed class S060DryopeModel : IDisposable
    {
        internal readonly List<Mesh> Meshes = new List<Mesh>();
        internal GameObject Root;
        private Material surface;
        private int segments;
        internal GameObject Build(Transform parent, Material material, int radialSegments = 24)
        {
            surface=material; segments=radialSegments;
            Root=Group(parent,"Dryope authored mechanism").gameObject;
            var fixedRoot=Group(Root.transform,"Fixed"); var moving=Group(Root.transform,"Moving");
            foreach(int side in new[]{-1,1})
            {
                float x=side*.57f;
                Box(fixedRoot,"Plate frame "+side,new Vector3(x-.035f,.49f,-1.53f),new Vector3(x+.035f,1.12f,3.48f));
                Box(fixedRoot,"Frame top flange "+side,new Vector3(x-.10f,1.08f,-1.53f),new Vector3(x+.10f,1.14f,3.48f));
                Box(fixedRoot,"Running plate carrier "+side,new Vector3(x-.035f,1.12f,-1.53f),new Vector3(x+.035f,1.62f,3.48f));
                for(int i=0;i<3;i++)
                {
                    float z=S060DryopeLayout.AxleZ(i);
                    Suspension(fixedRoot,side,i);
                    Brake(fixedRoot,side,i);
                    Box(fixedRoot,"Oil shelf "+side+" "+i,new Vector3(side*1.04f-.07f,1.33f,z-.07f),new Vector3(side*1.04f+.07f,1.36f,z+.07f));
                    Tube(fixedRoot,"Oil shelf support",new Vector3(x,1.31f,z),new Vector3(side*1.04f,1.34f,z),.025f);
                    var seat=Group(fixedRoot,"Oil seat "+(side<0?i:i+3));seat.localPosition=new Vector3(side*1.04f,1.36f,z);
                }
                float cx=side*S060DryopeLayout.RodX;
                Tube(fixedRoot,"Horizontal cylinder "+side,new Vector3(cx,1.05f,2.92f),new Vector3(cx,1.05f,3.48f),.325f);
                foreach(float z in new[]{2.92f,3.46f})Tube(fixedRoot,"Cylinder cover "+side,new Vector3(cx,1.05f,z),new Vector3(cx,1.05f,z+.025f),.345f);
                Box(fixedRoot,"Steam chest "+side,new Vector3(cx-.19f,1.32f,2.98f),new Vector3(cx+.19f,1.50f,3.40f));
                Tube(fixedRoot,"Steam admission "+side,new Vector3(cx,1.44f,3.25f),new Vector3(side*.60f,1.62f,3.25f),.065f);
                Tube(fixedRoot,"Exhaust branch "+side,new Vector3(cx,1.52f,3.05f),new Vector3(0,1.65f,3.05f),.075f);
                Tube(fixedRoot,"Cylinder mounting bracket "+side,new Vector3(x,1.10f,3.08f),new Vector3(cx,1.10f,3.08f),.08f);
                foreach(float y in new[]{.80f,1.30f})Box(fixedRoot,"Crosshead guide "+side,new Vector3(cx-.065f,y-.025f,2.32f),new Vector3(cx+.065f,y+.025f,2.97f));
                BearingHousing(fixedRoot,side);
                var gland=Ring(fixedRoot,"Piston rod gland "+side,0,.07f,.037f,.082f);
                gland.localPosition=new Vector3(cx,1.05f,2.91f);gland.localRotation=Quaternion.Euler(0,90,0);
                // Open guide yoke: the main rod passes between the upper/lower arms.
                foreach(float y in new[]{.77f,1.33f})Box(fixedRoot,"Guide carrier "+side,new Vector3(cx-.11f,y-.025f,2.30f),new Vector3(cx+.11f,y+.025f,2.34f));
                Tube(fixedRoot,"Guide carrier bracket "+side,new Vector3(x,1.37f,2.32f),new Vector3(cx,1.37f,2.32f),.045f);
                for(int end=0;end<2;end++)
                {
                    float z=end==0?2.98f:3.40f;
                    Tube(fixedRoot,"Cylinder drain "+side+" "+end,new Vector3(cx,.74f,z),new Vector3(cx,.66f,z),.015f);
                    var marker=Group(fixedRoot,"Cock "+(side>0?0:1)+" "+end);marker.localPosition=new Vector3(cx,.66f,z);marker.localRotation=Quaternion.Euler(90,0,0);
                }
                ForgedBeam(moving,"Main rod "+side,.043f,.055f);
                CrossheadBlock(moving,side);
                BearingEnd(moving,"Main bearing "+side,side,.085f);
                Tube(moving,"Piston rod "+side,Vector3.zero,Vector3.forward,.035f);
                ForgedBeam(moving,"Coupling rod "+side,.035f,.052f);
                Tube(moving,"Valve spindle "+side,Vector3.zero,Vector3.forward,.020f);
                for(int axle=0;axle<3;axle++)BearingEnd(moving,"Rod boss "+side+" "+axle,side,.10f);
                ForgedBeam(moving,"Crank web "+side,.043f,.072f);
            }
            foreach(float z in new[]{-1.50f,2.20f,3.45f})Box(fixedRoot,"Frame stretcher",new Vector3(-.60f,.98f,z-.045f),new Vector3(.60f,1.13f,z+.045f));
            Tube(fixedRoot,"Exhaust riser",new Vector3(0,1.65f,3.05f),new Vector3(0,2.0f,3.05f),.09f);
            Crankshaft(moving);
            // One visible right-hand 24:48 spur pair drives the coupled axle group.
            var delta=new Vector2(S060DryopeLayout.CrankZ-S060DryopeLayout.AxleZ(2),S060DryopeLayout.CrankY-S060DryopeLayout.Radius);
            float pinion=delta.magnitude/3,gear=pinion*2;
            float contactAngle=Mathf.Atan2(delta.y,delta.x),module=2*pinion/S060DryopeLayout.PinionTeeth;
            var crankGear=SpurGear(moving,"Crank pinion 24 teeth",S060DryopeLayout.PinionTeeth,pinion,contactAngle+Mathf.PI+Mathf.PI/S060DryopeLayout.PinionTeeth,false);
            crankGear.localPosition=new Vector3(0,S060DryopeLayout.CrankY,S060DryopeLayout.CrankZ);
            GearGuard(fixedRoot,gear+module,pinion+module,contactAngle);
            for(int axle=0;axle<3;axle++)
            {
                var wheel=Group(moving,"Axle "+axle);wheel.localPosition=new Vector3(0,S060DryopeLayout.Radius,S060DryopeLayout.AxleZ(axle));
                if(axle==2)SpurGear(wheel,"Driven gear 48 teeth",S060DryopeLayout.DrivenTeeth,gear,contactAngle,true);
                foreach(int side in new[]{-1,1})
                {
                    // Alias the installed middle driver at runtime; never export game meshes.
                    // Preserve native lateral dimensions/gauge and quartering, resize only Y/Z.
                    var native=Group(wheel,"Native S060 driver "+side);
                    native.localScale=new Vector3(side,S060DryopeLayout.WheelScale,S060DryopeLayout.WheelScale);
                    native.localRotation=Quaternion.Euler(side<0?180:-90,0,0);
                    native.gameObject.AddComponent<MeshFilter>();
                    native.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;
                }
            }
            return Root;
        }
        private void Suspension(Transform parent,int side,int axle)
        {
            float x=side*.57f,z=S060DryopeLayout.AxleZ(axle);
            var b=new S060MeyerBodywork.Builder();
            // Chamfered axlebox, separate front cover and hex cover fasteners.
            var profile=new[]{new Vector2(-.12f,-.09f),new Vector2(-.09f,-.12f),new Vector2(.09f,-.12f),new Vector2(.12f,-.09f),new Vector2(.12f,.09f),new Vector2(.09f,.12f),new Vector2(-.09f,.12f),new Vector2(-.12f,.09f)};
            Vector3 P(int i,float dx)=>new Vector3(x+dx,.60f+profile[i].x,z+profile[i].y);
            for(int i=0;i<8;i++)
            {
                int j=(i+1)%8;
                b.Quad(P(i,-.105f),P(j,-.105f),P(j,.105f),P(i,.105f),new Vector3(0,profile[i].x+profile[j].x,profile[i].y+profile[j].y));
                foreach(int face in new[]{-1,1})b.Tri(new Vector3(x+face*.105f,.60f,z),P(i,face*.105f),P(j,face*.105f),Vector3.right*face);
            }
            CylinderX(b,new Vector3(x+(side>0?.105f:-.125f),.60f,z),.083f,.02f,segments);
            foreach(int yy in new[]{-1,1})foreach(int zz in new[]{-1,1})CylinderX(b,new Vector3(x+(side>0?.125f:-.14f),.60f+yy*.061f,z+zz*.061f),.016f,.015f,6);
            Draw(parent,"Axlebox and cover "+side+" "+axle,b);
            foreach(int end in new[]{-1,1})Box(parent,"Horn guide",new Vector3(x-.125f,.43f,z+end*.15f-.025f),new Vector3(x+.125f,.79f,z+end*.15f+.025f));
            Box(parent,"Horn keeper",new Vector3(x-.13f,.42f,z-.18f),new Vector3(x+.13f,.46f,z+.18f));
            Box(parent,"Spring saddle",new Vector3(x-.05f,.71f,z-.045f),new Vector3(x+.05f,.85f,z+.045f));
            // Layered cambered leaves; each shorter leaf remains visibly separate.
            for(int leaf=0;leaf<6;leaf++)
            {
                float half=.34f-leaf*.035f;var spring=new S060MeyerBodywork.Builder();int steps=segments>12?12:6;
                for(int n=0;n<steps;n++)
                {
                    float a=-half+2*half*n/steps,c=-half+2*half*(n+1)/steps;
                    float Ya(float d)=>.84f+leaf*.019f+.065f*(d/.34f)*(d/.34f);
                    Vector3 Q(float d,float dx,float dy)=>new Vector3(x+dx,Ya(d)+dy,z+d);
                    spring.Quad(Q(a,-.065f,0),Q(c,-.065f,0),Q(c,.065f,0),Q(a,.065f,0),Vector3.down);
                    spring.Quad(Q(a,-.065f,.014f),Q(a,.065f,.014f),Q(c,.065f,.014f),Q(c,-.065f,.014f),Vector3.up);
                    foreach(int s in new[]{-1,1})spring.Quad(Q(a,s*.065f,0),Q(a,s*.065f,.014f),Q(c,s*.065f,.014f),Q(c,s*.065f,0),Vector3.right*s);
                    if(n==0)spring.Quad(Q(a,-.065f,0),Q(a,.065f,0),Q(a,.065f,.014f),Q(a,-.065f,.014f),Vector3.back);
                    if(n==steps-1)spring.Quad(Q(c,-.065f,0),Q(c,-.065f,.014f),Q(c,.065f,.014f),Q(c,.065f,0),Vector3.forward);
                }
                Draw(parent,"Cambered spring leaf "+leaf,spring);
            }
            Box(parent,"Spring centre clamp",new Vector3(x-.079f,.827f,z-.035f),new Vector3(x+.079f,.965f,z+.035f));
            foreach(int end in new[]{-1,1})
            {
                float ez=z+end*.34f;
                var eye=Ring(parent,"Spring eye",x,.145f,.018f,.035f);eye.localPosition=new Vector3(0,.91f,ez);
                foreach(int face in new[]{-1,1})Box(parent,"Spring shackle plate",new Vector3(x+face*.085f-.012f,.89f,ez-.034f),new Vector3(x+face*.085f+.012f,1.02f,ez+.034f));
                foreach(float y in new[]{.91f,1f})Tube(parent,"Spring shackle pin",new Vector3(x-.11f,y,ez),new Vector3(x+.11f,y,ez),.024f);
            }
        }
        private void Brake(Transform parent,int side,int axle)
        {
            float x=side*.78f,z=S060DryopeLayout.AxleZ(axle);
            // Concave face follows the resized native tread with running clearance.
            void Arc(string name,float inner,float outer,float width)
            {
                var b=new S060MeyerBodywork.Builder();int steps=segments>12?10:5;
                Vector3 P(float a,float r,float dx)=>new Vector3(x+dx,.60f+r*Mathf.Sin(a),z-r*Mathf.Cos(a));
                for(int i=0;i<steps;i++)
                {
                    float a=-.23f+.46f*i/steps,c=-.23f+.46f*(i+1)/steps;
                    var normal=new Vector3(0,Mathf.Sin((a+c)/2),-Mathf.Cos((a+c)/2));
                    b.Quad(P(a,inner,-width/2),P(c,inner,-width/2),P(c,inner,width/2),P(a,inner,width/2),-normal);
                    b.Quad(P(a,outer,-width/2),P(a,outer,width/2),P(c,outer,width/2),P(c,outer,-width/2),normal);
                    foreach(int s in new[]{-1,1})b.Quad(P(a,inner,s*width/2),P(a,outer,s*width/2),P(c,outer,s*width/2),P(c,inner,s*width/2),Vector3.right*s);
                    if(i==0)b.Quad(P(a,inner,-width/2),P(a,inner,width/2),P(a,outer,width/2),P(a,outer,-width/2),Vector3.down);
                    if(i==steps-1)b.Quad(P(c,inner,-width/2),P(c,outer,-width/2),P(c,outer,width/2),P(c,inner,width/2),Vector3.up);
                }
                Draw(parent,name,b);
            }
            Arc("Brake shoe "+side+" "+axle,.612f,.657f,.050f);
            Arc("Brake backing "+side+" "+axle,.657f,.681f,.060f);
            foreach(int face in new[]{-1,1})
                Tube(parent,"Forked brake hanger",new Vector3(x+face*.046f,.60f,z-.675f),new Vector3(x+face*.046f,1.02f,z-.70f),.018f);
            foreach(float y in new[]{.60f,1.02f})Tube(parent,"Brake hanger pivot",new Vector3(x-.075f,y,z-(y<.7f?.675f:.70f)),new Vector3(x+.075f,y,z-(y<.7f?.675f:.70f)),.029f);
            Tube(parent,"Brake mounting bracket",new Vector3(side*.57f,1.02f,z-.70f),new Vector3(x,1.02f,z-.70f),.035f);
            Tube(parent,"Brake crossbeam",new Vector3(0,.42f,z-.70f),new Vector3(x,.42f,z-.70f),.026f);
            Tube(parent,"Brake pull link",new Vector3(x,.42f,z-.70f),new Vector3(x,.60f,z-.675f),.023f);
        }
        private Transform Ring(Transform parent,string name,float x,float width,float inner,float outer)
        {
            var b=new S060MeyerBodywork.Builder();
            for(int i=0;i<segments;i++)
            {
                float a=i*2*Mathf.PI/segments,c=(i+1)*2*Mathf.PI/segments;
                Vector3 P(float t,float r,float dx)=>new Vector3(x+dx,Mathf.Sin(t)*r,Mathf.Cos(t)*r);
                var n=new Vector3(0,Mathf.Sin((a+c)/2),Mathf.Cos((a+c)/2));
                b.Quad(P(a,outer,-width/2),P(c,outer,-width/2),P(c,outer,width/2),P(a,outer,width/2),n);
                b.Quad(P(a,inner,-width/2),P(a,inner,width/2),P(c,inner,width/2),P(c,inner,-width/2),-n);
                foreach(int side in new[]{-1,1})b.Quad(P(a,inner,side*width/2),P(c,inner,side*width/2),P(c,outer,side*width/2),P(a,outer,side*width/2),Vector3.right*side);
            }
            return Draw(parent,name,b);
        }
        // Bevelled, waisted forgings replace featureless round bars. Unit Y remains
        // the motion contract; separate bearing ends retain circular proportions.
        private Transform ForgedBeam(Transform parent,string name,float halfX,float halfZ)
        {
            var b=new S060MeyerBodywork.Builder();
            var sections=new[]{0f,.12f,.26f,.74f,.88f,1f};
            var widths=new[]{1f,1f,.66f,.66f,1f,1f};
            Vector3 P(int section,int corner)
            {
                float x=halfX*widths[section],z=halfZ;
                var profile=new[]{new Vector2(-x*.72f,-z),new Vector2(x*.72f,-z),new Vector2(x,-z*.72f),new Vector2(x,z*.72f),new Vector2(x*.72f,z),new Vector2(-x*.72f,z),new Vector2(-x,z*.72f),new Vector2(-x,-z*.72f)};
                return new Vector3(profile[corner].x,sections[section],profile[corner].y);
            }
            for(int s=0;s<sections.Length-1;s++)for(int c=0;c<8;c++)
            {var a=P(s,c);var d=P(s,(c+1)%8);b.Quad(a,P(s+1,c),P(s+1,(c+1)%8),d,new Vector3((a.x+d.x)/2,0,(a.z+d.z)/2));}
            for(int c=0;c<8;c++){b.Tri(Vector3.zero,P(0,c),P(0,(c+1)%8),Vector3.down);b.Tri(Vector3.up,P(5,c),P(5,(c+1)%8),Vector3.up);}
            return Draw(parent,name,b);
        }
        private static void CylinderX(S060MeyerBodywork.Builder b,Vector3 centre,float radius,float length,int count)
        {
            var piece=new S060MeyerBodywork.Builder();piece.CylinderY(Vector3.zero,radius,length,count);
            int offset=b.V.Count;foreach(var v in piece.V)b.V.Add(centre+new Vector3(v.y,-v.x,v.z));foreach(int t in piece.T)b.T.Add(offset+t);
        }
        private void BearingEnd(Transform parent,string name,int side,float radius)
        {
            var b=new S060MeyerBodywork.Builder();
            // The web runs inboard of the connecting rod; this journal bridges
            // their separate planes without letting either forging cut the other.
            if(name.StartsWith("Main bearing ",StringComparison.Ordinal))
                CylinderX(b,new Vector3(side>0?-.14f:-.04f,0,0),.035f,.18f,segments);
            CylinderX(b,new Vector3(-.04f,0,0),radius,.08f,segments);
            CylinderX(b,new Vector3(side>0?.04f:-.055f,0,0),radius*.72f,.015f,segments);
            CylinderX(b,new Vector3(side>0?.055f:-.075f,0,0),radius*.42f,.020f,6);
            // A small locking pin across the retaining nut, visible in the near LOD.
            if(segments>12)b.Box(new Vector3(side*.067f-.005f,-.048f,-.006f),new Vector3(side*.067f+.005f,.048f,.006f));
            Draw(parent,name,b);
        }
        private void CrossheadBlock(Transform parent,int side)
        {
            var b=new S060MeyerBodywork.Builder();
            b.Box(new Vector3(-.080f,-.19f,-.085f),new Vector3(.080f,.19f,.085f));
            foreach(int y in new[]{-1,1})b.Box(new Vector3(-.085f,y*.20f-.02f,-.10f),new Vector3(.085f,y*.20f+.02f,.10f));
            CylinderX(b,new Vector3(-.10f,0,0),.065f,.20f,segments);
            CylinderX(b,new Vector3(side>0?.10f:-.12f,0,0),.041f,.02f,6);
            Draw(parent,"Crosshead "+side,b);
        }
        private void Crankshaft(Transform parent)
        {
            var b=new S060MeyerBodywork.Builder();
            CylinderX(b,new Vector3(-1f,0,0),.08f,2f,segments);
            foreach(int side in new[]{-1,1})
            {
                // Keep the flanges inboard of the native coupling-pin bearing sweep.
                CylinderX(b,new Vector3(side>0?.72f:-.86f,0,0),.10f,.14f,segments);
                CylinderX(b,new Vector3(side>0?.785f:-.825f,0,0),.135f,.04f,segments);
                for(int i=0;i<6;i++){float a=i*Mathf.PI/3;CylinderX(b,new Vector3(side>0?.825f:-.843f,Mathf.Sin(a)*.108f,Mathf.Cos(a)*.108f),.017f,.018f,6);}
                CylinderX(b,new Vector3(side>0?.99f:-1.025f,0,0),.108f,.035f,segments);
            }
            var t=Draw(parent,"Crankshaft",b);t.localPosition=new Vector3(0,S060DryopeLayout.CrankY,S060DryopeLayout.CrankZ);
            // Smooth cylindrical journal shading; retain flat shoulders and hex fasteners.
            var mesh=t.GetComponent<MeshFilter>().sharedMesh;var v=mesh.vertices;var n=mesh.normals;
            for(int i=0;i<n.Length;i++){float radius=new Vector2(v[i].y,v[i].z).magnitude;if(Mathf.Abs(n[i].x)<.1f&&(Mathf.Abs(radius-.08f)<.0001f||Mathf.Abs(radius-.10f)<.0001f))n[i]=new Vector3(0,v[i].y,v[i].z).normalized;}
            mesh.normals=n;mesh.RecalculateTangents();
        }
        private void BearingHousing(Transform parent,int side)
        {
            float x=side*.45f,z=S060DryopeLayout.CrankZ;
            var ring=Ring(parent,"Crank bearing sleeve "+side,x,.23f,.082f,.16f);ring.localPosition=new Vector3(0,1.05f,z);
            foreach(int end in new[]{-1,1})
            {
                Box(parent,"Split bearing foot",new Vector3(x-.135f,.85f,z+end*.18f-.035f),new Vector3(x+.135f,.91f,z+end*.18f+.035f));
                Tube(parent,"Bearing cap stud",new Vector3(x,.90f,z+end*.18f),new Vector3(x,1.20f,z+end*.18f),.018f);
                Tube(parent,"Bearing cap nut",new Vector3(x,1.20f,z+end*.18f),new Vector3(x,1.23f,z+end*.18f),.03f);
            }
            Tube(parent,"Bearing oil boss",new Vector3(x,1.20f,z),new Vector3(x,1.25f,z),.029f);
        }
        private Transform SpurGear(Transform parent,string name,int teeth,float pitch,float phase,bool driven)
        {
            // Standard 20-degree involute flanks, common module, full-depth roots
            // and small circumferential backlash. Both LODs retain every tooth.
            float module=2*pitch/teeth,pressure=20*Mathf.Deg2Rad;
            float baseRadius=pitch*Mathf.Cos(pressure),tip=pitch+module,root=pitch-1.25f*module;
            float halfThickness=Mathf.PI/(2*teeth)-(.04f*module)/(2*pitch);
            float invPitch=Mathf.Tan(pressure)-pressure;
            float Flank(float r){float a=Mathf.Acos(Mathf.Clamp(baseRadius/r,-1,1));return halfThickness+invPitch-(Mathf.Tan(a)-a);}
            var outline=new List<Vector3>();int steps=segments>12?6:3;
            void Point(float r,float a)=>outline.Add(new Vector3(0,r*Mathf.Sin(a),r*Mathf.Cos(a)));
            for(int tooth=0;tooth<teeth;tooth++)
            {
                float centre=phase+tooth*2*Mathf.PI/teeth,low=Mathf.Max(root,baseRadius);
                Point(root,centre-Mathf.PI/teeth);
                if(root<baseRadius)Point(root,centre-Flank(low));
                for(int s=0;s<=steps;s++){float r=Mathf.Lerp(low,tip,s/(float)steps);Point(r,centre-Flank(r));}
                for(int s=steps;s>=0;s--){float r=Mathf.Lerp(low,tip,s/(float)steps);Point(r,centre+Flank(r));}
                if(root<baseRadius)Point(root,centre+Flank(low));
            }
            float x=S060DryopeLayout.GearX,w=S060DryopeLayout.GearWidth,inner=driven?.40f:.13f;
            var b=new S060MeyerBodywork.Builder();
            for(int i=0;i<outline.Count;i++)
            {
                var a=outline[i];var c=outline[(i+1)%outline.Count];var edge=c-a;
                Vector3 P(Vector3 v,float dx)=>new Vector3(x+dx,v.y,v.z);
                b.Quad(P(a,-w/2),P(c,-w/2),P(c,w/2),P(a,w/2),new Vector3(0,-edge.z,edge.y));
                var ai=a.normalized*inner;var ci=c.normalized*inner;
                b.Quad(P(ai,-w/2),P(ai,w/2),P(ci,w/2),P(ci,-w/2),-(ai+ci));
                foreach(int side in new[]{-1,1})b.Quad(P(ai,side*w/2),P(ci,side*w/2),P(c,side*w/2),P(a,side*w/2),Vector3.right*side);
            }
            // Spokes are clocked clear of the native wheel's coupling pin.
            for(int i=0;i<6;i++)
            {
                float a=Mathf.PI/6+i*Mathf.PI/3;var piece=new S060MeyerBodywork.Builder();
                piece.Box(new Vector3(x-w/2,-.023f,driven?.10f:.055f),new Vector3(x+w/2,.023f,inner+.015f));
                int offset=b.V.Count;
                foreach(var v in piece.V)b.V.Add(new Vector3(v.x,v.y*Mathf.Cos(a)+v.z*Mathf.Sin(a),-v.y*Mathf.Sin(a)+v.z*Mathf.Cos(a)));
                foreach(int t in piece.T)b.T.Add(offset+t);
            }
            CylinderX(b,new Vector3(x-w/2,0,0),driven?.125f:.085f,w,segments);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;CylinderX(b,new Vector3(x+w/2,Mathf.Sin(a)*(driven?.095f:.06f),Mathf.Cos(a)*(driven?.095f:.06f)),.012f,.012f,6);}
            return Draw(parent,name,b);
        }
        private void GearGuard(Transform parent,float wheelTip,float pinionTip,float contactAngle)
        {
            // Open-faced guards leave the actual tooth engagement visible.
            foreach(var part in new[]{(y:.60f,z:S060DryopeLayout.AxleZ(2),r:wheelTip,a:contactAngle,gap:.9f,mount:1.31f),(y:1.05f,z:S060DryopeLayout.CrankZ,r:pinionTip,a:contactAngle+Mathf.PI,gap:1.3f,mount:1.44f)})
            {
                var b=new S060MeyerBodywork.Builder();int count=segments*2;
                Vector3 P(float a,float r,float x)=>new Vector3(x,part.y+r*Mathf.Sin(a),part.z+r*Mathf.Cos(a));
                for(int i=0;i<count;i++)
                {
                    float a=part.a+part.gap+(2*Mathf.PI-2*part.gap)*i/count,c=part.a+part.gap+(2*Mathf.PI-2*part.gap)*(i+1)/count;
                    var n=new Vector3(0,Mathf.Sin((a+c)/2),Mathf.Cos((a+c)/2));
                    b.Quad(P(a,part.r+.02f,.86f),P(a,part.r+.02f,.89f),P(c,part.r+.02f,.89f),P(c,part.r+.02f,.86f),-n);
                    b.Quad(P(a,part.r+.04f,.86f),P(c,part.r+.04f,.86f),P(c,part.r+.04f,.89f),P(a,part.r+.04f,.89f),n);
                    foreach(float x in new[]{.86f,.89f})b.Quad(P(a,part.r+.02f,x),P(c,part.r+.02f,x),P(c,part.r+.04f,x),P(a,part.r+.04f,x),x<.88f?Vector3.left:Vector3.right);
                }
                Draw(parent,"Open gear guard",b);
                Tube(parent,"Gear guard mount",new Vector3(.57f,part.mount,part.z),new Vector3(.875f,part.mount,part.z),.018f);
                Tube(parent,"Gear guard hanger",new Vector3(.875f,part.mount,part.z),new Vector3(.875f,part.y+part.r+.03f,part.z),.018f);
            }
        }
        internal static Transform Group(Transform parent,string name){var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        private Transform Box(Transform p,string name,Vector3 lo,Vector3 hi){var b=new S060MeyerBodywork.Builder();b.Box(lo,hi);return Draw(p,name,b);}
        private Transform Tube(Transform p,string name,Vector3 a,Vector3 z,float radius)
        {
            var b=new S060MeyerBodywork.Builder();b.CylinderY(Vector3.zero,radius,(z-a).magnitude,segments);
            var t=Draw(p,name,b);t.localPosition=a;t.localRotation=Quaternion.FromToRotation(Vector3.up,z-a);return t;
        }
        private Transform Draw(Transform parent,string name,S060MeyerBodywork.Builder b)
        {
            var m=new Mesh{name=name};m.SetVertices(b.V);m.SetTriangles(b.T,0);m.RecalculateNormals();
            // Per-face metric planar projection into the proven clean native iron island.
            var n=m.normals;var uv=new Vector2[b.V.Count];
            for(int i=0;i<uv.Length;i+=3)
            {
                var normal=n[i];var u=(Mathf.Abs(normal.y)>.9f?Vector3.right:Vector3.Cross(Vector3.up,normal)).normalized;var v=Vector3.Cross(normal,u);
                float u0=Vector3.Dot(b.V[i],u),v0=Vector3.Dot(b.V[i],v);
                float extent=0;for(int j=0;j<3;j++)extent=Mathf.Max(extent,Mathf.Abs(Vector3.Dot(b.V[i+j],u)-u0),Mathf.Abs(Vector3.Dot(b.V[i+j],v)-v0));
                float scale=parent.name=="Moving"||name.StartsWith("Driven gear ")?1f:Mathf.Min(.018f,.026f/Mathf.Max(extent,.001f));
                for(int j=0;j<3;j++)uv[i+j]=new Vector2(.524f+(Vector3.Dot(b.V[i+j],u)-u0)*scale,.133f+(Vector3.Dot(b.V[i+j],v)-v0)*scale);
            }
            // The large cylinder castings show a per-triangle patch as repeating
            // stripes; map each of these as one continuous surface instead.
            bool barrel=name.StartsWith("Horizontal cylinder ")||name.StartsWith("Cylinder cover ");
            if(barrel||name.StartsWith("Steam chest "))
            {
                const float scale=.012f;var centre=Vector3.zero;foreach(var p in b.V)centre+=p/b.V.Count;
                for(int i=0;i<uv.Length;i++)
                {
                    var normal=n[i];var p=b.V[i]-centre;
                    if(barrel&&Mathf.Abs(normal.y)<.5f)
                    {
                        // Round barrel: smooth shading, arc mirrored so no seam.
                        var radial=new Vector3(b.V[i].x,0,b.V[i].z);float radius=radial.magnitude;n[i]=radial/radius;
                        uv[i]=new Vector2(.524f+Mathf.Abs(Mathf.Atan2(radial.x,radial.z))*radius*scale,.133f+p.y*scale);
                    }
                    else
                    {
                        var u=(Mathf.Abs(normal.y)>.9f?Vector3.right:Vector3.Cross(Vector3.up,normal)).normalized;var v=Vector3.Cross(normal,u);
                        uv[i]=new Vector2(.524f+Vector3.Dot(p,u)*scale,.133f+Vector3.Dot(p,v)*scale);
                    }
                }
                m.normals=n;
            }
            m.uv=uv;m.RecalculateTangents();m.RecalculateBounds();Meshes.Add(m);
            var t=Group(parent,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=surface;return t;
        }
        public void Dispose(){if(Root!=null)Destroy(Root);foreach(var m in Meshes)if(m!=null)Destroy(m);Meshes.Clear();Root=null;}
        private static void Destroy(Object value){if(Application.isPlaying)Object.Destroy(value);else Object.DestroyImmediate(value);}
    }
    [DefaultExecutionOrder(1000)]
    internal sealed class S060DryopeMotion : MonoBehaviour
    {
        private sealed class Linkage
        {
            internal Transform[] Axles;
            internal Transform[] Main,Cross,Piston,Coupling,Crank,Valve;
            internal Transform Shaft,Pinion;
            internal Transform[] MainBearing;
            internal Transform[][] Boss;
            internal Linkage(Transform root)
            {
                Axles=Enumerable.Range(0,3).Select(i=>root.Find("Axle "+i)).ToArray();
                Transform[] Sides(string name)=>new[]{root.Find(name+" -1"),root.Find(name+" 1")};
                Main=Sides("Main rod");Cross=Sides("Crosshead");Piston=Sides("Piston rod");Coupling=Sides("Coupling rod");Crank=Sides("Crank web");Valve=Sides("Valve spindle");
                Shaft=root.Find("Crankshaft");MainBearing=Sides("Main bearing");
                Pinion=root.Find("Crank pinion 24 teeth");
                Boss=new[]{Enumerable.Range(0,3).Select(i=>root.Find("Rod boss -1 "+i)).ToArray(),Enumerable.Range(0,3).Select(i=>root.Find("Rod boss 1 "+i)).ToArray()};
            }
        }
        private S060DryopeEngine engine;
        private LocoSim.Implementations.Port gearedTurns;
        private Linkage[] moving;
        internal void Bind(S060DryopeEngine value,LocoSim.Implementations.Port replicatedTurns){engine=value;gearedTurns=replicatedTurns;BindGeometry();LateUpdate();}
        internal void BindGeometry(){moving=GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Moving").Select(t=>new Linkage(t)).ToArray();ApplyPose(0);}
        private void LateUpdate()
        {
            if(engine==null)return;
            double turns=S060MultiplayerSync.IsSimulationAuthority?engine.GearTurns:gearedTurns.Value;
            if(double.IsNaN(turns)||double.IsInfinity(turns)||turns<0||turns>=2)return;
            ApplyPose(turns);
        }
        internal void ApplyPose(double turns)
        {
            foreach(var root in moving)
            {
                root.Shaft.localRotation=Quaternion.AngleAxis((float)(-turns*360),Vector3.right);
                root.Pinion.localRotation=root.Shaft.localRotation;
                for(int i=0;i<3;i++)root.Axles[i].localRotation=Quaternion.AngleAxis((float)(turns/2*360),Vector3.right);
                for(int s=0;s<2;s++)
                {
                    int side=s==0?-1:1;
                    var pin=S060DryopeLayout.CrankPin(turns,side);var head=S060DryopeLayout.Crosshead(turns,side);
                    root.MainBearing[s].localPosition=pin;
                    Fit(root.Main[s],pin,head);root.Cross[s].localPosition=head;
                    Fit(root.Piston[s],head,new Vector3(pin.x,S060DryopeLayout.CrankY,3.06f));
                    float webX=side*S060DryopeLayout.CrankWebX;
                    Fit(root.Crank[s],new Vector3(webX,S060DryopeLayout.CrankY,S060DryopeLayout.CrankZ),new Vector3(webX,pin.y,pin.z));
                    Fit(root.Coupling[s],S060DryopeLayout.WheelPin(turns,side,0),S060DryopeLayout.WheelPin(turns,side,2));
                    for(int i=0;i<3;i++)root.Boss[s][i].localPosition=S060DryopeLayout.WheelPin(turns,side,i);
                    float vz=2.97f+.025f*Mathf.Sin((float)(turns*Math.PI*2)+(side<0?Mathf.PI/2:0));
                    Fit(root.Valve[s],new Vector3(pin.x,1.39f,vz-.18f),new Vector3(pin.x,1.39f,vz));
                }
            }
        }
        // Tube meshes are authored along local Y; their original unit length is one.
        private static void Fit(Transform t,Vector3 a,Vector3 b){t.localPosition=a;t.localRotation=Quaternion.FromToRotation(Vector3.up,b-a);t.localScale=new Vector3(1,(b-a).magnitude,1);}
    }
}
#endif
