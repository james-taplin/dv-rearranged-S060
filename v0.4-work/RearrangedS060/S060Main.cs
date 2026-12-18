#if B99_S060_FUNCTIONAL
using System;
using HarmonyLib;
using UnityModManagerNet;

namespace RearrangedS060
{
    public static class Main
    {
        public static UnityModManager.ModEntry.ModLogger Logger { get; private set; }
        public static string ModPath { get; private set; }
        internal static string RunningVersion => typeof(Main).Assembly.GetName().Version.ToString();
        internal static S060Settings Options { get; private set; }

        private static bool Load(UnityModManager.ModEntry entry)
        {
            Logger = entry.Logger;
            ModPath = entry.Path;
            var harmony = new Harmony(entry.Info.Id);
            try
            {
                Options = UnityModManager.ModSettings.Load<S060Settings>(entry);
                harmony.CreateClassProcessor(typeof(Patches.BogieAxlesPatch)).Patch();
                harmony.CreateClassProcessor(typeof(S060RadioRegistration)).Patch();
                S060Oiling.Register(harmony);
                S060Lifecycle.Register(harmony);
#if B99_S060_ARTICULATED
                harmony.CreateClassProcessor(typeof(S060DonorVisibility)).Patch();
                S060TenderPaint.Register(harmony);
                S060ArticulatedSimulation.Register(harmony);
                S060IndependentDrive.Register(harmony);
                S060GroupSlipEffects.Register(harmony);
                S060ExhaustPresentation.Register(harmony);
                S060NativeAudio.Register(harmony);
                S060StockCocks.Register(harmony);
                S060WheelCondition.Register(harmony);
                S060MeyerSupport.Register(harmony);
                S060FairlieSupport.Register(harmony);
                S060XvHtvSupport.Register(harmony);
#endif
#if B99_MEYER
                MeyerRuntime.Register(harmony);
#endif
                S060Settings.PowerBoostChanged = S060PowerBoost.RefreshAll;
                S060MultiplayerSync.Initialize();
                entry.OnUpdate = (mod, dt) => S060MultiplayerSync.Tick();
                entry.OnGUI = mod => S060OptionsWindow.Draw();
                entry.OnSaveGUI = mod => Options.Save(mod);
                // Conversions and per-car state must not outlive their patches.
                entry.OnUnload = mod => { Logger.Log("Restart the game to unload Rearranged S060."); return false; };
                S060RadioRegistration.AttachExisting();
                Logger.Log("S060 radio/settings build loaded: fitted layouts and per-car saves. Articulated choices require the matching Meyer/Dockside asset packs.");
                return true;
            }
            catch (Exception ex)
            {
                harmony.UnpatchAll(entry.Info.Id);
                Logger.LogException("S060 initialization failed", ex);
                return false;
            }
        }
    }
}
#endif
