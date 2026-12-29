using System;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using Verse;
using Verse.AI;

namespace ModTuneUp
{
    /// <summary>
    /// Drafted Auto-Combat: with AI Control on, only pawns are accepted as targets, so melee fighters stand idle
    /// next to enemy turrets (ranged ones still shoot them while waiting). When no pawn is left to fight,
    /// look for the best active enemy turret instead.
    /// </summary>
    [HarmonyPatch]
    [HarmonyPatchCategory("AutoCombatTurrets")]
    public static class AutoCombatTurrets
    {
        // Same scan as Auto-Combat's own search for pawns.
        private const TargetScanFlags ScanFlags =
            TargetScanFlags.NeedReachable | TargetScanFlags.NeedThreat | TargetScanFlags.NeedAutoTargetable;
        private const float MaxDistance = 900f;

        private static readonly Predicate<Thing> IsVisibleTurret =
            thing => thing is Building_Turret && thing.Spawned && !thing.Fogged();

        private static MethodBase TargetMethod() =>
            AccessTools.Method(AccessTools.TypeByName("BigAndSmall.JobGiver_AutoCombat"), "FindAttackTargetAnywhere",
                new[] { typeof(Pawn) });

        private static void Postfix(Pawn pawn, ref Thing __result)
        {
            if (__result != null || !AnyHostileTurret(pawn))
                return;
            __result = (Thing)AttackTargetFinder.BestAttackTarget(pawn, ScanFlags, IsVisibleTurret, 0f, MaxDistance,
                canBashDoors: true);
        }

        /// <summary>Cheap check that skips the map-wide search on maps without enemy turrets.</summary>
        private static bool AnyHostileTurret(Pawn pawn)
        {
            foreach (IAttackTarget target in pawn.Map.attackTargetsCache.GetPotentialTargetsFor(pawn))
            {
                if (target is Building_Turret)
                    return true;
            }
            return false;
        }
    }
}
