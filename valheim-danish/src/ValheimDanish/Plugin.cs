using BepInEx;
using BepInEx.Logging;
using HarmonyLib;

namespace ValheimDanish
{
    [BepInPlugin(Guid, "Valheim Danish", Version)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "valheim.danish";
        public const string Version = ModVersion.Value;

        internal static ManualLogSource Log;
        internal static Harmony Harmony;

        private void Awake()
        {
            Log = Logger;
            Harmony = Harmony.CreateAndPatchAll(typeof(Plugin).Assembly, Guid);
            Log.LogInfo($"Valheim Danish {Version} loaded.");
        }

        private void OnDestroy()
        {
            Harmony?.UnpatchSelf();
        }
    }
}
