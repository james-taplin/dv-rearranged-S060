using UnityEngine;

namespace RearrangedS060
{
    // S060-derived engineering layout, not dimensions of Livingston Thompson.
    public static class S060FairliePlan
    {
        public const float CabCentre = -2.4f, CabFront = -1.313f, CabRear = -3.487f;
        // Outer end of each fireman bunker, past the native water-hatch lid
        // (z -.248..+.292) that James asked the bunker to cover (17 Nov 2026).
        public const float BunkerOuterZ = .35f;
        public const float FrontCentre = .1498f, RearCentre = -4.9498f;
        public const float DriverRadius = .712128f, CrankRadius = .33535485f;
        public const float InnerAxle = -1.5476f, OuterAxle = 1.5508f;
        public const float CylinderZ = 3.0f, MainRodLength = 3.117108f;
        // Exact opposed native front anchor (+4.57), about the retained cab.
        public const float RearBodyEnd = -8.804f, RearCouplerZ = 2*CabCentre-4.57f;
        // Estimated added dry machinery/shell mass. The rear vessel contains no
        // simulated water or steam; original resource and boiler capacities stay.
        public const float AddedDryMass = 14000f;
        public static readonly float[] Axles = { InnerAxle, 0f, OuterAxle };
        public static Vector3 RearPoint(Vector3 front) => new Vector3(-front.x, front.y, 2 * CabCentre - front.z);
        public static float Centre(bool rear) => rear ? RearCentre : FrontCentre;
        public static Quaternion Facing(bool rear) => rear ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
    }
}
