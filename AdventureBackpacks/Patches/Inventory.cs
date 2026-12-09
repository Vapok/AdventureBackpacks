using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using HarmonyLib;
using UnityEngine;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;
namespace AdventureBackpacks.Patches;


public static class InventoryPatches
{
    private static bool _movingItemBetweenContainers;
    private static bool _droppingOutside;
    private static BackpackComponent _pendingSaveBackpack;
    private static Inventory _pendingSaveInventory;
    private static bool _pendingPropagateInventoryChanged;
    private static Inventory _pendingPropagateInventory;

    private static bool IsDebugLoggingEnabled()
    {
        return ConfigSyncBase.LoggingEnabled != null && ConfigSyncBase.LogLevel != null &&
               ConfigSyncBase.LoggingEnabled.Value && ConfigSyncBase.LogLevel.Value <= LogLevels.Debug;
    }

    internal static void QueuePendingBackpackSync(BackpackComponent backpack, Inventory inventory, bool needsSave, bool needsPropagate)
    {
        if (needsSave)
        {
            if (_pendingSaveBackpack != null && _pendingSaveBackpack != backpack && _pendingSaveInventory != null && !_pendingSaveBackpack.IsLoadingInventory)
            {
                _pendingSaveBackpack.Save(_pendingSaveInventory);
            }
            _pendingSaveBackpack = backpack;
            _pendingSaveInventory = inventory;
        }

        if (needsPropagate)
        {
            _pendingPropagateInventoryChanged = true;
            _pendingPropagateInventory = inventory;
        }
    }

    internal static void FlushPendingBackpackChanges()
    {
        if (_pendingSaveBackpack == null && !_pendingPropagateInventoryChanged)
            return;

        BackpackComponent saveBackpack = _pendingSaveBackpack;
        Inventory saveInventory = _pendingSaveInventory;
        bool shouldPropagate = _pendingPropagateInventoryChanged;
        Inventory propagateInventory = _pendingPropagateInventory;

        _pendingSaveBackpack = null;
        _pendingSaveInventory = null;
        _pendingPropagateInventoryChanged = false;
        _pendingPropagateInventory = null;

        if (saveBackpack != null && saveInventory != null && !saveBackpack.IsLoadingInventory)
        {
            saveBackpack.Save(saveInventory);
        }

        if (shouldPropagate && Player.m_localPlayer != null && propagateInventory != null)
        {
            InventoryChangedPatch.PropagateOnInventoryChanged(Player.m_localPlayer, propagateInventory);
        }
    }

    internal static void ClearPendingBackpackChanges()
    {
        _pendingSaveBackpack = null;
        _pendingSaveInventory = null;
        _pendingPropagateInventoryChanged = false;
        _pendingPropagateInventory = null;
    }

    internal static void ClearPendingSaveIfMatching(BackpackComponent backpack)
    {
        if (backpack != null && _pendingSaveBackpack == backpack)
        {
            _pendingSaveBackpack = null;
            _pendingSaveInventory = null;
        }
    }

    private static readonly Queue<KeyValuePair<ItemDrop.ItemData,DateTime>> ItemsAddedQueue = new();

    private static bool IsItemFromQueue(this ItemDrop.ItemData item)
    {
        if (ItemsAddedQueue.Any(x => x.Key.Equals(item)))
        {
            AdventureBackpacks.Log.Debug($"Item {item.m_shared.m_name} Found!");
            return true;
        }
        AdventureBackpacks.Log.Debug($"Item Not Found!");
        return false;
    }

    public static void ProcessItemsAddedQueue()
    {
        while (ItemsAddedQueue.Any() && DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds > 0.5)
        {
            AdventureBackpacks.Log.Debug($"Process Cache Removing {ItemsAddedQueue.Peek().Key.m_shared.m_name} for Date {ItemsAddedQueue.Peek().Value} with a difference of {DateTime.Now.Subtract(ItemsAddedQueue.Peek().Value).TotalSeconds} total seconds.");
            ItemsAddedQueue.Dequeue();
        }
    }    

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.Changed))]
    static class InventoryChangedCallbackGuardPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        private static bool _hasLoggedOnChangedError;

        [HarmonyPriority(Priority.First)]
        private static void Prefix(Inventory __instance, out Action __state)
        {
            __state = null;
            if (__instance == null || __instance.m_temoraryInventory || __instance.m_onChanged == null || !__instance.IsBackPackInventory())
                return;

            __state = __instance.m_onChanged;
            __instance.m_onChanged = null;
        }

        [HarmonyPriority(Priority.Last)]
        private static Exception Finalizer(Inventory __instance, Action __state, Exception __exception)
        {
            if (__state == null || __instance == null)
                return __exception;

            Action addedDuringChanged = __instance.m_onChanged;
            __instance.m_onChanged = (Action)Delegate.Combine(__state, addedDuringChanged);

            if (__exception != null)
                return __exception;

            Delegate[] invocationList = __state.GetInvocationList();
            for (int i = 0; i < invocationList.Length; i++)
            {
                Action callback = invocationList[i] as Action;
                if (callback == null)
                    continue;

                UnityEngine.Object unityTarget = callback.Target as UnityEngine.Object;
                if (callback.Target is UnityEngine.Object && unityTarget == null)
                {
                    __instance.m_onChanged = (Action)Delegate.Remove(__instance.m_onChanged, callback);
                    LogPrunedSubscriber(callback, null);
                    continue;
                }

                try
                {
                    callback();
                }
                catch (Exception ex)
                {
                    __instance.m_onChanged = (Action)Delegate.Remove(__instance.m_onChanged, callback);
                    LogPrunedSubscriber(callback, ex);
                }
            }

            return null;
        }

        private static void LogPrunedSubscriber(Action callback, Exception ex)
        {
            if (_hasLoggedOnChangedError || AdventureBackpacks.Log == null)
                return;

            _hasLoggedOnChangedError = true;
            string declaringType = callback.Method != null && callback.Method.DeclaringType != null
                ? callback.Method.DeclaringType.FullName
                : "UnknownType";
            string methodName = callback.Method != null ? callback.Method.Name : "UnknownMethod";

            if (ex != null)
            {
                AdventureBackpacks.Log.Warning($"Removed faulty external Inventory.m_onChanged subscriber ({declaringType}.{methodName}) from backpack inventory after exception: {ex.Message}");
            }
            else
            {
                AdventureBackpacks.Log.Warning($"Removed destroyed Unity Inventory.m_onChanged subscriber ({declaringType}.{methodName}) from backpack inventory.");
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.Changed))]
    static class InventoryChangedPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        private static bool _propagatingInventoryChanged;
        private static bool _hasLoggedPropagateError;

        internal static void RegisterBackpackItems(Player player, Inventory backpackInventory)
        {
            if (player == null || player.m_isLoading || backpackInventory == null)
                return;

            List<ItemDrop.ItemData> allItems = backpackInventory.GetAllItems();
            if (allItems == null)
                return;

            PlayerProfile playerProfile = Game.instance != null ? Game.instance.GetPlayerProfile() : null;
            bool canRegisterKnown = MessageHud.instance != null && player.m_knownMaterial != null;
            bool canShowTutorial = Tutorial.instance != null && player.m_shownTutorials != null;
            for (int i = 0; i < allItems.Count; i++)
            {
                ItemDrop.ItemData item = allItems[i];
                if (item == null || item.m_shared == null)
                    continue;

                if (canRegisterKnown)
                    player.AddKnownItem(item);

                if (playerProfile != null)
                {
                    bool isPickedUpTrophy = item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trophy && item.m_pickedUp;
                    if (!item.m_pickedUp)
                    {
                        item.m_pickedUp = true;
                        playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
                        playerProfile.IncrementStatItemPickup(item.m_shared.m_name, item.m_stack, item.m_cheated);
                    }
                    else if (isPickedUpTrophy && playerProfile.m_playerStats != null)
                    {
                        int difficultyIndex = Achievements.GetCurrentAchievementDifficultyIndex();
                        bool missingInBase = playerProfile.m_playerStats.Length > 1 && playerProfile.m_playerStats[1]?.m_itemPickupStats != null && !playerProfile.m_playerStats[1].m_itemPickupStats.ContainsKey(item.m_shared.m_name);
                        bool missingInDifficulty = difficultyIndex >= 0 && difficultyIndex < playerProfile.m_playerStats.Length && playerProfile.m_playerStats[difficultyIndex]?.m_itemPickupStats != null && !playerProfile.m_playerStats[difficultyIndex].m_itemPickupStats.ContainsKey(item.m_shared.m_name);
                        if (missingInBase || missingInDifficulty)
                        {
                            playerProfile.IncrementStat(PlayerStatType.ItemsPickedUp);
                            playerProfile.IncrementStatItemPickup(item.m_shared.m_name, item.m_stack, item.m_cheated);
                        }
                    }
                }

                if (!canShowTutorial)
                    continue;

                string itemName = item.m_shared.m_name;
                if (itemName == "$item_hammer")
                    player.ShowTutorial("hammer");
                else if (itemName == "$item_hoe")
                    player.ShowTutorial("hoe");
                else if (itemName == "$item_bellfragment")
                    player.ShowTutorial("bellfragment");
                else if (itemName == "$item_pickaxe_antler")
                    player.ShowTutorial("pickaxe");
                else if (itemName != null && itemName.CustomStartsWith("$item_shield"))
                    player.ShowTutorial("shield");
                else if (itemName != null && itemName.CustomStartsWith("$item_mold"))
                    player.ShowTutorial("mold");
                else if (itemName == "$item_frozenking_drop")
                    player.ShowTutorial("sacrificialblood");

                if (itemName == "$item_trophy_eikthyr")
                    player.ShowTutorial("boss_trophy");

                if (itemName == "$item_wishbone")
                    player.ShowTutorial("wishbone");
                else if (itemName == "$item_copperore" || itemName == "$item_tinore")
                    player.ShowTutorial("ore");
                else if (item.m_shared.m_food > 0f || item.m_shared.m_foodStamina > 0f)
                    player.ShowTutorial("food");
                else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket)
                    player.ShowTutorial("trinket");
            }
        }

        internal static void PropagateOnInventoryChanged(Player player, Inventory backpackInventory)
        {
            if (player == null || player.m_isLoading || backpackInventory == null || _propagatingInventoryChanged)
                return;

            if (player.m_inventory == null || player.m_nview == null || !player.m_nview.IsValid()
                || player.m_knownMaterial == null || player.m_shownTutorials == null
                || MessageHud.instance == null || ObjectDB.instance == null || Game.instance == null
                || Game.instance.GetPlayerProfile() == null || ZoneSystem.instance == null || Tutorial.instance == null)
                return;

            _propagatingInventoryChanged = true;
            try
            {
                RegisterBackpackItems(player, backpackInventory);
                player.OnInventoryChanged();
            }
            catch (Exception ex)
            {
                if (!_hasLoggedPropagateError && AdventureBackpacks.Log != null)
                {
                    _hasLoggedPropagateError = true;
                    AdventureBackpacks.Log.Error($"Exception in PropagateOnInventoryChanged: {ex}");
                }
            }
            finally
            {
                _propagatingInventoryChanged = false;
            }
        }

        static void Postfix(Inventory __instance)
        {
            if (__instance == null || Player.m_localPlayer == null)
                return;

            Player player = Player.m_localPlayer;
            if (__instance.IsBackPackInventory())
            {
                if (IsDebugLoggingEnabled())
                    AdventureBackpacks.Log.Debug($"#### Patch Inventory Changed: {__instance.m_name} (HashCode: {__instance.GetHashCode()}, Slots: {__instance.m_inventory.Count})");

                BackpackComponent backpack = player.GetEquippedBackpack();
                if (backpack != null)
                {
                    Inventory bpInventory = backpack.GetInventory();
                    if (IsDebugLoggingEnabled())
                    {
                        AdventureBackpacks.Log.Debug($"########################################");
                        AdventureBackpacks.Log.Debug($"####       Inventory.Changed       #####");
                        AdventureBackpacks.Log.Debug($"Changed Inventory: {__instance.m_name} (HashCode: {__instance.GetHashCode()})");
                        AdventureBackpacks.Log.Debug($"Backpack Item: {backpack.Item?.m_shared?.m_name}");
                        AdventureBackpacks.Log.Debug($"Backpack Inventory: {bpInventory?.m_name} (HashCode: {bpInventory?.GetHashCode()})");
                        AdventureBackpacks.Log.Debug($"########################################");
                    }

                    if (bpInventory == __instance)
                    {
                        if (IsDebugLoggingEnabled())
                            AdventureBackpacks.Log.Debug($"#### Before Save BackpackComponent Inventory Count: {bpInventory.m_inventory.Count}");
                        if (backpack.IsLoadingInventory)
                        {
                            if (IsDebugLoggingEnabled())
                                AdventureBackpacks.Log.Debug($"Bypassing Save - Inventory Is Loading ----->");
                        }
                        else
                        {
                            backpack.UpdateTeleportableStatus();
                            QueuePendingBackpackSync(backpack, __instance, true, true);
                        }
                        if (IsDebugLoggingEnabled())
                            AdventureBackpacks.Log.Debug($"#### After Save BackpackComponent Inventory Count: {bpInventory.m_inventory.Count}");
                    }
                    else
                    {
                        Container backpackContainer = player.GetBackpackContainerProxy(false);
                        if (backpackContainer != null && backpackContainer.m_inventory == __instance)
                        {
                            backpack.SetInventory(__instance);
                            if (!backpack.IsLoadingInventory)
                            {
                                QueuePendingBackpackSync(backpack, __instance, false, true);
                            }
                        }
                        else
                        {
                            List<ItemDrop.ItemData> allItems = player.GetInventory()?.GetAllItems();
                            ItemDrop.ItemData matchingBackpack = allItems?.FirstOrDefault(i => i.IsBackpack() && i.Data().Get<BackpackComponent>()?.GetInventory() == __instance);
                            if (matchingBackpack != null)
                            {
                                BackpackComponent comp = matchingBackpack.Data().Get<BackpackComponent>();
                                if (comp != null && !comp.IsLoadingInventory)
                                    comp.Save(__instance);
                            }
                        }
                    }
                }
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.GetAllPieceTables))]
    static class GetAllPieceTablesPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Postfix(Inventory __instance, List<PieceTable> tables)
        {
            if (__instance == null || tables == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
                return;

            BackpackComponent backpack = Player.m_localPlayer.GetEquippedBackpack();
            Inventory bpInventory = backpack != null ? backpack.GetInventory() : null;
            if (bpInventory == null || bpInventory == __instance || bpInventory.m_inventory == null)
                return;

            for (int i = 0; i < bpInventory.m_inventory.Count; i++)
            {
                ItemDrop.ItemData item = bpInventory.m_inventory[i];
                if (item != null && item.m_shared != null && item.m_shared.m_buildPieces != null && !tables.Contains(item.m_shared.m_buildPieces))
                {
                    tables.Add(item.m_shared.m_buildPieces);
                }
            }
        }
    }

    [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.OnDropOutside))]
    [HarmonyPriority(Priority.First)]
    static class OnDropOutsideItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Prefix(InventoryGui __instance)
        {
            if (__instance == null || __instance.m_dragItem == null)
                return;
            
            if (__instance.m_dragItem.IsBackpack() && __instance.m_dragItem.m_stack == 0)
                __instance.m_dragItem.m_stack = 1;

            _droppingOutside = true;
        }
        
        static void Postfix()
        {
            _droppingOutside = false;
        }
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.DropItem), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class HumanoidDropItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Prefix(ItemDrop.ItemData item)
        {
            _droppingOutside = true;
        }
        
        static void Postfix()
        {
            _droppingOutside = false;
        }
    }

    
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem1Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), new[] { typeof(ItemDrop.ItemData), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem2Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveOneItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class RemoveItem3Patch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null || __instance == null)
                return true;
            if (!RemoveItemPrefix(__instance, item))
            {
                __result = false;
                return false;
            }
            return true;
        }
    }
    private static bool RemoveItemPrefix(Inventory __instance, ItemDrop.ItemData item)
    {
        if (__instance == null || Player.m_localPlayer == null)
            return true;

        if (_movingItemBetweenContainers || _droppingOutside)
            return true;

        if (CraftingContext.IsActive)
        {
            return true;
        }

        if (AdventureBackpacks.PerformYardSale || AdventureBackpacks.QuickDropping || AdventureBackpacks.BypassMoveProtection)
            return true;

        if (Player.m_localPlayer.IsDead())
            return true;

        if (__instance != Player.m_localPlayer.GetInventory())
            return true;

        if (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && !InventoryGui.instance.m_currentContainer.IsBackpackProxy() && __instance == InventoryGui.instance.m_currentContainer.GetInventory())
            return true;

        if (!item.TryGetBackpackItem(out _))
            return true;

        AdventureBackpacks.Log.Debug($"Checking for Backpack {item.m_shared.m_name}");
        if (IsItemFromQueue(item))
        {
            AdventureBackpacks.Log.Debug($"Exiting RemoveItem for {item.m_shared.m_name}");
            return true;
        }

        var backpack = item.Data().Get<BackpackComponent>();
        if (backpack == null)
            return true;

        var inventory = backpack.GetInventory();
        if (inventory == null || inventory.m_inventory.Count == 0)
            return true;

        if (!Backpacks.PerformYardSale(Player.m_localPlayer, item, true))
        {
            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_yard_sale_blocked");
            return false;
        }

        return true;
    }


    [HarmonyPatch(typeof(Inventory), nameof(Inventory.CanAddItem), new[] { typeof(ItemDrop.ItemData), typeof(int) })]
    [HarmonyPriority(Priority.First)]
    static class CanAddItemPatch
    {
        private static bool _evaluatingCanAddItem;

        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, int stack, ref bool __result)
        {
            if (_evaluatingCanAddItem)
                return true;

            if (item == null || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
                return true;

            if (_movingItemBetweenContainers)
                return true;

            _evaluatingCanAddItem = true;
            try
            {
                if (StoreToBackpack.CanInventoryAccept(__instance, item, stack))
                    return true;

                if (CraftingContext.IsActive && !item.IsBackpack() && !item.TryGetBackpackItem(out _) && CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out Inventory craftBpInventory))
                {
                    if (StoreToBackpack.CanInventoryAccept(craftBpInventory, item, stack))
                    {
                        __result = true;
                        return false;
                    }
                }

                if (StoreToBackpack.ShouldStoreToBackpack(Player.m_localPlayer, item, out _))
                {
                    __result = true;
                    return false;
                }

                return true;
            }
            finally
            {
                _evaluatingCanAddItem = false;
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), new[] { typeof(ItemDrop.ItemData) })]
    [HarmonyPriority(Priority.First)]
    static class AddItemPatch
    {
        static bool Prefix(Inventory __instance, ItemDrop.ItemData item, ref bool __result)
        {
            if (item == null)
                return false;

            if (item.IsBackpack())
            {
                if (__instance.HaveEmptySlot())
                {
                    var noInception = Backpacks.CheckForInception(__instance, item);
                    if (noInception)
                    {
                        if (!_movingItemBetweenContainers)
                        {
                            ItemsAddedQueue.Enqueue(new KeyValuePair<ItemDrop.ItemData, DateTime>(item,DateTime.Now));
                        }
                    }
                    __result = noInception;
            
                    return noInception;
                }
            }

            if (Player.m_localPlayer != null && __instance == Player.m_localPlayer.GetInventory() && !_movingItemBetweenContainers)
            {
                if (CraftingContext.IsActive && !item.IsBackpack() && !item.TryGetBackpackItem(out _) && CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out Inventory craftBpInventory))
                {
                    if (!StoreToBackpack.CanInventoryAccept(__instance, item, item.m_stack))
                    {
                        bool fullyStoredCraft = StoreToBackpack.TryStoreItem(Player.m_localPlayer, item, craftBpInventory);
                        if (fullyStoredCraft)
                        {
                            __result = true;
                            return false;
                        }
                    }
                }

                if (StoreToBackpack.ShouldStoreToBackpack(Player.m_localPlayer, item, out Inventory backpackInventory))
                {
                    bool fullyStored = StoreToBackpack.TryStoreItem(Player.m_localPlayer, item, backpackInventory);
                    if (fullyStored)
                    {
                        __result = true;
                        return false;
                    }
                }
            }
            
            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Vector2i), typeof(bool), typeof(bool), typeof(bool) })]
    [HarmonyPriority(Priority.First)]
    static class AddItemCraftPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static bool Prefix(Inventory __instance, string name, int stack, int quality, int variant, long crafterID, string crafterName, Vector2i position, bool cheated, bool pickedUp, bool dropIfFullInv, ref ItemDrop.ItemData __result)
        {
            if (!CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance == null || __instance != Player.m_localPlayer.GetInventory())
                return true;

            if (_movingItemBetweenContainers || ObjectDB.instance == null)
                return true;

            GameObject prefab = ObjectDB.instance.GetItemPrefab(name);
            if (prefab == null)
                return true;

            ItemDrop itemDrop = prefab.GetComponent<ItemDrop>();
            if (itemDrop == null || itemDrop.m_itemData == null)
                return true;

            ItemDrop.ItemData itemData = itemDrop.m_itemData;
            if (itemData.IsBackpack() || itemData.TryGetBackpackItem(out _))
                return true;

            if (StoreToBackpack.CanInventoryAccept(__instance, itemData, stack))
                return true;

            if (CraftFromBackpack.CanCraftOutputToBackpack(Player.m_localPlayer, out Inventory craftBpInventory))
            {
                if (StoreToBackpack.CanInventoryAccept(craftBpInventory, itemData, stack))
                {
                    ItemDrop.ItemData createdItem = craftBpInventory.AddItem(name, stack, quality, variant, crafterID, crafterName, new Vector2i(-1, -1), cheated, pickedUp, dropIfFullInv);
                    if (createdItem != null)
                    {
                        __result = createdItem;
                        return false;
                    }
                }
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.RemoveItem), new[] { typeof(string), typeof(int), typeof(int), typeof(bool) })]
    [HarmonyPriority(600)]
    static class RemoveItemByNamePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static bool Prefix(Inventory __instance, string name, ref int amount, int itemQuality)
        {
            if (!CraftingContext.IsActive || Player.m_localPlayer == null || __instance != Player.m_localPlayer.GetInventory())
                return true;

            if (amount <= 0 || string.IsNullOrEmpty(name))
                return true;

            if (CraftFromBackpack.CanCraftFromBackpack(Player.m_localPlayer, out Inventory backpackInventory))
            {
                CraftFromBackpack.ProtectEquippedItems(__instance, name);

                int remainingForPlayer = CraftFromBackpack.DeductBackpackCraftingItem(Player.m_localPlayer, backpackInventory, name, amount, itemQuality);
                if (remainingForPlayer <= 0)
                {
                    return false;
                }

                amount = remainingForPlayer;
                return true;
            }

            return true;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.CountItems), new[] { typeof(string), typeof(int), typeof(bool) })]
    [HarmonyPriority(600)]
    static class CountItemsPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Postfix(Inventory __instance, string name, int quality, ref int __result)
        {
            if (__instance == null || !CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance != Player.m_localPlayer.GetInventory())
                return;

            List<ItemDrop.ItemData> allItems = __instance.GetAllItems();
            if (allItems != null)
            {
                int equippedCount = 0;
                for (int i = 0; i < allItems.Count; i++)
                {
                    ItemDrop.ItemData eq = allItems[i];
                    if (eq != null && eq.m_equipped && eq.m_shared != null && string.Equals(eq.m_shared.m_name, name) && (quality <= 0 || eq.m_quality == quality))
                    {
                        equippedCount += eq.m_stack;
                    }
                }
                if (equippedCount > 0)
                {
                    __result = Mathf.Max(0, __result - equippedCount);
                }
            }

            if (CraftingContext.CanCraftFromBackpack && CraftingContext.ActiveBackpackInventory != null)
            {
                int bpCount = quality > 0 ? CraftingContext.ActiveBackpackInventory.CountItems(name, quality) : CraftingContext.ActiveBackpackInventory.CountItems(name);
                if (CraftFromBackpack.LeaveOneItemInBackpack != null && CraftFromBackpack.LeaveOneItemInBackpack.Value && bpCount > 0)
                {
                    bpCount = Mathf.Max(0, bpCount - 1);
                }
                __result += bpCount;
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.HaveItem), new[] { typeof(string), typeof(bool) })]
    [HarmonyPriority(600)]
    static class HaveItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Postfix(Inventory __instance, string name, ref bool __result)
        {
            if (__result || !CraftingContext.IsActive || Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null || __instance != Player.m_localPlayer.GetInventory())
                return;

            if (CraftingContext.CanCraftFromBackpack && CraftingContext.ActiveBackpackInventory != null)
            {
                int bpCount = CraftingContext.ActiveBackpackInventory.CountItems(name);
                if (CraftFromBackpack.LeaveOneItemInBackpack != null && CraftFromBackpack.LeaveOneItemInBackpack.Value)
                {
                    if (bpCount > 1)
                    {
                        __result = true;
                    }
                }
                else if (bpCount > 0)
                {
                    __result = true;
                }
            }
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.DropItem), new[] { typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(Vector2i) })]
    [HarmonyPriority(Priority.First)]
    static class InventoryGridDropItemPatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static bool Prefix(InventoryGrid __instance, Inventory fromInventory, ItemDrop.ItemData item, int amount, Vector2i pos)
        {
            var itemAt = __instance.m_inventory.GetItemAt(pos.x, pos.y);
            
            if (itemAt == item)
                return true;
            if (itemAt == null || !(itemAt.m_shared.m_name != item.m_shared.m_name) && (item.m_shared.m_maxQuality <= 1 || itemAt.m_quality == item.m_quality) && itemAt.m_shared.m_maxStackSize != 1 || item.m_stack != amount)
                return true;

            if (AdventureBackpacks.PerformYardSale)
                return true;
            
            if (itemAt.IsBackpack() && fromInventory.IsBackPackInventory())
            {
                return Backpacks.CheckForInception(fromInventory, itemAt);
            }

            if (item.IsBackpack() && __instance.m_inventory.IsBackPackInventory())
            {
                return Backpacks.CheckForInception(__instance.m_inventory, item);
            }
            
            _movingItemBetweenContainers = true;

            return true;
        }
    }
    
    
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveAll), new[] { typeof(Inventory) })]
    [HarmonyPriority(Priority.First)]
    static class MoveAllPatch
    {
        static void Prefix(Inventory fromInventory, Inventory __instance)
        {
            AdventureBackpacks.PushBypassMoveProtection();
            if (fromInventory == null)
                return;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
            }
        }
        
        static void Finalizer()
        {
            _movingItemBetweenContainers = false;
            AdventureBackpacks.PopBypassMoveProtection();
        }
    }
    
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] {typeof(Inventory), typeof(ItemDrop.ItemData), typeof(int), typeof(int), typeof(int)})]
    [HarmonyPriority(Priority.First)]
    static class MoveItemToThisPatch
    {
        static bool Prefix(Inventory __0, ItemDrop.ItemData __1, int __2, int __3, int __4, Inventory __instance)
        {
            var fromInventory = __0;
            var item = __1;
            if (fromInventory == null || item == null)
                return false;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
                return true;
            }
            
            return Backpacks.CheckForInception(__instance, item);
        }

        static void Postfix()
        {
            _movingItemBetweenContainers = false;
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.MoveItemToThis), new[] {typeof(Inventory), typeof(ItemDrop.ItemData)})]
    [HarmonyPriority(Priority.First)]
    static class MoveItemToThisOtherPatch
    {
        static bool Prefix(Inventory __0, ItemDrop.ItemData __1, Inventory __instance)
        {
            var fromInventory = __0;
            var item = __1;
            if (fromInventory == null || item == null)
                return false;

            if (!__instance.IsBackPackInventory())
            {
                _movingItemBetweenContainers = true;
                return true;
            }

            
            return Backpacks.CheckForInception(__instance, item);
        }

        static void Postfix()
        {
            _movingItemBetweenContainers = false;
        }
    }

    
    [HarmonyPatch(typeof(Inventory), nameof(Inventory.UpdateTotalWeight))]
    static class UpdateTotalWeightPatch
    { 
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        static void Postfix(Inventory __instance)
        {
            if (__instance == null || Player.m_localPlayer == null)
                return;
            
            Player player = Player.m_localPlayer;
            
            if (__instance.IsBackPackInventory())
            {
                BackpackComponent backpack = player.GetEquippedBackpack();
                if (backpack != null && backpack.GetInventory() == __instance)
                {
                    player.GetInventory()?.UpdateTotalWeight();
                }
            }
        }
    }

    [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsTeleportable))]
    internal static class IsTeleportablePatch
    {
        [HarmonyPrepare]
        private static bool Prepare() => !PlayerExtensions.IsDedicatedOrHeadless();

        internal static bool IsBackpackTeleportable(BackpackComponent backpack, bool allowAllItems)
        {
            if (backpack == null)
                return true;

            backpack.UpdateTeleportableStatus();

            Inventory bpInventory = backpack.GetInventory();
            if (bpInventory == null)
                return true;

            return bpInventory.IsTeleportable(allowAllItems);
        }

        static void Postfix(Inventory __instance, bool allowAllItems, ref bool __result)
        {
            if (!__result || __instance == null || Player.m_localPlayer == null)
                return;

            if (__instance == Player.m_localPlayer.GetInventory())
            {
                BackpackComponent backpack = Player.m_localPlayer.GetEquippedBackpack();
                if (backpack != null && !IsBackpackTeleportable(backpack, allowAllItems))
                {
                    __result = false;
                    return;
                }
                
                List<ItemDrop.ItemData> items = __instance.GetAllItems();
                if (items != null)
                {
                    foreach (ItemDrop.ItemData item in items)
                    {
                        if (item == null)
                            continue;
                    
                        if (item.IsBackpack())
                        {
                            BackpackComponent bpComponent = item.Data()?.GetOrCreate<BackpackComponent>();
                            if (bpComponent != null && !IsBackpackTeleportable(bpComponent, allowAllItems))
                            {
                                __result = false;
                                return;
                            }
                        }
                    }
                }
            }
        }
    }
}
