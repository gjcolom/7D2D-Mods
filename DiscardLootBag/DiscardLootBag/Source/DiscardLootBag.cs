using System;
using System.Collections.Generic;
using System.Text;
using Audio;
using HarmonyLib;
using UnityEngine;

namespace DLB
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "1.0.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                new Harmony("com.dlb.discardlootbag").PatchAll();
                Log.Out($"[DLB] Discard Loot Bag v{Version} active");
            }
            catch (Exception ex)
            {
                Log.Error($"[DLB] Failed to initialize: {ex}");
            }
        }
    }

    /// <summary>
    /// Which entity classes are zombie loot bags: every class named in any entity class's LootDropEntityClass.
    /// Built from the loaded entity classes, so modded zombies' bags count too. DroppedLootContainer
    /// (a destroyed crate's bag), DroppedVehicleContainer and EntityBackpack are never named there.
    /// </summary>
    static class ZombieBags
    {
        static readonly HashSet<int> classes = new HashSet<int>();
        static int builtFrom = -1;

        public static bool Is(Entity e)
        {
            if (!(e is EntityLootContainer)) return false;
            Build();
            return classes.Contains(e.entityClass);
        }

        public static string ClassName(Entity e)
        {
            if (e == null) return "none";
            return EntityClass.list.TryGetValue(e.entityClass, out EntityClass ec) ? ec.entityClassName : e.GetType().Name;
        }

        static void Build()
        {
            if (builtFrom == EntityClass.list.Count) return;
            classes.Clear();
            foreach (EntityClass ec in EntityClass.list.Dict.Values)
            {
                if (ec?.lootDrops == null) continue;
                foreach (EntityClass.LootDrop d in ec.lootDrops) classes.Add(d.entityClass);
            }
            builtFrom = EntityClass.list.Count;
            var names = new List<string>();
            foreach (int c in classes)
                names.Add(EntityClass.list.TryGetValue(c, out EntityClass ec) ? ec.entityClassName : c.ToString());
            names.Sort(StringComparer.Ordinal);
            Settings.Step($"Zombie loot bag classes ({names.Count}): {string.Join(", ", names)}");
        }
    }

    /// <summary>The Discard button: drops every unlocked stack on the ground, exactly like dragging each one out of the window.
    /// No prompt: dropped items can be picked up again until the game's normal dropped-item lifetime runs out.</summary>
    static class Discard
    {
        public static XUiC_BagStorageWindowGroup Group(XUiC_BagContainer c)
        {
            XUiC_BagStorageWindowGroup g = c?.GetParentByType<XUiC_BagStorageWindowGroup>();
            if (g != null) return g;
            g = c?.xui?.FindWindowGroupByName(XUiC_BagStorageWindowGroup.ID)?.GetChildByType<XUiC_BagStorageWindowGroup>();
            return g != null && g.containerWindow == c ? g : null;
        }

        public static bool ShouldShow(XUiC_BagContainer c) => c?.Bag != null && ZombieBags.Is(Group(c)?.Entity);

        public static void OnPress(XUiC_BagContainer c)
        {
            Entity entity = Group(c)?.Entity;
            Bag bag = c?.Bag;
            string what = $"{ZombieBags.ClassName(entity)} #{entity?.entityId}";
            if (bag == null || !ZombieBags.Is(entity))
            {
                Settings.Step($"Discard pressed on {what}, which is not a zombie loot bag: ignored");
                return;
            }
            Settings.Step($"Discard pressed on {what}");

            // Same as vanilla Sort: store the slot locks the player toggled before acting on them.
            c.standardControls?.UpdateLockedSlotStates?.Invoke(c.standardControls);

            EntityPlayerLocal player = c.xui.playerUI.entityPlayer;
            if (player == null)
            {
                Settings.Result($"Discard on {what} skipped: no local player");
                return;
            }

            ItemStackGrid grid = bag.ItemGrid;
            var dropped = new List<ItemStack>();
            var sb = new StringBuilder();
            int items = 0, locked = 0;
            grid.suppressChanged = true;
            try
            {
                for (int i = 0; i < grid.Length; i++)
                {
                    ItemStack s = grid[i];
                    if (s.IsEmpty()) continue;
                    if (grid.IsLocked(i)) { locked++; continue; }
                    string name = s.itemValue.ItemClass?.Name ?? s.itemValue.type.ToString();
                    Settings.Step($"  slot {i}: {name} x{s.count} dropped to the ground");
                    if (sb.Length > 0) sb.Append(", ");
                    sb.Append(name).Append(" x").Append(s.count);
                    items += s.count;
                    dropped.Add(s.Clone());
                    s.Clear();
                }
            }
            finally
            {
                grid.suppressChanged = false;
            }
            // Same as vanilla Sort: one change event per unlocked slot. The bag window refreshes and,
            // on a client, the game sends the bag to the server (Entity.OnBagModified -> NetPackageBag).
            grid.NotifyUnlockedSlotsChanged();

            // Same call as dragging an item out of a window (XUiM_PlayerInventory.DropItem): the game's default
            // dropped-item lifetime; a client's drop goes to the server (NetPackageItemDrop).
            Vector3 pos = player.GetDropPosition();
            foreach (ItemStack d in dropped)
                GameManager.Instance.ItemDropServer(d, pos, Vector3.zero, player.entityId);
            if (dropped.Count > 0) Manager.BroadcastPlay("itemdropped");
            int stacks = dropped.Count;

            string kept = locked > 0 ? $"; {locked} locked stack(s) kept, so the bag stays" : "; bag is empty";
            Settings.Result($"Dropped {stacks} stack(s), {items} item(s) from {what} to the ground{kept}");
            if (stacks > 0) Settings.Step($"  items: {sb}");
            Settings.Step(ConnectionManager.Instance.IsServer
                ? "  bag and drops applied on this machine (host or single player)"
                : "  client: bag update and drops sent to the server");

            // Like vanilla Take All: when nothing is left, close the window next frame, and the game removes the empty bag.
            if (locked == 0)
            {
                ThreadManager.StartCoroutine(c.closeInventoryLater());
                Settings.Step("  bag empty: window closed");
            }
        }
    }

    // ---------------- Harmony patches ----------------

    /// <summary>Hook the Discard button (added to windowBagStorage by Config/XUi_InGame/windows.xml).</summary>
    [HarmonyPatch(typeof(XUiC_BagContainer), nameof(XUiC_BagContainer.Init))]
    static class BagContainerInit
    {
        static void Postfix(XUiC_BagContainer __instance)
        {
            XUiController btn = __instance.GetChildById("btnDiscardLootBag");
            if (btn == null)
            {
                Settings.Step($"Bag window '{__instance.WindowGroup?.Id}' has no Discard button (XUi patch missing?)");
                return;
            }
            btn.OnPress += (_s, _m) => Discard.OnPress(__instance);
            Settings.Step($"Discard button hooked in bag window '{__instance.WindowGroup?.Id}'");
        }
    }

    /// <summary>The button's visible="{dlb_discard_visible}" binding: zombie loot bags only.</summary>
    [HarmonyPatch(typeof(XUiC_BagContainer), "GetBindingValueInternal")]
    static class BagContainerBinding
    {
        static void Postfix(XUiC_BagContainer __instance, ref string _value, string _bindingName, ref bool __result)
        {
            if (_bindingName != "dlb_discard_visible") return;
            _value = Discard.ShouldShow(__instance).ToString();
            __result = true;
        }
    }

    [HarmonyPatch(typeof(XUiC_BagStorageWindowGroup), nameof(XUiC_BagStorageWindowGroup.OnOpen))]
    static class BagWindowOpen
    {
        static void Postfix(XUiC_BagStorageWindowGroup __instance)
        {
            Entity e = __instance.Entity;
            bool zombie = ZombieBags.Is(e);
            Settings.Step($"Bag window opened: {ZombieBags.ClassName(e)} #{e?.entityId} ({e?.GetType().Name}), " +
                          (zombie ? "zombie loot bag, Discard button shown" : "not a zombie loot bag, no Discard button"));
        }
    }

    /// <summary>Server side: a client's bag update arrived (Verbose log for zombie loot bags only).</summary>
    [HarmonyPatch(typeof(NetPackageBag), nameof(NetPackageBag.ProcessPackage))]
    static class ServerBagUpdate
    {
        static void Postfix(NetPackageBag __instance, World _world)
        {
            if (Settings.LogLevel < LogLevel.Verbose || _world == null) return;
            Entity e = _world.GetEntity(__instance.entityId);
            if (!ZombieBags.Is(e) || e.bag == null) return;
            int n = 0;
            for (int i = 0; i < e.bag.ItemGrid.Length; i++) if (!e.bag.ItemGrid[i].IsEmpty()) n++;
            Settings.Step($"Server: client update for {ZombieBags.ClassName(e)} #{e.entityId}, {n} stack(s) left" +
                          (n == 0 ? " (empty: removed when the player closes it)" : ""));
        }
    }
}
