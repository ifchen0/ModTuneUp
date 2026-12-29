using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ModTuneUp
{
    /// <summary>
    /// Drafted Auto-Combat: ghoul frenzy can be set to auto-cast but is never cast, because the vanilla
    /// "can the AI use this now" check of hediff-giving abilities always says no for the player's faction.
    /// Cast it here instead, once the target is close enough for the speed boost to matter.
    /// </summary>
    [HarmonyPatch]
    [HarmonyPatchCategory("AutoCombatGhoulFrenzy")]
    public static class AutoCombatGhoulFrenzy
    {
        // Frenzy lasts 15 seconds: enough to rush in from here and still have time left for the fight.
        private const float MaxTargetDistance = 20f;

        private static MethodBase TargetMethod() =>
            AccessTools.Method(AccessTools.TypeByName("BigAndSmall.JobGiver_AutoCombat"), "TrySelfBuff",
                new[] { typeof(Pawn), typeof(List<Ability>) });

        /// <summary><paramref name="abilities"/> only holds the abilities the player set to auto-cast.</summary>
        private static void Postfix(Pawn pawn, List<Ability> abilities, ref Job __result)
        {
            if (__result != null)
                return;
            Thing target = pawn.mindState.enemyTarget;
            if (target == null || !target.Spawned || !pawn.Position.InHorDistOf(target.Position, MaxTargetDistance))
                return;
            foreach (Ability ability in abilities)
            {
                if (ability.def.defName == "GhoulFrenzy" && ability.CanCast)
                {
                    __result = ability.GetJob(pawn, pawn);
                    return;
                }
            }
        }
    }
}
