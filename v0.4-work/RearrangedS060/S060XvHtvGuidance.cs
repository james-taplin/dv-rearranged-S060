#if B99_S060_ARTICULATED
using System;
using DV;
using DV.PointSet;
using UnityEngine;

namespace RearrangedS060
{
    // Read-only presentation probe. Never move a native traveller, switch a
    // junction, or add rail forces. Coordinates use the same origin as Bogie.
    internal sealed class S060XvHtvGuidance
    {
        private PointSetTraveller probe;
        internal bool Sample(Bogie carrier,Transform datum,float axleZ,out Vector2 pose)
        {
            pose=Vector2.zero;
            if(carrier==null||carrier.HasDerailed||carrier.track==null||carrier.traveller==null)return false;
            int facing=Math.Sign(carrier.TrackDirectionSign);if(facing==0)return false;
            float offset=axleZ-datum.InverseTransformPoint(carrier.transform.position).z;
            for(int pass=0;pass<4;pass++)
            {
                if(!Travel(carrier.track,carrier.traveller.Span,offset*facing,facing,out int direction))return false;
                var position=datum.InverseTransformPoint((Vector3)(probe.worldPosition+new Vector3d(WorldMover.currentMove)));
                var forward=datum.InverseTransformDirection(probe.worldForward*direction).normalized;
                if(forward.z<.5f)return false;
                float error=axleZ-position.z;
                if(Mathf.Abs(error)<.001f)
                {pose=new Vector2(position.x,Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg);return true;}
                offset+=error/forward.z;
                if(Mathf.Abs(offset)>8f)return false;
            }
            return false;
        }
        private bool Travel(RailTrack track,double span,double distance,int facing,out int direction)
        {
            direction=facing;double target=span+distance;
            // Enough connected sections for a local axle probe, including short
            // turnout links. Unavailable or pathological routes fail neutral.
            for(int hop=0;hop<16;hop++)
            {
                var points=track.GetKinkedPointSet();if(points==null||points.points==null||points.points.Length<2||points.span<=0)return false;
                if(target>=0&&target<=points.span)
                {
                    if(probe==null)probe=new PointSetTraveller(points);else probe.pointSet=points;
                    probe.MoveToSpan(target);return true;
                }
                bool start=target<0;double remaining=start?-target:target-points.span;
                var branch=start?track.GetInBranch():track.GetOutBranch();if(branch==null||branch.track==null)return false;
                direction*=start!=branch.first?1:-1;track=branch.track;
                target=branch.first?remaining:track.GetKinkedPointSet().span-remaining;
            }
            return false;
        }
    }
}
#endif
