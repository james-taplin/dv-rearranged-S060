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
        // Bunker section (front-left frame; the rear one is its mirror). The
        // native tank skin outside SkinKeepX (outer face |x| 1.28-1.31, top rim
        // to y 2.93) stays; the bunker sits inside it, y 1.80 to 2.86, a small lip
        // over the tank top (James's white boxes, 9 Dec 2026).
        public const float BunkerOuterX = -1.255f, BunkerInnerX = -.78f, SkinKeepX = -1.26f;
        public const float BunkerFloorY = 1.80f, BunkerTopY = 2.86f, BunkerWall = .03f;
        // Native front end (buffer-beam block, z 3.5..4.0 in the native body) is
        // kept whole from here outward at the front and copied reversed to the
        // rear (James, 9 Dec 2026: both ends looked broken with parts cut away).
        public const float NativeEndZ = 3.55f;
        // Rear cab windows become copies of the smaller front ones, with their
        // wall panel and wipers (James, 10 Dec 2026). Step 2 retires the native
        // rear glass and wipers and cuts both rear window frames out of the
        // cab interior (the outside rear wall is already the turned front) (native openings x .75..1.20,
        // y 2.51..3.28; the cut also takes the frame, motor and the wall up to
        // the front window's top). Depth z -3.56..-3.37: the outside wall and
        // frame are flat at -3.50, the inside wall and fittings reach -3.38, and
        // the outside grab handles (z -3.62..-3.65) stay. Off until step 3
        // fills the openings. Switched on 10 Dec 2026 for James's in-game test.
        public static readonly bool ReplaceRearWindows = true;
        public static readonly Bounds[] RearWindowCuts =
        {
            new Bounds(new Vector3(-.975f, 2.925f, -3.465f), new Vector3(.55f, 1.05f, .19f)),
            new Bounds(new Vector3(.975f, 2.925f, -3.465f), new Vector3(.55f, 1.05f, .19f)),
        };
        // The native brake release (bracket x .227, handle x 1.295, both y .992,
        // z -2.466) up and back to James's yellow box, 1 Jan 2027: its wire
        // reaches the cab floor plate and its inner end sits in the cross
        // stretcher of the under-cab pan.
        public static readonly Vector3 BrakeReleaseShift = new Vector3(0f, .22f, -.169f);
        public const float FrontCentre = .1498f, RearCentre = -4.9498f;
        public const float DriverRadius = .712128f, CrankRadius = .33535485f;
        public const float InnerAxle = -1.5476f, OuterAxle = 1.5508f;
        public const float CylinderZ = 3.0f, MainRodLength = 3.117108f;
        // Exact opposed native front anchor (+4.57), about the retained cab.
        public const float RearBodyEnd = -8.804f, RearCouplerZ = 2*CabCentre-4.57f;
        // Estimated added dry machinery/shell mass. The rear vessel contains no
        // simulated water or steam; original resource and boiler capacities stay.
        public const float AddedDryMass = 14000f;
        // Second boiler (James, 9 Dec 2026). The rear barrel is decorative and
        // unsimulated, so a working boiler's steel and water are carried as
        // fixed dry mass on top of the rear machinery above. Sized from the
        // native S060 boiler (1.25 m x 4.6 m, 3,600 kg spawn water). Steel is an
        // estimate: 14 mm barrel shell 2.0 t, tubes 1.3 t, firebox with
        // wrapper, stays and tubeplates 3.5 t, smokebox, dome, fittings and
        // cladding 1.5 t. Its water does not drain with use.
        public const float SecondBoilerSteelMass = 8300f, SecondBoilerWaterMass = 3600f;
        public const float SecondBoilerMass = SecondBoilerSteelMass + SecondBoilerWaterMass;
        // Mirror of the front barrel (cab front to +4.6 m) about the cab
        // centre, on an estimated 2.2 m boiler axis.
        public static readonly Vector3 SecondBoilerCentre = new Vector3(0f, 2.2f, 2 * CabCentre - (CabFront + 4.6f / 2));
        public static readonly Vector3 RearMachineryCentre = new Vector3(0f, 1.6f, -5.3f);
        public const float TotalAddedMass = AddedDryMass + SecondBoilerMass;
        public static readonly float[] Axles = { InnerAxle, 0f, OuterAxle };
        public static Vector3 RearPoint(Vector3 front) => new Vector3(-front.x, front.y, 2 * CabCentre - front.z);
        public static float Centre(bool rear) => rear ? RearCentre : FrontCentre;
        public static Quaternion Facing(bool rear) => rear ? Quaternion.Euler(0, 180, 0) : Quaternion.identity;
    }
}
