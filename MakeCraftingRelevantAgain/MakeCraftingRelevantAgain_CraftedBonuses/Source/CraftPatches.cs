using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace MCRA
{
    static class IL
    {
        // new ItemValue(int type, int minQuality, int maxQuality, bool, string[], float)
        public static readonly ConstructorInfo QualityCtor = typeof(ItemValue).GetConstructors()
            .First(c => { var p = c.GetParameters(); return p.Length >= 3 && p[0].ParameterType == typeof(int) && p[1].ParameterType == typeof(int) && p[2].ParameterType == typeof(int); });

        public static bool IsQualityCtor(CodeInstruction ci) => ci.opcode == OpCodes.Newobj && Equals(ci.operand, QualityCtor);
    }

    /// <summary>
    /// Backpack crafting and crafting at a workstation while its window is open (runs on the crafting player's game).
    /// XUiC_RecipeStack.outputStack: right after
    ///     outputItemValue = new ItemValue(recipe.itemValueType, outputQuality, outputQuality);
    /// (only reached for new items, not repairs) we roll the attributes.
    /// </summary>
    [HarmonyPatch(typeof(XUiC_RecipeStack), "outputStack")]
    static class Patch_RecipeStack_outputStack
    {
        static readonly FieldInfo fOutput = AccessTools.Field(typeof(XUiC_RecipeStack), "outputItemValue");

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            bool done = false;
            for (int i = 0; i < code.Count - 1 && !done; i++)
            {
                if (IL.IsQualityCtor(code[i]) && code[i + 1].opcode == OpCodes.Stfld && Equals(code[i + 1].operand, fOutput))
                {
                    code.InsertRange(i + 2, new[]
                    {
                        new CodeInstruction(OpCodes.Ldarg_0),
                        new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_RecipeStack_outputStack), nameof(Hook))),
                    });
                    done = true;
                }
            }
            if (!done) Log.Error("[MCRA] outputStack: injection point not found, backpack crafting will not roll bonuses");
            return code;
        }

        static void Hook(XUiC_RecipeStack stack)
        {
            EntityPlayerLocal local = stack.xui?.playerUI?.entityPlayer;
            EntityAlive crafter = local;
            if (stack.startingEntityId > 0 && (local == null || stack.startingEntityId != local.entityId))
                crafter = GameManager.Instance.World?.GetEntity(stack.startingEntityId) as EntityAlive ?? local;
            CraftRoller.Apply(stack.outputItemValue, stack.recipe, crafter, "craft");
        }
    }

    /// <summary>
    /// Workstation finishing its queue while nobody has it open (runs on the server / host).
    /// TileEntityWorkstation.HandleRecipeQueue: right after
    ///     itemValue = new ItemValue(recipe.itemValueType, quality, quality);
    /// </summary>
    [HarmonyPatch(typeof(TileEntityWorkstation), "HandleRecipeQueue")]
    static class Patch_Workstation_HandleRecipeQueue
    {
        static readonly FieldInfo fQuality = AccessTools.Field(typeof(RecipeQueueItem), "Quality");

        static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var code = instructions.ToList();
            bool done = false;
            for (int i = 0; i < code.Count - 1 && !done; i++)
            {
                if (!IL.IsQualityCtor(code[i]) || !code[i + 1].IsStloc()) continue;

                // The RecipeQueueItem local is the one loaded right before "ldfld RecipeQueueItem::Quality".
                CodeInstruction loadQueueItem = null;
                for (int j = i - 1; j > 0 && j > i - 12; j--)
                    if (code[j].opcode == OpCodes.Ldfld && Equals(code[j].operand, fQuality) && code[j - 1].IsLdloc())
                    { loadQueueItem = code[j - 1]; break; }
                if (loadQueueItem == null) break;

                code.InsertRange(i + 2, new[]
                {
                    LdlocFromStloc(code[i + 1]),
                    new CodeInstruction(loadQueueItem.opcode, loadQueueItem.operand),
                    new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Patch_Workstation_HandleRecipeQueue), nameof(Hook))),
                });
                done = true;
            }
            if (!done) Log.Error("[MCRA] HandleRecipeQueue: injection point not found, closed-workstation crafting will not roll bonuses");
            return code;
        }

        static CodeInstruction LdlocFromStloc(CodeInstruction st)
        {
            if (st.opcode == OpCodes.Stloc_0) return new CodeInstruction(OpCodes.Ldloc_0);
            if (st.opcode == OpCodes.Stloc_1) return new CodeInstruction(OpCodes.Ldloc_1);
            if (st.opcode == OpCodes.Stloc_2) return new CodeInstruction(OpCodes.Ldloc_2);
            if (st.opcode == OpCodes.Stloc_3) return new CodeInstruction(OpCodes.Ldloc_3);
            return new CodeInstruction(st.opcode == OpCodes.Stloc_S ? OpCodes.Ldloc_S : OpCodes.Ldloc, st.operand);
        }

        static void Hook(ItemValue iv, RecipeQueueItem item)
        {
            if (item?.Recipe == null) return;
            EntityAlive crafter = GameManager.Instance.World?.GetEntity(item.StartingEntityId) as EntityAlive;
            CraftRoller.Apply(iv, item.Recipe, crafter, "workstation");
        }
    }
}
