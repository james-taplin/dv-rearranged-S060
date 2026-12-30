using System;
using HarmonyLib;
using UnityEngine;

namespace RearrangedS060
{
    // Fixes ported from Rearranged S282 (docs/S282-MERGE-LEDGER.md, items A2-A4).

    // DV raises InteriorLoaded and ExternalInteractableLoaded (and their unload
    // events) inside TrainCar's own load calls, each time the player comes near.
    // A throw skips every later subscriber and fails DV's call, every time
    // (S282 59db7c23). Event subscriptions go through Run, which logs once per
    // owner and returns. Setup still calls the handler directly and lets it
    // throw, so a failed setup rolls back.
    internal sealed class S060EventGuard
    {
        private readonly string label;
        private bool logged;
        internal S060EventGuard(string label) { this.label = label; }

        internal void Run(Action<GameObject> handler, GameObject value, string stage)
        {
            try { handler(value); }
            catch (Exception ex)
            {
                if (logged) return;
                logged = true;
                Main.Logger.LogException("S060 " + label + " may be incomplete after an error while " + stage +
                    "; later errors on this locomotive are not logged", ex);
            }
        }
    }

    // DV's ChainCouplerFixPositionBug records a coupler mount's localPosition in
    // Awake and writes it back in every OnEnable. ChainCouplerVisibilityOptimizer
    // disables chains out of view beyond 50 m, so a chain or hose mount S060 moved
    // would snap back to its stock place when the player returned (S282 bf0fee2b).
    // Keep the native reset point equal to wherever the mount was last placed.
    internal static class S060ChainReset
    {
        private static readonly AccessTools.FieldRef<ChainCouplerFixPositionBug, Vector3> Initial =
            AccessTools.FieldRefAccess<ChainCouplerFixPositionBug, Vector3>("initialLocalPosition");

        internal static void Follow(Transform mount)
        {
            if (mount == null) return;
            foreach (var fix in mount.GetComponentsInChildren<ChainCouplerFixPositionBug>(true))
                if (fix != null) Initial(fix) = fix.transform.localPosition;
        }

        internal static void Follow(VisualCouplerInit visual)
        {
            if (visual == null) return;
            Follow(visual.transform); Follow(visual.chain); Follow(visual.hoses);
        }
    }

    // Ghost dynamo (S282 253396bd): rewriting a native rotary's hinge while it is
    // deflected re-captures the joint's rest frame at that angle. With the dynamo
    // switch ON (90 deg) its spring then drove it to 180 deg, past its limits,
    // where it read off and later oscillated. Turn the hinged body back to its
    // zero angle for the write, then Return() it, so any re-capture happens at
    // rest. Both the rigidbody pose and the transform are turned and restored,
    // because the native HingeJointAngleFix reads the transform.
    internal static class S060HingeRest
    {
        internal struct Pose
        {
            internal Rigidbody Body; internal Quaternion Rotation, TransformRotation; internal Vector3 Position, TransformPosition;
            internal void Return()
            {
                if (Body == null) return;
                Body.transform.SetPositionAndRotation(TransformPosition, TransformRotation);
                Body.rotation = Rotation; Body.position = Position;
            }
        }

        internal static Pose TurnToRest(HingeJoint hinge)
        {
            var body = hinge != null ? hinge.GetComponent<Rigidbody>() : null;
            float angle = body != null ? hinge.angle : 0f;
            if (body == null || float.IsNaN(angle) || Mathf.Abs(angle) < 1e-3f) return default;
            var pose = new Pose { Body = body, Rotation = body.rotation, Position = body.position,
                TransformRotation = body.transform.rotation, TransformPosition = body.transform.position };
            Vector3 pivot = body.position + body.rotation * Vector3.Scale(hinge.anchor, body.transform.lossyScale);
            Vector3 axis = (body.rotation * hinge.axis).normalized;
            // Unity's hinge angle sign depends on the joint frame; take whichever
            // turn actually reaches the zero angle.
            Turn(pose, pivot, axis, -angle);
            if (Mathf.Abs(hinge.angle) > Mathf.Abs(angle) * .5f) Turn(pose, pivot, axis, angle);
            return pose;
        }

        private static void Turn(Pose pose, Vector3 pivot, Vector3 axis, float degrees)
        {
            var q = Quaternion.AngleAxis(degrees, axis);
            Quaternion rotation = q * pose.Rotation; Vector3 position = pivot + q * (pose.Position - pivot);
            pose.Body.transform.SetPositionAndRotation(position, rotation);
            pose.Body.rotation = rotation; pose.Body.position = position;
        }
    }
}
