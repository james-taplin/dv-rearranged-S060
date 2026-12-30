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
        internal static bool SideSkin(Vector3 a,Vector3 b,Vector3 c,bool bunker=false)
        {
            var cross=Vector3.Cross(b-a,c-a);var centre=(a+b+c)/3;
            // The bunker's narrow bottom strip belongs to the tiled side too.
            return cross.magnitude>(bunker?.03f:.10f)&&Mathf.Abs(cross.normalized.x)>.98f&&Mathf.Abs(centre.x)>1.27f&&cross.x*centre.x>0;
        }
    }
}
#endif
