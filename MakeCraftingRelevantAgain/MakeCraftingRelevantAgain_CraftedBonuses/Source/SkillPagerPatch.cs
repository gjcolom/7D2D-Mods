using HarmonyLib;

namespace MCRA
{
    /// <summary>
    /// Crafting skill pages: vanilla sets the pager's last page from the skill's max level
    /// (e.g. Food 100 = 20 pages), not from its number of unlock rows, so the page buttons
    /// (shown by ModQuality's bundled pager / the SkillUnlockPager mod) step into blank pages.
    /// Recount from the rows. Harmless when the pager is hidden (vanilla): it only changes the page limit.
    /// </summary>
    [HarmonyPatch(typeof(XUiC_SkillCraftingInfoWindow), nameof(XUiC_SkillCraftingInfoWindow.SkillChanged))]
    static class Patch_SkillCraftingInfoWindow_SkillChanged
    {
        static void Postfix(XUiC_SkillCraftingInfoWindow __instance)
        {
            if (__instance.pager == null || __instance.skillsPerPage <= 0) return;
            int rows = __instance.CurrentSkill?.ProgressionClass?.DisplayDataList?.Count ?? 0;
            __instance.pager.SetLastPageByElementsAndPageLength(rows, __instance.skillsPerPage);
        }
    }
}
