# 2.4.12 - Loot Pickup Performance & Stability Fixes
* **Loot Pickup Stutter Fix**: Fixed lag spikes when picking up loot while wearing a backpack, especially in large modpacks or when using dedicated equipment-slot mods. Recipe discovery checks no longer re-scan your inventory and backpack repeatedly on every item pickup.
* **Faster Auto-Store**: Picking up multiple items at once now saves and syncs your backpack once per frame instead of once per item.
* **Stability Fixes**: Added extra safety checks when checking backpack effects and syncing newly picked up items during world load or unload.

<details>
<summary><b>2.0 Changelog History (Valheim Release)</b> (<i>click to expand</i>)</summary>



### 2.4.11 - Backpack Transfer & Compatibility Fixes
* **Third-Party Container Mod Protection**: Fixed an issue where broken listeners left behind by other mods (such as ValheimRAFT / ValheimVehicles) could break backpack item transfers, causing 0-stack ghost items, duplicated items, or Take All stopping early.
* **Inventory Sync Stability**: Added extra safety checks when syncing backpack items during world load and unload so missing game objects cannot cause errors.



### 2.4.10 - Store Packaging & Dependency Alignment
* **Compatibility**: Updated internal dependencies and store build packaging.

### 2.4.9 - Valheim 1.0.32 Update & Stability Fixes
* **Inventory Sync & Quick-Transfer Fixes**: Fixed errors that could happen when syncing backpack items during world load, checking backpack effects, or quick-transferring items while closing a container.
* **Compatibility**: Updated Jotunn to 2.30.3 and dependencies for Valheim 1.0.32 stability.

### 2.4.8 - Backpack Item Discovery & Valheim 1.0.30 Update
* **Recipe, Trophy & Build Piece Discovery**: Items and trophies that go directly into your equipped backpack (through auto-store, inventory overflow, crafting output, or moving from a chest) now automatically unlock recipes, register trophies, count toward achievements, and unlock new building pieces even if your Hammer is stored inside your backpack.
* **Compatibility**: Updated dependencies for Valheim 1.0.30.
### 2.4.7 - Valheim 1.0.21 Update & Stability Fixes
* **Model Style Fallback**: Backpacks now automatically fall back to their Modern or Classic model when the selected Model Style is not available for that bag (fixing Ashlands and Deep North packs failing to load when set to Classic).
* **Chest & Backpack Tabs**: Improved compatibility with third-party inventory mods when switching between chest and backpack tabs.
* **Tooltips & Quick Transfer**: Fixed rare errors when hovering over backpacks or right-clicking items between containers.
* **Documentation**: Added AI transparency audit disclosure to README.
* **Compatibility**: Updated dependencies for Valheim 1.0.21 and BepInEx 5.4.2360.


### 2.4.6 - Crafting Performance & UI Optimization
* **Crafting Station Performance**: Fixed a severe stutter when opening crafting stations with a backpack equipped. Material requirement checks are now hundreds of times faster and no longer cause frame hitching, especially in bases with many nearby storage containers.
* **Streamlined Station Opening**: Opening a crafting station with a backpack equipped now sets up the crafting panel and backpack container in a single pass instead of reloading the menu twice.
* **Stability Fixes**: Fixed a crash when unbinding the quick-drop hotkey, fixed an error on dedicated servers when stacking items, and added safeguards for status effect loading and custom translations.
* **Dependencies**: Updated internal dependencies for stability.

### 2.4.5 - Dynamic Portal Restrictions & Inter-Mod Compatibility
* **Dynamic Portal Restrictions**: Backpacks now dynamically update their teleportability status based on their contents. Carrying untraversable items (such as metals and ores) inside a backpack now marks the backpack as non-teleportable.
* **Third-Party Portal Mod Compatibility**: Fully respects custom teleportation rules from third-party mods (such as PortalRules, ProperPortals, and BossGatedPortals). If an installed mod allows specific metals through portals, backpacks carrying those items will be allowed through as well.
* **Visual Portal Ban Indicator**: Carrying restricted items inside a backpack now displays the native red portal restriction icon over the backpack slot in your inventory.

### 2.4.4 - Custom Texture Packs, Visual Overhauls & Controller Fixes
* **Custom Texture Pack Support**: Added built-in support for selectable texture packs! Players can now choose between Native textures and any installed companion texture packs (such as the new official **Adventure Backpacks HD** pack) under each backpack's settings.
* **Official HD Texture Pack**: Introduced **Adventure Backpacks HD**, a companion mod featuring 2K upscaled textures for all backpacks and serving as an open-source example for community artists.
* **Texture Pack Creator Guide**: Added an easy step-by-step guide and template project in `Docs/CREATING_TEXTURE_PACKS.md` for creators who want to build their own visual packs.
* **Developer API Overhaul**: Added new methods and strongly-typed backpack helpers to `ABAPI` and the drop-in `ABAPIClient` for registering custom visual bundles.
* **Controller Navigation Fix**: Fixed a crash when using gamepad right-stick controls on recent game updates.
* **Dependencies**: Updated internal dependencies for stability.

### 2.4.3 - API Patcher Resolution & Mod Interop
* **API Patcher Compatibility**: Resolved an issue in the internal API patcher where downstream mods embedding the developer API stub could encounter an error during startup.
* **Downstream Mod Interoperability**: Ensured smooth API linking for companion mods that integrate with Adventure Backpacks.

### 2.4.2 - 35-Language Translation Updates & Container UI Guard
* **Complete 35-Language Translations**: Fully translated and updated all 35 Valheim-supported language files with names and descriptions for the new Ashlands (Cinderward Pack) and Deep North (Frostbound Haversack) backpacks.
* **Compatibility Translations**: Added missing translations for the Spectral Shroud backpack across all remaining language files.
* **Container Header Safety**: Added defensive checks when localizing container and backpack header titles to protect against rare interface errors.

### 2.4.1 - Container Interaction & Companion Mod Fixes
* **Container Transfer Fix**: Fixed an issue where shift-clicking an equipped backpack while interacting with a full external container or companion NPC (such as Vikings for Hire) could cause the backpack to be dropped and emptied onto the ground.
* **Container Tabs Stability**: Added safety checks when switching tabs or closing external containers to prevent errors if a container is missing or destroyed.

### 2.4.0 - Ashlands & Deep North Backpacks, Model Overhaul & Valheim 1.0.20 Alignment
* **New Backpacks**: Added the **Cinderward Pack** (Ashlands / Heat Resistance against extreme lava heat and boiling water) and **Frostbound Haversack** (Deep North / Frost Resistance and Second Wind).
* **Modern & Classic Visual Models**: Overhauled 3D visual models and textures across all backpacks. Added a client setting for each backpack to freely choose between **Modern** and **Classic** models (requires game restart).
* **Special Thanks**: Huge thanks to **BaalEvan** for contributing the updated 3D backpack models and collaborating on the Ashlands and Deep North packs!
* **Lox Backpack Frost Resistance**: Restored Frost Resistance to Level 1 by default so crafting the Plains Backpack from a Lox Cape no longer removes your mountain frost protection.
* **Tooltips & Upgrades**: Backpack tooltips now clearly show damage resistances (like Frost Resistance) under armor matching vanilla capes. Upgrading backpacks now properly refreshes active status effects immediately.
* **Developer API**: Added `WouldStorePickup` query methods to `ABAPI` and `ABAPIClient` allowing external mods (like item magnets) to check whether ground items will be stored in an equipped backpack without modifying inventory state.
* **Controller Support**: Added full game controller navigation, debounced stick stepping, and focus management to the startup mod overview window.
* **Compatibility**: Resolved a conflict with custom tool mods that could cause errors and respawn issues when equipping tools.
* **Dependencies**: Updated dependencies for stability and Valheim 1.0.20 compatibility.


### 2.3.4 - Developer & AI Integration Standards
* **Developer & AI Agent Guidelines**:
  * Added comprehensive AI agent integration standards, guidelines, and core domain invariants to the repository (`AGENTS.md`, `.cursorrules`, `copilot-instructions.md`, `llms.txt`).

* **Sidecar XML Documentation Packaging**:
  * Enabled XML documentation file generation for release builds, shipping `AdventureBackpacks.xml` sidecar with the mod DLL so decompilers and developer IDEs automatically render full tooltips and API usage warnings.

### 2.3.3 - Armor Stand & Item Stand Mod Compatibility
* **Armor Stand & Item Stand Protection**:
  * Fixed an issue where swapping or exchanging backpacks on Armor Stands or Item Stands using equipment swap mods could cause items to drop onto the ground.
* **Item Safeguard & Duplication Fix**:
  * Fixed a bug where emptied backpacks could retain their contents in saved data, preventing duplicate items from being created when backpacks are transferred or swapped in rare circumstances.


### 2.3.2 - Controller Binding & Mod Compatibility Improvements
* **Container Tab Gamepad Controls**:
  * Default gamepad shortcut is now **Right Trigger + Right Stick Click (RT + R3)** to switch between chest and backpack tabs when viewing a container.
    * Prevents input conflicts with Quick Stack Store and Inventory Actions.
  * Tab switching now requires the container grid to be actively focused so navigating player inventory slots will not switch tabs.
  * Added expanded single-button and combo keybind choices in the configuration manager under Local Config (`Container Tabs Gamepad Button`).
  * Updated Gamepad Keyhints
* **UI Mod Compatibility**:
  * Improved UI compatibility and layout alignment when running UI mods like ZenUI.

### 2.3.1 - Controller Navigation Hotfix
* **Controller & Gamepad Input Issue Fixed**:
  * Fixed an issue where holding the controller modifier button (L2) to split stacks or quick-move items from a chest inadvertently triggered container tab switching to the backpack.
  * Keyboard arrow keys (`LeftArrow` / `RightArrow`) for tab switching are now strictly ignored when a gamepad is active, reserving directional inputs exclusively for inventory slot navigation and stack splitting.
  * Container tab switching is now completely blocked while holding trigger modifiers (L2 / R2), while dragging items, and while the stack split dialog is open.
  * Dynamically displays the configured controller button for the container tab HUD hint.
  * To my Controller friends, sorry about that!

### 2.3.0 - Container Tabs, Crafting Auto-Open & HUD Key Hints
* **Chest & Backpack Container Tabs**:
  * When opening chests or world containers with an equipped backpack, interactive Chest and Backpack tabs now display directly below the container title.
  * Easily toggle between chest storage and your backpack using the on-screen buttons, Left and Right arrow keys, or gamepad Right Stick Click (R3).
  * The container panel smoothly expands downward when tabs are active, keeping all item slots completely visible and unobstructed without overlapping the player inventory above.
  * Custom chest names and localized backpack names are fully preserved.
  * Enabled by default and configurable under Local Config (`Enable Container Tabs`).
* **Crafting Station Auto-Open**:
  * Added an option to automatically open your backpack alongside crafting stations. Enabled by default and configurable under Local Config (`Open with Crafting Station`).
* **HUD Key Hints**:
  * Added bottom-right HUD key hints for backpack interactions, showing active keyboard and gamepad bindings while viewing containers and inventory.
* **Startup Safety**:
  * Improved startup safety to prevent rare errors if status effects are loaded before the game database is ready.
* **Mod Developer API Enhancements**: Added new methods to the developer API (`ABAPI`) and reflection client (`ABAPI_Client.cs`):
  * `IsBackpackOpen()`: Check whether the backpack GUI is currently open on the player's screen.
  * `OpenBackpack(player, gui, activeGroup)`: Open the backpack with specific UI group focus (such as crafting stations or inventory).
  * `IsOpenWithCraftingStationEnabled()` & `IsOpenWithInventoryEnabled()`: Check whether crafting station or inventory auto-opening are enabled in user configuration.
  * `IsEnableContainerTabsEnabled()`: Check whether container tabs are enabled in user configuration.
  * `HasActiveExternalContainer()`: Check whether an external container (chest) is currently open and managed alongside the backpack.



### 2.2.12 - Startup Screen Stability & Dependency Updates
* Fixed an issue where the game startup screen could cause errors or fail to show under certain mod loading conditions.
* Updated internal dependencies for stability.


### 2.2.11 - Performance Optimization & Frame Stutter Fix
* **Performance & Frame Rate Improvement**:
  * Fixed an issue that caused small frame hitches and lower frame rates in large bases with many building pieces and creatures.
  * Optimized network ownership checks so normal game objects skip backpack checks, significantly reducing memory usage and eliminating micro-stutters.

### 2.2.10 - Backpack Upgrade & Item Duplication Fix
* **Backpack Upgrade Duplication Fix**:
  * Fixed an issue where upgrading a backpack at a crafting station or upgrader dropped duplicate contents onto the workbench while retaining them inside the upgraded bag.
* **Crafting & Inventory Hardening**:
  * Added safety checks during crafting and inventory queries to prevent errors on dedicated servers and when crafting items with external inventory mods.

### 2.2.9 - UI Input & Mod Interoperability Fix
* **Inventory Input & Mod Interoperability**:
  * Improved compatibility with mods that modify inventory input keys (such as Marketplace and Server NPCs), preventing startup errors and ensuring backpack hotkeys continue to respond properly.

### 2.2.8 - QuickStackStore & Container Sorting Compatibility
* **Inventory & Container Sorting Compatibility**:
  * Fixed an issue where using QuickStackStore's sort button while having a backpack open caused an error and prevented the backpack from sorting. Backpacks now sort cleanly alongside chest and inventory sorting mods.
* **Biome & Effect Registration Safeguards**:
  * Hardened backpack biome and power registration to prevent errors when loading backpacks or reading custom configuration settings.

### 2.2.7 - Forge of Potential Upgrades & Infinite Quality Support
* **Forge of Potential Upgrading**: Backpacks can now be upgraded at the Deep North Forge of Potential using Protection Idols. Each backpack tier accepts its matching biome idol (Meadows through Mistlands, plus legacy and compatibility backpacks).
* **Infinite Quality Scaling**: Quality levels beyond level 4 are now fully supported. Armor, carry weight bonuses, and speed modifier improvements continue to scale as your backpack increases in quality.
* **Inventory Sizing Protection**: Backpack inventory slot counts remain stable at maximum size (Level 4 dimensions) when upgrading beyond level 4, preventing unexpected inventory resizing or dropped items.
* **Forge of Potential Yard Sale Safety**: If an upgrade fails and breaks at the Forge of Potential, your backpack's contents are safely dropped at your feet instead of being lost with the destroyed pack.

### 2.2.6 - Mod Developer Integration & Inventory APIs
* **Mod Developer Integration Options**: Added comprehensive integration documentation and support for two ways other mod authors can integrate with Adventure Backpacks:
  * A lightweight reflection client (`ABAPI_Client.cs`) for zero-dependency integration.
  * Direct assembly references with dynamic bytecode redirection, allowing third-party mods to safely bundle API stubs without version conflicts.
* **Backpack Inventory Enumeration**: Added helper methods to retrieve all equipped and worn backpack inventories on a player, making it easier for crafting, storage, and utility mods to audit or interact with backpack contents.
* **Dedicated Server Stability**: Hardened backpack inventory resizing routines on dedicated servers to ensure inventory state resets properly if unexpected errors occur during transfers.

### 2.2.5 - Portal Interoperability & Crafting Stability
* **Portal Mod Interoperability**: Improved compatibility with portal mods (such as Proper Portals and World Advancement Progression).
* **Crafting Null Reference Fix**: Added protections during backpack material consumption to prevent rare errors when third-party mods modify item removal routines.

### 2.2.4 - Backpack Armor & Speed Tuning
* **Configurable Backpack Armor**: Added a setting to customize the armor value provided per backpack level (defaults to 1 armor per level), giving your backpacks protective defense as you upgrade them.
* **Extended Inventory Armor Support**: Backpack armor now correctly applies to your character's total armor when equipped in custom or extra equipment slots alongside shoulder capes.
* **Speed Penalty Scaling Option**: Added a setting to choose whether the movement speed penalty scales down as you upgrade your backpack or stays at a flat value across all tiers.
* **Backpack Tooltip Info**: Tooltips now clearly show armor values and elemental resistances when equipped or inspected in custom equipment slots.
* **Server Stability**: Hardened backpack initialization and status effect checks to prevent startup errors on dedicated servers.

### 2.2.3 - Death & Tombstone Recovery Fix
* **Tombstone & Death Item Protection**: Fixed an issue where dying with a backpack or retrieving items from a gravestone/tombstone could trigger an unwanted yard sale and drop backpack contents on the ground in rare situations.
* **Container Transfer Stability**: Hardened container "Take All" operations across multiplayer dedicated servers to ensure backpack contents are safely preserved during fast inventory transfers.

### 2.2.2 - Dedicated Server Hardening & Stability
* **Portal Restriction Fix**: Fixed a multi-mod interoperability issue where ores and non-teleportable metals stored inside backpacks could bypass portal restrictions when using custom equipment slot mods or carried in inventory under rare circumstances.
* **Dedicated Server Safety**: Hardened yard sale routines and backpack weight calculations when running on dedicated servers without local players.
* **Cheb's Necromancy Compatibility**: Restored compatibility with Cheb's Necromancy, fixing an issue where the Spectral Shroud backpack failed to load and preventing asset bundle conflicts during startup.
* **Dependency Updates**: Updated internal dependencies for stability.


### 2.2.1 - Crafting Interoperability & Enchantment Transfer Fix
* **Crafting & Enchantment Transfer Compatibility**:
  * Fixed an issue where crafting a backpack from an enchanted cape while having a backpack equipped could prevent third-party mod enchantments and socketed gems from transferring over to the newly crafted backpack.
  * Improved how crafting materials are consumed so third-party mods that track, monitor, or enhance crafting can cleanly observe items being used from both your inventory and your equipped backpack.
* **Crafting Interface Compatibility**:
  * Added a setting to toggle the total ingredient count display (`Available/Required`) in the crafting panel.
  * Added a configurable pattern to detect when another mod has already formatted requirement amounts, preventing conflicts with other crafting and container mods.
  * Improved color compatibility with mods like Nearby Crafting so requirement indicators remain clear when items are stored in nearby chests.

### 2.2.0 - Crafting & Container Automation Overhaul
* **Crafting & Building Overhaul**:
  * You can now craft items and build structures directly using materials stored in your equipped backpack.
  * Works smoothly alongside popular container mods like AzuCraftyBoxes and ValheimPlus.
  * Your equipped weapons, armor, and gear are fully protected and will never be consumed as crafting ingredients.
  * Added a setting that keeps at least one of each item in your backpack so you never accidentally use up the last piece of your travel supplies.
  * Added a setting that when your main inventory is full, newly crafted items are placed directly into your equipped backpack if space is available.
* **Stability & Compatibility Improvements**:
  * Improved stability and prevented errors when crafting rapidly or playing on multiplayer servers.

### 2.1.13 - Stone Portal & Door Key Compatibility
* **Stone Portal Teleportation**: Fixed an issue where backpacks carrying ores or metals were blocked from teleporting through Stone Portals.
* **Door Keys & World Levels**: Fixed key checks so doors correctly recognize key world levels when stored inside backpacks.
* **Server Stability**: Added safety checks to prevent crafting and inventory errors on dedicated servers.

### 2.1.12 - Configuration Sync Update
* **Configuration Sync**: Resolved a library configuration synchronization issue.

### 2.1.11 - Craft From Backpack Null Safety & Dependency Updates
* **Additional AzuEPI Compatibility**: Fixed an issue where loading into a world or server while using AzuEPI could cause your cape to stop protecting you from mountain freezing under certain circumstances.
* **Craft From Backpack Null Safety**: Fixed an issue where crafting with empty or missing item slots could cause errors when pulling materials from your backpack.
* **Server & Stability Protections**: Added safety checks to prevent errors on dedicated servers and resolved edge-case power activation issues.
* **Localization Support Completed**: Added 19 additional translations to support all languages supported by Valheim.
* **Dependency Updates**: Updated Jotunn to 2.30.2 and internal dependencies for stability.

### 2.1.10 - Azu Extended Player Inventory & Status Effect Fixes
* **Azu Extended Player Inventory & Cape Status Fix**: Fixed an issue when using extended inventory mods where swapping or unequipping cloaks and capes caused their effects to get stuck on your character.
* **Cold & Warmth Message Loop Fix**: Fixed an issue where "You feel cold" and "You are getting warmer" messages could loop rapidly and freeze on the screen.
* **Status Effect Monitoring**: Improved how backpack powers are tracked so they work cleanly alongside other equipment and third-party mods.

### 2.1.9 - Umbrella Water Resistance & Weather Fixes
* **Water Resistance & Umbrella Mechanic**:
  * Reworked water resistance so standing in the rain keeps you dry and prevents the Wet effect from reappearing or resetting.
  * Swimming or wading in deep water will still make you wet.
  * When leaving the water into the rain, your existing Wet timer will now continue to count down naturally rather than being reset by the rain.
* **Cold Resistance & Weather Mod Compatibility**:
  * Improved Cold Resistance to prevent cold effects when playing with weather mods like Seasonality during winter conditions.
* **Weather & Fireplace Warmth**:
  * Restored natural game behavior around campfires and sheltered buildings in rainy conditions.
* **Stability & Server Protections**:
  * Added safety checks during game startup and server loading to prevent errors when loading swamp backpacks and water resistance effects.
  * Fixed an issue where dedicated servers could fail to load backpacks due to waiting on user interface events.
  * Updated shared libraries to fix locked settings and improve server configuration synchronization.

### 2.1.8 - Ecosystem Compatibility & Documentation Update
* **Mod Ecosystem Documentation & Verification**:
  * Updated and expanded the verified mod compatibility guide to reflect community standards.
  * Added explicit compatibility entries for AzuExtendedPlayerInventory, Extra Slots, and Equipment and Quick Slots (EAQS).
  * Removed references to outdated legacy mods.
* **ContentsWithin Integration**:
  * Fixed an issue where hovering over a player's equipped backpack could display container contents when using the ContentsWithin mod.
* **Cape Appearance with Extended Inventory**:
  * Fixed an issue where wearing a cape alongside a backpack caused the cape to turn invisible when using the AzuExtendedPlayerInventory mod (thanks @BaalEvan!).
* **Dedicated Server Hardening & Stability**:
  * Added startup safeguards to ensure client-only features (such as menus, quick item transfers, and local interactions) are completely skipped on dedicated servers.
* **Dependency Updates**:
  * Updated shared libraries and Jotunn dependencies to their latest stable releases.

### 2.1.7 - Storage & Inventory Mod Compatibility
* **Storage & Chest Mod Compatibility**:
  * Fixed an issue where opening a backpack while using certain storage mods (such as MidgardPlus) could cause an error and stop the container from working properly.
  * Isolated the backpack window system so external chest and sorting mods no longer conflict with player network data.
* **AzuExtendedPlayerInventory Compatibility**:
  * Fixed a startup conflict that caused game errors when Adventure Backpacks and AzuExtendedPlayerInventory were installed together.
* **Crafting & Resource Safety**:
  * Improved crafting from backpacks to prevent errors when rapidly crafting items or consuming materials from nearly empty item stacks.
* **General Stability**:
  * Added safeguards when reading backpack settings and biome powers to prevent unexpected errors.

### 2.1.6 - Bug Fixes & Slot Mod Compatibility
> **Author's Note**:
> A huge thank you to **shudnal** for the wonderful support and integration work provided for Adventure Backpacks! I apologize for inadvertently changing method signatures on you in recent updates. Moving forward, backwards compatibility for mods interfacing with Adventure Backpacks is a top priority.

* **shudnal's Extra Slots Compatibility & Death Safeguard**:
  * Fixed an issue where dying while wearing a backpack alongside **shudnal's ExtraSlotsCustomSlots** (Extra Slots) caused the game to hang on a black screen without dropping items or creating a tombstone.
  * Restored full compatibility with equipment and slot extension mods when unequipping backpacks.
* **Storage & Crafting Mod Safeguards**:
  * Added safeguards when opening and closing backpacks alongside chest and crafting mods to prevent crashes and errors in the background.

### 2.1.5 - Multi-Player Isolation & Crafting Mod Compatibility
> **Author's Note**:
> I apologize for the rush updates that occurred today which ended up in 2.1.4 having a number of issues in multi-player as well as various crafting mods. This has been resolved and tested. As always, please let me know if you encounter issues.

* **AzuCraftyBoxes & Crafting Mod Support**:
  * Added seamless integration with AzuCraftyBoxes so crafting stations properly show and consume crafting materials directly from your equipped backpack.
  * Building pieces with the hammer and bulk-crafting now recognize backpack resources smoothly.
* **Developer API Enhancements**:
  * Added new methods to the public mod API allowing other mod developers to easily access equipped backpack storage.
* **Dedicated Server & Multiplayer Improvements**:
  * Fixed an issue that could cause errors on dedicated servers when players joined or equipped backpacks.
  * Backpack inventory windows are now strictly isolated to your own character on your own screen, preventing multiplayer conflicts.
* **Stability & Compatibility Fixes**:
  * Added safeguards to prevent crashes when loading backpacks, crafting items, or opening inventory with other chest and sorting mods installed.
  * Fixed an issue where saving or loading character data could sometimes encounter an error.

### 2.1.4 - Container Proxy Compatibility & Defensive Safety
* **External Storage Mod Compatibility**:
  * Improved compatibility with chest sorting and storage mods when closing or updating backpack containers.
  * Updated the backpack storage window to display your equipped backpack's name.
* **Defensive Safety & Error Handling**:
  * Added safeguards across equipping, unequipping, crafting, and backpack window management to prevent unexpected errors.

### 2.1.3 - Auto-Store Hotfix
* Fixed an issue where auto-storing items into the equipped backpack could cause errors when interacting with external container, drawer, or sorting mods.

### 2.1.2 - Player Container Isolation & Ecosystem Compatibility
* **Player Entity Container Isolation**:
  * Removed the direct `Container` component from the root Player character object, preventing external container mods and vanilla systems from misidentifying the player as a world chest or container piece.
  * Migrated all backpack container operations to a dedicated, isolated child proxy GameObject (`AB_BackpackProxy`) that exists exclusively to back the backpack UI window.
* **Container Proxy Virtualization & Stability Fixes**:
  * Added safeguards to intercept container network routines on the local proxy, resolving an issue where opening, updating, or closing the backpack could cause errors (`NullReferenceException` in `Container.SetInUse`).
  * Ensured container actions like `Take All` and `Stack All` interact smoothly with the backpack proxy and local inventory.
  * Added lifecycle management to guarantee clean destruction and cleanup of the proxy upon unequipping gear, character death, or respawning.

### 2.1.1 - Crafting & Container Mod Compatibility
* **Compatibility with ValheimPlus, ItemDrawers & Container Mods**:
  * Fixed an issue where enabling `Enable Craft From Backpack` prevented building hammer pieces and crafting recipes from detecting materials in nearby chests.
  * Converted crafting requirement checks to cooperative hooks so vanilla game systems and other crafting/container mods evaluate uninterrupted.
* **Auto Store to Backpack & Crafting Item Fixes**:
  * Resolved an issue where empty or mod-manipulated inventory slots could cause an error when crafting or building (`NullReferenceException` in `ConsumeCraftingItem`).
  * Resolved an issue where uninitialized or modded items could cause an error during automatic storage (`NullReferenceException` in `StoreToBackpack.TryStoreItem`).
  * Ensured partial item consumption smoothly delegates remaining material requirements to external container networks.
* **Equipment & Stability Fixes**:
  * Fixed an error that could occur when unequipping gear (`NullReferenceException` in `Humanoid.UnequipItem`).
  * Added error handling during localization loading so malformed community translation files no longer prevent backpacks from initializing.

### 2.1.0 - Craft From Backpack & Auto Store To Backpack
* **New Feature: Craft From Backpack**:
  * When enabled, crafting at crafting stations and building placeables with the hammer considers materials in both the Player inventory and the currently equipped backpack.
  * When crafting or building, materials are pulled from the Player inventory first, and then the equipped backpack inventory.
  * When player inventory is full, newly crafted items can optionally be placed directly into the equipped backpack if space is available.
  * Added server-synced settings: `Enable Craft From Backpack` and `Enable Craft Output To Backpack` under `Server Config`.
* **New Feature: Auto Store To Backpack**:
  * When enabled, picked up or looted items already present in the equipped backpack (at least 1 item) automatically store into the equipped backpack instead of Player inventory (assuming room).
  * If the backpack has no room for the item, storage automatically falls back to Player inventory.
  * If Player inventory is full, items automatically continue storing into the equipped backpack without showing "Inventory Full" (configurable overflow).
  * Full compatibility with storage and container mods (AzuAutoStore, CraftFromContainers, AzuCraftyBoxes) and safeguards to prevent accidental storing when manually moving items in open backpack containers.
  * Added server-synced settings: `Enable Auto Store to Backpack` and `Enable Inventory Overflow To Backpack` under `Server Config`.

### 2.0.10 - Fix Recipe Upgrades & Backpack Status Effects
* **Fix for Backpack Status Effect Initialization**:
  * Fixed an issue where newly crafted or spawned backpacks did not immediately activate their equipment status effects (including Frost Resistance, carry weight bonus, and speed modifiers) until restarting or reloading the game.
  * Fixed an issue where the "Frost Resistance" buff icon could display in the status bar while the player still suffered from the Freezing debuff in Mountain biomes.
* **Fix for "Require Only One Resource" Configuration**:
  * Fixed an issue where enabling `Require only one resource` in the configuration caused backpack upgrade recipes to falsely indicate they were ready to craft when missing required materials.
* **Bugs Fixed from Submitted Error Reports**:
  * Fixed an issue where backpacks initialized early during startup could cause an error when game localization was not yet loaded.
  * Fixed a configuration issue where mod settings could trigger a missing field error when interacting with third-party configuration managers.

### 2.0.9 - General Bugfixes and Splash Window Updates
* **Bugs Fixed from Submitted Error Reports**:
  * 5x NullReferenceExceptions
  * 3x ArgumentNullExceptions
  * 3x TypeLoadExceptions
  * 1x AmbiguousMatchException
  * 1x JsonReaderException
  * 1x FieldAccessException
  * 1x IOException, SemanticErrorException, and MethodAccessException
* **Splash Window Updates**:
  * Telemetry is now unchecked when first loaded (Opt-In visibility)
  * Added Send Error Logs (Opt-Out)
  * Privacy Policy is now available directly in-game
  * Added Data Disclaimers on hover over checkboxes for transparency on what data is sent

### 2.0.8 - Jewelcrafting Font Compatibility
* Fixed: Jewelcrafting packages its own font which was overriding part of a vanilla font, causing the Splash screen to appear blank.

### 2.0.7 - Updated README with Telemetry Information
* Updated the README.md with Anonymous Telemetry information per request of mod stores.

### 2.0.6 - Unified Splash Screen & Telemetry Controls
* **Unified Startup Splash Screen**: Integrated with a centralized startup splash screen.
  * Added configurable `Show on Game Startup` which can be enabled or disabled in the configuration file.
* **Anonymous Telemetry**: 
  * Added configurable `Enable Anonymous Telemetry` configuration which can be enabled or disabled in the configuration file.
    * Defaults to enabled with auto-opt-in on launch. Uncheck to Opt-Out
    * ANONYMOUS DATA ONLY - I track version number and usage data. No personal data is ever collected. For more information, see the [Privacy Policy](https://vapok.io/privacy-policy/).

### 2.0.4 - Container Mod Compatibility & Item Duplication Fix
* Fixed: Item duplication and inventory reset when building or crafting with container-scanning mods (e.g. AzuCraftyBoxes, CraftFromContainers).
* Fixed: Inventory desynchronization between player container component and equipped backpack data.
* Fixed: Prevented container-saving logic from writing to the player character's network ZDO data.
* Minor stability and null-safety improvements during backpack resizing.

### 2.0.3 - Fix API DLL Size
* Fixed: `AdventureBackpacksAPI.dll` size bloat by excluding asset bundles and mod-only source files from API build configuration.

### 2.0.2 - Transpiler Resilience & Mod Compatibility Update
* Overhauled Transpilers for requirement counting and resource consumption (`Player.HaveRequirementItems`, `Player.ConsumeResources`, `InventoryGui.SetupRequirement`) to support mods injecting crafting logic (AzuCraftyBoxes, Valheim Plus, EpicLoot, AzuAutoStore).
* Improved `Humanoid.UpdateEquipmentStatusEffects` transpiler resilience against opcode variations.
* Added defensive null checks across requirement parsing and unequipped item consumption helpers.

### 2.0.1 - ZenDragon ModLib Compatibility
* Added defensive transpiler checks for compatibility with ZenDragon's MobLib.

### 2.0.0 - Valheim 1.0+ Adventure Backpacks
* Updated Adventure Backpacks for Valheim 1.0.
* Updated all Transpilers and Harmony References.
* Fixed: Drop rates now properly account for World Scaling and Level/Star creature ratings.
* Added config settings to adjust drops by Level Factor and World Scaling Factor.

</details>

