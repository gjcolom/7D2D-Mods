using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace ST
{
    public sealed class ModApi : IModApi
    {
        public const string Version = "1.1.0";

        public void InitMod(Mod modInstance)
        {
            try
            {
                Settings.Load(modInstance?.Path);
                Tuner.KeepAfterClose = Settings.KeepAfterClose;
                new Harmony("com.st.sighttuner").PatchAll();
                Log.Out($"[ST] Sight Tuner v{Version} active (console: sighttuner / stune)");
            }
            catch (Exception ex)
            {
                Log.Error($"[ST] Failed to initialize: {ex}");
            }
        }
    }

    /// <summary>The tunable aim values of one gun setup.</summary>
    public sealed class Values
    {
        public Vector3 Offset;
        public int ZoomOut, ZoomIn, WeaponFov;
        public Values Clone() => (Values)MemberwiseClone();
        public override string ToString() => $"offset {Fmt.V(Offset)}, aim zoom out {ZoomOut} / in {ZoomIn}, weapon FOV {WeaponFov}";
    }

    /// <summary>Where a value comes from: the item's own Action1, a mod's item_property_overrides, or the game default.</summary>
    public sealed class Source
    {
        public string Kind;      // "item", "mod", "default"
        public string Mod;       // modifier item name when Kind == "mod"
        public bool ModWildcard; // the override is under name="*" (all items), not this item
        public override string ToString() => Kind == "mod" ? $"mod {Mod}{(ModWildcard ? " (*)" : "")}" : Kind;
    }

    /// <summary>The held gun as the tuner sees it.</summary>
    public sealed class Target
    {
        public EntityPlayerLocal Player;
        public ItemActionZoom Action;
        public ItemActionZoom.ItemActionDataZoom Data;
        public string ItemName;
        public bool Scoped;
        public string Key;
        public Values Baseline;
        public readonly Dictionary<string, Source> Sources = new Dictionary<string, Source>();
        public string OffsetProp => Scoped ? "ScopeCameraOffset" : "SightsCameraOffset";
    }

    public sealed class Entry
    {
        public Values Work;
        public Values Base;
    }

    public static class Tuner
    {
        public const string PropZoomOut = "Zoom_max_out", PropZoomIn = "Zoom_max_in", PropWeaponFov = "WeaponCameraFOV";

        /// <summary>Tuned values per gun setup (item name + the mods that supply aim values), kept for the session.</summary>
        public static readonly Dictionary<string, Entry> Tuned = new Dictionary<string, Entry>();

        /// <summary>Setups whose tuned values were dropped: their XML values are put back once, then forgotten.</summary>
        public static readonly Dictionary<string, Values> Restore = new Dictionary<string, Values>();

        public static bool KeepAfterClose = true;

        static bool patchErrorLogged;

        /// <summary>Reads the held gun: its aim action, its XML values (with mod overrides) and where each comes from.</summary>
        public static bool TryGetTarget(EntityPlayerLocal p, out Target t, out string why)
        {
            t = null;
            if (p == null) { why = "no local player"; return false; }
            ItemClass item = p.inventory?.holdingItem;
            ItemInventoryData held = p.inventory?.holdingItemData;
            if (item == null || held == null) { why = "nothing held"; return false; }
            var action = item.Actions != null && item.Actions.Length > 1 ? item.Actions[1] as ItemActionZoom : null;
            var data = held.actionData != null && held.actionData.Count > 1 ? held.actionData[1] as ItemActionZoom.ItemActionDataZoom : null;
            if (action == null || data == null) { why = $"{item.GetItemName()} has no aim (Zoom) action"; return false; }

            t = new Target { Player = p, Action = action, Data = data, ItemName = item.GetItemName(), Scoped = data.HasScope };
            ItemValue iv = held.itemValue;
            int zoomOut = ParseInt(Resolve(t, iv, PropZoomOut, data.BaseFOV.ToString(CultureInfo.InvariantCulture), true), data.BaseFOV);
            float origWeaponFov = p.vp_FPWeapon != null ? p.vp_FPWeapon.originalRenderingFieldOfView : 75f;
            t.Baseline = new Values
            {
                Offset = StringParsers.ParseVector3(Resolve(t, iv, t.OffsetProp, "0,0,0", true)),
                ZoomOut = zoomOut,
                ZoomIn = ParseInt(Resolve(t, iv, PropZoomIn, zoomOut.ToString(CultureInfo.InvariantCulture), true), zoomOut),
                // The game only takes WeaponCameraFOV from mod overrides, never from the item itself.
                WeaponFov = ParseInt(Resolve(t, iv, PropWeaponFov, origWeaponFov.ToCultureInvariantString(), false), (int)origWeaponFov),
            };
            t.Key = KeyFor(t.ItemName, iv);
            why = null;
            return true;
        }

        static int ParseInt(string s, int fallback)
        {
            try { return StringParsers.ParseSInt32(s); } catch { return fallback; }
        }

        /// <summary>Same lookup order as the game (ItemValue.GetPropertyOverride): mods, then cosmetic mods, then the item.</summary>
        static string Resolve(Target t, ItemValue iv, string prop, string fallback, bool itemCanHaveIt)
        {
            bool onItem = itemCanHaveIt && t.Action.Properties != null && t.Action.Properties.Values.ContainsKey(prop);
            string value = onItem ? t.Action.Properties.Values[prop] : fallback;
            var src = new Source { Kind = onItem ? "item" : "default" };
            if (FindOverride(iv, t.ItemName, prop, out string modValue, out string mod, out bool wildcard))
            {
                value = modValue;
                src = new Source { Kind = "mod", Mod = mod, ModWildcard = wildcard };
            }
            t.Sources[prop] = src;
            return value;
        }

        static bool FindOverride(ItemValue iv, string itemName, string prop, out string value, out string mod, out bool wildcard)
        {
            value = null; mod = null; wildcard = false;
            if (iv == null) return false;
            foreach (ItemValue m in ModsOf(iv))
            {
                if (!(m?.ItemClass is ItemClassModifier icm)) continue;
                string v = "";
                if (icm.GetPropertyOverride(prop, itemName, ref v))
                {
                    value = v;
                    mod = icm.GetItemName();
                    wildcard = !(icm.PropertyOverrides.ContainsKey(itemName) && icm.PropertyOverrides[itemName].Values.ContainsKey(prop));
                    return true;
                }
            }
            return false;
        }

        static IEnumerable<ItemValue> ModsOf(ItemValue iv)
        {
            for (int i = 0; i < iv.ModificationCount; i++) yield return iv.GetModification(i);
            for (int i = 0; i < iv.CosmeticModCount; i++) yield return iv.GetCosmeticMod(i);
        }

        /// <summary>A gun with different aim-value mods (e.g. a scope) is tuned separately.</summary>
        public static string KeyFor(string itemName, ItemValue iv)
        {
            var mods = new List<string>();
            if (iv != null)
                foreach (string prop in new[] { "SightsCameraOffset", "ScopeCameraOffset", PropZoomOut, PropZoomIn, PropWeaponFov })
                    if (FindOverride(iv, itemName, prop, out _, out string mod, out _) && !mods.Contains(mod))
                        mods.Add(mod);
            return mods.Count == 0 ? itemName : itemName + " + " + string.Join(" + ", mods);
        }

        /// <summary>Puts values into the gun's aim data, and (while aiming) into the weapon camera, as the game would.</summary>
        public static void Apply(EntityPlayerLocal p, ItemActionZoom.ItemActionDataZoom data, Values v)
        {
            if (data.HasScope) data.ScopeCameraOffset = v.Offset;
            else data.SightsCameraOffset = v.Offset;
            data.MaxZoomOut = v.ZoomOut;
            data.MaxZoomIn = v.ZoomIn;
            data.CurrentZoom = v.ZoomIn == v.ZoomOut
                ? v.ZoomOut
                : Mathf.Clamp(data.CurrentZoom, Mathf.Min(v.ZoomIn, v.ZoomOut), Mathf.Max(v.ZoomIn, v.ZoomOut));

            if (!p.AimingGun) return;
            vp_FPWeapon w = p.vp_FPWeapon;
            if (w != null)
            {
                w.AimingPositionOffset = v.Offset;
                w.RenderingFieldOfView = v.WeaponFov;
                w.Refresh();
            }
            // Scoped overlays (sniper scopes) draw their own view; the world FOV is left to the game there.
            if (data.ZoomOverlay == null && !p.bLerpCameraFlag && !data.bZoomInProgress && p.playerCamera != null
                && (int)p.playerCamera.fieldOfView != (int)data.CurrentZoom)
                p.playerCamera.fieldOfView = (int)data.CurrentZoom;
        }

        /// <summary>Called every frame for the held gun's aim action, right after the game's own update.</summary>
        public static void OnHoldingUpdate(ItemActionData actionData)
        {
            if (Tuned.Count == 0 && Restore.Count == 0) return;
            try
            {
                if (!(actionData is ItemActionZoom.ItemActionDataZoom data)) return;
                if (!(data.invData?.holdingEntity is EntityPlayerLocal p)) return;
                string key = KeyFor(data.invData.item.GetItemName(), data.invData.itemValue);
                if (Restore.TryGetValue(key, out Values orig))
                {
                    Restore.Remove(key);
                    Apply(p, data, orig);
                    Settings.Step($"{key}: XML values put back ({orig})");
                }
                if (Tuned.TryGetValue(key, out Entry e)) Apply(p, data, e.Work);
            }
            catch (Exception ex)
            {
                if (!patchErrorLogged) { patchErrorLogged = true; Log.Error($"[ST] Applying tuned values failed (logged once): {ex}"); }
            }
        }

        /// <summary>Drops tuned values; each setup gets its XML values back the next time it is held.</summary>
        public static void DropAll(string why)
        {
            if (Tuned.Count == 0) return;
            foreach (var kv in Tuned) Restore[kv.Key] = kv.Value.Base;
            Settings.Result($"Tuned values dropped ({why}): {string.Join("; ", Tuned.Keys)}");
            Tuned.Clear();
        }

        public static void Drop(string key, string why)
        {
            if (!Tuned.TryGetValue(key, out Entry e)) return;
            Restore[key] = e.Base;
            Tuned.Remove(key);
            Settings.Result($"{key}: tuned values dropped ({why}), back to XML ({e.Base})");
        }
    }

    [HarmonyPatch(typeof(ItemActionZoom), nameof(ItemActionZoom.OnHoldingUpdate))]
    static class Patch_ItemActionZoom_OnHoldingUpdate
    {
        static void Postfix(ItemActionData _actionData)
        {
            Watch.Poll(_actionData);
            Tuner.OnHoldingUpdate(_actionData);
        }
    }

    /// <summary>Console: sighttuner / stune. ("st" is the game's settime.)</summary>
    public sealed class ConsoleCmdSightTuner : ConsoleCmdAbstract
    {
        public override bool IsExecuteOnClient => true;
        public override bool AllowedInMainMenu => false;
        public override string[] getCommands() => new[] { "sighttuner", "stune" };
        public override string getDescription() => "Sight Tuner: opens or closes the live sight tuning panel for the held gun";
        public override string getHelp() =>
            "sighttuner         open or close the panel (holds the gun aimed while open)\n" +
            "sighttuner off     close the panel\n" +
            "sighttuner drop    drop all tuned values (guns go back to their XML values)\n" +
            "sighttuner watch [on|off]  log aim on/off changes (with their cause) and the held gun's animator states\n" +
            "Short form: stune";

        public override void Execute(List<string> _params, CommandSenderInfo _senderInfo)
        {
            LocalPlayerUI ui = LocalPlayerUI.GetUIForPrimaryPlayer();
            if (ui == null || ui.entityPlayer == null || ui.windowManager == null)
            {
                SdtdConsole.Instance.Output("[ST] Sight Tuner only works in game, on the local player.");
                return;
            }
            string arg = _params.Count > 0 ? _params[0].ToLowerInvariant() : "";
            GUIWindowManager wm = ui.windowManager;
            TunerWindow w = TunerWindow.For(wm);
            switch (arg)
            {
                case "":
                    if (wm.IsWindowOpen(w))
                    {
                        wm.Close(w);
                        SdtdConsole.Instance.Output("[ST] Sight Tuner panel closed.");
                    }
                    else
                    {
                        wm.Open(w, false);
                        SdtdConsole.Instance.Output("[ST] Sight Tuner panel opened. Close the console to use it.");
                    }
                    break;
                case "off":
                    wm.Close(w);
                    SdtdConsole.Instance.Output("[ST] Sight Tuner panel closed.");
                    break;
                case "watch":
                    {
                        string w2 = _params.Count > 1 ? _params[1].ToLowerInvariant() : "";
                        bool on = w2 == "on" || (w2 != "off" && !Watch.On);
                        Watch.Set(on);
                        SdtdConsole.Instance.Output($"[ST] Watch {(on ? "on" : "off")}.");
                    }
                    break;
                case "drop":
                    Tuner.DropAll("console 'drop'");
                    SdtdConsole.Instance.Output("[ST] Tuned values dropped.");
                    break;
                default:
                    SdtdConsole.Instance.Output(GetHelp());
                    break;
            }
        }
    }

    /// <summary>
    /// The panel: a GUIWindow (the game's own IMGUI window class, like the F1 console). With alwaysUsesMouseCursor the game
    /// shows the cursor and ignores player input while it is open, so the forced aim isn't released by the aim button.
    /// </summary>
    public sealed class TunerWindow : GUIWindow
    {
        public const string WindowId = "SightTunerPanel";
        const int GuiId = 0x51A7;
        static readonly string[] RowNames = { "Left / Right (X)", "Down / Up (Y)", "Back / Forward (Z)", "Aim zoom out", "Aim zoom in", "Weapon FOV" };
        static readonly string[] NegLabels = { "Left", "Down", "Back", "-", "-", "-" };
        static readonly string[] PosLabels = { "Right", "Up", "Fwd", "+", "+", "+" };

        Rect rect;
        Target target;
        string targetKey;
        string status;
        Values work;
        readonly string[] buf = new string[6];
        int offStep, fovStep;
        bool forcedAim;
        int reasserts;

        TunerWindow() : base(WindowId)
        {
            alwaysUsesMouseCursor = true;
        }

        public static TunerWindow For(GUIWindowManager wm)
        {
            if (wm.nameToWindowMap.TryGetValue(WindowId, out GUIWindow found) && found is TunerWindow existing) return existing;
            var w = new TunerWindow();
            wm.Add(w);
            return w;
        }

        EntityPlayerLocal Player => playerUI?.entityPlayer;

        public override void OnOpen()
        {
            base.OnOpen();
            rect = new Rect(Settings.PanelX, Settings.PanelY, 460f, 0f);
            target = null; targetKey = null; forcedAim = false; reasserts = 0;
            Settings.Step($"Panel opened (tuned setups this session: {Tuner.Tuned.Count}, keep after close {Tuner.KeepAfterClose})");
            RefreshTarget();
        }

        public override void OnClose()
        {
            base.OnClose();
            EntityPlayerLocal p = Player;
            if (forcedAim && p != null && p.AimingGun)
            {
                p.AimingGun = false;
                Settings.Step($"Aim released (re-asserted {reasserts} time(s) while open)");
            }
            forcedAim = false;
            if (!Tuner.KeepAfterClose) Tuner.DropAll("panel closed, keep after close off");
            Settings.Step($"Panel closed (tuned setups kept: {Tuner.Tuned.Count})");
            isInputActive = false;
        }

        public override void Update()
        {
            base.Update();
            EntityPlayerLocal p = Player;
            if (p == null || p.IsDead()) { windowManager?.Close(this); return; }

            if (!isInputActive && playerUI.playerInput != null && playerUI.playerInput.PermanentActions.Cancel.WasPressed)
            {
                Settings.Step("Esc pressed: closing panel");
                windowManager.Close(this);
                return;
            }

            RefreshTarget();

            // Hold the aim while the panel is open.
            if (target != null && !p.AimingGun && p.IsAimingGunPossible())
            {
                p.AimingGun = true;
                if (!forcedAim) Settings.Step($"Aim forced on for {target.ItemName}");
                else reasserts++;
                forcedAim = true;
            }
        }

        void RefreshTarget()
        {
            EntityPlayerLocal p = Player;
            if (!Tuner.TryGetTarget(p, out Target t, out string why))
            {
                if (target != null || status != why) Settings.Step($"No tunable gun: {why}");
                target = null; targetKey = null; status = why;
                return;
            }
            if (t.Key == targetKey) { target.Player = p; target.Data = t.Data; return; }

            target = t; targetKey = t.Key; status = null;
            work = Tuner.Tuned.TryGetValue(t.Key, out Entry e) ? e.Work : t.Baseline.Clone();
            FillBuffers();
            Settings.Step($"Held gun: {t.Key}; {(t.Scoped ? "scope fitted (ScopeCameraOffset)" : "iron sights (SightsCameraOffset)")}; " +
                          $"XML: {t.Baseline}; {(e != null ? "tuned: " + e.Work : "not tuned yet")}; " +
                          $"sources: {string.Join(", ", t.Sources.Select(kv => kv.Key + "=" + kv.Value))}");
        }

        void FillBuffers()
        {
            for (int i = 0; i < 6; i++) buf[i] = Get(i);
        }

        string Get(int row)
        {
            switch (row)
            {
                case 0: return Fmt.F(work.Offset.x);
                case 1: return Fmt.F(work.Offset.y);
                case 2: return Fmt.F(work.Offset.z);
                case 3: return work.ZoomOut.ToString(CultureInfo.InvariantCulture);
                case 4: return work.ZoomIn.ToString(CultureInfo.InvariantCulture);
                default: return work.WeaponFov.ToString(CultureInfo.InvariantCulture);
            }
        }

        void Set(int row, float value, string how)
        {
            if (target == null) return;
            string before = Get(row);
            switch (row)
            {
                case 0: work.Offset.x = value; break;
                case 1: work.Offset.y = value; break;
                case 2: work.Offset.z = value; break;
                case 3: work.ZoomOut = Mathf.Clamp(Mathf.RoundToInt(value), 1, 179); break;
                case 4: work.ZoomIn = Mathf.Clamp(Mathf.RoundToInt(value), 1, 179); break;
                default: work.WeaponFov = Mathf.Clamp(Mathf.RoundToInt(value), 1, 179); break;
            }
            if (!Tuner.Tuned.ContainsKey(target.Key))
                Tuner.Tuned[target.Key] = new Entry { Work = work, Base = target.Baseline.Clone() };
            Tuner.Restore.Remove(target.Key);
            FillBuffers();
            Settings.Result($"{target.Key}: {RowNames[row]} {before} -> {Get(row)} ({how}); now {work}");
        }

        void Nudge(int row, int dir)
        {
            if (row < 3)
            {
                float step = Settings.OffsetSteps[Mathf.Clamp(offStep, 0, Settings.OffsetSteps.Length - 1)];
                float cur = row == 0 ? work.Offset.x : row == 1 ? work.Offset.y : work.Offset.z;
                // Round to the step's precision so repeated nudges don't collect float noise.
                Set(row, (float)Math.Round(cur + dir * step, 5), $"{(dir < 0 ? NegLabels[row] : PosLabels[row])} {Fmt.F(step)}");
            }
            else
            {
                int step = Settings.FovSteps[Mathf.Clamp(fovStep, 0, Settings.FovSteps.Length - 1)];
                int cur = row == 3 ? work.ZoomOut : row == 4 ? work.ZoomIn : work.WeaponFov;
                Set(row, cur + dir * step, $"{(dir < 0 ? "-" : "+")}{step}");
            }
        }

        void Typed(int row)
        {
            if (float.TryParse(buf[row].Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float v))
                Set(row, v, "typed");
            else
            {
                Settings.Step($"Typed value '{buf[row]}' for {RowNames[row]} is not a number; ignored");
                buf[row] = Get(row);
            }
        }

        void ResetTarget()
        {
            if (target == null) return;
            if (Tuner.Tuned.ContainsKey(target.Key)) Tuner.Drop(target.Key, "Reset");
            else Settings.Step($"{target.Key}: Reset, nothing was tuned");
            work = target.Baseline.Clone();
            FillBuffers();
        }

        public override void OnGUI()
        {
            base.OnGUI();
            float s = Mathf.Max(0.5f, Settings.PanelScale * Screen.height / 1080f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));
            rect = GUILayout.Window(GuiId, rect, Draw, "Sight Tuner", GUILayout.Width(460f));
            isInputActive = GUIUtility.keyboardControl != 0;
        }

        void Draw(int id)
        {
            Event ev = Event.current;
            if (ev.type == EventType.KeyDown && (ev.keyCode == KeyCode.Return || ev.keyCode == KeyCode.KeypadEnter))
            {
                string focused = GUI.GetNameOfFocusedControl();
                if (focused != null && focused.StartsWith("st_row") && int.TryParse(focused.Substring(6), out int row) && target != null)
                {
                    Typed(row);
                    GUI.FocusControl(null);
                    GUIUtility.keyboardControl = 0;
                    ev.Use();
                }
            }

            if (target == null)
            {
                GUILayout.Label("No tunable gun: " + (status ?? "hold a gun with an aim action") + ".");
            }
            else
            {
                GUILayout.Label(target.Key);
                GUILayout.Label(target.Scoped ? "Scope fitted: tuning ScopeCameraOffset" : "Iron sights: tuning SightsCameraOffset");
                bool tuned = Tuner.Tuned.ContainsKey(target.Key);
                GUILayout.Label(tuned ? "Tuned (differs from XML)" : "XML values");

                GUILayout.BeginHorizontal();
                GUILayout.Label("Offset step", GUILayout.Width(110f));
                offStep = GUILayout.Toolbar(offStep, Settings.OffsetSteps.Select(Fmt.F).ToArray());
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                GUILayout.Label("FOV step", GUILayout.Width(110f));
                fovStep = GUILayout.Toolbar(fovStep, Settings.FovSteps.Select(x => x.ToString(CultureInfo.InvariantCulture)).ToArray());
                GUILayout.EndHorizontal();

                for (int row = 0; row < 6; row++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(RowNames[row], GUILayout.Width(130f));
                    if (GUILayout.Button(NegLabels[row], GUILayout.Width(60f))) Nudge(row, -1);
                    GUI.SetNextControlName("st_row" + row);
                    buf[row] = GUILayout.TextField(buf[row] ?? "", GUILayout.Width(90f));
                    if (GUILayout.Button(PosLabels[row], GUILayout.Width(60f))) Nudge(row, +1);
                    GUILayout.EndHorizontal();
                }
            }

            bool keep = GUILayout.Toggle(Tuner.KeepAfterClose, " Keep tuned values after closing (this session)");
            if (keep != Tuner.KeepAfterClose)
            {
                Tuner.KeepAfterClose = keep;
                Settings.Step($"Keep after close switched {(keep ? "on" : "off")}");
            }

            GUILayout.BeginHorizontal();
            GUI.enabled = target != null;
            if (GUILayout.Button("Reset")) ResetTarget();
            if (GUILayout.Button("Log XML")) XmlLines.Log(target, work);
            GUI.enabled = true;
            if (GUILayout.Button("Close")) windowManager.Close(this);
            GUILayout.EndHorizontal();
            GUILayout.Label("Aim is held while this is open. Type a value and press Enter. Esc closes.");
            GUI.DragWindow();
        }
    }

    /// <summary>Writes the XML lines that make tuned values permanent, for a patch mod.</summary>
    static class XmlLines
    {
        public static void Log(Target t, Values v)
        {
            if (t == null) return;
            var lines = new List<string>();
            Values b = t.Baseline;
            if (v.Offset != b.Offset) lines.AddRange(For(t, t.OffsetProp, Fmt.V(v.Offset)));
            if (v.ZoomOut != b.ZoomOut) lines.AddRange(For(t, Tuner.PropZoomOut, v.ZoomOut.ToString(CultureInfo.InvariantCulture)));
            if (v.ZoomIn != b.ZoomIn) lines.AddRange(For(t, Tuner.PropZoomIn, v.ZoomIn.ToString(CultureInfo.InvariantCulture)));
            if (v.WeaponFov != b.WeaponFov) lines.AddRange(For(t, Tuner.PropWeaponFov, v.WeaponFov.ToString(CultureInfo.InvariantCulture)));

            // Always Normal level or above: this is the point of the tool.
            global::Log.Out($"[ST] ===== XML for {t.Key} (XML values: {b}; tuned: {v}) =====");
            if (lines.Count == 0) global::Log.Out("[ST] (no changes from the XML values)");
            foreach (string l in lines) global::Log.Out("[ST] " + l);
            global::Log.Out("[ST] ===== end =====");
        }

        static IEnumerable<string> For(Target t, string prop, string value)
        {
            Source src = t.Sources.TryGetValue(prop, out Source s) ? s : new Source { Kind = "default" };
            string item = t.ItemName;
            if (src.Kind == "mod" && !src.ModWildcard)
            {
                yield return $"<!-- {prop}: from mod {src.Mod}'s override for this item -->";
                yield return $"<set xpath=\"/item_modifiers/item_modifier[@name='{src.Mod}']/item_property_overrides[@name='{item}']/property[@name='{prop}']/@value\">{value}</set>";
            }
            else if (src.Kind == "mod")
            {
                yield return $"<!-- {prop}: from mod {src.Mod}'s override for all items (*); add one for this item -->";
                yield return $"<append xpath=\"/item_modifiers/item_modifier[@name='{src.Mod}']\"><item_property_overrides name=\"{item}\"><property name=\"{prop}\" value=\"{value}\"/></item_property_overrides></append>";
            }
            else if (prop == Tuner.PropWeaponFov)
            {
                yield return $"<!-- {prop} = {value}: the game only reads this from a mod's item_property_overrides (an attachment), never from the item itself; no item line possible -->";
            }
            else if (src.Kind == "item")
            {
                yield return $"<!-- {prop}: on the item's Action1 -->";
                yield return $"<set xpath=\"/items/item[@name='{item}']/property[@class='Action1']/property[@name='{prop}']/@value\">{value}</set>";
            }
            else
            {
                yield return $"<!-- {prop}: not set on the item (game default); add it to Action1 -->";
                yield return $"<append xpath=\"/items/item[@name='{item}']/property[@class='Action1']\"><property name=\"{prop}\" value=\"{value}\"/></append>";
            }
        }
    }
}
