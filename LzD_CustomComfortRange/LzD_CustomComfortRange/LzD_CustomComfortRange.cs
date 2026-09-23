using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace LzD_CustomComfortRange
{
    [BepInPlugin(modID, modName, modVersion)]
    [BepInProcess("valheim.exe")]
    public class LzD_CustomComfortRange : BaseUnityPlugin
    {
        public const string modID = "lzd_customcomfortrange";
        public const string modName = "LzD Custom Comfort Range";
        public const string modVersion = "1.0.0";

        private readonly Harmony harmony = new Harmony(modID);

        //general settings
        private static ConfigEntry<bool> modEnabled;
        private static ConfigEntry<bool> logsEnabled;
        private static ConfigEntry<float> comfortRangeMult;

        void Awake()
        {
            modEnabled = Config.Bind<bool>("1 - General", "a. Mod enabled", true, "Enable or disable the mod completely");
            logsEnabled = Config.Bind<bool>("1 - General", "b. Logs enabled", false, "Enable or disable logs completely");
            comfortRangeMult = Config.Bind<float>("1 - General", "c. Comfort Range Multiplier", 2f, "The amount by which the comfort base range will be multiplied");

            if (!modEnabled.Value) return;

            harmony.PatchAll();
            Log($"{modName} mod initialized");
        }

        void OnDestroy()
        {
            harmony.UnpatchSelf();
        }

        static void Log(string msg)
        {
            if (!logsEnabled.Value) return;
            Debug.Log(msg);
        }

        [HarmonyPatch(typeof(Piece), nameof(Piece.GetAllComfortPiecesInRadius))]
        static class Piece_GetAllComfortPiecesInRadius_Patch
        {
            static void Prefix(ref float radius)
            {
                if (!modEnabled.Value) return;

                float newRadius = radius * comfortRangeMult.Value;
                if (radius == newRadius) return;

                Log($"Changing comfort radius from {radius} to {newRadius}");
                radius = newRadius;
            }
        }
    }
}
