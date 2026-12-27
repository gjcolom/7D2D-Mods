using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace OCQ
{
    public enum ContractType { Clear, FetchClear, Infested, RestorePower }

    /// <summary>Claim: wild locations. Reclaim: claimed, failed, or contested ones nobody is on.</summary>
    public enum ContractKind : byte { Claim, Reclaim }

    /// <summary>
    /// Contract items and the "issued by" stamp.
    /// The stamp is item metadata: it is saved with the item and sent to clients with it
    /// (ItemValue.Write/Read include Metadata), so every copy knows its selling trader.
    /// </summary>
    public static class Contracts
    {
        public static readonly ContractType[] AllTypes =
            { ContractType.Clear, ContractType.FetchClear, ContractType.Infested, ContractType.RestorePower };

        public static readonly ContractKind[] AllKinds = { ContractKind.Claim, ContractKind.Reclaim };

        static readonly string[][] items =
        {
            new[] { "ocqClaimClear", "ocqClaimFetchClear", "ocqClaimInfested", "ocqClaimRestorePower" },
            new[] { "ocqReclaimClear", "ocqReclaimFetchClear", "ocqReclaimInfested", "ocqReclaimRestorePower" },
        };
        static readonly string[] typeNames = { "Clear", "Fetch/Clear", "Infested", "Restore Power" };

        // Metadata keys. M2c reads these to make the selling trader the quest giver.
        public const string MetaTraderId = "ocqTraderId";        // int: trader entity id (vanilla QuestGiverID)
        public const string MetaTraderClass = "ocqTraderClass";  // string: entity class name, localized for display
        public const string MetaTraderPos = "ocqTraderPos";      // string: "x,y,z" trader position (vanilla's 3 m turn-in fallback)
        public const string MetaFaction = "ocqFaction";          // int: quest faction for trader points

        public static string ItemName(ContractKind k, ContractType t) => items[(int)k][(int)t];
        public static string TypeName(ContractType t) => typeNames[(int)t];
        public static string KindName(ContractKind k) => k == ContractKind.Claim ? "Claim" : "Reclaim";
        /// <summary>For log lines: "Fetch/Clear Claim", "Clear Reclaim".</summary>
        public static string Name(ContractKind k, ContractType t) => $"{TypeName(t)} {KindName(k)}";

        public static bool TryGetContract(ItemValue iv, out ContractKind kind, out ContractType type)
        {
            kind = ContractKind.Claim;
            type = ContractType.Clear;
            ItemClass ic = iv?.ItemClass;
            if (ic == null) return false;
            string name = ic.GetItemName();
            foreach (ContractKind k in AllKinds)
            {
                int i = Array.IndexOf(items[(int)k], name);
                if (i < 0) continue;
                kind = k;
                type = (ContractType)i;
                return true;
            }
            return false;
        }

        /// <summary>Localization key of the player-facing job name ("Clear", "Infested Clear", ...).</summary>
        public static string TypeKey(ContractType t) => "ocqType" + t;

        public static bool IsContract(ItemValue iv) => TryGetContract(iv, out _, out _);

        /// <summary>Sets the price of every contract from the settings. Runs on every machine, after items are loaded.</summary>
        public static void ApplyPrices()
        {
            foreach (ContractKind k in AllKinds)
                foreach (string name in items[(int)k])
                {
                    ItemClass ic = ItemClass.GetItemClass(name);
                    if (ic == null) { Log.Warning($"[OCQ] Item {name} not found; is Config/items.xml installed?"); continue; }
                    ic.EconomicValue = k == ContractKind.Claim ? Settings.ClaimContractPrice : Settings.ReclaimContractPrice;
                }
        }

        public static void Stamp(ItemValue iv, EntityTrader trader)
        {
            Vector3 p = trader.position;
            iv.SetMetadata(MetaTraderId, trader.entityId);
            iv.SetMetadata(MetaTraderClass, EntityClass.list[trader.entityClass].entityClassName);
            iv.SetMetadata(MetaTraderPos, string.Format(CultureInfo.InvariantCulture, "{0:F1},{1:F1},{2:F1}", p.x, p.y, p.z));
            iv.SetMetadata(MetaFaction, (int)trader.NPCInfo.QuestFaction);
        }

        public static bool TryGetTraderPos(ItemValue iv, out Vector3 pos)
        {
            pos = Vector3.zero;
            if (!iv.TryGetMetadata(MetaTraderPos, out string s)) return false;
            string[] a = s.Split(',');
            return a.Length == 3
                && float.TryParse(a[0], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.x)
                && float.TryParse(a[1], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.y)
                && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out pos.z);
        }

        /// <summary>"Issued by: Trader Rekt (1203 E, 455 S)", or null if the item is not a contract.</summary>
        public static string IssuedByText(ItemValue iv)
        {
            if (!IsContract(iv)) return null;
            if (!iv.TryGetMetadata(MetaTraderClass, out string cls) || !TryGetTraderPos(iv, out Vector3 pos))
                return Localization.Get("ocqIssuedByUnknown");
            return string.Format(Localization.Get("ocqIssuedBy"), Localization.Get(cls), MapCoords(pos));
        }

        /// <summary>Localized name of the issuing trader ("Trader Rekt").</summary>
        public static string TraderName(ItemValue iv) =>
            iv.TryGetMetadata(MetaTraderClass, out string cls) ? Localization.Get(cls) : Localization.Get("ocqTraderUnknown");

        // Same style as the game's map: z is north/south, x is east/west.
        public static string MapCoords(Vector3 p)
        {
            int x = Mathf.RoundToInt(p.x), z = Mathf.RoundToInt(p.z);
            return $"{Math.Abs(z)} {(z >= 0 ? "N" : "S")}, {Math.Abs(x)} {(x >= 0 ? "E" : "W")}";
        }
    }
}
