using System;
namespace RearrangedS060
{
    // Wire-only IDs. Existing saved arrangement/scale pairs remain unchanged.
    internal static class S060NetworkSelection
    {
        // ShortWheelbase took wire ID 11 before the Tender arrangement took
        // enum value 11, so the Tender travels as 12.
        internal const int ShortWheelbase = 11, Tender = 12;
        internal static bool IsSupported(int id) => S060Selection.IsSupported(id) || id == ShortWheelbase || id == Tender;
        internal static int Encode(S060Selection selection) => selection.Arrangement == S060Arrangement.SixCoupled && !selection.IsStock
            ? ShortWheelbase : selection.Arrangement == S060Arrangement.Tender ? Tender : (int)selection.Arrangement;
        internal static S060Selection Decode(int id)
        {
            if (!IsSupported(id)) throw new ArgumentOutOfRangeException(nameof(id));
            if (id == Tender) return new S060Selection(S060Arrangement.Tender, 1f);
            return id == ShortWheelbase ? S060Selection.ForConversion(S060Arrangement.SixCoupled, 1f)
                : new S060Selection((S060Arrangement)id, 1f);
        }
    }
}
