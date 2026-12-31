using HarmonyLib;

namespace OCQ
{
    /// <summary>
    /// Action0 of every contract item (items.xml: Class "OCQ.Contract, OpenContractQuests").
    /// Clicking does nothing; holding R opens the wheel with Start Claim (Start Reclaim), Check Eligibility and
    /// Show Locations (Hide Locations).
    /// </summary>
    public class ItemActionContract : ItemAction
    {
        const int CmdStart = 0, CmdCheck = 1, CmdFind = 2;

        public override void ExecuteAction(ItemActionData _actionData, bool _bReleased) { }

        public override bool HasRadial() => true;

        public override void SetupRadial(XUiC_Radial _xuiRadialWindow, EntityPlayerLocal _epl)
        {
            _xuiRadialWindow.ResetRadialEntries();
            Contracts.TryGetContract(_epl.inventory.holdingItemItemValue, out ContractKind kind, out ContractType type);
            _xuiRadialWindow.CreateRadialEntry(CmdStart, "ui_game_symbol_quest", "UIAtlas", "",
                Localization.Get(kind == ContractKind.Reclaim ? "ocqWheelStartReclaim" : "ocqWheelStart"));
            _xuiRadialWindow.CreateRadialEntry(CmdCheck, "ui_game_symbol_search", "UIAtlas", "", Localization.Get("ocqWheelCheck"));
            _xuiRadialWindow.CreateRadialEntry(CmdFind, "ui_game_symbol_map", "UIAtlas", "",
                Localization.Get(LocationMarkers.IsShowing(kind, type) ? "ocqWheelHideLocations" : "ocqWheelShowLocations"));
            _xuiRadialWindow.SetCommonData(GUI_2.UIUtils.GetButtonIconForAction(_epl.playerInput.Activate), HandleRadial,
                new XUiC_Radial.RadialContextHoldingSlotIndex(_epl.inventory.holdingItemIdx), -1, false,
                XUiC_Radial.RadialValidSameHoldingSlotIndex);
        }

        static void HandleRadial(XUiC_Radial _sender, int _commandIndex, XUiC_Radial.RadialContextAbs _context)
        {
            EntityPlayerLocal player = _sender.xui.playerUI.entityPlayer;
            if (_commandIndex == CmdStart) ContractUse.Request(player, ContractMode.Start);
            else if (_commandIndex == CmdCheck) ContractUse.Request(player, ContractMode.Check);
            else if (_commandIndex == CmdFind) LocationMarkers.Toggle(player);
        }
    }

    /// <summary>
    /// Vanilla only opens an item's wheel on R for guns and "dynamic melee" weapons.
    /// IsHoldingDynamicMelee is used nowhere but that check, so answering true for contracts and the Claim Survey opens the wheel
    /// without side effects.
    /// </summary>
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsHoldingDynamicMelee))]
    static class Patch_Inventory_IsHoldingDynamicMelee
    {
        static void Postfix(Inventory __instance, ref bool __result)
        {
            if (__result) return;
            ItemClass ic = __instance.holdingItem;
            if (ic?.Actions != null && ic.Actions.Length > 0 && (ic.Actions[0] is ItemActionContract || ic.Actions[0] is ItemActionClaimSurvey)) __result = true;
        }
    }
}
