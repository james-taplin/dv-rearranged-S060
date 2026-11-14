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
        private readonly Transform[] main=new Transform[2],cross=new Transform[2],piston=new Transform[2],eccentric=new Transform[2],radius=new Transform[2],combination=new Transform[2],valve=new Transform[2];
        private readonly Transform[,] coupling=new Transform[2,2];
        internal void Bind(Transform frame,Transform car,Bogie carrier,Port phase,int group)
        {
            this.frame=frame;this.car=car;this.carrier=carrier;this.phase=phase;this.group=group;
            var moving=frame.Find("Moving");
            for(int axle=0;axle<3;axle++)
            {axles[axle]=moving.Find("Axle "+axle);for(int side=0;side<2;side++)wheels[axle,side]=axles[axle].Find("Wheel "+(side==0?-1:1));}
            for(int s=0;s<2;s++)
            {
                int side=s==0?-1:1;
                main[s]=moving.Find("Main rod "+side);cross[s]=moving.Find("Crosshead "+side);piston[s]=moving.Find("Piston rod "+side);
                eccentric[s]=moving.Find("Eccentric rod "+side);radius[s]=moving.Find("Radius rod "+side);combination[s]=moving.Find("Combination lever "+side);valve[s]=moving.Find("Valve spindle "+side);
                for(int i=0;i<2;i++)coupling[s,i]=moving.Find("Coupling rod "+side+" "+i);
            }
            ApplyPose(phase?.Value??0,0,0);
        }
        private void LateUpdate()
        {
            if(phase==null)return;
            float yaw=0,lateral=0;
            if(carrier!=null&&car!=null)
            {yaw=Mathf.DeltaAngle(car.eulerAngles.y,carrier.transform.eulerAngles.y);lateral=car.InverseTransformPoint(carrier.transform.position).x;}
            ApplyPose(phase.Value,yaw,lateral);
        }
        // Native tracking bogies are the physical approximation. These bounded
        // visual offsets do not pretend to supply Klien-Lindner contact forces.
        internal void ApplyPose(float turns,float yawDegrees,float lateral)
        {
            for(int axle=0;axle<3;axle++)
            {
                float play=S060XvHtvPlan.Play(group,axle);
                float z=S060XvHtvPlan.AxleZ(group,axle);
                float offset=lateral+Mathf.Tan(yawDegrees*Mathf.Deg2Rad)*(z-S060XvHtvPlan.Centre(group));
                axles[axle].localPosition=new Vector3(Mathf.Clamp(offset,-play,play),.70f,z);
                bool outer=(group==0&&axle==0)||(group==1&&axle==2);
                axles[axle].localRotation=outer?Quaternion.Euler(0,Mathf.Clamp(yawDegrees,-2f,2f),0):Quaternion.identity;
                for(int s=0;s<2;s++)wheels[axle,s].localRotation=Quaternion.AngleAxis(360*turns+(s==0?90:0),Vector3.right);
            }
            for(int s=0;s<2;s++)
            {
                int side=s==0?-1:1;var pin=S060XvHtvPlan.Pin(turns,side,group,1,S060XvHtvPlan.RodX);
                var crosshead=S060XvHtvPlan.Crosshead(turns,side,group);Fit(main[s],pin,crosshead);cross[s].localPosition=crosshead;
                var gland=new Vector3(side*1.2f,.70f,group==0?1.80f:3.30f);Fit(piston[s],crosshead,gland);
                Vector3 WheelPin(int a)=>frame.InverseTransformPoint(axles[a].TransformPoint(new Vector3(side*S060XvHtvPlan.CouplingX,
                    -S060XvHtvPlan.Crank*Mathf.Sin(2*Mathf.PI*turns+(s==0?Mathf.PI/2:0)),S060XvHtvPlan.Crank*Mathf.Cos(2*Mathf.PI*turns+(s==0?Mathf.PI/2:0)))));
                for(int i=0;i<2;i++)Fit(coupling[s,i],WheelPin(i),WheelPin(i+1));
                // Schematic Heusinger links, driven by the same crank phase.
                // Exact historical valve events remain the native engine's job.
                var returnPin=pin+new Vector3(side*.07f,-.12f*Mathf.Cos(2*Mathf.PI*turns),-.12f*Mathf.Sin(2*Mathf.PI*turns));
                var expansion=new Vector3(side*1.28f,1.10f,group==0?.92f:4.18f);
                var top=crosshead+new Vector3(side*.08f,.36f,0);
                Fit(eccentric[s],returnPin,expansion);Fit(radius[s],expansion,top);Fit(combination[s],crosshead,top);
                Fit(valve[s],top,new Vector3(top.x,top.y,gland.z));
            }
        }
        private static void Fit(Transform t,Vector3 a,Vector3 b)
        {var d=b-a;t.localPosition=a;t.localRotation=Quaternion.FromToRotation(Vector3.forward,d);t.localScale=new Vector3(1,1,d.magnitude);}
    }
}
#endif
