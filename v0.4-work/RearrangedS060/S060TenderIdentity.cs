namespace RearrangedS060
{
    internal static class S060TenderIdentity
    {
        internal const string Livery = "RearrangedS060_ShortTender";
        internal const string Legacy = "RearrangedS282_ShortenedTender";
        internal static bool Accepts(string id) => id == Livery || id == Legacy;
        internal static bool PaintPair(string loco, string tender) => loco == "LocoS060" && tender == Livery;
    }
}
