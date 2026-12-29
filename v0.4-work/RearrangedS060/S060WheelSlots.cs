using System;

namespace RearrangedS060
{
    internal static class S060WheelSlots
    {
        // Native S060 wheel identities are 0..2; the added axle is 3. Reused
        // native wheels retain their keys; newly authored units use free keys.
        internal static int[] Map(int[] originalIndexes)
        {
            if (originalIndexes == null || originalIndexes.Length > 6) throw new ArgumentException("Invalid S060 wheel count.");
            var used = new bool[6]; var result = (int[])originalIndexes.Clone();
            foreach (int id in result)
            {
                if (id == -1) continue;
                if (id < 0 || id > 2 || used[id]) throw new ArgumentException("Invalid or repeated native S060 wheel.");
                used[id] = true;
            }
            for (int i = 0; i < result.Length; i++)
            {
                if (result[i] != -1) continue;
                int slot = Array.FindIndex(used, value => !value);
                if (slot < 0) throw new ArgumentException("No S060 wheel identity available.");
                used[slot] = true; result[i] = slot;
            }
            return result;
        }
        internal static bool Valid(int[] states) => states != null && (states.Length == 4 || states.Length == 5 || states.Length == 6) && Array.TrueForAll(states, value => value >= 0 && value <= 2);

        internal static int[] Pad(int[] states)
        {
            var result = new int[6];
            if (states != null) Array.Copy(states, result, states.Length);
            return result;
        }

        // Dormant damaged wheels must survive changing to a smaller layout.
        // Healthy unused slots can continue to use the older, shorter schema.
        internal static int SavedCount(int activeWheels, int[] states)
        {
            if (states == null || states.Length != 6 || activeWheels < 0 || activeWheels > 6)
                throw new ArgumentException("Invalid wheel-condition capacity.");
            return activeWheels == 6 || states[5] != 0 ? 6 : activeWheels == 5 || states[4] != 0 ? 5 : 4;
        }
    }
}
