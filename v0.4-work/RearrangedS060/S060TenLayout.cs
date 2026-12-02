namespace RearrangedS060
{
    // Fixed one-metre drivers and unchanged gauge, with the stock cylinder station.
    internal static class S060TenLayout
    {
        internal const float Diameter = 1f, Scale = Diameter / S060Selection.StockDiameter;
        internal const float DriverSetSetback = .46f;
        internal const float SourceRear = S060EightLayout.NativeRear - 2 * S060EightLayout.NativePitch;
        internal static float ForwardOffset => S060EightLayout.ForwardOffset(Scale);
        internal static float Position(float sourceZ) => sourceZ * Scale + ForwardOffset - DriverSetSetback;
    }
}
