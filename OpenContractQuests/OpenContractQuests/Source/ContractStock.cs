using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace OCQ
{
    /// <summary>
    /// Adds Claim and Reclaim contracts to a quest trader's stock each time vanilla restocks it.
    /// Done in code rather than trader XML groups because the stock depends on who is online
    /// (the trader-tier gate) and each contract is stamped with the selling trader.
    /// </summary>
    public static class ContractStock
    {
        public static void OnRestock(TraderManager manager, TraderData data)
        {
            EntityTrader trader = FindTrader(data);
            if (trader == null) return;                                  // vending machines and player shops
            TraderInfo info = data.TraderInfo;
            if (info == null || info.PlayerOwned || info.Rentable || info.IsVendingMachine) return;
            if (trader.NPCInfo == null || trader.NPCInfo.QuestFaction == 0) return; // not a quest trader

            int tier = HighestOnlineTier(trader.NPCInfo.QuestFaction);
            var sb = new StringBuilder();
            var gated = new List<string>();
            int added = 0;
            foreach (ContractKind k in Contracts.AllKinds)
            {
                sb.Append(k == ContractKind.Claim ? "" : "; ").Append(Contracts.KindName(k)).Append(": ");
                if (k == ContractKind.Reclaim && Settings.ClaimsOnly) { sb.Append("none (ClaimsOnly)"); continue; }
                foreach (ContractType t in Contracts.AllTypes)
                {
                    Settings.StockEntry e = Settings.StockFor(k, t);
                    int n = e.CountAt(tier);
                    if (tier < e.FromTraderTier) gated.Add($"{Contracts.Name(k, t)} (tier {e.FromTraderTier})");
                    sb.Append(t == ContractType.Clear ? "" : ", ").Append(Contracts.TypeName(t)).Append(' ').Append(n);
                    string item = Contracts.ItemName(k, t);
                    for (int i = 0; i < n; i++)
                    {
                        ItemValue iv = ItemClass.GetItem(item);
                        if (iv == null || iv.type == 0) { Log.Warning($"[OCQ] Item {item} missing; is Config/items.xml installed?"); break; }
                        Contracts.Stamp(iv, trader);
                        data.PrimaryInventoryAdd(new TraderData.Entry(new ItemStack(iv, 1)));
                        added++;
                    }
                }
            }
            int surveys = 0;
            ItemValue sv = ItemClass.GetItem(SurveyMarkers.ItemName);
            if (sv == null || sv.type == 0) { if (Settings.SurveyStock > 0) Log.Warning($"[OCQ] Item {SurveyMarkers.ItemName} missing; is Config/items.xml installed?"); }
            else
                for (int i = 0; i < Settings.SurveyStock; i++)
                {
                    data.PrimaryInventoryAdd(new TraderData.Entry(new ItemStack(ItemClass.GetItem(SurveyMarkers.ItemName), 1)));
                    surveys++;
                }
            sb.Append($"; Claim Survey: {surveys}");
            sb.Insert(0, $"[OCQ] Restock: {trader.LocalizedEntityName} at {Contracts.MapCoords(trader.position)}, highest online trader tier {tier}: {added} contracts (");
            sb.Append(')');
            if (gated.Count > 0) sb.Append("; not stocked yet (needs a higher trader tier): ").Append(string.Join(", ", gated));
            Log.Out(sb.ToString());
        }

        /// <summary>
        /// Highest trader tier with this faction among players in the world right now.
        /// On the server every online player's quest journal is loaded (vanilla builds their quest lists from it).
        /// If a client restocks while its trader window is open, it only knows its own tier reliably;
        /// others count as tier 1 there, which can only lower the result.
        /// </summary>
        static int HighestOnlineTier(byte faction)
        {
            int best = 1;
            World world = GameManager.Instance.World;
            if (world == null) return best;
            foreach (EntityPlayer p in world.Players.list)
            {
                if (p?.QuestJournal == null) continue;
                best = Math.Max(best, p.QuestJournal.GetCurrentFactionTier(faction));
            }
            return best;
        }

        public static EntityTrader FindTrader(TraderData data)
        {
            World world = GameManager.Instance.World;
            if (world == null) return null;
            List<Entity> list = world.Entities.list;
            for (int i = 0; i < list.Count; i++)
                if (list[i] is EntityTrader t && ReferenceEquals(t.TraderData, data)) return t;
            return null;
        }
    }

    [HarmonyPatch(typeof(TraderManager), nameof(TraderManager.TraderInventoryRequested))]
    static class Patch_TraderManager_TraderInventoryRequested
    {
        static void Postfix(TraderManager __instance, TraderData trader, bool __result)
        {
            if (!__result) return; // no restock happened
            try { ContractStock.OnRestock(__instance, trader); }
            catch (Exception ex) { Log.Error($"[OCQ] Adding contracts at restock failed: {ex}"); }
        }
    }

    /// <summary>Appends "Issued by: ..." to a contract's description in the item info panel (inventory and trader).</summary>
    [HarmonyPatch(typeof(XUiC_ItemInfoWindow), nameof(XUiC_ItemInfoWindow.GetBindingValueInternal))]
    static class Patch_ItemInfoWindow_Description
    {
        static void Postfix(XUiC_ItemInfoWindow __instance, ref string value, string bindingName)
        {
            if (bindingName != "itemdescription") return;
            string issued = Contracts.IssuedByText(__instance.itemStack?.itemValue);
            if (issued != null) value = (string.IsNullOrEmpty(value) ? "" : value + "\n\n") + issued;
        }
    }
}
