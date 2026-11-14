#if B99_S060_ARTICULATED
using UnityEngine;

namespace RearrangedS060
{
    internal static class S060XvHtvSurface
    {
        // Measured disconnected footpegs and their bolts, in the native car
        // datum. Cab entry stairs and the tank-front ladder are separate parts.
        internal static bool Step(Bounds b,bool bunker)
        {
            float inner=Mathf.Min(Mathf.Abs(b.min.x),Mathf.Abs(b.max.x));
            if(inner<1.28f)return false;
            if(bunker)return b.min.y>1.48f&&b.max.y<2.16f&&b.min.z> -3.95f&&b.max.z< -3.55f;
            return b.min.y>1.78f&&b.max.y<1.93f&&b.min.z> -1.24f&&b.max.z<-.94f ||
                b.min.y>2.38f&&b.max.y<2.53f&&b.min.z>-.91f&&b.max.z<-.61f;
        }
        internal static bool SideSkin(Vector3 a,Vector3 b,Vector3 c)
        {
            var cross=Vector3.Cross(b-a,c-a);var centre=(a+b+c)/3;
            return cross.magnitude>.10f&&Mathf.Abs(cross.normalized.x)>.98f&&Mathf.Abs(centre.x)>1.27f&&cross.x*centre.x>0;
        }
        internal static Vector2 CleanPaint(Vector3 p,bool bunker)
        {
            // Clean green paint inside the existing S060 atlas, between its
            // baked step imprints. No shared texture or paint material is edited.
            float z=bunker?Mathf.InverseLerp(S060XvHtvPlan.NativeBunkerRear,S060XvHtvPlan.BunkerFront,p.z):Mathf.InverseLerp(-1.31f,2.78f,p.z);
            return new Vector2(Mathf.Lerp(.815f,.855f,z),Mathf.Lerp(.35f,.38f,Mathf.InverseLerp(1.20f,2.83f,p.y)));
        }
    }
}
#endif
