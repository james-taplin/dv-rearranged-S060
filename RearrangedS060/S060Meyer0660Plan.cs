using System;
using UnityEngine;

namespace RearrangedS060
{
    // Preliminary authoring geometry for the separate 0-6+6-0. The 0.23.2
    // 0-4+4-0 uses MeyerPlan unchanged. These datums are not an integrated
    // drivetrain and do not establish full mechanical or gameplay clearance.
    internal static class S060Meyer0660Plan
    {
        internal const float DriverScale = .70f;
        internal const float DriverRadius = (float)MeyerPlan.DriverRadius * DriverScale;
        internal const float AxlePitch = (float)MeyerPlan.AxlePitch * DriverScale;
        internal const int AxlesPerBogie = 3;
        // Preliminary cylinder placement, to be checked against the actual
        // body, pipe and articulation geometry before it is accepted.
        internal const float CylinderShiftZ = .70f;
        internal const float CylinderZ = MeyerPlan.CylinderZ + CylinderShiftZ;
        internal const int MainRodAxle = 1;
        internal const float CrankRadius = MeyerPlan.CrankRadius * DriverScale;
        internal const float PistonStroke = 2 * CrankRadius;

        internal static float AxleStation(int index)
        {
            if (index < 0 || index >= AxlesPerBogie) throw new ArgumentOutOfRangeException(nameof(index));
            return (index - 1) * AxlePitch;
        }

        // Apply at an axle-aligned parent: only the radial plane is reduced.
        // Retain the lateral component, including the left-side mirror.
        internal static Vector3 RadialScale(Vector3 original) =>
            new Vector3(original.x, original.y * DriverScale, original.z * DriverScale);
    }
}
