using System.Reflection;
using HarmonyLib;

namespace ModTuneUp
{
    /// <summary>
    /// Free-ish Will: hides the colonist "Free will" inspect tab. The per-pawn free will toggle stays in the Work tab.
    /// </summary>
    [HarmonyPatch]
    [HarmonyPatchCategory("FreeWillHideTab")]
    public static class FreeWillHideTab
    {
        private static MethodBase TargetMethod() =>
            AccessTools.PropertyGetter(AccessTools.TypeByName("FreeWill.ITab_Pawn_FreeWill"), "IsVisible");

        private static void Postfix(ref bool __result) => __result = false;
    }
}
