using System;
using System.Collections.Generic;
using System.Text;
using HarmonyLib;

namespace OCQ
{
    /// <summary>
    /// Adds Claim contracts to a quest trader's stock each time vanilla restocks it.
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
            var gated = new List<ContractType>();
            int[] counts = new int[Contracts.AllTypes.Length];
            foreach (ContractType t in Contracts.AllTypes)
            {
                counts[(int)t] = Settings.Stock[(int)t].CountAt(tier);
                if (tier < Settings.Stock[(int)t].FromTraderTier) gated.Add(t);
            }

            int added = 0;
            foreach (ContractType t in Contracts.AllTypes)
            {
                for (int i = 0; i < counts[(int)t]; i++)
                {
                    ItemValue iv = ItemClass.GetItem(Contracts.ClaimItemName(t));
                    if (iv == null || iv.type == 0) { Log.Warning($"[OCQ] Item {Contracts.ClaimItemName(t)} missing; no contracts stocked"); return; }
                    Contracts.Stamp(iv, trader);
                    data.PrimaryInventoryAdd(new TraderData.Entry(new ItemStack(iv, 1)));
                    added++;
                }
            }

            var sb = new StringBuilder();
            sb.Append($"[OCQ] Restock: {trader.LocalizedEntityName} at {Contracts.MapCoords(trader.position)}, highest online trader tier {tier}: {added} contracts (");
            for (int i = 0; i < counts.Length; i++)
                sb.Append(i == 0 ? "" : ", ").Append(Contracts.TypeName((ContractType)i)).Append(' ').Append(counts[i]);
            sb.Append(')');
            if (gated.Count > 0)
            {
                sb.Append("; not stocked yet (needs a higher trader tier): ");
                for (int i = 0; i < gated.Count; i++)
                    sb.Append(i == 0 ? "" : ", ").Append(Contracts.TypeName(gated[i])).Append(" (tier ").Append(Settings.Stock[(int)gated[i]].FromTraderTier).Append(')');
            }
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
