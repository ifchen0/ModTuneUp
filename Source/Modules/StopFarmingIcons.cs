using System;
using HarmonyLib;
using UnityEngine;
using Verse;

namespace ModTuneUp
{
    /// <summary>
    /// Stop farming, it's enough!: the zone policy buttons look up icons the mod does not ship, so all three
    /// fall back to the same checkbox texture. Fill its button texture array with icons composed from vanilla art.
    /// </summary>
    public static class StopFarmingIcons
    {
        public static void Apply()
        {
            Type icons = AccessTools.TypeByName("StopFarmingItsEnough.ZonePolicyIcons")
                ?? throw new MissingMemberException("StopFarmingItsEnough.ZonePolicyIcons");
            // Reading the fields runs the class's static constructor first, so our textures are not overwritten later.
            var names = (string[])(AccessTools.Field(icons, "Names") ?? throw new MissingFieldException("Names")).GetValue(null);
            var buttons = (Texture2D[])(AccessTools.Field(icons, "Buttons") ?? throw new MissingFieldException("Buttons")).GetValue(null);
            for (int i = 0; i < buttons.Length && i < names.Length; i++)
            {
                Texture2D tex = ContentFinder<Texture2D>.Get("ModTuneUp/StopFarming/" + names[i], false);
                if (tex != null)
                    buttons[i] = tex;
            }
        }
    }
}
