using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Assets.Items;
using AdventureBackpacks.Components;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Patches;
using BepInEx;
using UnityEngine;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.StatusEffects;
using Vapok.Common.Shared;
using Random = System.Random;

namespace AdventureBackpacks.Assets
{
    public static class Backpacks
    {

        private static ILogIt _log = AdventureBackpacks.Log;
        private static List<string> _backpackTypes = new();
        private static HashSet<string> _backpackTypesSet = new();
        
        public static List<string> BackpackTypes => _backpackTypes;

        public static void LoadBackpackTypes(List<string> backpackTypes)
        {
            _backpackTypes = backpackTypes ?? new List<string>();
            _backpackTypesSet = new HashSet<string>(_backpackTypes);
        }

        public static bool IsBackpackType(string name)
        {
            return !string.IsNullOrEmpty(name) && _backpackTypesSet.Contains(name);
        }

        internal static bool TryGetBackpackItem(this ItemDrop.ItemData itemData, out BackpackItem backpack)
        {
            backpack = null;
            
            if (itemData?.m_shared?.m_name == null)
                return false;

            return TryGetBackpackItemByName(itemData.m_shared.m_name, out backpack);
        }

        internal static bool TryGetBackpackItemByName(string name, out BackpackItem backpack)
        {
            backpack = null;

            if (string.IsNullOrWhiteSpace(name) || BackpackFactory.BackpackItems == null)
                return false;

            if (_backpackTypesSet.Count > 0 && !_backpackTypesSet.Contains(name))
                return false;

            foreach (BackpackItem candidate in BackpackFactory.BackpackItems)
            {
                if (candidate != null && string.Equals(candidate.ItemName, name))
                {
                    backpack = candidate;
                    return true;
                }
            }

            return false;
        }

        public static void UpdateItemDataConfigValues(object sender, EventArgs e)
        {
            if (Player.m_localPlayer == null || Player.m_localPlayer.GetInventory() == null)
                return;

            var player = Player.m_localPlayer;
            if (InventoryGui.instance != null)
                InventoryGui.instance.Hide();
            
            void SearchInventory(List<ItemDrop.ItemData> inventory)
            {
                if (inventory == null)
                    return;
                
                foreach (var item in inventory)
                {
                    if (item == null)
                        continue;
                
                    if (item.IsBackpack() && item.TryGetBackpackItem(out var backpack))
                    {
                        var currentBackpack = item.Data().GetOrCreate<BackpackComponent>();
                        var size = backpack.GetInventorySize(currentBackpack.Item.m_quality);
                        if (currentBackpack.InventoryNeedsValidating(size))
                        {
                            ValidateBackpackInventorySizing(player, item);
                        }
                        UpdateStatusEffects(item);
                    }
                }
            }
            
            // Get a list of all  items.
            var inventory = Player.m_localPlayer.GetInventory();

            if (inventory != null)
            {
                SearchInventory(inventory.m_inventory);    
            }

            // Get a list of all equipped items.
            var equipped = Player.m_localPlayer.GetInventory().GetEquippedItems();

            if (equipped != null)
            {
                SearchInventory(equipped);    
            }
            
            Player.m_localPlayer.UpdateEquipmentStatusEffects();
        }
        
        public static Inventory NewInventoryInstance(string name, int itemMQuality = 1)
        {
            Inventory newInventory = null;
            var uiInventoryName = $"{name} $vapok_mod_level {itemMQuality}";
            
            if (!TryGetBackpackItemByName(name, out var backpack))
                return null;
            var backpackSize = backpack.GetInventorySize(itemMQuality);
            
            newInventory = new Inventory(uiInventoryName, null, backpackSize.x, backpackSize.y);
            
            return newInventory;
        }

        public static Vector2 ValidateMinMaxChestSize(float x, float y)
        {
            if (x > 8)
                x = 8;

            if (x < 1)
                x = 1;
            
            if (y < 1)
                y = 1;

            return new Vector2(x, y);
        }
        public static Vector2i ValidateMinMaxChestSizeInt(int x, int y)
        {
            if (x > 8)
                x = 8;

            if (x < 1)
                x = 1;
            
            if (y < 1)
                y = 1;

            return new Vector2i(x, y);
        }
        public static void ValidateBackpackInventorySizing(Player player, ItemDrop.ItemData currentBackpack)
        {
            if (player == null || currentBackpack?.m_shared == null)
                return;

            AdventureBackpacks.Log.Debug($"############################################");
            AdventureBackpacks.Log.Debug($"####  ValidateBackpackInventorySizing  #####");
            AdventureBackpacks.Log.Debug($"{currentBackpack.m_shared.m_name}");
            AdventureBackpacks.Log.Debug($"############################################");
            var stackTrace = new StackTrace();

            for (int i = 1; i <= 20; i++)
            {
                if (stackTrace.FrameCount < i)
                    break;
                
                var callingMethod = stackTrace.GetFrame(i)?.GetMethod();
                AdventureBackpacks.Log.Debug($"[{i}]Called by: {callingMethod?.DeclaringType?.FullName}.{callingMethod?.Name}");
            }
            
            if (!currentBackpack.TryGetBackpackItem(out BackpackItem backpackDefinition)) return;

            Vector2i targetDimensions = backpackDefinition.GetInventorySize(currentBackpack.m_quality);
            int targetWidth = targetDimensions.x;
            int targetHeight = targetDimensions.y;
            int backpackSize = targetWidth * targetHeight;
            AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### Backpack Slot Size: {backpackSize}");
                        
            var backpackItem = currentBackpack.Data().GetOrCreate<BackpackComponent>();
            var currentInventory = backpackItem.GetInventory();
            if (currentInventory == null)
            {
                AdventureBackpacks.Log.Warning($"[{currentBackpack.m_shared.m_name}] ValidateBackpackInventorySizing: backpack inventory was null; skipping.");
                return;
            }

            AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### Current Inventory Dimensions: {currentInventory.m_width}x{currentInventory.m_height}, Slot Count: {currentInventory.m_inventory.Count}");

            if (currentInventory.m_width != targetWidth || currentInventory.m_height != targetHeight)
            {
                AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}] Resizing backpack inventory from ({currentInventory.m_width}x{currentInventory.m_height}) to ({targetWidth}x{targetHeight})");

                if (backpackSize < currentInventory.m_inventory.Count)
                {
                    var diff = currentInventory.m_inventory.Count - backpackSize;
                    AdventureBackpacks.Log.Debug($"[{currentBackpack.m_shared.m_name}]### I need to YEET {diff} items");
                    PerformYardSale(player, backpackItem.Item, true, diff);
                }

                backpackItem.IsLoadingInventory = true;
                try
                {
                    Inventory newInventory = NewInventoryInstance(backpackDefinition.ItemName, currentBackpack.m_quality);
                    if (newInventory == null)
                    {
                        AdventureBackpacks.Log.Warning(
                            $"[{currentBackpack.m_shared.m_name}] Could not create resized inventory instance; skipping MoveAll.");
                    }
                    else
                    {
                        try
                        {
                            newInventory.MoveAll(currentInventory);
                            backpackItem.SetInventory(newInventory);
                        }
                        catch (Exception ex)
                        {
                            AdventureBackpacks.Log.Warning(
                                $"[{currentBackpack.m_shared.m_name}] Error moving inventory contents during resize: {ex.Message}");
                        }
                    }
                }
                finally
                {
                    backpackItem.IsLoadingInventory = false;
                }
            }
            
            if (player.IsThisBackpackEquipped(currentBackpack) && InventoryGuiPatches.BackpackIsOpen)
            {
                var backpackContainer = player.GetBackpackContainerProxy(false);
                if (backpackContainer != null)
                    backpackItem.UpdateContainerSizing(ref backpackContainer);
            }
            AdventureBackpacks.Log.Debug($"############################################");
            AdventureBackpacks.Log.Debug($"DONE  ValidateBackpackInventorySizing  DONE");
            AdventureBackpacks.Log.Debug($"{currentBackpack.m_shared.m_name}");
            AdventureBackpacks.Log.Debug($"############################################");

        }
        
        public static bool CheckForInception(Inventory instance, ItemDrop.ItemData item)
        {
            if (instance.IsBackPackInventory() && Player.m_localPlayer != null)
            {
                // If the item is a backpack...
                if (item.TryGetBackpackItem(out var backpack))
                {
                    backpack.InceptionCounter++;

                    switch (backpack.InceptionCounter)
                    {
                        case 1:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception1");
                            break;
                        case 2:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception2");
                            break;
                        case 5:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception3");
                            break;
                        case 10:
                            Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception4");

                            var interval = new Random(42);
                            var timeInterval = interval.Next(5000,20000);
                            backpack.YardSaleTimer = new System.Timers.Timer(timeInterval);
                            backpack.YardSaleTimer.AutoReset = false;
                            backpack.YardSaleTimer.Enabled = false;
                            backpack.YardSaleTimer.Elapsed += (sender,e) =>  YardSaleEvent(backpack);
                            backpack.YardSaleTimer.Start();
                            break;
                    }
                    
                    // Nope!
                    return false;
                }
            }
            return true;
        }
        public static bool PerformYardSale(Player mLocalPlayer, ItemDrop.ItemData itemData, bool backpackOnly = false, int numberItems = 0)
        {
            return PerformYardSale(mLocalPlayer, itemData, backpackOnly, numberItems, false);
        }

        public static bool PerformYardSale(Player mLocalPlayer, ItemDrop.ItemData itemData, bool backpackOnly, int numberItems, bool skipInventoryCheck)
        {
            if (mLocalPlayer == null || itemData == null || !itemData.IsBackpack())
                return true;

            if (AdventureBackpacks.BypassMoveProtection || mLocalPlayer.IsDead())
                return true;

            if (!skipInventoryCheck && mLocalPlayer.GetInventory() != null && !mLocalPlayer.GetInventory().ContainsItem(itemData))
                return true;

            if (InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null && InventoryGui.instance.m_currentContainer.GetComponent<TombStone>() != null)
                return true;

            BackpackComponent backpack = itemData.Data().Get<BackpackComponent>();
            if (backpack == null)
                return true;

            bool dropWasBlocked = false;

            void EmtpyInventory(Inventory inventory)
            {
                if (inventory == null || inventory.m_inventory == null || backpack.IsEmptyingBackpack)
                    return;

                string backpackSharedName = itemData.m_shared != null ? itemData.m_shared.m_name : "Backpack";
                AdventureBackpacks.Log.Debug($"[{backpackSharedName}]Number of Items: {numberItems}");
                AdventureBackpacks.Log.Debug($"[{backpackSharedName}]Inventory Count: {inventory.m_inventory.Count}");

                backpack.IsEmptyingBackpack = true;
                try
                {
                    if (numberItems == 0)
                    {
                        while (inventory.m_inventory.Count > 0)
                        {
                            if (inventory.m_inventory.Count == 0 || inventory.m_inventory[0] == null || inventory.m_inventory[0].m_shared == null)
                                break;

                            ItemDrop.ItemData item = inventory.m_inventory[0];

                            int amount = inventory.CountItems(item.m_shared.m_name, -1);

                            int dropAmount = amount > item.m_stack ? item.m_stack : amount;
                            int totalBefore = inventory.CountItems(item.m_shared.m_name, -1);
                            mLocalPlayer.DropItem(inventory,item,dropAmount);
                            if (inventory.CountItems(item.m_shared.m_name, -1) >= totalBefore)
                            {
                                AdventureBackpacks.Log.Warning($"[{backpackSharedName}] DropItem did not remove from inventory (another mod may have blocked it). Stopping to avoid duplication.");
                                dropWasBlocked = true;
                                break;
                            }
                        }
                    }
                    else
                    {
                        int dropped = 0;
                        while (dropped < numberItems && inventory.m_inventory.Count > 0)
                        {
                            if (inventory.m_inventory.Count == 0 || inventory.m_inventory[0] == null || inventory.m_inventory[0].m_shared == null)
                                break;

                            ItemDrop.ItemData item = inventory.m_inventory[0];

                            int amount = inventory.CountItems(item.m_shared.m_name, -1);
                            AdventureBackpacks.Log.Debug($"[{backpackSharedName}] Number of {item.m_shared.m_name}: {amount}");
                            AdventureBackpacks.Log.Debug($"[{backpackSharedName}] Stack Size of {item.m_shared.m_name}: {item.m_stack}");

                            int dropAmount = amount > item.m_stack ? item.m_stack : amount;
                            AdventureBackpacks.Log.Debug($"[{backpackSharedName}] Drop Amount: {dropAmount}");

                            int totalBefore = inventory.CountItems(item.m_shared.m_name, -1);
                            mLocalPlayer.DropItem(inventory, item, dropAmount);
                            if (inventory.CountItems(item.m_shared.m_name, -1) >= totalBefore)
                            {
                                AdventureBackpacks.Log.Warning($"[{backpackSharedName}] DropItem did not remove from inventory (another mod may have blocked it). Stopping to avoid duplication.");
                                dropWasBlocked = true;
                                break;
                            }
                            dropped++;
                        }
                    }
                    AdventureBackpacks.Log.Debug($"[{backpackSharedName}] Inventory Count (end): {inventory.m_inventory.Count}");
                }
                finally
                {
                    backpack.IsEmptyingBackpack = false;
                }
            }

            Inventory backpackInventory = backpack.GetInventory();
            EmtpyInventory(backpackInventory);
            backpack.Save();

            if (dropWasBlocked)
            {
                if (!backpackOnly)
                    AdventureBackpacks.PerformYardSale = false;
                return false;
            }

            if (!backpackOnly)
            {
                Inventory playerInventory = mLocalPlayer.GetInventory();
                EmtpyInventory(playerInventory);

                mLocalPlayer.UnequipAllItems();

                EmtpyInventory(playerInventory);

                if (Player.m_localPlayer != null)
                {
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_no_inception5");
                }
                AdventureBackpacks.PerformYardSale = false;
            }
            else
            {
                if (Player.m_localPlayer != null)
                {
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center, "$vapok_mod_thor_saves_contents");
                }
            }

            return true;
        }
        
        private static void YardSaleEvent(BackpackItem backpack)
        {
            backpack.YardSaleTimer.Stop();
            AdventureBackpacks.PerformYardSale = true;
        }

        public static CustomSE UpdateStatusEffects(ItemDrop.ItemData itemData)
        {
            if (itemData == null)
                return null;

            if (!itemData.TryGetBackpackItem(out var backpack))
                return null;
            
            var backpackName = itemData.m_shared.m_name;
            
            var backpackQuality = itemData.m_quality;
            
            var statusEffects = new CustomSE(Enums.StatusEffects.Stats, $"SE_{backpackName}_{backpackQuality}");
            
            var defaultStatusName = $"{backpackName} $vapok_mod_level {backpackQuality} $vapok_mod_effect";
            

            if (backpack.ShowBackpackStatusEffect.Value)
            {
                statusEffects.Effect.m_name = string.IsNullOrEmpty(backpack.CustomStatusEffectName.Value) ? defaultStatusName : backpack.CustomStatusEffectName.Value;
                statusEffects.Effect.m_startMessageType = MessageHud.MessageType.TopLeft;
                statusEffects.Effect.m_startMessage = $"$vapok_mod_useful_backpack";
            }
            
            List<HitData.DamageModPair> modifierList = new List<HitData.DamageModPair>();
            float armorPerLevel = backpack.ArmorPerLevel != null ? backpack.ArmorPerLevel.Value : itemData.m_shared.m_armorPerLevel;
            itemData.m_shared.m_armorPerLevel = armorPerLevel;
            itemData.m_shared.m_armor = armorPerLevel;
            
            //Apply Frost Resistance if configured.
            var frostResistEffect = EffectsFactory.EffectList[BackpackEffect.FrostResistance];
            if (frostResistEffect.IsEffectActive(itemData))
                modifierList.Add(FrostResistance.EffectMod);
            
            var trollEffect = EffectsFactory.EffectList[BackpackEffect.TrollArmor];
            //Apply Troll Armor Set if configured.
            if (trollEffect.HasActiveStatusEffect(itemData, out var trollSneakEffect))
            {
                itemData.m_shared.m_setName = "troll";
                itemData.m_shared.m_setSize = 4;
                itemData.m_shared.m_setStatusEffect = trollSneakEffect;
            }
            else
            {
                itemData.m_shared.m_setName = string.Empty;
                itemData.m_shared.m_setSize = 0;
                itemData.m_shared.m_setStatusEffect = null;
            }
            
            backpack.UpdateStatusEffects(backpackQuality, statusEffects, modifierList, itemData);
            
            itemData.m_shared.m_maxDurability = 1000f;
            ((SE_Stats)statusEffects.Effect).m_mods = modifierList;
            if (backpack.ShowBackpackStatusEffect.Value)
            {
                ((SE_Stats)statusEffects.Effect).m_icon = itemData.GetIcon();   
            }

            itemData.AddSEToItem(statusEffects);
            
            return statusEffects;
        }
    }
}