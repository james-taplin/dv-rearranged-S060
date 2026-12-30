#if B99_S060_ARTICULATED
using System;
using LocoSim.Implementations;
using UnityEngine;

namespace RearrangedS060
{
    [DefaultExecutionOrder(160)]
    internal sealed class S060XvHtvMotion : MonoBehaviour
    {
        private Transform frame,car;
        private Bogie carrier;
        private Port phase;
        private int group;
        private readonly Transform[] axles=new Transform[3];
        private readonly Transform[,] wheels=new Transform[3,2];
        private readonly Transform[,] cranks=new Transform[3,2];
        private readonly Vector2[] guidance=new Vector2[3];
        private readonly S060XvHtvGuidance track=new S060XvHtvGuidance();
        private readonly Transform[,] oilSeats=new Transform[3,2],oilSurfaces=new Transform[3,2];
        internal int Updates {get;private set;}
        internal int SampledAxles {get;private set;}
        internal int LastFrame {get;private set;}
        internal float LastTurns {get;private set;}
        private readonly Transform[] main=new Transform[2],cross=new Transform[2],piston=new Transform[2],eccentric=new Transform[2],radius=new Transform[2],combination=new Transform[2],valve=new Transform[2];
        private readonly Transform[,] coupling=new Transform[2,2];
        internal void Bind(Transform frame,Transform car,Bogie carrier,Port phase,int group)
        {
            this.frame=frame;this.car=car;this.carrier=carrier;this.phase=phase;this.group=group;
            var moving=frame.Find("Moving");
            for(int axle=0;axle<3;axle++)
            {
                axles[axle]=moving.Find("Axle "+axle);var drive=moving.Find("Fixed drive "+axle);
                for(int s=0;s<2;s++){int side=s==0?-1:1;wheels[axle,s]=axles[axle].Find("Wheel "+side);cranks[axle,s]=drive==null?wheels[axle,s]:drive.Find("Crank "+side);}
            }
            for(int s=0;s<2;s++)
            {
                int side=s==0?-1:1;
                main[s]=moving.Find("Main rod "+side);cross[s]=moving.Find("Crosshead "+side);piston[s]=moving.Find("Piston rod "+side);
                eccentric[s]=moving.Find("Eccentric rod "+side);radius[s]=moving.Find("Radius rod "+side);combination[s]=moving.Find("Combination lever "+side);valve[s]=moving.Find("Valve spindle "+side);
                for(int i=0;i<2;i++)coupling[s,i]=moving.Find("Coupling rod "+side+" "+i);
                for(int a=0;a<3;a++)
                {
                    string seatName="Big end oil seat "+side+" "+a;
                    oilSeats[a,s]=moving.Find(seatName)??S060XvHtvModel.Group(moving,seatName);
                    var rod=a==1?main[s]:coupling[s,a==0?0:1];
                    oilSurfaces[a,s]=rod.Find((a==1?"Native main rod":"Native coupling rod")+"/Native big-end surface "+(a==2?1:0));
                    if(oilSurfaces[a,s]==null)throw new InvalidOperationException("Native big-end oiling surface is missing.");
                }
            }
            ApplyPose(phase?.Value??0,guidance);
        }
        private void LateUpdate()
        {
            // Native tracking is independent of a stopped, delayed or guest
            // phase port. Missing phase must never freeze steering in a curve.
            if(frame==null)return;
            float turns=phase!=null?phase.Value:LastTurns;
            if(float.IsNaN(turns)||float.IsInfinity(turns))turns=LastTurns;
            ApplyTrackPose(turns);Updates++;LastFrame=Time.frameCount;
        }
        internal Transform OilSeat(int axle,int side)=>oilSeats[axle,side<0?0:1];
        internal void ApplyTrackPose(float turns)
        {
            SampledAxles=0;
            for(int a=0;a<3;a++)
                if(a==1||car==null||!track.Sample(carrier,frame,S060XvHtvPlan.AxleZ(group,a),out guidance[a]))guidance[a]=Vector2.zero;else SampledAxles++;
            ApplyPose(turns,guidance);
        }
        // Native bogies still own guidance forces. Sampled wheelset poses are
        // bounded presentation, with the end drive shafts fixed in their frame.
        internal void ApplyPose(float turns,Vector2[] poses)
        {
            LastTurns=turns;
            for(int axle=0;axle<3;axle++)
            {
                float play=S060XvHtvPlan.Play(group,axle);
                float z=S060XvHtvPlan.AxleZ(group,axle);
                axles[axle].localPosition=new Vector3(Mathf.Clamp(poses[axle].x,-play,play),S060XvHtvPlan.Radius,z);
                bool outer=(group==0&&axle==0)||(group==1&&axle==2);
                axles[axle].localRotation=outer?Quaternion.Euler(0,Mathf.Clamp(poses[axle].y,-S060XvHtvPlan.OuterYaw,S060XvHtvPlan.OuterYaw),0):Quaternion.identity;
                for(int s=0;s<2;s++)
                {var rotation=Quaternion.AngleAxis(360*turns+(s==0?90:0),Vector3.right);wheels[axle,s].localRotation=rotation;cranks[axle,s].localRotation=rotation;}
            }
            for(int s=0;s<2;s++)
            {
                int side=s==0?-1:1;var pin=S060XvHtvPlan.Pin(turns,side,group,1,S060XvHtvPlan.RodX);
                var crosshead=S060XvHtvPlan.Crosshead(turns,side,group);Fit(main[s],pin,crosshead);cross[s].localPosition=crosshead;
                var gland=new Vector3(side*1.2f,S060XvHtvPlan.Radius,S060XvHtvPlan.Gland(group));Fit(piston[s],crosshead,gland);
                Vector3 WheelPin(int a)=>frame.InverseTransformPoint(cranks[a,s].TransformPoint(new Vector3(side*S060XvHtvPlan.CouplingX,0,S060XvHtvPlan.Crank)));
                for(int i=0;i<2;i++)Fit(coupling[s,i],WheelPin(i),WheelPin(i+1));
                // Schematic Heusinger links, driven by the same crank phase.
                // Exact historical valve events remain the native engine's job.
                var returnPin=frame.InverseTransformPoint(wheels[1,s].Find("Native return pin").position);
                var expansion=new Vector3(side*1.28f,S060XvHtvPlan.Radius+.40f,S060XvHtvPlan.Centre(group)+(group==0?1:-1)*(S060XvHtvPlan.RodLength-.34f));
                var top=crosshead+new Vector3(side*.08f,.36f,0);
                Fit(eccentric[s],returnPin,expansion);Fit(radius[s],expansion,top);Fit(combination[s],crosshead,top);
                Fit(valve[s],top,new Vector3(top.x,top.y,gland.z));
                for(int a=0;a<3;a++)
                {
                    var surface=oilSurfaces[a,s];var rod=surface.parent;
                    var centre=rod.TransformPoint(new Vector3(0,0,surface.localPosition.z));
                    var up=Vector3.ProjectOnPlane(frame.up,rod.right).normalized;
                    // A circular eye has an upper surface even when the front
                    // main rod faces backwards. Do not carry its local twelve-
                    // o'clock marker underneath the bearing at half a turn.
                    oilSeats[a,s].position=centre+up*(surface.localPosition.y*Mathf.Abs(frame.lossyScale.y));
                    oilSeats[a,s].rotation=frame.rotation;
                }
            }
        }
        private static void Fit(Transform t,Vector3 a,Vector3 b)
        {
            var d=b-a;double length=Math.Sqrt((double)d.x*d.x+(double)d.y*d.y+(double)d.z*d.z);
            t.localPosition=a;t.localScale=new Vector3(1,1,(float)length);
            if(length<1e-9){t.localRotation=Quaternion.identity;return;}
            // Exact minimal rotation without Unity's near-parallel snap. The
            // planar backwards case rotates about X, preserving rod-side depth.
            double x=-d.y,y=d.x,w=length+d.z,n=Math.Sqrt(x*x+y*y+w*w);
            t.localRotation=n<1e-9?Quaternion.AngleAxis(180,Vector3.right):new Quaternion((float)(x/n),(float)(y/n),0,(float)(w/n));
        }
    }
}
#endif
