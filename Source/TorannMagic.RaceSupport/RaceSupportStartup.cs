using System;
using HarmonyLib;
using Verse;

namespace TorannMagic.RaceSupport
{
    [StaticConstructorOnStartup]
    public static class RaceSupportStartup
    {
        private static bool initialized;
        private static Harmony harmony;

        static RaceSupportStartup()
        {
            EnsureInitialized();
        }

        public static void EnsureInitialized()
        {
            if (initialized) return;
            initialized = true;

            try
            {
                RaceDetector.Refresh();
                FantasyCeBridge.Initialize();

                harmony = new Harmony("huginn.rwom.racesupport");
                RaceSupportPatches.Install(harmony);

                Log.Message($"[RWoM: Race Support] Ready — detected {RaceDetector.XenotypeCount} xenotypes and {RaceDetector.RaceCount} humanlike races ({RaceDetector.CustomAlienRaceCount} custom/HAR). FantasyCE bridge: {(FantasyCeBridge.IsDetected ? "CONNECTED" : "not loaded")}.");
            }
            catch (Exception ex)
            {
                Log.Error("[RWoM: Race Support] Initialization failed: " + ex);
            }
        }
    }
}
