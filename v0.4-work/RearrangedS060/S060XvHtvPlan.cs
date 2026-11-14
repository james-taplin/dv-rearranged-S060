using System;
using UnityEngine;

namespace RearrangedS060
{
    // Historical overall wheelbase, wheel diameter and stroke. Intermediate
    // axle spacing and fittings are a proportioned sketch, not a works drawing.
    internal static class S060XvHtvPlan
    {
        internal const float Radius=.700f, Crank=.315f, Pitch=1.650f;
        internal const float RearCentre=-1.350f, FrontCentre=6.450f, CylinderCentre=2.550f;
        internal const float RodLength=2.700f, RodX=1.200f, CouplingX=1.080f;
        internal const float CabFront=-1.313f, BoilerY=2.850f, BoilerDiameter=1.450f;
        internal const float LengthOverBuffers=14.660f, EmptyMass=74600f, ServiceMass=92200f;
        internal const float Water=8500f, Coal=2200f, BoilerDesignContents=6900f;
        internal const float InnerPlay=.026f, OuterPlay=.037f;
        internal static float Centre(int group)=>group==0?RearCentre:FrontCentre;
        internal static float AxleZ(int group,int axle)=>Centre(group)+(axle-1)*Pitch;
        internal static float Play(int group,int axle)=>axle==1?0:((group==0&&axle==0)||(group==1&&axle==2)?OuterPlay:InnerPlay);
        internal static Vector3 Pin(double turns,int side,int group,int axle,float x=CouplingX)
        {
            double a=2*Math.PI*turns+(side<0?Math.PI/2:0);
            return new Vector3(side*x,Radius-Crank*(float)Math.Sin(a),AxleZ(group,axle)+Crank*(float)Math.Cos(a));
        }
        internal static Vector3 Crosshead(double turns,int side,int group)
        {
            var pin=Pin(turns,side,group,1,RodX);float dy=pin.y-Radius;
            return new Vector3(pin.x,Radius,pin.z+(group==0?1:-1)*Mathf.Sqrt(RodLength*RodLength-dy*dy));
        }
    }
}
