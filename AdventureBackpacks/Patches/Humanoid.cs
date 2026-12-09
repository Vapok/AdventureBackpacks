using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using System.Threading;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine.SceneManagement;
using Vapok.Common.Managers;

namespace AdventureBackpacks.Patches;

public class HumanoidPatches
{
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UpdateEquipmentStatusEffects))]
    static class HumanoidUpdateEquipmentStatusEffectsPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool patchedSuccess = false;
            
            List<CodeInstruction> instrs = instructions.ToList();

            int counter = 0;

            CodeInstruction LogMessage(CodeInstruction instruction)
            {
                AdventureBackpacks.Log.Debug($"IL_{counter}: Opcode: {instruction.opcode} Operand: {instruction.operand}");
                return instruction;
            }

            CodeInstruction ldlocInstruction = new(OpCodes.Ldloc_0); 

            for (int i = 0; i < instrs.Count; ++i)
            {

                yield return LogMessage(instrs[i]);
                counter++;

                if (i > 0 && (instrs[i].opcode == OpCodes.Stloc_0 || instrs[i].opcode == OpCodes.Stloc_S || instrs[i].opcode == OpCodes.Stloc) && instrs[i - 1].opcode == OpCodes.Newobj)
                {
                    if (instrs[i].labels.Count > 0)
                        instrs[i].MoveLabelsTo(ldlocInstruction);
          
                    yield return LogMessage(ldlocInstruction);
                    counter++;

                    yield return LogMessage(new CodeInstruction(OpCodes.Ldarg_0));
                    counter++;
          
                    yield return LogMessage(new CodeInstruction(OpCodes.Call, AccessTools.DeclaredMethod(typeof(EquipmentEffectCache), nameof(EquipmentEffectCache.AddActiveBackpackEffects))));
                    counter++;

                    yield return LogMessage(new CodeInstruction(OpCodes.Stloc_0));
                    counter++;
                    
                    patchedSuccess = true;
                }
            }

            if (!patchedSuccess)
            {
                AdventureBackpacks.Log.Error($"{nameof(Humanoid.UpdateEquipmentStatusEffects)} Transpiler Failed To Patch");
                Thread.Sleep(5000);
            }
        }

        [HarmonyPostfix]
        private static void Postfix(Humanoid __instance)
        {
            if (__instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
                return;

            if (__instance is not Player player)
                return;

            SEMan seMan = player.GetSEMan();
            if (seMan == null)
                return;

            if (player.IsBackpackEquipped())
            {
                EquipmentEffectCache.AddActiveBackpackEffects(__instance.m_equipmentStatusEffects, __instance);

                if (EquipmentEffectCache.ActiveEffects != null)
                {
                    HashSet<StatusEffect> registered = EffectsFactory.GetRegisteredEffects();
                    if (registered != null)
                    {
                        foreach (StatusEffect statusEffect in registered)
                        {
                            if (statusEffect == null)
                                continue;

                            if (statusEffect.name.StartsWith("SE_vapok_ab_") && !EquipmentEffectCache.ActiveEffects.Contains(statusEffect) && seMan.HaveStatusEffect(statusEffect.NameHash()))
                            {
                                seMan.RemoveStatusEffect(statusEffect.NameHash());
                                __instance.m_equipmentStatusEffects.Remove(statusEffect);
                            }
                        }
                    }

                    foreach (StatusEffect statusEffect in EquipmentEffectCache.ActiveEffects)
                    {
                        if (statusEffect == null)
                            continue;

                        if (!__instance.m_equipmentStatusEffects.Contains(statusEffect))
                            __instance.m_equipmentStatusEffects.Add(statusEffect);

                        if (!seMan.HaveStatusEffect(statusEffect.NameHash()))
                            seMan.AddStatusEffect(statusEffect, false, 0, 0f, -1);
                    }
                }
            }
            else
            {
                if (EquipmentEffectCache.ActiveEffects != null && EquipmentEffectCache.ActiveEffects.Count > 0)
                    EquipmentEffectCache.ActiveEffects.Clear();

                HashSet<StatusEffect> registered = EffectsFactory.GetRegisteredEffects();
                if (registered != null)
                {
                    foreach (StatusEffect statusEffect in registered)
                    {
                        if (statusEffect == null)
                            continue;

                        if (statusEffect.name.StartsWith("SE_vapok_ab_") && seMan.HaveStatusEffect(statusEffect.NameHash()))
                        {
                            seMan.RemoveStatusEffect(statusEffect.NameHash());
                            __instance.m_equipmentStatusEffects.Remove(statusEffect);
                        }
                    }
                }
            }
        }
    }
    
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UnequipItem))]
    static class HumanoidUnequipItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Prefix(ItemDrop.ItemData __0)
        {
            try
            {
                if (__0 == null || Player.m_localPlayer == null)
                    return;

                Scene scene = SceneManager.GetActiveScene();
                if (scene.name == null || string.Equals(scene.name, "start"))
                    return;

                Player player = Player.m_localPlayer;
                ItemDrop.ItemData item = __0;

                if (item.IsBackpack() && player.m_shoulderItem == item)
                {
                    BackpackComponent backpackInventory = player.GetEquippedBackpack();
                    if (backpackInventory == null) return;

                    backpackInventory.Save();
                    InventoryPatches.ClearPendingBackpackChanges();

                    InventoryGui inventoryGui = InventoryGui.instance;

                    if (inventoryGui != null && inventoryGui.IsContainerOpen())
                    {
                        if (ContainerTabs.HasActiveExternalContainer)
                        {
                            if (ContainerTabs.IsViewingBackpack)
                            {
                                ContainerTabs.SwitchToChest(inventoryGui, player);
                            }
                            ContainerTabs.Reset(inventoryGui);
                        }
                        else if (inventoryGui.m_currentContainer != null && inventoryGui.m_currentContainer.IsBackpackProxy())
                        {
                            inventoryGui.CloseContainer();
                            InventoryGuiPatches.BackpackIsOpen = false;
                        }
                    }
                    
                    player.DestroyBackpackContainerProxy();
                    InventoryGuiPatches.BackpackEquipped = false;
                }
            }
            catch (System.Exception ex)
            {
                AdventureBackpacks.Log?.Warning($"Error during Humanoid.UnequipItem: {ex.Message}");
            }
        }

        static void Postfix(Humanoid __instance, ItemDrop.ItemData __0)
        {
            try
            {
                if (__0 == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
                    return;

                if (!__0.IsBackpack())
                    return;

                Player player = Player.m_localPlayer;
                if (player.m_shoulderItem == null)
                {
                    Inventory inventory = player.GetInventory();
                    List<ItemDrop.ItemData> equippedItems = inventory?.GetEquippedItems();
                    if (equippedItems != null)
                    {
                        for (int i = 0; i < equippedItems.Count; i++)
                        {
                            ItemDrop.ItemData item = equippedItems[i];
                            if (item != null && item.m_equipped && item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder && !item.IsBackpack())
                            {
                                player.m_shoulderItem = item;
                                player.SetupEquipment();
                                break;
                            }
                        }
                    }
                }
            }
            catch (System.Exception ex)
            {
                AdventureBackpacks.Log?.Warning($"Error during Humanoid.UnequipItem Postfix: {ex.Message}");
            }
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
    static class HumanoidEquipItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();


        static void Postfix(Humanoid __instance, ItemDrop.ItemData __0, bool __result)
        {
            try
            {
                AdventureBackpacks.Log.Debug($"##########   EquipItem Start");
                if (__0 is null || !__result || __instance == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer)
                    return;
                
                var scene = SceneManager.GetActiveScene();
                if (scene.name == null || string.Equals(scene.name, "start"))
                    return;
                
                var player = Player.m_localPlayer;
                var item = __0;

                if (item.IsBackpack() && item.TryGetBackpackItem(out var backpack))
                {
                    InventoryGuiPatches.BackpackEquipped = true;
                    
                    var backpackItem = item.Data().GetOrCreate<BackpackComponent>();
                    
                    if (!backpackItem.IsEmptyingBackpack)
                    {
                        var size = backpack.GetInventorySize(backpackItem.Item.m_quality);
                        if (backpackItem.InventoryNeedsValidating(size))
                        {
                            Backpacks.ValidateBackpackInventorySizing(player, backpackItem.Item);
                        }
                        else
                        {
                            var backpackContainer = player.GetBackpackContainerProxy(false);
                            if (backpackContainer != null)
                                backpackItem.UpdateContainerSizing(ref backpackContainer);
                        }
                    }
                }
                AdventureBackpacks.Log.Debug($"##########   EquipItem End");
            }
            catch (System.Exception ex)
            {
                AdventureBackpacks.Log?.Warning($"Error during Humanoid.EquipItem: {ex.Message}");
            }
        }
    }
}

