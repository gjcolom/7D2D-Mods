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
        public const string Version = "1.1.0";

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
    /// Which containers get the Discard button: temporary ones, that the game removes (or turns into something
    /// that holds nothing) once they are emptied. Read from the game's own data, so modded containers count too.
    /// </summary>
    static class Temporary
    {
        /// <summary>
        /// Bag window. Every EntityLootContainer is removed once touched and empty (EntityContainerAbs.OnUpdateEntity):
        /// zombie loot bags, dropped bags, Twitch boxes. Other entities count when their loot list has destroy_on_close
        /// (airdrop supply crates). Never player death backpacks (user decision), vehicles or drones.
        /// </summary>
        public static bool Is(Entity e, out string why)
        {
            if (e == null) { why = "no entity"; return false; }
            if (e is EntityBackpack) { why = "player death backpack, excluded"; return false; }
            if (e is EntityLootContainer) { why = "loot bag (removed when empty)"; return true; }
            LootContainer lc = LootContainer.GetLootContainer(e.GetLootList());
            if (lc != null && lc.destroyOnClose != LootContainer.DestroyOnClose.False)
            {
                why = $"loot list '{e.GetLootList()}' destroy_on_close {lc.destroyOnClose}";
                return true;
            }
            why = "keeps its storage";
            return false;
        }

        /// <summary>
        /// Crate window. A world container whose loot list has destroy_on_close is damaged to destruction when closed
        /// empty (GameManager.CheckDestroyTileEntity): it vanishes, or becomes a version that holds nothing
        /// (safes, mailboxes and dishwashers go through one more container stage that has the same rule).
        /// </summary>
        public static bool Is(TEFeatureStorage te, out string why)
        {
            if (te == null) { why = "no container"; return false; }
            LootContainer lc = LootContainer.GetLootContainer(te.lootListName);
            if (lc != null && lc.destroyOnClose != LootContainer.DestroyOnClose.False)
            {
                why = $"loot list '{te.lootListName}' destroy_on_close {lc.destroyOnClose}";
                return true;
            }
            why = $"loot list '{te.lootListName}' keeps its storage";
            return false;
        }

        public static string Name(Entity e)
        {
            if (e == null) return "none";
            string cls = EntityClass.list.TryGetValue(e.entityClass, out EntityClass ec) ? ec.entityClassName : e.GetType().Name;
            return $"{cls} #{e.entityId}";
        }

        public static string Name(TEFeatureStorage te)
        {
            if (te == null) return "none";
            string block = te.blockValue.Block?.GetBlockName() ?? "?";
            return $"{block} at {te.ToWorldPos()}";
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

        public static bool ShouldShow(XUiC_BagContainer c) => c?.Bag != null && Temporary.Is(Group(c)?.Entity, out _);
        public static bool ShouldShow(XUiC_LootWindow w) => Temporary.Is(w?.te, out _);

        /// <summary>Bag window (entity containers).</summary>
        public static void OnPress(XUiC_BagContainer c)
        {
            Entity entity = Group(c)?.Entity;
            Bag bag = c?.Bag;
            string what = Temporary.Name(entity);
            if (bag == null || !Temporary.Is(entity, out string why))
            {
                Settings.Step($"Discard pressed on {what}, which is not a temporary container: ignored");
                return;
            }
            Settings.Step($"Discard pressed on {what} ({why})");

            // Same as vanilla Sort: store the slot locks the player toggled before acting on them.
            c.standardControls?.UpdateLockedSlotStates?.Invoke(c.standardControls);

            // Same as vanilla Sort: one change event per unlocked slot. The bag window refreshes and,
            // on a client, the game sends the bag to the server (Entity.OnBagModified -> NetPackageBag).
            if (!DropUnlocked(bag.ItemGrid, c.xui.playerUI.entityPlayer, what, out int locked)) return;

            if (locked == 0)
            {
                // Like vanilla Take All: close the window next frame; the game then removes the empty container.
                ThreadManager.StartCoroutine(c.closeInventoryLater());
                Settings.Step("  container empty: window closed");
            }
        }

        /// <summary>Crate window (world block containers).</summary>
        public static void OnPress(XUiC_LootWindow w)
        {
            TEFeatureStorage te = w?.te;
            string what = Temporary.Name(te);
            if (te == null || !Temporary.Is(te, out string why))
            {
                Settings.Step($"Discard pressed on {what}, which is not a temporary container: ignored");
                return;
            }
            Settings.Step($"Discard pressed on {what} ({why})");

            w.standardControls?.UpdateLockedSlotStates?.Invoke(w.standardControls);

            // Same as vanilla Sort: the grid's change events mark the container modified (sent to the server
            // on a client), and NotifyListeners refreshes the window.
            if (!DropUnlocked(te.ItemGrid, w.xui.playerUI.entityPlayer, what, out int locked)) return;
            te.Parent.NotifyListeners();

            if (locked == 0)
            {
                // Like vanilla Take All: close the window next frame; the game then removes or downgrades the block.
                ThreadManager.StartCoroutine(w.closeInventoryLater());
                Settings.Step("  container empty: window closed");
            }
        }

        /// <summary>Empties every unlocked slot and drops those stacks at the player's feet. False if nothing could be done.</summary>
        static bool DropUnlocked(ItemStackGrid grid, EntityPlayerLocal player, string what, out int locked)
        {
            locked = 0;
            if (player == null)
            {
                Settings.Result($"Discard on {what} skipped: no local player");
                return false;
            }

            var dropped = new List<ItemStack>();
            var sb = new StringBuilder();
            int items = 0;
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
            grid.NotifyUnlockedSlotsChanged();

            // Same call as dragging an item out of a window (XUiM_PlayerInventory.DropItem): the game's default
            // dropped-item lifetime; a client's drop goes to the server (NetPackageItemDrop).
            Vector3 pos = player.GetDropPosition();
            foreach (ItemStack d in dropped)
                GameManager.Instance.ItemDropServer(d, pos, Vector3.zero, player.entityId);
            if (dropped.Count > 0) Manager.BroadcastPlay("itemdropped");

            string kept = locked > 0 ? $"; {locked} locked stack(s) kept, so the container stays" : "; container is empty";
            Settings.Result($"Dropped {dropped.Count} stack(s), {items} item(s) from {what} to the ground{kept}");
            if (dropped.Count > 0) Settings.Step($"  items: {sb}");
            Settings.Step(ConnectionManager.Instance.IsServer
                ? "  container and drops applied on this machine (host or single player)"
                : "  client: container update and drops sent to the server");
            return true;
        }
    }

    // ---------------- Harmony patches: bag window (entity containers) ----------------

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

    /// <summary>The button's visible="{dlb_discard_visible}" binding.</summary>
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
            bool show = Temporary.Is(e, out string why);
            Settings.Step($"Bag window opened: {Temporary.Name(e)} ({e?.GetType().Name}): {why}, " +
                          (show ? "Discard button shown" : "no Discard button"));
        }
    }

    /// <summary>Server side: a client's bag update arrived (Verbose log, temporary containers only).</summary>
    [HarmonyPatch(typeof(NetPackageBag), nameof(NetPackageBag.ProcessPackage))]
    static class ServerBagUpdate
    {
        static void Postfix(NetPackageBag __instance, World _world)
        {
            if (Settings.LogLevel < LogLevel.Verbose || _world == null) return;
            Entity e = _world.GetEntity(__instance.entityId);
            if (e?.bag == null || !Temporary.Is(e, out _)) return;
            int n = 0;
            for (int i = 0; i < e.bag.ItemGrid.Length; i++) if (!e.bag.ItemGrid[i].IsEmpty()) n++;
            Settings.Step($"Server: client update for {Temporary.Name(e)}, {n} stack(s) left" +
                          (n == 0 ? " (empty: removed when the player closes it)" : ""));
        }
    }

    // ---------------- Harmony patches: crate window (world block containers) ----------------

    /// <summary>Hook the Discard button (added to windowLooting by Config/XUi_InGame/windows.xml).</summary>
    [HarmonyPatch(typeof(XUiC_LootWindow), nameof(XUiC_LootWindow.Init))]
    static class LootWindowInit
    {
        static void Postfix(XUiC_LootWindow __instance)
        {
            XUiController btn = __instance.GetChildById("btnDiscardLootBag");
            if (btn == null)
            {
                Settings.Step($"Crate window '{__instance.WindowGroup?.Id}' has no Discard button (XUi patch missing?)");
                return;
            }
            btn.OnPress += (_s, _m) => Discard.OnPress(__instance);
            Settings.Step($"Discard button hooked in crate window '{__instance.WindowGroup?.Id}'");
        }
    }

    [HarmonyPatch(typeof(XUiC_LootWindow), nameof(XUiC_LootWindow.GetBindingValueInternal))]
    static class LootWindowBinding
    {
        static void Postfix(XUiC_LootWindow __instance, ref string _value, string _bindingName, ref bool __result)
        {
            if (_bindingName != "dlb_discard_visible") return;
            _value = Discard.ShouldShow(__instance).ToString();
            __result = true;
        }
    }

    [HarmonyPatch(typeof(XUiC_LootWindow), nameof(XUiC_LootWindow.OnOpen))]
    static class LootWindowOpen
    {
        static void Postfix(XUiC_LootWindow __instance)
        {
            TEFeatureStorage te = __instance.te;
            bool show = Temporary.Is(te, out string why);
            Settings.Step($"Crate window opened: {Temporary.Name(te)}: {why}, " + (show ? "Discard button shown" : "no Discard button"));
        }
    }
}
