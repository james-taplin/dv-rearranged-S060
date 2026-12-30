namespace RearrangedS060
{
    // Probe-derived stock-driver layout. The pony axle is independently sized:
    // no mechanism, gauge, driver pitch or cylinder rescaling is involved.
    internal static class S060TrailingLayout
    {
        internal const float CentreZ = -3.09f;
        // B99 imported rim bounds: 0.38659 m above the axle pivot.
        internal const float AxleHeight = .360f, RimRadius = .38659f;
        // At the moved station the native support cap is at Y .8575.
        // The frame underside slopes from Y .836 to .979 across this mount.
        internal const float MountRadius = .15f, MountBottomY = .851f, MountTopY = 1.005f;
        internal const int PoweredAxles = 3, TotalAxles = 4;
        internal const float DriverWeightFraction = 3f / 4f;
    }
}
