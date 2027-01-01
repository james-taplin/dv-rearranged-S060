#if B99_S060_FUNCTIONAL
using UnityEngine;

namespace RearrangedS060
{
    internal static class S060OptionsWindow
    {
        internal static void Draw()
        {
            GUILayout.Label("To change an S060, use WHEEL REARRANGER on the comms radio.");
            var car = S060Targeting.Target();
            if (car != null)
            {
                // Why a saved or random arrangement is missing is shown only here.
                string status = car.GetComponent<S060Lifecycle>()?.Status;
                GUILayout.Label(S060Conversion.Describe(car) + (string.IsNullOrEmpty(status) ? "" : "\n" + status));
            }
            S060MultiplayerSync.Draw();
            GUILayout.Space(8);
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !S060MultiplayerSync.IsClient;
            Main.Options.Draw();
            GUI.enabled = enabled;
        }
    }
}
#endif
