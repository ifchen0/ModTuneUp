using System;
using System.Collections.Generic;
using HarmonyLib;
using RimWorld;
using UnityEngine;
using Verse;

namespace ModTuneUp
{
    public enum ModuleState { Off, Active, TargetMissing, Failed }

    /// <summary>
    /// One independently toggleable fix or tweak for another mod. Its Harmony patch classes carry
    /// [HarmonyPatchCategory(Id)] and are applied only when the module is enabled and its target mod is active.
    /// Patches must find the target mod's types by name, never by a DLL reference.
    /// </summary>
    public sealed class TuneUpModule
    {
        public readonly string Id;
        public readonly bool IsTweak;

        /// <summary>packageId of the mod this module changes; the module does nothing without it.</summary>
        public readonly string TargetPackageId;

        /// <summary>Shown as the group header when the target mod is not loaded.</summary>
        public readonly string TargetName;

        /// <summary>Extra settings drawn under the module while it is active.</summary>
        public Action<Listing_Standard> DrawSettings;

        /// <summary>Runs once after the module's patches are applied at startup.</summary>
        public Action OnActivated;

        /// <summary>A tweak small enough to start enabled: it only changes something once used, or only the UI.</summary>
        public bool OnByDefault;

        public ModuleState State;

        public TuneUpModule(string id, bool isTweak, string targetPackageId, string targetName)
        {
            Id = id;
            IsTweak = isTweak;
            TargetPackageId = targetPackageId;
            TargetName = targetName;
        }

        public bool DefaultOn => !IsTweak || OnByDefault;
        public bool IsActive => State == ModuleState.Active;
        public string Label => ("MTU_" + Id).Translate();
        public string Description => ("MTU_" + Id + "_Desc").Translate();

        public ModMetaData TargetMod() =>
            ModLister.GetActiveModWithIdentifier(TargetPackageId, ignorePostfix: true);

        /// <summary>Group header: the loaded mod's own name, or the stored name when it is not loaded.</summary>
        public string GroupName => TargetMod()?.Name ?? TargetName;
    }

    public static class Modules
    {
        // Grouped by target mod; within a group, plain toggles first and modules with extra settings last.
        public static readonly List<TuneUpModule> All = new List<TuneUpModule>
        {
            new TuneUpModule("FreeWillHideTab", true, "stoneman.freewill", "Free-ish Will"),
            new TuneUpModule("StopFarmingIcons", true, "GentleCode.StopFarmingItsEnough", "Stop farming, it's enough!")
                { OnByDefault = true, OnActivated = StopFarmingIcons.Apply },
            new TuneUpModule("AutoCombatGhoulFrenzy", false, "RedMattis.AutoCombat", "Drafted Auto-Combat"),
            new TuneUpModule("AutoCombatTurrets", false, "RedMattis.AutoCombat", "Drafted Auto-Combat"),
        };

        public static TuneUpModule Get(string id) => All.Find(m => m.Id == id);

        public static bool IsActive(string id) => Get(id)?.IsActive == true;
    }

    public class TuneUpSettings : ModSettings
    {
        // Only modules switched away from their default are stored.
        private Dictionary<string, bool> overrides = new Dictionary<string, bool>();

        public bool IsEnabled(TuneUpModule module) =>
            overrides.TryGetValue(module.Id, out bool on) ? on : module.DefaultOn;

        public void SetEnabled(TuneUpModule module, bool on)
        {
            if (on == module.DefaultOn)
                overrides.Remove(module.Id);
            else
                overrides[module.Id] = on;
        }

        public override void ExposeData()
        {
            Scribe_Collections.Look(ref overrides, "overrides", LookMode.Value, LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
                overrides ??= new Dictionary<string, bool>();
        }
    }

    public class ModTuneUpMod : Mod
    {
        public static ModTuneUpMod Instance;
        public static TuneUpSettings Settings;
        private const float DescriptionIndent = 12f;
        private const float CheckboxColumn = 36f;
        private const float SearchHeight = 30f;
        private Vector2 scroll;
        private float viewHeight;
        private readonly QuickSearchWidget search = new QuickSearchWidget();

        public ModTuneUpMod(ModContentPack content) : base(content)
        {
            Instance = this;
            Settings = GetSettings<TuneUpSettings>();
        }

        public static void Save() => Instance.WriteSettings();

        public override string SettingsCategory() => "Mod Tune-Up";

        public override void DoSettingsWindowContents(Rect inRect)
        {
            search.OnGUI(new Rect(inRect.x, inRect.y, Mathf.Min(300f, inRect.width), SearchHeight - 6f), () => scroll = Vector2.zero);
            inRect.yMin += SearchHeight;
            Rect view = new Rect(0f, 0f, inRect.width - 16f, Mathf.Max(viewHeight, inRect.height));
            Widgets.BeginScrollView(inRect, ref scroll, view);
            var listing = new Listing_Standard { maxOneColumn = true };
            listing.Begin(view);
            listing.Label("MTU_RestartNote".Translate());
            int shown = 0;
            string group = null;
            foreach (TuneUpModule module in Modules.All)
            {
                string name = module.GroupName;
                if (!search.filter.Matches(module.Label) && !search.filter.Matches(module.Description) && !search.filter.Matches(name))
                    continue;
                if (name != group)
                {
                    listing.GapLine();
                    Text.Font = GameFont.Medium;
                    listing.Label(name);
                    Text.Font = GameFont.Small;
                    group = name;
                }
                DrawModule(listing, module);
                shown++;
            }
            search.noResultsMatched = shown == 0;
            if (shown == 0)
            {
                listing.GapLine();
                GUI.color = Color.gray;
                listing.Label("MTU_NoSearchMatches".Translate());
                GUI.color = Color.white;
            }
            viewHeight = listing.CurHeight;
            listing.End();
            Widgets.EndScrollView();
        }

        private static void DrawModule(Listing_Standard listing, TuneUpModule module)
        {
            if (module.State == ModuleState.TargetMissing)
            {
                GUI.color = Color.gray;
                listing.Label(module.Label + "  " + "MTU_TargetMissing".Translate(module.TargetName));
            }
            else
            {
                bool on = Settings.IsEnabled(module);
                listing.CheckboxLabeled(module.Label, ref on, module.Description);
                Settings.SetEnabled(module, on);
                if (module.State == ModuleState.Failed)
                {
                    GUI.color = ColorLibrary.RedReadable;
                    listing.Label("MTU_Failed".Translate());
                }
                else if (on != module.IsActive)
                {
                    GUI.color = ColorLibrary.Gold;
                    listing.Label("MTU_RestartRequired".Translate());
                }
            }
            // Indent only moves the start, so narrow the column too: keeps the text clear of the checkbox column.
            float width = listing.ColumnWidth;
            listing.ColumnWidth = width - DescriptionIndent - CheckboxColumn;
            listing.Indent(DescriptionIndent);
            GUI.color = Color.gray;
            listing.Label(module.Description);
            GUI.color = Color.white;
            if (module.IsActive && module.DrawSettings != null)
                module.DrawSettings(listing);
            listing.Outdent(DescriptionIndent);
            listing.ColumnWidth = width;
            listing.Gap(6f);
        }
    }

    [StaticConstructorOnStartup]
    public static class Startup
    {
        static Startup()
        {
            var harmony = new Harmony("ifchen0.modtuneup");
            foreach (TuneUpModule module in Modules.All)
            {
                if (module.TargetMod() == null)
                {
                    module.State = ModuleState.TargetMissing;
                    continue;
                }
                if (!ModTuneUpMod.Settings.IsEnabled(module))
                    continue;
                try
                {
                    harmony.PatchCategory(typeof(Startup).Assembly, module.Id);
                    module.OnActivated?.Invoke();
                    module.State = ModuleState.Active;
                }
                catch (Exception e)
                {
                    // Usually the target mod changed; keep the failure to this module.
                    module.State = ModuleState.Failed;
                    Log.Warning($"[Mod Tune-Up] {module.Id} could not be applied and was turned off: {e}");
                    try { harmony.UnpatchCategory(typeof(Startup).Assembly, module.Id); } catch { }
                }
            }
        }
    }
}
