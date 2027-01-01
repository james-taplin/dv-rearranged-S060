using System;
using UnityEngine;

namespace RearrangedS060
{
    // A proportioned sketch, not a works drawing. James, 2026-12-07: body
    // 2.5 m shorter than the first sketch, drivers, stroke and axle spacing
    // reduced, and the rear engine moved back under the cab and bunker.
    internal static class S060XvHtvPlan
    {
        internal const float Radius=.567f, Crank=.25515f, Pitch=1.500f;
        internal const float RearCentre=-2.240f, FrontCentre=4.160f, CylinderCentre=(RearCentre+FrontCentre)/2;
        internal const float RodLength=1.930f, GuideHalf=.400f, RodX=1.200f, CouplingX=1.080f;
        internal const float CabFront=-1.313f, BoilerY=2.406f, BoilerDiameter=1.450f;
        // Native jacket datum throughout: lower the forward barrel to the cab.
        internal static float DomeY(float y)=>y<=3.16f?y:3.16f+(y-3.16f)*.75f;
        internal const float BunkerFactor=2.5f,BunkerFront=-3.499817f,NativeBunkerRear=-4.211569f;
        internal const float RearExtension=(BunkerFront-NativeBunkerRear)*(BunkerFactor-1);
        // Sketch allowance: 6 mm steel at 7,850 kg/m3 for added floor,
        // shoulders and two side walls; translated end plates are not counted.
        internal const float BunkerAddedSteel=(2.60f+1.15f+2*2.64f)*RearExtension*.006f*7850f;
        internal const float BaseLengthOverBuffers=12.160f,LengthOverBuffers=BaseLengthOverBuffers+RearExtension,EmptyMass=74600f+BunkerAddedSteel;
        internal const float Water=8500f, Coal=2200f*BunkerFactor, BoilerDesignContents=6900f;
        internal const float ServiceMass=EmptyMass+Water+Coal+BoilerDesignContents;
        internal static float ReferenceCentreZ=>(92200f*CylinderCentre+(BunkerAddedSteel+3300f)*(BunkerFront+BunkerZ(NativeBunkerRear))*.5f)/ServiceMass;
        // Measured native rear sheet. Fittings and the upper lamp mounted on it
        // follow this face, not their own centres, so the stretch leaves no gap.
        internal const float RearFace=-4.172f;
        internal static float BunkerZ(float z)=>z>=BunkerFront?z:BunkerFront+(z-BunkerFront)*BunkerFactor;
        // Rigid frames, carriers at the engine centres (6.4 m chord). James,
        // 2026-12-21: wheelsets must reach DV's tightest curve, about R33.4.
        // There the end axles need 179 mm and 8.09 deg, the inner 110 mm
        // (exact chord geometry); limits add ~4% so about R32 still tracks.
        // Clearance geometry (crank webs, axleboxes, hollow bore) is sized for
        // the clean-running envelope below; tighter poses may visibly clip.
        internal const float InnerPlay=.115f, OuterPlay=.185f, OuterYaw=8.5f;
        internal const float CleanInnerPlay=.026f, CleanOuterPlay=.037f, CleanOuterYaw=2f;
        internal static float Centre(int group)=>group==0?RearCentre:FrontCentre;
        // The opposed inner cylinders fill the space between the two guides.
        internal static float Gland(int group)=>Centre(group)+(group==0?1:-1)*(RodLength+GuideHalf);
        internal static float AxleZ(int group,int axle)=>Centre(group)+(axle-1)*Pitch;
        // The native brake release stood across the second driver. James,
        // 31 Dec 2026: hang it midway between the first two axles instead.
        internal const float NativeBrakeReleaseZ=-2.466f,BrakeReleaseShift=RearCentre-Pitch*.5f-NativeBrakeReleaseZ;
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
