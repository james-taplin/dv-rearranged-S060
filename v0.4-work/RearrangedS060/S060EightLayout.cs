using System;

namespace RearrangedS060
{
    // Preserve the stock cylinder station while fitting the fixed small drivers.
    internal static class S060EightLayout
    {
        internal const float MaximumScale = .80f;
        internal const float DriverSetSetback = .41f;
        internal const float NativePitch = 1.5493f;
        internal const float NativeRear = -1.3978f;
        internal const float NativeAddedRear = NativeRear - NativePitch;
        internal const float NativeFront = 1.7006f;
        internal const float NativeGearFront = 3.460f;
        internal const float CylinderAnchorZ = 2.817f;
        internal const float CouplerInnerFace = 3.470f;
        internal const float BodyFront = 4.0921f;
        internal static float FitScale(float requested)
        {
            if (float.IsNaN(requested) || float.IsInfinity(requested) || requested < .55f || requested > 1.15f)
                throw new ArgumentOutOfRangeException(nameof(requested));
            return MaximumScale; // authored arrangement; old slider values migrate here
        }
        internal static float ForwardOffset(float scale) => CylinderAnchorZ * (1f - scale);
        internal static float Position(float sourceZ, float scale) => sourceZ * scale + ForwardOffset(scale) - DriverSetSetback;
    }
}
