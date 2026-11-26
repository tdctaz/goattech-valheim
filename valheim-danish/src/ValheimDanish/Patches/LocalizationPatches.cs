using HarmonyLib;

namespace ValheimDanish.Patches
{
    [HarmonyPatch(typeof(Localization), nameof(Localization.SetupLanguage))]
    internal static class LocalizationSetupLanguagePatch
    {
        private static void Postfix(Localization __instance, string language)
        {
            Translations.Apply(__instance, language);
        }
    }
}
