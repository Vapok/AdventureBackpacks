# 2.4.12 - Loot Pickup Performance & Stability Fixes
* **Discovery-Check Context Bypass (`Patches/Player.cs`)**:
  * Updated `PlayerHaveRequirementsPatch` (`mode == Player.RequirementMode.IsKnown`), `PlayerHaveRequirementsRecipePatch` (`discover == true`), and `PlayerHaveRequirementItemsPatch` (`discover == true`) to track entry via `out bool __state` and skip `CraftingContext.Enter()` / `Exit()` when evaluating recipe or piece discovery checks.
  * Eliminates thousands of `CraftingContext.ResolveActiveBackpack()` invocations, inventory scans, and `CustomDataManager` lookups per `Player.UpdateKnownRecipesList()` pass during item pickups.
* **Zero-Allocation Backpack & Prefab Resolution (`Assets/Factories/BackpackFactory.cs`, `Assets/Backpacks.cs`, `Extensions/PlayerExtensions.cs`)**:
  * Added `_nonBackpackPrefabIds` (`HashSet<int>`) negative caching in `BackpackFactory.IsBackpackPrefab(GameObject)` so non-backpack item prefabs avoid repeated native Unity `prefab.name` string allocations, clearing and pre-populating caches in `RegisterExternalBackpack` and `CreateAssets`.
  * Replaced LINQ `FirstOrDefault` closure allocation in `Backpacks.TryGetBackpackItemByName` with an O(1) `_backpackTypesSet` check and explicit `foreach` loop.
  * Added `PlayerExtensions.ResolveBackpackComponent` (`info.Get<BackpackComponent>() ?? info.GetOrCreate<BackpackComponent>()`) to avoid redundant `Add<T>` string key allocations in `GetEquippedBackpack`.
  * Removed redundant `IsBackpackEquipped()` double inventory scans prior to `GetEquippedBackpack()` in `CraftFromBackpack`, `StoreToBackpack`, and `InventoryPatches`.
* **Same-Frame Backpack Save Coalescing & Debug Log Gating (`Components/BackpackComponent.cs`, `Patches/Inventory.cs`, `Patches/Humanoid.cs`, `AdventureBackpacks.cs`)**:
  * Guarded interpolated debug log calls in `BackpackComponent` and `InventoryChangedPatch` with `IsDebugLoggingEnabled()` and logged `Value.Length` rather than allocating copies of full Base64 inventory strings.
  * Coalesced same-frame `backpack.Save(...)` and `PropagateOnInventoryChanged(...)` calls via `InventoryPatches.QueuePendingBackpackSync` and `FlushPendingBackpackChanges()` in `AdventureBackpacks.LateUpdate()`, keeping `UpdateTeleportableStatus()` immediate and clearing/flushing pending state on synchronous `BackpackComponent.Save()`, `HumanoidUnequipItemPatch.Prefix`, `PlayerOnDeathPatch.Prefix`, and `PlayerOnDestroyPatch.Postfix`.
* **Sentry Stability Fixes (`Assets/Effects/EffectsBase.cs`, `Patches/Inventory.cs`)**:
  * Extended `InventoryChangedPatch.PropagateOnInventoryChanged` and `RegisterBackpackItems` with null guards for `MessageHud.instance`, `player.m_knownMaterial`, and `player.m_shownTutorials` (resolves `ADVENTUREBACKPACKS-44`).
  * Guarded `player.m_nview == null` before calling `player.IsDead()` in `EffectsBase.IsEffectActive(Humanoid)` (resolves `ADVENTUREBACKPACKS-1C`).

# 2.4.11 - Backpack Transfer & Compatibility Fixes
* **External `Inventory.m_onChanged` Callback Isolation (`Patches/Inventory.cs`)**:
  * Added `InventoryChangedCallbackGuardPatch` on `Inventory.Changed` (`Priority.First` prefix + `Priority.Last` finalizer) targeting backpack inventories (`__instance.IsBackPackInventory()`) with zero-allocation fast-path short-circuiting when `m_onChanged == null` or `m_temoraryInventory` is true.
  * Isolates external third-party `m_onChanged` subscribers (such as leaked anonymous delegates from destroyed `ValheimVehicles.SharedScripts.AmmoController` instances) so they cannot throw mid-transfer and abort `Inventory.MoveItemToThis`, `Inventory.MoveAll`, `Inventory.StackAll`, or `StoreToBackpack.TryStoreItem` (resolves [#214](https://github.com/Vapok/AdventureBackpacks/issues/214) and `ADVENTUREBACKPACKS-3F`).
  * Automatically prunes destroyed `UnityEngine.Object` targets or throwing external delegates via `Delegate.Remove` and logs once (`_hasLoggedOnChangedError`) while preserving healthy subscribers and existing `InventoryChangedPatch.Postfix(Inventory __instance)` signature compatibility.
* **Inventory Sync Null Guards (`Patches/Inventory.cs`)**:
  * Hardened `InventoryChangedPatch.RegisterBackpackItems` and `PropagateOnInventoryChanged` with null guards for `Game.instance`, `Game.instance.GetPlayerProfile()`, `ZoneSystem.instance`, and `Tutorial.instance`, plus guarded one-time error logging (`_hasLoggedPropagateError`) around `player.OnInventoryChanged()` (resolves `ADVENTUREBACKPACKS-44`).

# 2.4.10 - Store Packaging & Dependency Alignment
* **Dual-Flavor Store Build Pipeline**:
  * Updated internalized dependency `Vapok.Valheim.Common` to `3.1032.2`.
  * Added MSBuild `StoreTarget=Hexium` configuration so Thunderstore `Release` builds link the clean public NuGet package while Hexium, Nexus Mods, and GitHub Releases link the guarded `Hexium` build.

# 2.4.9 - Valheim 1.0.32 Update & Stability Fixes
* **Sentry Stability Fixes (`Patches/Inventory.cs`, `Assets/Effects/EffectsBase.cs`, `Features/QuickTransfer.cs`)**:
  * Guarded `InventoryChangedPatch.PropagateOnInventoryChanged` against null `player.m_inventory`, invalid `player.m_nview`, and uninitialized `ObjectDB.instance` (resolves `ADVENTUREBACKPACKS-44`).
  * Added defensive null guards for `BackpackBiome`, `BiomeQualityLevels`, and config entries in `EffectsBase.IsEffectActive(ItemDrop.ItemData)` matching the `Humanoid` overload (resolves `ADVENTUREBACKPACKS-45`).
  * Guarded `QuickTransfer.UseItemPatch.Prefix` against null `item.m_shared`, null inventory backing lists, and null `m_moveItemEffects.m_effectPrefabs` (resolves `ADVENTUREBACKPACKS-3F`).
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1032.1.
  * Updated `JotunnLib` to 2.30.3 and aligned game assembly references to Valheim 1.0.32.

# 2.4.8 - Backpack Item Discovery & Valheim 1.0.30 Update
* **Backpack Item Discovery & `Player.OnInventoryChanged` Propagation (`Patches/Inventory.cs`)**:
  * In `InventoryChangedPatch`, added `RegisterBackpackItems` and `PropagateOnInventoryChanged` when saving the equipped backpack inventory (`!player.m_isLoading`).
  * Registers all backpack items via `player.AddKnownItem(item)`, records `item.m_pickedUp` and Valheim 1.0 `PlayerStatType.ItemsPickedUp` / `IncrementStatItemPickup` achievement metrics, triggers first-time Hugin tutorials (`player.ShowTutorial`), and invokes `player.OnInventoryChanged()` with re-entrancy protection (resolves [#212](https://github.com/Vapok/AdventureBackpacks/issues/212), [#213](https://github.com/Vapok/AdventureBackpacks/pull/213)).
  * Added `GetAllPieceTablesPatch.Postfix` on `Inventory.GetAllPieceTables` to include `PieceTable` definitions from tools (such as the Hammer, Hoe, or Cultivator) stored inside the equipped backpack when `Player.UpdateKnownRecipesList()` evaluates build piece unlocks.
  * Added `[HarmonyPrepare]` headless guards to `InventoryChangedPatch` and `GetAllPieceTablesPatch`.
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1030.1.
  * Aligned game assembly references to Valheim 1.0.30.

# 2.4.7 - Valheim 1.0.21 Update & Stability Fixes
* **Bidirectional Model Style Fallback (`VisualPackRegistry.cs`, `BackpackFactory.cs`)**:
  * Added `VisualPackRegistry.HasNativeBundle`, `HasStyleSupport`, and `ResolveEffectiveStyle` to verify embedded resource and visual pack availability for the requested `ModelStyle` (`Modern` vs `Classic`).
  * Automatically falls back to `Modern` when a backpack is configured as `Classic` without a classic model (such as `BackpackAshlands` and `BackpackDeepNorth`), and falls back to `Classic` when a `Modern` model does not exist.
* **Container Tabs & Inventory Grid Compatibility**:
  * Passed active `Player` instance instead of `null` into `InventoryGrid.UpdateInventory` inside `ContainerTabs.SwitchToBackpack` and `ContainerTabs.SwitchToChest` to prevent `NullReferenceException` in third-party postfixes.
  * Added defensive null guards for `ZInput.instance`, `ConfigRegistry.EnableContainerTabs`, and container transforms in `ContainerTabs` and `InventoryGuiPatches`.
* **Tooltip, QuickTransfer & Effect Hardening**:
  * Hardened `ItemDataGetTooltipPatch.Postfix`, `QuickTransfer.UseItemPatch.Prefix`, `EffectsBase.IsEffectActive`, `Demister.ToggleEffect`, `InventoryGridPatches.UpdateGuiPatch.Prefix`, `Backpacks.PerformYardSale` (`EmtpyInventory`), and `BackpackComponent.Deserialize` against null item/config/grid states, dedicated server null `m_localPlayer` calls, and third-party custom data collisions (`ADVENTUREBACKPACKS-1Z`, `ADVENTUREBACKPACKS-3Q`, `ADVENTUREBACKPACKS-3R`).
  * Eliminated per-frame native `UnityEngine.Object.name` string allocations in `InventoryGridPatches.UpdateGuiPatch.Prefix` by comparing directly against `InventoryGui.instance.m_containerGrid`.
  * Added headless/dedicated server guards to `InventoryGuiPatches.ShowBackpack` and `HideBackpack`.
* **Dependency & Engine Alignment**:
  * Inherited `VapokModBase` to declare `[BepInIncompatibility("IAmOnTheInternetAndItIsScary.NoPopUpsInMyValheim")]`.
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1021.2.
  * Aligned game assembly references to Valheim 1.0.21 and BepInEx 5.4.2360.

# 2.4.6 - Crafting Performance & UI Optimization
* **Hot-Path Crafting Context & Live Backpack Resolution (`Features/CraftingContext.cs`, `Patches/Inventory.cs`)**:
  * Added `ActiveBackpackInventory` and `CanCraftFromBackpack` tracking to `CraftingContext`. On outermost `Enter()` (depth 0 -> 1), resolves the player's equipped backpack `Inventory` reference once and releases it on `Exit()`/`Reset()`.
  * In `CountItemsPatch.Postfix` and `HaveItemPatch.Postfix`, replaced repeated calls to `CraftFromBackpack.CanCraftFromBackpack` with `CraftingContext.CanCraftFromBackpack && CraftingContext.ActiveBackpackInventory != null`.
  * Evaluates live `ActiveBackpackInventory.CountItems(...)` directly on the backpack inventory instance without repeating Jotunn `classKey` reflection, `Assembly.GetName()` allocations, or inventory traversal on every requirement check, reducing per-call cost from ~90 µs to ~0.42 µs (~214x speedup).
  * Retained 100% live inventory checks: item counts are never cached or snapshot, eliminating any risk of shadow inventories, stale counts, or crafting desync when items are moved or pulled by container mods.
* **Zero-Allocation Equipped Items Scanning (`Patches/Inventory.cs`, `Extensions/PlayerExtensions.cs`)**:
  * In `CountItemsPatch.Postfix`, replaced `__instance.GetEquippedItems()` with an in-place loop over `__instance.GetAllItems()` filtering by `item.m_equipped`.
  * In `PlayerExtensions.IsBackpackEquipped`, `IsThisBackpackEquipped`, and `GetEquippedBackpack`, replaced `GetEquippedItems()` calls with non-allocating loops over `GetAllItems()`, eliminating thousands of throwaway heap list allocations per station open and resolving mid-open GC spikes (`GC 0/0/0`).
* **Zero-Allocation Backpack Identification (`Assets/Backpacks.cs`, `Assets/Factories/BackpackFactory.cs`, `Extensions/ItemDataExtensions.cs`)**:
  * Synchronized a cached `HashSet<string> _backpackTypesSet` alongside `Backpacks.BackpackTypes` for O(1) string checks (`Backpacks.IsBackpackType`).
  * Implemented `BackpackFactory.IsBackpackPrefab(GameObject prefab)` backed by `HashSet<GameObject>` pointer checks and cached prefab names, eliminating native Unity C++ `prefab.name` string allocations and LINQ closures in `ItemDataExtensions.IsBackpack`.
* **Single-Pass Station Opening & Double Rebuild Elimination (`Patches/InventoryGui.cs`)**:
  * Implemented `InventoryGuiShowPatch.Prefix` to intercept `container == null && activeGroup == 3` (crafting station open) when `OpenWithCraftingStation` is enabled, sizing the proxy container and assigning `container = backpackContainer` directly before vanilla `Show()` runs.
  * Completely eliminates the secondary full UI and recipe list rebuild previously triggered by postfix `localPlayer.OpenBackpack()`.
  * Added pre-compiled regex evaluation via `CraftFromBackpack.IngredientRegex` and integrated `CraftingContext.CanCraftFromBackpack` in `InventoryGuiSetupRequirementPatch.Postfix`.
* **Production Stability & Sentry Fixes (`AdventureBackpacks.cs`, `Assets/Effects/`, `Patches/Container.cs`, `Assets/Factories/BackpackFactory.cs`, `Patches/InventoryGui.cs`)**:
  * In `AdventureBackpacks.Update`, guarded `ConfigRegistry.HotKeyDrop.Value.MainKey != KeyCode.None` before calling `ZInput.GetKeyDown`, eliminating `ArgumentOutOfRangeException: key: None` when the drop hotkey is unbound.
  * In `ColdResistance.cs` and `FrostResistance.cs`, added null guards for `ObjectDB.instance` and status effects before reading `.m_icon` during startup.
  * In `Patches/Container.cs`, added `[HarmonyPrepare]` headless guard and null-checked `__instance` on `ContainerStackAllPatch`, `ContainerIsOwnerPatch`, `ContainerIsInUsePatch`, and `ContainerCheckAccessPatch`.
  * In `BackpackFactory.ResolveModelBundle` and `BackpackItem.SafeGetTranslation`, added fallback string handling to prevent null configuration section names when encountering malformed community YAML translations.
  * In `Patches/InventoryGui.cs`, added defensive null checks on `ConfigRegistry.OpenWithInventory` and `CloseInventory` in `ShowBackpack` and `HideBackpack`.

# 2.4.5 - Dynamic Portal Restrictions & Inter-Mod Compatibility
* **Dynamic Per-Instance SharedData Teleportability (`Components/BackpackComponent.cs`, `Patches/Inventory.cs`)**:
  * Implemented `EnsureClonedSharedData` to shallow-clone `Item.m_shared` via `MemberwiseClone` only when a backpack's teleportable status differs from its prefab definition, isolating per-item state without mutating global ObjectDB prefabs or causing heap churn on empty packs.
  * Implemented `UpdateTeleportableStatus` and `IsInventoryTeleportable` to evaluate `_backpackInventory.IsTeleportable(false)`. Updates `Item.m_shared.m_teleportable` whenever backpack inventory contents change (`Save()`), load (`Deserialize()`, `FirstLoad()`, `Load()`), or before portal evaluation in `IsTeleportablePatch.IsBackpackTeleportable`.
  * Preserved full inter-mod compatibility with third-party portal modifications (e.g. `PortalRules`, `ProperPortals`, `BossGatedPortals`) by delegating to `Inventory.IsTeleportable(false)` and updating the item's own `m_shared.m_teleportable` so mods querying player inventory items directly observe accurate cargo weight and restriction flags.
  * In `IsInventoryTeleportable`, added null guard for `ZoneSystem.instance` during main menu character preview loading (`FejdStartup.SetupCharacterPreview`), falling back to direct item inspection to avoid unhandled NullReferenceExceptions when `ZoneSystem.instance.GetGlobalKey` is evaluated outside an active world session.

# 2.4.4 - Custom Texture Packs, Visual Overhauls & Controller Fixes
* **Custom Visual Pack System (`VisualPackRegistry.cs`, `BackpackFactory.cs`, `ConfigRegistry.cs`)**:
  * Implemented `VisualPackRegistry` to manage external AssetBundle overrides by pack name, backpack identifier, and model style (`Modern` or `Classic`).
  * Added `Texture Pack` string setting to `ConfigRegistry` per backpack (`Satchel`, `Rugged Backpack`, etc.), populating available options dynamically from `VisualPackRegistry.GetAvailablePacksFor(...)`.
  * In `BackpackFactory.CreateBackpack<T>`, replaced direct bundle loading with `ResolveModelBundle(...)` to query `VisualPackRegistry.TryGetOverride(...)` before falling back to native embedded assets.
  * Added game restart notification via `Player.m_localPlayer.Message` when changing texture pack settings.
* **Public Visual Pack API (`ABAPI.cs`, `Structs.cs`, `Docs/ABAPI_Client.cs`)**:
  * Added `BackpackName` enum (`Meadows`, `BlackForest`, `Swamp`, `Mountains`, `Plains`, `Mistlands`, `Ashlands`, `DeepNorth`) and `BackpackExtensions.ToBackpackId()` to eliminate string typos.
  * Added `ABAPI.RegisterVisualBundle(...)`, `ABAPI.HasVisualBundle(...)`, and `ABAPI.GetAvailableVisualPacks(...)` overloads supporting both `BackpackName` enum and raw string identifiers.
  * Updated zero-dependency client wrapper `Docs/ABAPI_Client.cs` and `AdventureBackpacks.HD/API/ABAPI_Client.cs` with matching delegates and overloads.
* **Official Reference Texture Pack (`AdventureBackpacks.HD/`)**:
  * Built `AdventureBackpacks.HD` companion plugin (`vapok.mods.adventurebackpackshd`) registering 14 2K upscaled AssetBundles under the `"Native HD"` pack name.
  * Added release staging targets and packaging scripts for Thunderstore and Nexus Mods (Optional Files).
* **Gamepad Right Stick Input Fix (`Vapok.Valheim.Common` 3.1020.2)**:
  * Updated internalized `Vapok.Valheim.Common` to `3.1020.2`, replacing deprecated `ZInput.GetJoyRightStick()` with `ZInput.GetJoyRightStickX()` / `ZInput.GetJoyRightStickY()` in `SplashGamepadController.HandleRightStickScrolling`, resolving Sentry issue `ADVENTUREBACKPACKS-31`.

# 2.4.3 - API Patcher Resolution & Mod Interop
* **Internal API Patcher MethodDefinition Invariant (`APIManager/Patcher.cs`)**:
  * In `Patcher.FixupModuleReferences.VisitMethod`, added guard check `!(method is MethodDefinition)` alongside `!(method is MethodSpecification)`.
  * Prevents Mono.Cecil `InvalidCastException: Unable to cast object of type 'Mono.Cecil.TypeReference' to type 'Mono.Cecil.TypeDefinition'` when downstream mods embed and compile copies of `AdventureBackpacks.API.ABAPI` directly into their own assemblies.
  * Rebuilt and synchronized internalized `APIManager.dll` across `References/APIManager/` and project binaries.

# 2.4.2 - 35-Language Translation Updates & Container UI Guard
* **35-Language Localization Parity (`Translations/*.json`)**:
  * Synchronized all 35 Valheim-supported language files with localized item names and descriptions for `vapok_mod_item_backpack_ashlands` (Cinderward Pack) and `vapok_mod_item_backpack_deepnorth` (Frostbound Haversack).
  * Added missing translations for `item_friendlyskeletonwand_spectralshroud_backpack` (Spectral Shroud of Holding) across the remaining 13 language files.
* **Container Header Title Localization Safety (`Features/ContainerTabs.cs`)**:
  * In `ContainerTabs.SwitchToBackpack` and `ContainerTabs.SwitchToChest`, added defensive null check on `Localization.instance` before invoking `Localize()` on container inventory names (`gui.m_containerName.text`), preventing possible NullReferenceExceptions if container switching executes during uninitialized or torn-down UI states.

# 2.4.1 - Container Interaction & Companion Mod Fixes
* **Equipped Backpack Unequip Guard (`Patches/Humanoid.cs`)**:
  * In `HumanoidUnequipItemPatch.Prefix`, corrected container close guard from generic `inventoryGui.IsContainerOpen()` to verify `inventoryGui.m_currentContainer.IsBackpackProxy()`.
  * If an external container is active (`ContainerTabs.HasActiveExternalContainer`), safely switches back to the external chest (`ContainerTabs.SwitchToChest`) and resets tabs rather than closing the active external container.
  * Prevents `InventoryGui.instance.m_currentContainer` from being set to `null` while `InventoryGui.OnSelectedItem` is in the middle of executing item move logic when an equipped backpack is shift-clicked.
* **InventoryGui Finalizer Guard (`Patches/InventoryGui.cs`)**:
  * In `InventoryGuiOnSelectedItem.Finalizer`, added `if (mod == InventoryGrid.Modifier.Drop)` guard around the legacy `Player.m_localPlayer.DropItem` fallback.
  * Prevents unhandled exceptions during item move/transfer actions from inadvertently triggering `DropItem`, `PerformYardSale`, and closing the UI.
* **Container Tabs Null Safety (`Features/ContainerTabs.cs`)**:
  * In `ContainerTabs.SwitchToBackpack` and `ContainerTabs.SwitchToChest`, added defensive null checks on container inventories before querying names or updating grids.
  * In `ContainerTabs.ClearExternalContainer`, added a try-catch and `m_nview != null && m_nview.IsValid()` guard before calling `_cachedExternalContainer.SetInUse(false)`.

# 2.4.0 - Ashlands & Deep North Backpacks, Model Overhaul & Valheim 1.0.20 Alignment
* **Ashlands & Deep North Biome Backpacks (`BackpackAshlands.cs`, `BackpackDeepNorth.cs`)**:
  * Implemented `BackpackAshlands` (Cinderward Pack) with configurable `HeatResistance` reducing lava damage and delaying boiling water damage.
  * Implemented `BackpackDeepNorth` (Frostbound Haversack) with `FrostResistance` and Quality 4 `SecondWindEffect` triggering adrenaline surge on critical health.
* **Modern & Classic Visual Model Architecture (`BackpackFactory.cs`, `BackpackItem.cs`)**:
  * Built standalone embedded AssetBundles for original classic models (`classic_backpack_*`) alongside reworked higher-detail modern assets.
  * Encapsulated asset instantiation in `BackpackFactory.CreateBackpack<T>()`, dynamically resolving target AssetBundles at startup.
  * Registered per-backpack client unsynced `Model Style` configuration (`ConfigRegistry.ModelStyle.Modern` / `ConfigRegistry.ModelStyle.Classic`) under each bag's English section (`[Backpack: Satchel]`, `[Backpack: Rugged Backpack]`, etc.).
  * Added runtime `.SettingChanged` listener alerting players via center HUD message (`Player.m_localPlayer.Message`) and logging that a game restart is required when toggling model styles.
* **Prefab Particle Sanitization (`AssetItem.cs`, `BackpackBlackForest.prefab`)**:
  * Removed legacy `CinderParticles` GameObject and rogue `ParticleSystem` components from Black Forest prefab assets.
  * Added runtime guard `StripUnwantedParticles()` in `AssetItem` to ensure non-target particle emitters never leak into world space.
* **Public Developer API Query (`API/ABAPI.cs`, `Docs/ABAPI_Client.cs`, `Docs/AdventureBackpacksAPI.md`)**:
  * Added `WouldStorePickup(Player player, ItemDrop.ItemData item)` and `WouldStorePickup(Player player, ItemDrop.ItemData item, out Inventory backpackInventory)` to `ABAPI` and `ABAPIClient`.
  * Allows external auto-pickup and magnet mods (such as EvuMagnets) to evaluate whether ground item drops would be accepted into an equipped backpack under active auto-store, inventory overflow, and anti-inception rules without modifying inventory contents or mutating state.
  * Synchronized integration documentation in `Docs/API_INTEGRATION.md` and `AGENTS.md` with official replacement guidance replacing unsafe reflection into `StoreToBackpack.ShouldStoreToBackpack`.
* **Plains Backpack Frost Resistance Progression (`Assets/Items/BackpackItems/BackpackPlains.cs`)**:
  * Restored `EffectsFactory.EffectList[BackpackEffect.FrostResistance].RegisterEffectBiomeQuality(BackpackBiomes.Plains, 1)` default from 3 to 1, aligning default progression with `CapeLox` crafting recipe requirements and preventing loss of mountain frost protection on crafting.
* **Equipment Effect Cache & Quality Refresh (`Patches/Humanoid.cs`)**:
  * In `HumanoidUpdateEquipmentStatusEffectsPatch.Postfix`, updated `AddActiveBackpackEffects` invocation to run unconditionally when a backpack is equipped, ensuring active status effects are properly refreshed when a backpack's quality level is upgraded or modified.
  * Purged stale `SE_vapok_ab_` effects from `Player.m_equipmentStatusEffects` and `SEMan` that are no longer active on the currently equipped backpack.
* **Backpack Tooltip Damage Modifier Rendering (`Patches/ItemDrop.cs`)**:
  * In `ItemDataGetTooltipPatch.Postfix`, added damage modifier resolution supporting `SE_Stats.m_mods` and dynamically evaluating biome quality thresholds (e.g. `FrostResistance`) for crafting recipe previews and inventory tooltips, formatting modifiers under `$item_armor` to match native Valheim cape tooltips.
* **Startup Overview Controller Navigation**:
  * In internalized `Vapok.Valheim.Common` 3.1020.2, added full controller navigation, debounced stick stepping, and focus management to `ModSplashManager`.
* **Dependency & Engine Alignment**:
  * Decoupled legacy standalone `PieceManager` from internalized `Vapok.Valheim.Common` 3.1020.2, eliminating tool category conflicts and respawn NRE loops with custom build tool mods.
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1020.2.
  * Aligned game assembly references to Valheim 1.0.20.

# 2.3.4 - Developer & AI Integration Standards
* **Developer & AI Agent Guidelines Integration (`AGENTS.md`, `.cursorrules`, `.github/copilot-instructions.md`, `llms.txt`)**:
  * Established open agent standard (`AGENTS.md`) and ecosystem-wide agent instructions defining core invariants: single equipped backpack constraint, anti-inception prohibition (Thor's Inventory Guard), `RemoveItem` multi-context monitoring, and `PerformYardSale` sanctity.
  * Added side-by-side remediation table mapping unsafe internal reflection hacks to strongly typed `ABAPIClient` calls.
* **Sidecar XML Documentation Packaging (`AdventureBackpacks.csproj`)**:
  * Enabled `<GenerateDocumentationFile>` on `Release|AnyCPU` configuration, outputting `AdventureBackpacks.xml`.
  * Updated MSBuild `Copy` target to automatically copy `AdventureBackpacks.xml` alongside `AdventureBackpacks.dll` into the Release staging directory (`Modding/Releases/AdventureBackpacks-Vapok/plugins`).
  * Enriched XML doc comments on `ABAPI` and key API methods with explicit anti-reflection warnings and feature request directions.

# 2.3.3 - Armor Stand & Item Stand Mod Compatibility
* **Armor Stand & Item Stand Protection (`Patches/ArmorStand.cs`, `Patches/ItemStand.cs`)**:
  * In `ArmorStandPatches`, converted `ArmorStandUpdateAttachPatch` from direct boolean assignment (`BypassMoveProtection = true/false`) to re-entrant `AdventureBackpacks.PushBypassMoveProtection()` in `Prefix` and `AdventureBackpacks.PopBypassMoveProtection()` in Harmony `Finalizer` to guarantee depth tracking is safely unwound even on unhandled exceptions.
  * Added `ArmorStandUseItemPatch` targeting `ArmorStand.UseItem(Switch, Humanoid, ItemDrop.ItemData)` with `PushBypassMoveProtection()` in `Prefix` and `PopBypassMoveProtection()` in `Finalizer`, ensuring third-party quick-swap mods (e.g. MySix ArmorStandSwap, SwapGear) executing synchronous equipment swaps within `UseItem` do not trip `Inventory.RemoveItemPrefix` or fire Thor's yard sale.
  * In `ItemStandStandPatches`, mirrored the identical protection model across both `ItemStand.UpdateAttach` and `ItemStand.UseItem(Humanoid, ItemDrop.ItemData)`.
* **Yard Sale Data Serialization & Duplication Prevention (`Assets/Backpacks.cs`)**:
  * In `Backpacks.PerformYardSale(Player, ItemDrop.ItemData, bool, int, bool)`, added `backpack.Save()` immediately following `EmtpyInventory(backpackInventory)` so the emptied backpack inventory state is immediately serialized to `itemData.m_customData["AdventureBackpacks"]`.
  * Eliminates ghost item data retention that previously enabled exponential item duplication if a backpack underwent multiple yard sales or external container swaps.

# 2.3.2 - Controller Binding & Mod Compatibility Improvements
* **Container Tab Gamepad Combination & Context Isolation (`Features/ContainerTabs.cs`, `Patches/Player.cs`, `Configuration/ConfigRegistry.cs`)**:
  * In `ConfigRegistry`, updated `ContainerTabsGamepadButton` default binding to `"JoyRTrigger + JoyRStick"` (RT + R3) and populated `AcceptableValueList<string>` with 25 single buttons and combination strings (`+` syntax) to prevent input conflicts with Quick Stack Store and Inventory Actions while providing comprehensive user customizability.
  * In `ContainerTabs.IsGamepadButtonTriggered(string buttonConfig)`, added multi-button combo parsing: verifies modifier keys (`JoyLTrigger`, `JoyAltKeys`, `JoyRTrigger`, etc.) are held via `ZInput.GetButton()` before evaluating `ZInput.GetButtonDown(mainBtn)`. For single buttons, guards against active triggers and keyboard shift/ctrl modifiers.
  * In `ContainerTabs.IsContainerGroupActive(InventoryGui gui)`, verifies `gui.ActiveGroup == 0` or `gui.m_containerGrid.m_uiGroup.IsActive` so controller tab swapping only triggers when the player is actively interacting with the container grid, preventing tab switching while navigating player inventory slots.
  * Added `PlayerUpdatePatch` in `Patches/Player.cs` with high priority (`[HarmonyPriority(Priority.High)]`) on `Player.Update` to invoke `ContainerTabs.CheckGamepadInput` and consume stick clicks via `ContainerTabs.ResetGamepadButtonStatus`, preventing downstream mod postfixes (such as Quick Stack Store's "Store All") from firing concurrently.
* **UI Mod Compatibility (`Features/ContainerTabs.cs`)**:
  * Cleaned container tab anchoring and layout rebuilder hooks ensuring tab elements align properly without clipping container frames when running ZenUI.
* **HUD Key Hints Multi-Button Formatting (`Features/BackpackKeyHints.cs`)**:
  * In `BackpackKeyHints.SetupHintRow`, resolved missing label text by consolidating gamepad hints into a single `TMP_Text` element when child labels are absent on cloned native button hint prefabs.
  * Added `GetGamepadButtonDisplayName` to decompose combination keybinds (e.g. `JoyRTrigger + JoyRStick`) and resolve native Valheim gamepad `<sprite>` glyph tags for each key part separated by `+`.

# 2.3.1 - Controller Navigation Hotfix
* **Gamepad & Controller Input Safety (`Features/ContainerTabs.cs`, `Features/BackpackKeyHints.cs`)**:
  * In `ContainerTabs.Update`, strictly isolated directional keyboard checks (`KeyCode.LeftArrow`, `KeyCode.RightArrow`, `KeyCode.Comma`, `KeyCode.Period`, `KeyCode.Less`, `KeyCode.Greater`) to `!ZInput.IsGamepadActive()`. When a controller is active, directional inputs are reserved exclusively for native `InventoryGrid` selection navigation and `SplitDialog` slider adjustments, preventing Steam Input / Unity D-Pad arrow emulation from inadvertently switching tabs.
  * Added comprehensive input guards across `SwitchToBackpack`, `SwitchToChest`, `ToggleTab`, and `Update` ensuring tab switching cannot execute while:
    * Trigger or modifier keys are depressed (`JoyLTrigger`, `JoyAltKeys`, `JoyRTrigger`, `LeftShift`, `RightShift`, `LeftControl`, `RightControl`).
    * Modal dialogs are active (`gui.m_splitDialog.gameObject.activeInHierarchy`).
    * Items are being dragged (`gui.m_dragItem != null || gui.m_dragGo != null`).
    * Text input is active (`InventoryGuiPatches.CheckForTextInput()`).
  * In `SwitchToBackpack` and `SwitchToChest`, automatically reset gamepad selection to `(0, 0)` via `gui.m_containerGrid.SetGamepadSelection(new Vector2i(0, 0))` when switching container contexts on a controller.
  * In `BackpackKeyHints`, dynamically query `ZInput.instance.GetBoundKeyString("JoyRStick")` with fallback to `"R3"` for the gamepad HUD tab hint.

# 2.3.0 - Container Tabs, Crafting Auto-Open & HUD Key Hints
* **Chest & Backpack Container Tabs (`Features/ContainerTabs.cs`, `Patches/InventoryGui.cs`, `Configuration/ConfigRegistry.cs`)**:
  * Implemented `ContainerTabs` feature providing interactive `[ Chest ]` and `[ Backpack ]` toggle tabs within `gui.m_container` when opening external containers with an equipped backpack.
  * Preserved vanilla and custom chest titles in `gui.m_containerName`, positioning the tab bar 6px directly below the title header.
  * Added dynamic downward container stretching (`ContainerExtraHeight = 44f`) in `EnsureContainerStretched`: pins the top edge of `gui.m_container` (`anchoredPosition.y -= ContainerExtraHeight * (1f - pivot.y)`) and shifts the `InventoryGrid` direct child downward, keeping item slots fully visible without overlapping the player inventory panel above.
  * Added `RestoreContainerSize` invoked via `ClearExternalContainer` and `Reset` in `InventoryGuiCloseContainerPatch` and `InventoryGuiHidePatch` to return container panel and grid dimensions to native values upon closure.
  * Added keyboard (`LeftArrow` / `RightArrow`) and gamepad (`JoyRStick` / R3) navigation hooks in `ContainerTabs.Update` to cycle between active container and backpack proxy.
  * Added `EnableContainerTabs` configuration entry under `"Local Config"` (default: `true`).
  * In `Patches/Container.cs` (`ContainerInteractPatch`), suppressed backpack open/close hotkeys while interacting with active world containers.
* **Crafting Station Auto-Open (`Patches/InventoryGui.cs`, `Configuration/ConfigRegistry.cs`)**:
  * Added `OpenWithCraftingStation` configuration entry under `"Local Config"` (default: `true`).
  * In `InventoryGuiPatches`, added `InventoryGuiShowPatch` on `InventoryGui.Show(Container, int)` to open the player's equipped backpack alongside crafting stations (`activeGroup == 3`, `container == null`).
  * Added re-entrancy protection flag `_isOpening` to prevent recursion when calling `Show` from within the postfix.
  * Added active UI group overload `PlayerExtensions.OpenBackpack(this Player, InventoryGui, int activeGroup)` to pass active group 3 directly into `instance.Show(backpackContainer, activeGroup)` without losing focus on the station crafting panel.
  * In `InventoryGuiHidePatch.Postfix`, ensured `BackpackIsOpen = false` is cleanly set whenever `InventoryGui.Hide()` is invoked.
* **HUD Key Hints (`Features/BackpackKeyHints.cs`, `Patches/InventoryGui.cs`)**:
  * Added `BackpackKeyHints` module cloning `KeyHints.instance.m_buildHints` to render dedicated bottom-right HUD hints for backpack interactions.
  * Automatically switches binding glyphs dynamically between keyboard (`B`, `Left/Right Arrow`) and controller (`JoyLStick`, `JoyRStick`).
* **35-Language Localization (`Translations/*.json`, `AdventureBackpacks/Translations/English.json`)**:
  * Added localized translation strings for container tabs (`$piece_chestwood`, `$vapok_mod_backpack`, `$vapok_mod_toggle_chest_backpack`) and configuration entries across all 35 supported languages.
* **Status Effect Startup Null-Safety (`Assets/Effects/EffectsBase.cs`)**:
  * In `EffectsBase.SetStatusEffect(string effectName)`, added defensive null-checks for `string.IsNullOrEmpty(effectName)` and `ObjectDB.instance == null` before querying `ObjectDB.instance.GetStatusEffect(...)`, preventing `NullReferenceException` during early startup status effect registration ([ADVENTUREBACKPACKS-2M](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2M)).
* **ABAPI & ABAPIClient Additions (`API/ABAPI.cs`, `Docs/ABAPI_Client.cs`)**:
  * Added `ABAPI.HasActiveExternalContainer()`, `ABAPI.IsViewingBackpackInContainer()`, `ABAPI.ToggleContainerTab()`, `ABAPI.SwitchToChestTab()`, and `ABAPI.SwitchToBackpackTab()` with companion wrapper methods in `ABAPIClient`.
  * Added `ABAPI.IsBackpackOpen()` and `ABAPIClient.IsBackpackOpen()` to query whether the backpack GUI is currently open.
  * Added `ABAPI.OpenBackpack(Player, InventoryGui, int activeGroup)` and companion overload in `ABAPIClient` to support opening backpacks with specific active UI groups.
  * Added `ABAPI.IsOpenWithCraftingStationEnabled()` and `ABAPI.IsOpenWithInventoryEnabled()` with matching client wrapper methods.
  * Retained public XML doc comments (`/// <summary>`) on all new API integration surfaces.

# 2.2.12 - Startup Screen Stability & Dependency Updates
* **Startup Screen Stability**:
  * In `Vapok.Valheim.Common` 3.1017.1, resolved `NullReferenceException` in `ModSplashManager` during startup notice display and component destruction ([ADVENTUREBACKPACKS-2C](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2C), [ADVENTUREBACKPACKS-2B](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2B)).
* **Dependency & Engine Alignment**:
  * Updated internalized dependency `Vapok.Valheim.Common` to 3.1017.1.
  * Aligned game assembly references to Valheim 1.0.17.

# 2.2.11 - Network View Ownership Check Fast-Path Optimization
* **ZNetView IsOwner & InvokeRPC Performance Optimization (`Patches/Container.cs`)**:
  * In `ZNetViewIsOwnerPatch`, added `if (__instance == null || __instance.GetZDO() != null) return true;` as the initial fast path.
  * In vanilla Valheim, `ZNetView.IsOwner()` is invoked thousands of times per frame across active pieces, creatures, characters, and wear components. Previously, evaluating `__instance.gameObject.name.StartsWith(...)` on every call incurred native C++ `get_gameObject` interop and triggered string allocations on Mono's GC heap (~400,000 strings/sec in populated bases), consuming 3–4 ms/frame and inducing stop-the-world garbage collection stutter.
  * Because `AB_BackpackProxy` specifically suppresses `ZNetView.Awake()` and never possesses an initialized `ZDO`, verifying `__instance.GetZDO() != null` short-circuits in <1ns via an in-register pointer comparison for all standard game entities, completely bypassing Unity string allocation.
  * Applied the matching `__instance.GetZDO() != null` fast-path check in `ZNetViewInvokeRpcPatch` and `ZNetViewInvokeRpcWithTargetPatch` on `ZNetView.InvokeRPC` overloads.

# 2.2.10 - Backpack Upgrade & Item Duplication Fix
* **Crafting Upgrade Survival & Yard Sale Protection (`Patches/InventoryGui.cs`)**:
  * In `InventoryGuiDoCraftingPatch`, resolved item duplication during backpack upgrades where `bool survived` incorrectly evaluated to false on successful upgrades due to vanilla's `Inventory.RemoveItem` removing the pre-upgrade `ItemData` reference prior to generating the upgraded item.
  * Added `GridPos` and `ItemName` tracking in `__state` during `Prefix`. In `Postfix`, verifies if the newly created upgraded backpack exists at `GridPos` with matching item identity or across inventory on standard crafting stations before evaluating destruction.
  * Ensures `Backpacks.PerformYardSale` is strictly triggered only when an upgrader station (such as the Forge of Potential) breaks and permanently destroys a backpack without generating a replacement.
  * Automatically invokes `Backpacks.ValidateBackpackInventorySizing` on the new item instance to ensure newly unlocked quality tier dimensions are initialized immediately.
* **Crafting & Inventory Query Null-Safety Hardening (`Patches/Inventory.cs`)**:
  * In `AddItemCraftPatch.Prefix`, added explicit null guards for `Player.m_localPlayer.GetInventory()`, `__instance`, and `ObjectDB.instance` before querying item prefabs, preventing `NullReferenceException` during background additions on dedicated servers ([ADVENTUREBACKPACKS-2F](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2F)).
  * In `CountItemsPatch.Postfix`, added explicit null guards for `__instance` and `Player.m_localPlayer.GetInventory()` before querying equipped items during crafting context, preventing `NullReferenceException` ([ADVENTUREBACKPACKS-2J](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2J)).

# 2.2.9 - UI Input & Transpiler Interoperability Fix
* **InventoryGui.Update Transpiler Hardening (`Patches/InventoryGui.cs`)**:
  * In `InventoryGuiUpdateTranspiler`, updated the pattern-matching anchor for `DetectInputToHide` injection. Previously, the transpiler matched `ZInput.GetKeyDown(KeyCode.Escape)` followed by string literal operand `"Use"`. Replaced the `"Use"` string check with a structural check for `OpCodes.Ldstr` followed by `OpCodes.Call` to `ZInput.GetButtonDown(string)`.
  * Prevents transpiler failure and startup errors when running alongside mods that mutate or replace the vanilla `"Use"` keybind string in `InventoryGui.Update` (such as `Marketplace and Server NPCs`, which replaces `"Use"` with `"None"`).

# 2.2.8 - QuickStackStore & Container Sorting Compatibility
* **Proxy Container Network View Parity & RPC Protection (`Patches/Container.cs`)**:
  * Added `ZNetViewIsOwnerPatch` prefix on `ZNetView.IsOwner()` returning `true` for `AB_BackpackProxy`. Aligns `m_nview.IsOwner()` with existing `Container.IsOwner()` patch so third-party inventory and sorting mods (such as Goldenrevolver's QuickStackStore) that inspect `container.m_nview` instead of `container.IsOwner()` recognize client ownership and sort backpack inventories locally rather than attempting remote RPC routing.
  * Added `ZNetViewInvokeRpcPatch` and `ZNetViewInvokeRpcWithTargetPatch` prefixes on `ZNetView.InvokeRPC` overloads for `AB_BackpackProxy` to suppress RPC transmission on proxy network views without a ZDO, preventing `NullReferenceException` crashes.
* **Biome Configuration & Effect Lookup Hardening (`Assets/Items/BackpackItems/*.cs`)**:
  * Hardened `RegisterConfigSettings()` across `BackpackPlains`, `BackpackMountains`, `BackpackMistlands`, `BackpackBlackForest`, `BackpackMeadows`, and `ExternalBackpack` with explicit `BackpackBiome != null` checks and `EffectsFactory.EffectList.ContainsKey(...)` verification before accessing effect collections, preventing `NullReferenceException` crashes during mod initialization ([ADVENTUREBACKPACKS-21](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-21)).

# 2.2.7 - Deep North Forge of Potential Compatibility & Quality Scaling
* **Forge of Potential Upgrading (`Assets/Factories/BackpackFactory.cs`, `Patches/ObjectDB.cs`, `Assets/Items/AssetItem.cs`, `Assets/Items/BackpackItem.cs`, `Assets/Items/BackpackItems/*.cs`, `Compats/ChebsNecromancy.cs`)**:
  * In `AssetItem.cs`, added `_upgraderIngredients` list, `UpgraderIngredients` property, and `AddUpgraderIngredient(string prefabName, int quantity = 1)`.
  * In `BackpackFactory.cs`, implemented `ApplyUpgraderResources(ObjectDB objectDB)` to iterate registered backpacks and inject `Piece.Requirement` with `m_upgraderResource = true`, `m_amountPerLevel = 0`, and `m_recover = false` onto corresponding recipes in `ObjectDB.m_recipes`.
  * Added `ObjectDBPatches` (`Patches/ObjectDB.cs`) hooking `ObjectDB.CopyOtherDB` and `ObjectDB.Awake` (Priority.Last) to invoke `BackpackFactory.ApplyUpgraderResources(__instance)`.
  * Registered tier-matching Protection Idols (`Upgrader0Armor` through `Upgrader5Armor`) across all built-in, legacy, and compatibility backpack definitions.
* **ABAPI Upgrader Ingredients (`API/Structs.cs`, `Assets/Items/BackpackItems/ExternalBackpack.cs`)**:
  * Added `public readonly List<RecipeIngredient> UpgraderIngredients = new ();` to `ABAPI.BackpackDefinition` with full XML documentation comments.
  * In `ExternalBackpack.cs`, mapped third-party `UpgraderIngredients` directly to internal `AddUpgraderIngredient`.
* **Quality Scaling & Inventory Sizing Protection (`Assets/Backpacks.cs`, `Assets/Items/BackpackItem.cs`)**:
  * In `BackpackItem.GetInventorySize(int quality)`, clamped quality lookup to maximum defined tier (`Math.Min(quality, 4)`) and implemented downward fallback iteration (`for (int q = clampedQuality; q >= 1; q--)`) to prevent unmapped quality tiers from resetting dimensions to 1x1.
  * In `Backpacks.ValidateBackpackInventorySizing`, updated target dimension resolution to call `backpackDefinition.GetInventorySize(currentBackpack.m_quality)` instead of direct `BackpackSize.TryGetValue(m_quality)` lookup, resolving dimension mismatch warnings and preventing inventory reset loops at quality >= 5.
* **Forge of Potential Break Protection & Yard Sale Hardening (`Patches/InventoryGui.cs`, `Assets/Backpacks.cs`)**:
  * In `Assets/Backpacks.cs`, added `PerformYardSale(Player mLocalPlayer, ItemDrop.ItemData itemData, bool backpackOnly, int numberItems, bool skipInventoryCheck)` overload allowing yard sales when an item has already been removed from player inventory due to crafting destruction.
  * In `Patches/InventoryGui.cs` (`InventoryGuiDoCraftingPatch`), added `__state` tracking of upgrading backpack items in `Prefix`. In `Postfix`, detects if an upgrading backpack failed and broke during Forge of Potential processing (`!player.GetInventory().ContainsItem(backpack.Item)`), triggering `Backpacks.PerformYardSale` with `skipInventoryCheck: true` to prevent contents from being permanently deleted.

# 2.2.6 - Mod Developer Integration & Inventory APIs
* **ABAPI Inventory Enumeration (`API/ABAPI.cs`)**:
  * Added `GetAllBackpackInventories(Player player)` returning `List<Inventory>` containing all valid backpack inventories equipped or carried on the specified player.
  * Added `TryGetAllBackpackInventories(Player player, out List<Inventory> backpackInventories)` providing safe boolean try-pattern access for third-party mod integrations.
  * Documented both methods with full XML documentation comments in `API/ABAPI.cs`.
* **Zero-Dependency Integration Client (`Docs/ABAPI_Client.cs`, `Docs/API_INTEGRATION.md`)**:
  * Provided `ABAPI_Client.cs` standalone drop-in reflection client for mod developers who wish to integrate with Adventure Backpacks without taking a compile-time or distribution dependency on `AdventureBackpacksAPI.dll`.
  * Implemented cached delegate reflection filtered by assembly name (`assembly.GetName().Name == "AdventureBackpacks"`).
* **Inventory Resize Exception Hardening (`Assets/Backpacks.cs`)**:
  * In `Backpacks.ValidateBackpackInventorySizing`, wrapped `newInventory.MoveAll(currentInventory)` in a `try...catch` and guarded `backpackItem.IsLoadingInventory = false` within a `finally` block. Guarantees that any server or third-party method exceptions during inventory resizing cannot leave the backpack in a permanent loading lock state (resolves Sentry issue [ADVENTUREBACKPACKS-2E](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-2E)).

# 2.2.5 - Portal Interoperability & Crafting Stability
* **Portal Teleportation Interoperability (`Patches/Inventory.cs`, `Patches/Humanoid.cs`)**:
  * In `Patches/Inventory.cs` (`IsTeleportablePatch.IsBackpackTeleportable`), removed hardcoded manual loops over `m_shared.m_teleportable` and `m_toolTier >= 1000`. Simplified method to delegate directly to `bpInventory.IsTeleportable(allowAllItems)`. This allows external portal mods (such as Proper Portals, which transpiles `Inventory.IsTeleportable` to unconditionally return true) and progression mods (such as World Advancement Progression, which dynamically evaluates boss progression keys on inventories) to govern portal behavior on backpack contents uniformly without Adventure Backpacks enforcing preemptive restrictions.
  * In `Patches/Humanoid.cs`, removed `HumanoidIsTeleportablePatch` (`[HarmonyPriority(Priority.VeryLow)]` on `Humanoid.IsTeleportable`). Decoupled character-level portal validation from Adventure Backpacks so third-party mods modifying character or player teleportation rules retain full authority without being overridden.
* **Crafting Item Deduction Hardening (`Features/CraftFromBackpack.cs`)**:
  * In `CraftFromBackpack.DeductBackpackCraftingItem`, wrapped `backpackInventory.RemoveItem(itemName, toConsumeFromBp, itemQuality)` in a defensive `try...catch` block, preventing nested removal exceptions or third-party item hook failures from escaping and aborting craft operations (resolves Sentry issue [ADVENTUREBACKPACKS-22](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-22)).

# 2.2.4 - Backpack Armor & Speed Tuning
* **Backpack Armor Scaling & Configuration (`Assets/Items/BackpackItem.cs`, `Assets/Items/AssetItem.cs`, `Assets/Backpacks.cs`, `Patches/Player.cs`, `Patches/ItemDrop.cs`)**:
  * In `BackpackItem.cs`, implemented `RegisterArmorPerLevel(int defaultValue = 1)` declaring synced configuration entry `Armor Per Level` (0–50 range, order 7) across all backpacks.
  * In `AssetItem.cs` (`ResetPrefabArmor`), dynamically assigns configured `ArmorPerLevel` to `itemData.m_shared.m_armorPerLevel` and `itemData.m_shared.m_armor`.
  * In `Backpacks.cs` (`UpdateStatusEffects`), assigned `itemData.m_shared.m_armorPerLevel` and `itemData.m_shared.m_armor` from `backpack.ArmorPerLevel.Value` so armor values properly re-evaluate during runtime item upgrades and configuration sync.
  * In `Patches/Player.cs`, added `PlayerGetBodyArmorPatch` postfix on `Player.GetBodyArmor()` with `[HarmonyPrepare]` dedicated server exclusion: iterates equipped items on `Player.m_localPlayer` and adds backpack armor to `__result` when the backpack is equipped in a custom or extended inventory slot and not already counted as `m_shoulderItem`.
  * In `Patches/ItemDrop.cs`, added `ItemDataGetTooltipPatch` postfix on `ItemDrop.ItemData.GetTooltip(...)` with `[HarmonyPrepare]` dedicated server exclusion: detects backpacks missing `$item_armor` in generated tooltip string and injects formatted armor and damage modifier text into tooltip layout.
* **Speed Modifier Scaling Control (`Assets/Items/BackpackItem.cs`, `Assets/Items/BackpackItems/*.cs`)**:
  * In `BackpackItem.cs`, implemented `Scale Speed Modifier By Level` configuration entry (`bool`, default: `true`, order 9).
  * In `BackpackItem.cs`, implemented `GetSpeedModifier(int quality)`: divides `SpeedMod.Value / quality` when scaling is enabled, or returns static `SpeedMod.Value` across all quality tiers when disabled.
  * Updated all backpack classes (`BackpackMeadows`, `BackpackBlackForest`, `BackpackSwamp`, `BackpackMountains`, `BackpackPlains`, `BackpackMistlands`, `ExternalBackpack`, `LegacyIronBackpack`, `LegacySilverBackpack`) to assign `itemData.m_shared.m_movementModifier = GetSpeedModifier(quality)`.
* **Dedicated Server & Null Safety Hardening (`Assets/Effects/EffectsBase.cs`, `Assets/Effects/FrostResistance.cs`, `Assets/Effects/ExternalEffect.cs`, `Assets/Effects/TrollArmor.cs`, `Assets/Items/BackpackItems/*.cs`, `Patches/ItemDrop.cs`)**:
  * Added defensive `EnabledEffect == null` checks across `EffectsBase.IsEffectActive(ItemDrop.ItemData)`, `FrostResistance.IsEffectActive(Humanoid)`, `ExternalEffect.HasActiveStatusEffect / IsEffectActive`, and `TrollArmor.IsEffectActive`, resolving Sentry issue [ADVENTUREBACKPACKS-1C](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1C) on dedicated servers.
  * Added `if (Item == null) return;` early return in `BackpackMeadows`, `BackpackBlackForest`, `BackpackMountains`, `BackpackPlains`, and `BackpackMistlands` constructors, resolving [ADVENTUREBACKPACKS-25](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-25).
  * Added `[HarmonyPrepare]` dedicated server exclusion to `ItemDataGetTooltipPatch` in `Patches/ItemDrop.cs`.
* **ABAPI Updates (`API/Structs.cs`, `API/Privates.cs`)**:
  * Added `ArmorPerLevel` and `ScaleSpeedModByQuality` to `ABAPI.BackpackDefinition` with full XML doc comments.

# 2.2.3 - Death & Container Move Hardening
* **Tombstone Recovery & Death Yard Sale Protection (`AdventureBackpacks.cs`, `Patches/Player.cs`, `Patches/Container.cs`, `Patches/Inventory.cs`, `Patches/InventoryGui.cs`, `Assets/Backpacks.cs`)**:
  * In `AdventureBackpacks.cs`, converted `BypassMoveProtection` into a reentrant property backed by an atomic depth counter (`PushBypassMoveProtection()` and `PopBypassMoveProtection()`), guaranteeing nested transfer operations cannot prematurely disable protection.
  * In `Player.cs` (`PlayerOnDeathPatch`), wrapped `Player.OnDeath` in `[HarmonyPrefix]` and `[HarmonyFinalizer]` with `PushBypassMoveProtection` and `PopBypassMoveProtection`, preventing slot unequip operations from triggering yard sales and duplicating items during character death.
  * In `Container.cs`, updated `ContainerTakeAllPatch` with `PushBypassMoveProtection` and `[HarmonyFinalizer]`, and added `ContainerRpcTakeAllResponsePatch` hooking `Container.RPC_TakeAllResponse` to maintain move protection across asynchronous network Take All responses on dedicated servers.
  * In `InventoryGui.cs`, added `InventoryGuiOnTakeAllPatch` on `InventoryGui.OnTakeAll` to protect GUI Take All container transfers.
  * In `Inventory.cs` (`MoveAllPatch`), added move protection push and finalizer pop around `Inventory.MoveAll`.
  * In `Inventory.cs` (`RemoveItemPrefix`), added invariant checks ensuring yard sales are never triggered when `Player.m_localPlayer.IsDead()`, when the item is being removed from an inventory other than the local player's inventory (`__instance != Player.m_localPlayer.GetInventory()`), or when an open non-proxy container is active in `InventoryGui`.
  * In `Backpacks.PerformYardSale`, added early return guards if `BypassMoveProtection` is active, if the player is dead, if the item is not currently in the player's inventory, or if the active container in `InventoryGui` is a `TombStone`.

# 2.2.2 - Dedicated Server Hardening & Stability
* **Portal Teleportation & Inventory Hardening (`Components/BackpackComponent.cs`, `Patches/Inventory.cs`, `Patches/Humanoid.cs`, `Extensions/PlayerExtensions.cs`, `Extensions/ItemDataExtensions.cs`)**:
  * In `BackpackComponent.GetInventory()`, added self-healing deserialization when `_backpackInventory` is null: automatically deserializes stored `Value` (or legacy `OldPluginCustomData`) on demand, preventing uninstantiated backpack inventories from returning null.
  * In `Inventory.cs` (`IsTeleportablePatch`), added `IsBackpackTeleportable` helper: directly inspects items within the backpack's inventory for `!subItem.m_shared.m_teleportable || subItem.m_shared.m_toolTier >= 1000` before evaluating recursive `IsTeleportable`, preventing third-party prefix suppressions or null inventories from bypassing vanilla portal restrictions.
  * In `Patches/Humanoid.cs`, added `HumanoidIsTeleportablePatch` targeting `Humanoid.IsTeleportable` with `[HarmonyPriority(Priority.VeryLow)]`: evaluates equipped and carried backpack contents directly at the character layer when `Player.IsTeleportable` is invoked, acting as the definitive final authority and preventing downstream postfixes from external progression mods from overriding portal restrictions when ores are stored in backpacks.
  * In `PlayerExtensions.cs` (`IsBackpackEquipped`, `IsThisBackpackEquipped`, `GetEquippedBackpack`), added native detection of equipped backpacks via `player.GetInventory().GetEquippedItems()`, providing seamless compatibility with custom equipment slot mods (such as AzuExtendedPlayerInventory) where backpacks are worn in non-shoulder slots.
  * In `ItemDataExtensions.cs` (`IsBackpack`), expanded backpack detection to cross-reference `m_dropPrefab.name` against registered prefab definitions and verify `BackpackComponent` custom data presence, preventing third-party item renaming or localization overrides from causing backpack checks to fail.
* **Cheb's Necromancy Asset & Compatibility Fix (`Features/Utilities.cs`, `Compats/ChebsNecromancy.cs`)**:
  * In `Utilities.LoadAssetBundle`, switched from `AssetUtils.LoadAssetBundle` to `AssetUtils.LoadAssetBundleFromResources(assetBundleFileName, typeof(AdventureBackpacks).Assembly)`, resolving an issue where the embedded `chebsbackpack` asset bundle was looked up as a file on disk and returned null, preventing the Spectral Shroud backpack from registering.
  * In `ChebsNecromancy.SetupNecromancyBackpackUsingApi`, wrapped status effect extraction in a `try...finally` block that calls `assetBundle.Unload(false)`, releasing the bundle metadata and file handle so Cheb's Necromancy can load its own `chebgonaz` AssetBundle without throwing "another AssetBundle with the same files is already loaded" during `OnVanillaPrefabsAvailable`.
* **Dedicated Server Null Guards (`Assets/Backpacks.cs`, `Patches/ItemDrop.cs`)**:
  * In `Backpacks.PerformYardSale`, added explicit null check for `mLocalPlayer == null` before querying active equipment or inventory, preventing `NullReferenceException` on headless dedicated servers during server item drops (resolves Sentry issue [ADVENTUREBACKPACKS-1Z](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1Z)).
  * In `ItemDrop.cs` (`OverrideBackpackWeight`), verified `Player.m_localPlayer != null` before evaluating local player weight modifications on server-spawned items.

# 2.2.1 - Crafting Interoperability & Enchantment Transfer Fix
* **Crafting Resource Consumption Coordination (`Patches/Inventory.cs`, `Features/CraftFromBackpack.cs`)**:
  * Refactored `RemoveItemByNamePatch` on `Inventory.RemoveItem(string, int, int, bool)` to run at `[HarmonyPriority(600)]` while returning `true` with the adjusted remaining player shortage when player inventory contributes to the craft.
  * Added `ProtectEquippedItems`: ensures unequipped items precede equipped items in `playerInventory.m_inventory` without altering grid coordinates (`m_gridPos`), guaranteeing that both downstream observer mods (such as EpicLoot's prefix at Priority 400) and vanilla Valheim consume unequipped materials instead of worn gear.
  * Added `DeductBackpackCraftingItem`: calculates and deducts only the exact shortage needed from the equipped backpack via `backpackInventory.RemoveItem(itemName, toConsumeFromBp, itemQuality)`, triggering external mod hooks on backpack items while delegating player inventory deduction entirely to native vanilla and container-pulling mods.
  * Completely eliminates double-consumption desyncs with `ValheimPlus` and `AzuCraftyBoxes` while ensuring enchantment and socket data cleanly transfer from sacrificed capes to crafted backpacks.
* **Crafting Requirement Display Interoperability (`Patches/InventoryGui.cs`, `Features/CraftFromBackpack.cs`)**:
  * Added `Display Total Ingredient Count` setting (`bool`, default: `true` under `Automation (Local Only)`) to allow toggling the `Available/Required` requirement count display.
  * Added `Ingredient Count Match Pattern` setting (`string`, default: `\d+[/(]\d+` under `Automation (Local Only)`) regex pattern detecting if a third-party mod has already embellished the requirement amount text (e.g. `123/10` or `10(123)`), cleanly yielding label formatting to other mods.
  * Added color non-interference guard: if a third-party mod (such as `NearbyCrafting` / `NearbyContainers`) has already marked a requirement valid (`Color.white`), AdventureBackpacks preserves the white indicator and will not revert it to flashing red.
  * Added companion API accessor `ABAPI.IsDisplayTotalIngredientCountEnabled()`.

# 2.2.0 - Crafting & Container Automation Overhaul
* **Crafting & Building Architecture Refactor (`Features/CraftingContext.cs`, `Features/CraftFromBackpack.cs`)**:
  * Implemented `CraftingContext`: a thread-safe, reentrant scope using `Interlocked` active depth tracking and an `IDisposable` struct scope (`CraftingContext.Scope`).
  * Added external mod suppression management (`CraftingContext.Suppress` / `Unsuppress`) allowing third-party mods to dynamically yield or re-enable backpack crafting injection.
  * Encapsulated material consumption via `CraftFromBackpack.ConsumeCraftingItem` with configurable priority (`PlayerInventoryFirst` vs `BackpackFirst`), strict non-equipped item filtering (`!item.m_equipped`), and fail-safe exception handling.
  * Added dedicated server early-return guards throughout `CraftFromBackpack` and `PlayerExtensions.IsDedicatedOrHeadless()`, completely resolving `ADVENTUREBACKPACKS-V`.
* **Leave One Item In Backpack Safeguard (`Features/CraftFromBackpack.cs`, `Patches/Inventory.cs`, `Patches/Player.cs`)**:
  * Added `Leave One Item In Backpack` setting under `Automation (Local Only)` (default: `true`).
  * In `Inventory.CountItems` and `Inventory.HaveItem` within `CraftingContext`, dynamically reserves 1 unit per item type in the backpack so resource queries see `Mathf.Max(0, count - 1)`.
  * In `CraftFromBackpack.ConsumeFromBackpack`, caps maximum consumable items across matching stacks to `Mathf.Max(0, total - 1)` to prevent consuming the last item.
  * In `Player.GetFirstRequiredItem`, verifies backpack has `> 1` items before nominating backpack resources.
* **Full Inventory Crafting Output Redirection (`Patches/Inventory.cs`)**:
  * Implemented `AddItemCraftPatch` on `Inventory.AddItem(string, int, ...)` with `Priority(First)` active strictly during `CraftingContext`.
  * When crafting an unstackable or space-constrained item while player inventory is full, redirects creation to `CraftFromBackpack.CanCraftOutputToBackpack` before vanilla drops it to the ground.
* **Building HUD & Requirement Interoperability (`Patches/Hud.cs`, `Patches/InventoryGui.cs`, `Patches/Player.cs`)**:
  * Added `HudSetupPieceInfoPatch` wrapping `Hud.SetupPieceInfo` in `CraftingContext` with `[HarmonyPrepare]` dedicated server exclusion, ensuring hammer build piece requirements reflect available backpack resources.
  * Added `InventoryGuiSetupRequirementPatch` with `int.TryParse` fallback guard: formats requirement text as `totalAvailable/requiredAmount` when unformatted, and safely steps back when third-party container mods (e.g. `AzuCraftyBoxes`, `ValheimPlus`) format the string first.
  * Wrapped `InventoryGui.UpdateRecipeList`, `InventoryGui.UpdateRecipe`, `InventoryGui.OnCraftPressed`, `InventoryGui.DoCrafting`, `Player.HaveRequirements`, `Player.HaveRequirementItems`, and `Player.UpdatePlacement` in `CraftingContext`.
* **Personal Automation Settings Migration (`Features/CraftFromBackpack.cs`, `Features/StoreToBackpack.cs`)**:
  * Converted all 6 backpack automation configurations (`Enable Craft From Backpack`, `Enable Craft Output To Backpack`, `Material Consumption Priority`, `Leave One Item In Backpack`, `Enable Auto Store to Backpack`, and `Enable Inventory Overflow To Backpack`) from synced `Server Config` to unsynced `Automation (Local Only)`.
  * Preserved full player autonomy for automation preferences while eliminating unnecessary network sync overhead.
  * Replaced lazy `var` keywords with explicit types across `StoreToBackpack.cs`.
* **API Additions (`API/ABAPI.cs`, `Docs/AdventureBackpacksAPI.md`)**:
  * Added public API methods: `IsCraftFromBackpackEnabled()`, `IsCraftingContextActive()`, `GetConsumptionPriority()`, `IsLeaveOneItemInBackpackEnabled()`, `SuppressNativeCrafting(string)`, and `UnsuppressNativeCrafting(string)`.
  * Updated companion API assembly versioning in `AssemblyInfo.cs` to 2.2.0.0.

# 2.1.13 - Stone Portal & Door Key Compatibility
* **Stone Portal Teleportation (`Patches/Inventory.cs`)**:
  * Updated `IsTeleportablePatch.Postfix` on `Inventory.IsTeleportable` to capture the `bool allowAllItems` parameter from the target method and forward it to `bpInventory.IsTeleportable(allowAllItems)` for both equipped and inventory backpacks.
  * Corrected regression from 2.0.0 where `allowAllItems` was hardcoded to `false`, which improperly blocked players carrying ores/metals in backpacks from teleporting through Stone Portals (`teleport_world_stone`).
* **Door Key Evaluation & World Level Gating (`Patches/Door.cs`)**:
  * Updated `HaveDoorKeyPatch.Postfix` on `Door.HaveKey` to capture `Humanoid player` and `bool matchWorldLevel` parameters.
  * Evaluated key presence against `bpInventory.HaveItem(keyName, matchWorldLevel)`, properly supporting New Game+ world level door key restrictions and evaluating character contexts accurately.
* **Server & Crafting Null Safety (`Features/CraftFromBackpack.cs`, `Patches/Player.cs`)**:
  * Added `PlayerExtensions.IsDedicatedOrHeadless()` early-return guards to `CraftFromBackpack.ConsumeCraftingItem` and `PlayerPatches.ConsumeUnEquippedItems` to prevent headless dedicated server null dereferencing, resolving `ADVENTUREBACKPACKS-V`.

# 2.1.12 - Configuration Sync Update
* **Library Configuration Synchronization (`Vapok.Valheim.Common`)**:
  * Updated internalized `Vapok.Valheim.Common` to 3.21.1015.
  * Resolves dedicated server issue where admin-only synchronized configurations were stuck in `ReadOnly = true` mode, preventing authorized server admins from editing mod settings in `ConfigDrawers`.
  * Synchronizes admin status immediately upon receiving `ZNet.RPC_AdminList`.
* **API Hardening (`API/Privates.cs`)**:
  * Added null safety checks in `Privates.GetBackPackDefinition` when accessing backpack config properties (`WeightMultiplier`, `CarryBonus`, `SpeedMod`, `EnableFreezing`, `BackpackBiome`) and handling null backpack references, resolving `NullReferenceException` in `ADVENTUREBACKPACKS-1S`.

# 2.1.11 - Craft From Backpack Null Safety & Dependency Updates
* **Extended Inventory Cape Desync & Armor Damage Protection (`Patches/Humanoid.cs`, `Patches/Player.cs`)**:
  * Added high-priority prefix to `HumanoidEquipItemPatch` resetting `item.m_equipped = false` during character loading (`Player.Load` -> `EquipInventoryItems`) when `AzuExtendedPlayerInventory` is present, allowing AzuEPI's custom slot interceptor to capture the backpack cleanly without vanilla unequipping `m_shoulderItem`.
  * Added `HumanoidUnequipItemPatch.Postfix` to automatically rebind `player.m_shoulderItem` to any equipped cape if `m_shoulderItem` becomes null after unequipping a backpack.
  * Added `PlayerApplyArmorDamageModsPatch` with dedicated server isolation, ensuring any equipped cape's damage modifiers (e.g. Wolf Cape Frost Resistance) are evaluated if `m_shoulderItem` is null or occupied by a backpack.
* **Craft From Backpack Null Safety (`Features/CraftFromBackpack.cs`)**:
  * Added validation in `ConsumeCraftingItem` checking `item == null || item.m_stack <= 0` across both player and backpack inventory matching enumerations.
  * Resolves `NullReferenceException` in `ADVENTUREBACKPACKS-V` when crafting items concurrently with empty or invalidated inventory elements.
* **Dedicated Server Update Bypass & Null Safety (`AdventureBackpacks.cs`, `Assets/Items/BackpackItem.cs`, `Assets/Factories/EffectsFactory.cs`, `Assets/Effects/EffectsBase.cs`)**:
  * Added early return on headless dedicated servers in `AdventureBackpacks.Update()` and added null-safety to `EffectsFactory.Instance?.ToggleEffects()`, resolving `ADVENTUREBACKPACKS-1Q`.
  * Initialized `BackpackSize = new();` by default and safeguarded dictionary indexer in `RegisterBackpackSize()`, resolving `ADVENTUREBACKPACKS-19`.
  * Cleared `_effectList` and `_allEffects` before registering in `EffectsFactory.RegisterEffects()`, resolving `ADVENTUREBACKPACKS-1N`.
  * Added Unity-safe null guards in `EffectsBase.IsEffectActive()`, resolving `ADVENTUREBACKPACKS-1C`.
* **Dedicated Server Input Detection & Headless Standardization (`Extensions/PlayerExtensions.cs`, `Patches/InventoryGui.cs`)**:
  * Standardized `PlayerExtensions.IsDedicatedOrHeadless()` to use `Jotunn.Managers.GUIManager.IsHeadless()`, removing reliance on `SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null` which failed to detect WindowsPlayer dedicated server environments at plugin startup.
  * Added defensive checks in `InventoryGuiPatches.DetectInputToHide` and `DetectInputToShow` returning `false` when running in dedicated/headless mode or when `ZInput.instance == null`, resolving `ADVENTUREBACKPACKS-11`.
* **Dependency Updates**:
  * Updated internalized `Vapok.Valheim.Common` to 3.20.1015.
  * Updated `JotunnLib` dependency to 2.30.2.

# 2.1.10 - Extended Inventory & Status Effect Fixes
* **Retirement of Destructive Status Removal Interception (`Patches/SEMan.cs`)**:
  * Completely removed `SEManPatches.RemoveStatusEffects` (`SEMan.RemoveStatusEffect` prefix returning `false`).
  * Eliminates aggressive status effect ownership that prevented vanilla Valheim and third-party inventory mods (such as `AzuExtendedPlayerInventory`) from stripping status effects when capes/cloaks (e.g. Feather Cape `SlowFall`) or armor set pieces were unequipped or swapped.
* **Non-Owning Status Effect Monitor (`Patches/Humanoid.cs`)**:
  * Implemented a `[HarmonyPostfix]` monitor on `Humanoid.UpdateEquipmentStatusEffects` restricted strictly to `Player.m_localPlayer`.
  * When a backpack is equipped, validates that all active backpack effects in `EquipmentEffectCache.ActiveEffects` are present in `m_equipmentStatusEffects` and `m_seman`. If missing due to an external mod bypassing or altering the transpiler set, safely applies them without touching or modifying any other equipment status effects.
  * When no backpack is equipped, clears `EquipmentEffectCache.ActiveEffects` and cleans up only internal custom effects (`SE_vapok_ab_*`), leaving vanilla gear status effects completely untouched.
* **Cold Resistance Environmental Interception & Message Loop Fix (`Patches/SEMan.cs`, `Assets/Effects/ColdResistance.cs`)**:
  * Extended `SEManPatches.AddStatusEffectPatch` to intercept `SEMan.s_statusEffectCold` when `ColdResistance` is active during `PlayerUpdateEnvStatusEffectsPatch.IsUpdatingEnvStatusEffects`.
  * Blocks vanilla from adding the `Cold` status effect during environmental ticks (`__result = null; return false;`), preventing the 60 Hz add/remove oscillation loop.
  * Updated `ColdResistance.OnUpdateEnvStatusEffects` to check `seMan.HaveStatusEffect(SEMan.s_statusEffectCold)` before removing existing cold status and passed `quiet: true` to suppress the "You are getting warmer" message. Eliminates HUD message queue flooding and permanently frozen status messages.
* **Code Modernization & Type Discipline (`Features/EquipmentEffectCache.cs`, `Patches/Humanoid.cs`)**:
  * Enforced explicit typing across `EquipmentEffectCache.cs` and `HumanoidPatches`, removing lazy `var` declarations in compliance with workspace engineering rules.
* **Runtime Access & Assembly Compatibility Hardening (`Assets/Items/BackpackItem.cs`, `Assets/Items/AssetItem.cs`, `Extensions/PlayerExtensions.cs`)**:
  * Replaced direct access to private `Localization.m_instance` with the engine-public `Localization.instance` property in `BackpackItem.cs`, resolving `FieldAccessException` reported in Sentry on unpublicized game runtimes.
  * Removed direct calls to the private `ItemDrop.Save()` method from `AssetItem.ResetPrefabArmor()` and `PlayerExtensions.EjectBackpack()`, resolving `MethodAccessException` on unpublicized game runtimes.

# 2.1.9 - Umbrella Water Resistance & Weather Fixes
* **Environmental Status Effect Lifecycle Hooking (`Patches/Player.cs`)**:
  * Implemented `PlayerUpdateEnvStatusEffectsPatch` with `[HarmonyPrepare]` dedicated server isolation.
  * Added `Prefix`, `Postfix`, and `Finalizer` around `Player.UpdateEnvStatusEffects` managing `IsUpdatingEnvStatusEffects` state flag.
  * Executes virtual `EffectsBase.OnUpdateEnvStatusEffects(Player player)` on active backpack effects during the environmental cycle.
* **Umbrella Rain Prevention & Immersion Decoupling (`Patches/SEMan.cs`)**:
  * Added `AddStatusEffectPatch` targeting `SEMan.AddStatusEffect(int, bool, int, float, short)`.
  * When `IsUpdatingEnvStatusEffects` is active and the status effect hash matches `SEMan.s_statusEffectWet`, verifies if the character possesses an active `WaterResistance` backpack effect.
  * If water resistant, blocks rain-applied wetness (`__runOriginal = false`, `__result = null`).
  * Decouples rain application from water submersion (`Character.UpdateWater`), preserving natural swimming wetness while allowing prior wet status timers to tick down cleanly without rain resets.
* **Winter Cold Resistance & Weather Mod Overwrites (`Assets/Effects/ColdResistance.cs`)**:
  * Implemented `OnUpdateEnvStatusEffects(Player player)` in `ColdResistance` to invoke `player.GetSEMan().RemoveStatusEffect(SEMan.s_statusEffectCold, true)`.
  * Neutralizes winter weather overrides from external mods (such as Seasonality's `EnvMan.IsCold` Postfix) while maintaining engine-native cold handling.
* **Retirement of Destructive Environment Overrides (`Patches/EnvMan.cs`)**:
  * Emptied legacy `EnvManIsCold` and `EnvManIsWet` patches.
  * Restores authentic vanilla physics for campfires, structural cover, and ambient drying calculations.
* **Defensive Null-Safety & Headless Server Hardening (`Assets/Items/BackpackItems/BackpackSwamp.cs`, `Assets/Effects/Waterproof.cs`, `AdventureBackpacks.cs`)**:
  * Added defensive null checks around `ObjectDB.instance` and `wet.m_icon` in `Waterproof.LoadExternalStatusEffect`.
  * Added null guards on `Item`, `Item.DropsFrom`, and `BackpackBiome` in `BackpackSwamp`, resolving startup exception [ADVENTUREBACKPACKS-1G](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1G).
  * Updated `AdventureBackpacks.Awake()` to invoke `InitializeBackpacks` immediately when `PlayerExtensions.IsDedicatedOrHeadless()`, resolving headless server initialization stalls caused by missing FejdStartup / UI events.
* **Shared Library Upgrade (`Vapok.Valheim.Common v3.17.1015`)**:
  * Updated `Vapok.Valheim.Common` to `v3.17.1015`, resolving premature `ReadOnly` setting attribute assignments and restoring synchronization hooks with Jotunn config sync and admin status handlers.

# 2.1.8 - Ecosystem Compatibility & Documentation Update
* **ContentsWithin Container Proxy Hook Update (`Compats/ContentsWithin.cs`)**:
  * Updated `ContainerAccessPrefix` to validate container targets using `ContainerPatches.IsBackpackProxy()` instead of obsolete `container.name.Equals("Player(Clone)")`.
  * Guarantees that hover contents inspection from MSchmoecker's `ContentsWithin` correctly identifies and ignores modern `AB_BackpackProxy` child containers attached to players.
* **AzuExtendedPlayerInventory Cape Rendering Fix (`AdventureBackpacks.cs`)**:
  * Replaced static plugin detection with dynamic patch inspection via `BoneReorderAlreadyApplied()`.
  * Checks whether `VisEquipment.SetShoulderEquipped` has already been patched by an external `BoneReorder` postfix before applying ours.
  * Resolves an issue where capes became invisible when worn alongside a backpack with `AzuExtendedPlayerInventory` installed (PR #189, credit @BaalEvan).
  * Enclosed `BoneReorder.ApplyOnEquipmentChanged` in defensive exception handling to prevent unexpected startup aborts.
* **Documentation & Compatibility Catalogue (`README.md`)**:
  * Updated and verified compatibility entries across modern Valheim mod ecosystem.
  * Separated and clarified entries for `AzuCraftyBoxes`, `AzuAutoStore`, `AzuExtendedPlayerInventory`, `EquipmentAndQuickSlots` (EAQS), and `ExtraSlots`.
  * Deprecated outdated reference to `AutoSplitStack`.
* **Dedicated Server Hardening & Isolation**:
  * Implemented fail-before-patching via `[HarmonyPrepare]` returning `!PlayerExtensions.IsDedicatedOrHeadless()` across all client-only patch classes:
    * `Features/QuickTransfer.cs` (`OnRightClickItemPatch`, `UseItemPatch`).
    * `Patches/InventoryGui.cs` (`InventoryGuiDoCraftingPrefix`, `InventoryGuiOnSelectedItem`, `InventoryGuiUpdateTranspiler`, `InventoryGuiSetupRequirementPatch`).
    * `Patches/GuiBar.cs` (`GuiBarAwakePatch`).
    * `Patches/InventoryGrid.cs` (`UpdateGuiPatch`).
    * `Patches/Inventory.cs` (`OnDropOutsideItemPatch`, `InventoryGridDropItemPatch`, `HumanoidDropItemPatch`, `UpdateTotalWeightPatch`, `IsTeleportablePatch`).
    * `Patches/Humanoid.cs` (`HumanoidUpdateEquipmentStatusEffectsPatch`, `HumanoidUnequipItemPatch`, `HumanoidEquipItemPatch`).
    * `Patches/EnvMan.cs` (`EnvManIsCold`, `EnvManIsWet`).
    * `Patches/Door.cs` (`HaveDoorKeyPatch`).
    * `Patches/Recipe.cs` (`RecipeGetAmountPatch`).
    * `Patches/SEMan.cs` (`RemoveStatusEffects`).
    * `Patches/FejdStartup.cs` (`FejdStartupAwakePatch`).
  * Prevents Harmony from generating dynamic detours or hooking engine methods on headless/dedicated server instances, completely eliminating detour overhead, client HUD/GUI references, and `MissingMethodException` during character interactions ([ADVENTUREBACKPACKS-14](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-14)).
  * Added dedicated server short-circuit guards to `Compats/AzuCraftyBoxesCompat.cs`, `Compats/ContentsWithin.cs`, `BoneReorder.ApplyOnEquipmentChanged` in `AdventureBackpacks.cs`, and `Features/StoreToBackpack.cs`.
* **Dependency & Reference Synchronization**:
  * Updated `Vapok.Valheim.Common` SDK reference to `v3.16.1015`.
  * Updated `JotunnLib` reference to `v2.30.2`.

# 2.1.7 - Storage & Inventory Mod Compatibility
* **Proxy Container Network View Isolation (`Patches/Container.cs`, `Extensions/PlayerExtensions.cs`)**:
  * Added a dedicated `ZNetView` component to `AB_BackpackProxy` with `ZNetViewAwakePatch` prefix suppressing `Awake()`.
  * Prevents ZDO registration in `ZDOMan` and isolates `container.m_nview` from `Player.m_localPlayer.m_nview`.
  * Resolves Sentry key collision [ADVENTUREBACKPACKS-18](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-18) where external container mods (such as MidgardPlus registering `"MP_SharedOpen2"`, hash `-1559719815`) collided when registering RPCs on proxy container awakes.
* **AzuExtendedPlayerInventory BoneReorder Compatibility (`AdventureBackpacks.cs`)**:
  * Guarded `BoneReorder.ApplyOnEquipmentChanged` against active `Azumatt.AzuExtendedPlayerInventory` installations via `Chainloader.PluginInfos`.
  * Eliminates dual-patching of `VisEquipment.SetHelmetEquipped` that triggered `InvalidProgramException` ([ADVENTUREBACKPACKS-1B](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1B)).
* **Crafting Item Consumption Bounds & Stack Safety (`Features/CraftFromBackpack.cs`, `Patches/Player.cs`)**:
  * Hardened `ConsumeCraftingItem` and `PlayerPatches.ConsumeUnEquippedItems` with explicit typing and null/empty stack guards (`item == null || item.m_stack <= 0`).
  * Resolves `NullReferenceException` and `ArgumentOutOfRangeException` during rapid-click crafting ([ADVENTUREBACKPACKS-V](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-V) and [ADVENTUREBACKPACKS-1A](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1A)).
* **Defensive Config & Effect Null Guards (`Assets/Items/BackpackItem.cs`, `Assets/Effects/EffectsBase.cs`)**:
  * Guarded all `SettingChanged` event subscriptions against null `ConfigEntry` objects in `BackpackItem` ([ADVENTUREBACKPACKS-19](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-19)).
  * Guarded against null `backpack.BackpackBiome` in `EffectsBase.IsEffectActive` ([ADVENTUREBACKPACKS-1C](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-1C)).

# 2.1.6 - Bug Fixes & Slot Mod Compatibility
* **Downstream Reflection Signature Restoration (`Patches/Humanoid.cs`)**:
  * Restored the 1-argument `Prefix(ItemDrop.ItemData __0)` signature on `HumanoidUnequipItemPatch.Prefix`.
  * Downstream ecosystem slot extension mods (specifically `shudnal-ExtraSlotsCustomSlots`) unpatch our Harmony hook and dynamically invoke `HumanoidUnequipItemPatch.Prefix` via reflection with a single `ItemDrop.ItemData` argument during unequip sequences.
  * Resolves an unhandled `TargetParameterCountException` during `Player.CreateTombStone` -> `Humanoid.UnequipAllItems` that aborted tombstone spawning, item dropping, and player respawn timers on character death.
* **Proxy Container Awake Guard & Network View Initialization (`Patches/Container.cs`)**:
  * In `ContainerAwakePatch.Prefix`, initialized `m_nview` (pointing to `Player.m_localPlayer.m_nview`) and `m_inventory` on `AB_BackpackProxy` if null before returning `false`.
  * Resolves Sentry regression [ADVENTUREBACKPACKS-Z](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-Z) where third-party mod postfixes on `Container.Awake` (such as `AzuCraftyBoxes.Patches.ContainerAwakePatch.Postfix`) dereferenced `container.m_nview.IsValid()` before `AddComponent<Container>()` finished returning.

# 2.1.5 - Multi-Player Isolation & Crafting Mod Compatibility
* **AzuCraftyBoxes Dynamic Compatibility Bridge (`Compats/AzuCraftyBoxesCompat.cs` & `Compats/BackpackContainerRealProxy.cs`)**:
  * Implemented decoupled dynamic compatibility for Azumatt's `AzuCraftyBoxes` without compile-time binary dependencies, eliminating `TypeLoadException` risks if the mod is absent or updated.
  * Utilized `System.Runtime.Remoting.Proxies.RealProxy` to dynamically implement `AzuCraftyBoxes.IContainers.IContainer` via a transparent proxy duck-typed at runtime.
  * Injected the transparent proxy into `AzuCraftyBoxes.Util.Functions.Boxes.QueryFrame.Get<Player>` via Harmony postfix, automatically integrating equipped backpack storage into AzuCraftyBoxes' chest radius queries, crafting station consumption (`MiscFunctions.ProcessRequirements`), building piece requirements, and UI count computations (`UiItemBank`).
  * Proxy implementation directly manages `ItemCount`, `ContainsItem`, `ProcessContainerInventory`, `GetInventory`, `GetPosition`, `Save`, `GetPrefabName`, and `RemoveItem`, cleanly decrementing stack counts, saving backpack state, and invoking `backpackInventory.Changed()`.
  * Implemented explicit `Equals`, `GetHashCode`, and `ToString` dispatches on `BackpackContainerRealProxy` alongside reverse iteration deduplication in `AzuCraftyBoxesCompat.QueryFrameGetPostfix`. Prevents duplicate proxy instances from accumulating in Azu's 0.25-second `_cachedAll` list across game frames, eliminating fluctuating/spinning material numbers in the crafting UI.
  * Added fallback postfixes on `UiItemBank.GetTotalAnyQuality` and `GetTotalAtQuality` that activate only if `QueryFrame.Get` fails to bind, guaranteeing accurate crafting requirement counts.
  * Included graceful error trapping and BepInEx log warnings if AzuCraftyBoxes is detected but reflection binding fails.
* **Public Developer API Enhancements & Bug Fixes (`API/ABAPI.cs` & `API/Privates.cs`)**:
  * Fixed boolean inversion in `Privates.GetBackPackDefinitionFromComponent` (`if (!isBackpack || backpack == null) return null;`), resolving a critical bug where `ABAPI.GetEquippedBackpack()` and `ABAPI.GetBackpack()` returned `null` for all default mod backpacks.
  * Added `ABAPI.GetEquippedBackpackInventory(Player player)` and `ABAPI.TryGetEquippedBackpackInventory(Player player, out Inventory inventory)` to provide direct, clean access to the equipped backpack's `Inventory`.
  * Added `ABAPI.GetBackpackInventory(ItemDrop.ItemData itemData)` and `ABAPI.TryGetBackpackInventory(ItemDrop.ItemData itemData, out Inventory inventory)` allowing third-party mods to retrieve backpack inventories directly from inventory items.
* **Multi-Player State Isolation & Dedicated Server Bypass (`Extensions/PlayerExtensions.cs`)**:
  * Removed static `_backpackProxyContainer` field that previously caused multi-player state clobbering across concurrent character instances.
  * Proxies are now stored per-player on a dedicated child GameObject (`AB_BackpackProxy`) parented directly to that player's transform.
  * Added `IsDedicatedOrHeadless()` runtime check (`ZNet.instance?.IsDedicated() == true` or `SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null`) and `player != Player.m_localPlayer` checks ensuring container proxies are never instantiated on dedicated servers or remote multiplayer clients.
  * Introduced `createIfMissing` parameter (default `false`) across `GetBackpackContainerProxy()`. Equipment handling (`Humanoid.EquipItem`), inventory modification listeners (`Inventory.Changed`), and container resizing checks no longer eagerly spawn proxy containers. Proxies are only created when `PlayerExtensions.OpenBackpack()` explicitly requests one for the local player's `InventoryGui`.
  * Fully resolves Sentry crash [ADVENTUREBACKPACKS-Z](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-Z).
* **Early Awake Intercept for Third-Party Container Mods (`Patches/Container.cs`)**:
  * Added `[HarmonyPriority(Priority.First)]` to `ContainerAwakePatch` on `Container.Awake()`. Ensures Adventure Backpacks suppresses vanilla `Container.Awake()` on proxy containers before any third-party mods (such as `AzuAutoStore`) execute their awake patches on the proxy.
* **Defensive Null Safety & Deserialization Hardening (`Components/BackpackComponent.cs`)**:
  * Fixed `NullReferenceException` in `BackpackComponent.Deserialize` ([ADVENTUREBACKPACKS-13](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-13)) by enclosing debug logging inside the `try/catch` block and null-guarding `Item?.m_shared?.m_name` and inventory counts.
  * Added defensive null checks to `CraftFromBackpack.ConsumeCraftingItem` ([ADVENTUREBACKPACKS-V](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-V)).
* **Codebase Cleanliness & Ground Rules Enforcement**:
  * Removed obsolete summary blocks (`/// <summary>`) and paragraph comments across `Features/CraftFromBackpack.cs`, `Features/StoreToBackpack.cs`, and `Extensions/InventoryExtensions.cs`.

# 2.1.4 - Container Proxy Compatibility & Defensive Null Safety
* **External Storage Mod Compatibility & Proxy Virtualization (`Patches/Container.cs`, `Components/BackpackComponent.cs`, `Extensions/PlayerExtensions.cs`)**:
  * Added `[HarmonyPriority(Priority.First)]` to `ContainerSetInUsePatch` on `Container.SetInUse(bool)`. Ensures Adventure Backpacks' intercept runs before third-party container management mods (specifically `AzuAutoStore.Patches.ContainerSetInUseClearWithoutOwnershipPatch`), suppressing the call chain and preventing `NullReferenceException` when closing or updating the backpack container.
  * In `PlayerExtensions.GetBackpackContainerProxy()`, assigned `_backpackProxyContainer.m_nview = player.m_nview` and changed default proxy container name from generic `$piece_container` to `"Backpack"`. Ensures any external mod inspecting `container.m_nview` evaluates cleanly against the player's network view without null dereferences.
  * In `BackpackComponent.UpdateContainerSizing()`, dynamically synchronized `backpackContainer.m_name = Item?.m_shared?.m_name ?? inventory.GetName()`, so open backpack containers accurately identify by their specific backpack item name rather than a generic piece name.
* **Defensive Null Safety & Exception Guards (`Patches/Humanoid.cs`, `Patches/InventoryGui.cs`, `Patches/Player.cs`, `Features/CraftFromBackpack.cs`)**:
  * Added comprehensive `try/catch` handlers and null guards in `HumanoidPatches.UnequipItemPrefix` and `EquipItemPostfix` around scene verification and proxy destruction.
  * Added defensive null checks and `try/catch` error trapping in `InventoryGuiPatches.HideBackpack()`, `ShowBackpack()`, and `DetectInputToHide()` / `DetectInputToShow()` to prevent UI update failures.
  * Added null validation in `PlayerPatches.ConsumeUnEquippedItems` and `CraftFromBackpack.ConsumeCraftingItem` preventing null dereferencing when searching or consuming crafting materials across inventories.

# 2.1.3 - Auto-Store Item Data & Stack Space Null Safety
* **Defensive Stack Space Scanning (`Extensions/InventoryExtensions.cs`, `Features/StoreToBackpack.cs`)**:
  * Implemented `SafeFindFreeStackSpace(this Inventory, string, float)` extension method to replace vanilla `Inventory.FindFreeStackSpace`. Vanilla `FindFreeStackSpace` iterates over `m_inventory` without null-checking items or `item.m_shared`, throwing `NullReferenceException` ([ADVENTUREBACKPACKS-W](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-W)) if an external container or inventory management mod leaves an uninitialized slot or null entry in the backpack inventory.
  * Replaced all calls to `FindFreeStackSpace` in `StoreToBackpack.ShouldStoreToBackpack`, `StoreToBackpack.CanInventoryAccept`, and `StoreToBackpack.TryStoreItem` with `SafeFindFreeStackSpace`.
* **Defensive Item Presence Scanning (`Extensions/InventoryExtensions.cs`, `Features/StoreToBackpack.cs`, `Patches/Player.cs`, `Patches/Door.cs`)**:
  * Implemented `SafeHaveItem(this Inventory, string)` extension method guarding against null items and uninitialized `m_shared` entries.
  * Updated `StoreToBackpack.ShouldStoreToBackpack` to use `backpackInventory.SafeHaveItem` when evaluating whether to auto-store.
  * Updated `PlayerPatches.PlayerHaveRequirementsPatch` to use `SafeHaveItem` when checking crafting requirements against player and backpack inventories.
  * Updated `DoorPatches.HaveDoorKeyPatch` to safely evaluate key availability with null-propagation and `SafeHaveItem`.

# 2.1.2 - Player Container Isolation & Ecosystem Compatibility
* **Player Root Container De-Pollution (`Patches/Player.cs`, `Patches/Humanoid.cs`)**:
  * Removed `PlayerAwakePatch` which added a `Container` component directly to `Player.gameObject`.
  * Eliminates component pollution on the root player entity, preventing external container mods (ValheimPlus, AzuCraftyBoxes, ItemDrawers, etc.) and vanilla systems from misidentifying the player character as a world chest or piece container.
* **Dedicated Child Proxy Architecture (`Extensions/PlayerExtensions.cs`)**:
  * Created `GetBackpackContainerProxy(this Player)` to host the `Container` component exclusively on a dedicated child GameObject (`AB_BackpackProxy`) parented under `player.transform`.
  * Added transform hierarchy verification (`_backpackProxyContainer.transform.parent == player.transform`) to ensure stale proxy instances are discarded across player deaths, respawns, or character switches.
  * Added `DestroyBackpackContainerProxy(this Player)` to cleanly destroy the proxy GameObject and reset references upon unequipping backpacks or player death (`Player.UnequipDeathDropItems`).
* **Container Proxy Virtualization Patches (`Patches/Container.cs`)**:
  * Added `ContainerSetInUsePatch` on `Container.SetInUse(bool)` to suppress vanilla execution for `IsBackpackProxy()`, preventing `NullReferenceException` crashes caused by `m_nview.IsOwner()` on proxies without a `ZNetView` during `InventoryGui.UpdateContainer()` and `InventoryGui.CloseContainer()`.
  * Added `ContainerTakeAllPatch` on `Container.TakeAll(Humanoid character, ref bool __result)` matching vanilla parameter names, delegating item transfers from backpack to player inventory, and setting `__result = true;`.
  * Added `ContainerLoadPatch` on `Container.Load(ref bool __result)` and `ContainerSavePatch` on `Container.Save()` to prevent attempts to serialize or deserialize backpack proxy inventories into the player ZDO.
  * Added `ContainerAwakePatch` on `Container.Awake()` to suppress RPC registrations and repeating `CheckForChanges` polling on the proxy.
  * Added `ContainerIsOwnerPatch` (`__result = true;`), `ContainerIsInUsePatch` (`__result = false;`), `ContainerCheckAccessPatch` (`__result = true;`), and `ContainerStackAllPatch` to cleanly virtualize container UI behaviors.

# 2.1.1 - Crafting & Container Mod Compatibility
* **Cooperative, Non-Destructive Crafting Requirement Hooks (`Patches/Player.cs`)**:
  * Refactored `PlayerHaveRequirementsPatch` on `Player.HaveRequirements(Piece, Player.RequirementMode)` from a destructive Harmony Prefix (`return false`) to a cooperative, additive `[HarmonyPostfix]`. If vanilla or external container mods (such as **ValheimPlus `CraftFromChest`** or **ItemDrawers**) already satisfy the piece requirement (`__result == true`), the postfix exits immediately without interference. Only when `__result == false` does it check if the equipped backpack inventory satisfies any remaining shortfall.
  * Refactored `PlayerGetFirstRequiredItemPatch` on `Player.GetFirstRequiredItem` from an unconditional destructive Prefix (`return false`) to a cooperative `[HarmonyPostfix]`. If vanilla or an external mod resolves a matching ingredient (`__result != null`), it yields immediately; otherwise, it searches the equipped backpack inventory as a fallback.
  * Refactored `PlayerHaveRequirementItemsPatch` for single-ingredient recipes (`m_requireOnlyOneIngredient`) from a destructive Prefix to a cooperative `[HarmonyPostfix]` that only intervenes when `__result == false`.
* **Crafting Item Consumption & Sentry Bugfix (`Features/CraftFromBackpack.cs` & `Patches/Player.cs`)**:
  * Fixed `NullReferenceException` in `CraftFromBackpack.ConsumeCraftingItem` ([ADVENTUREBACKPACKS-V](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-V)) by adding defensive `x != null && x.m_shared != null` guards and safe `string.Equals` checks across all inventory and backpack item LINQ queries.
  * Added matching null-safety checks in `PlayerPatches.ConsumeUnEquippedItems` and `PlayerPatches.AdjustCountIfEquipped`.
* **Auto Store Item Data Null Safety (`Features/StoreToBackpack.cs`, `Assets/Backpacks.cs`, `Extensions/ItemDataExtensions.cs`)**:
  * Fixed `NullReferenceException` in `StoreToBackpack.TryStoreItem` ([ADVENTUREBACKPACKS-W](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-W)) by adding comprehensive null checks in `ItemDataExtensions.IsBackpack`, `Backpacks.TryGetBackpackItem`, and `StoreToBackpack.TryStoreItem` before querying `m_shared` properties or stack sizes.
  * Added null-safe empty slot calculation guarding against null `backpackInventory.m_inventory`.
* **Equipment & Scene Transition Guards (`Patches/Humanoid.cs`)**:
  * Fixed `NullReferenceException` in `Humanoid.UnequipItem` and `Humanoid.EquipItem` ([ADVENTUREBACKPACKS-S](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-S)) by verifying `__instance == Player.m_localPlayer` before executing player-specific backpack unequip operations and guarding scene name checks.
* **Community Translation Error Handling (`Assets/Items/BackpackItem.cs`)**:
  * Wrapped localization translation fetching in `SafeGetTranslation` to catch unhandled `SemanticErrorException` crashes ([ADVENTUREBACKPACKS-A](https://vapok-gaming.sentry.io/issues/ADVENTUREBACKPACKS-A)) caused by malformed community YAML/JSON translation files.
* **Inventory Crafting Consumption Coordination (`Patches/Inventory.cs`)**:
  * Refactored `RemoveItemByNamePatch` on `Inventory.RemoveItem(string, int, int, bool)` to remove `[HarmonyPriority(Priority.First)]` and allow partial consumption delegation. If `ConsumeCraftingItem` cannot completely fulfill the required amount, `amount` is updated to `remaining` and the call proceeds to vanilla/external container managers (`return true`) instead of destructively swallowing the removal.

# 2.1.0 - Craft From Backpack & Auto Store To Backpack
* **Craft From Backpack (`Features/CraftFromBackpack.cs`)**:
  * Implemented `CraftFromBackpack` feature allowing placeable building (hammer) and crafting stations to consider items in the equipped backpack.
  * Added Harmony Prefix on `Player.HaveRequirements(Piece, Player.RequirementMode)` to include equipped backpack inventory items when checking building requirements.
  * Updated `PlayerPatches.AdjustCountIfEquipped` to add items present in the equipped backpack inventory (supporting quality-specific checks), feeding directly into existing `Player.HaveRequirementItems` and `InventoryGui.SetupRequirement` transpilers so recipe requirements and HUD counts reflect backpack inventory.
  * Updated `PlayerPatches.ConsumeUnEquippedItems` and `CraftFromBackpack.ConsumeCraftingItem` to pull required resources from Player inventory first (skipping equipped items), then pull any remaining needed amount from the equipped backpack inventory, returning 0 to vanilla `Player.ConsumeResources`.
  * Updated `PlayerPatches.PlayerGetFirstRequiredItemPatch` to check equipped backpack inventory as a fallback for single-ingredient recipes.
  * Added Harmony Prefix on `Inventory.RemoveItem(string, int, int, bool)` during active crafting (`IsDoingCrafting`) to route through `CraftFromBackpack.ConsumeCraftingItem`.
  * Added server-synced configurations: `Enable Craft From Backpack` and `Enable Craft Output To Backpack` under `Server Config`.
* **Auto Store To Backpack (`Features/StoreToBackpack.cs`)**:
  * Implemented `StoreToBackpack` feature allowing picked up, looted, or gained items to store automatically into the equipped backpack if the backpack already has $\ge 1$ of that item and has available space.
  * Added overflow protection: if the player inventory is full and the equipped backpack is empty or has space, incoming items automatically store into the backpack instead of triggering "Inventory Full" (`$msg_noroom`) feedback.
  * Added Harmony Prefix on `Inventory.CanAddItem(ItemDrop.ItemData, int)` on the player inventory to return `true` when `StoreToBackpack.ShouldStoreToBackpack` allows the item or when crafting output overflows into the backpack, enabling `Player.AutoPickup`, container loot-all, and crafting station creation when player inventory is full.
  * Updated `InventoryPatches.AddItemPatch` on `Inventory.AddItem(ItemDrop.ItemData)` to route eligible items into `StoreToBackpack.TryStoreItem`, supporting partial stack storage and falling back to player inventory for remainders or when backpack space is exhausted.
  * Safeguards implemented: strictly excludes backpacks (preventing backpack inception), skips when moving items between containers or when `BackpackIsOpen` in `InventoryGui`, and bypasses during yard sales or quick dropping.
  * Added server-synced configurations: `Enable Auto Store to Backpack` and `Enable Inventory Overflow To Backpack` under `Server Config`.

# 2.0.10 - Fix Recipe Upgrades & Backpack Status Effects
* **Backpack Status Effects & Frost Resistance Initialization (`BackpackComponent` & `FrostResistance`)**:
  * In `BackpackComponent.FirstLoad()` and `BackpackComponent.Load()`, added explicit calls to `Backpacks.UpdateStatusEffects(Item)` when instantiating a new backpack inventory. This ensures that `item.m_shared.m_equipStatusEffect`, armor calculations, carry weight bonuses, speed modifiers, and Troll set bonuses are initialized immediately upon crafting or spawning rather than waiting for a subsequent `Deserialize()` event on game reload.
  * In `FrostResistance.LoadExternalStatusEffect()`, assigned `FrostResistance.EffectMod` (`HitData.DamageModifier.Resistant` for Frost) directly to `SE_vapok_ab_frost_resistance`'s `m_mods`. This guarantees that the buff status effect itself directly grants Frost resistance to the player via `m_seman`, eliminating any desync between the HUD buff icon and actual environmental protection against the Freezing debuff.
* **Vanilla Crafting & Upgrade Fixes (`m_requireOnlyOneIngredient`)**:
  * Added Harmony Prefix on `Player.HaveRequirementItems`:
    * When `recipe.m_requireOnlyOneIngredient` is enabled, explicitly filters out and skips requirements where `neededAmount <= 0` for that quality tier.
    * Resolves vanilla issue where $0 \ge 0$ false-positive match on 0-cost base items (e.g. `CapeFeather` on higher tier upgrades) caused the Craft/Upgrade button to illuminate without actual materials in inventory.
  * Added Harmony Prefix on `Player.GetFirstRequiredItem`:
    * Skips requirements where `neededAmount <= 0`.
    * Iterates item quality starting from valid quality $q = 1$ through `maxQuality` (vanilla started at $j = 0$ returning `null`).
    * Selects unequipped items to prevent equipped gear from being consumed.
  * Added Harmony Prefix on `Recipe.GetAmount`:
    * Added null-safety guard for `singleReqItem != null` prior to calculating quality bonus multipliers, preventing unhandled `NullReferenceException` crashes.
* **Bugfixes & Null Safety Guards**:
  * In `BackpackItem.cs`, added defensive null-conditional checks on Valheim's `Localization.instance` and `Localization.m_instance` during early startup to prevent `NullReferenceException` before game localization is initialized.
  * In `BackpackItem.cs`, imported `Vapok.Common.Shared` to bind directly to internal `ConfigurationManagerAttributes`, preventing runtime `MissingFieldException` on `Category` when third-party configuration managers are present.
  * Added null validation on `Item` before setting `Item.SectionName` in `SetupBackpackDef()`.

# 2.0.9 - General Bugfixes and Splash Window Updates
* **Bugfixes & Null Safety Guards**:
  * Added defensive null checks in `AssetItem` across `GetItemDrop()`, `RegisterShaderSwap()`, `SetPersistence()`, and `ResetPrefabArmor()` to prevent `NullReferenceException` and `ArgumentNullException` during early asset instantiation.
  * Added null validation and defensive `try/catch` error handling in `PlayerExtensions.OpenBackpack()` when retrieving and attaching `Container` components on the player `GameObject`.
  * Guarded `PlayerPatches.AwakePostfix` with defensive `GetComponent<Container>()` checks and `try/catch` handlers.
  * Added defensive exception handling to `InventoryGuiPatches.CheckForTextInput()`.
* **Configuration & Error Reporting**:
  * Added `Send Error Reports` configuration setting (`ConfigRegistry.SendErrorReports`), defaulting to enabled (Opt-Out).
  * Set `Enable Anonymous Telemetry` default to false (Opt-In).
  * Registered `SendErrorReports` with `ModSplashManager`.
* **Vapok.Common Dependency Bump**:
  * Updated internalized dependency to `Vapok.Valheim.Common` 3.12.1014 bringing in-game scrollable Privacy Policy overlay, multi-language localization, and hover data disclaimers.

# 2.0.8 - Jewelcrafting Font Compatibility
* **Compatibility Fix**: Fixed issue where Jewelcrafting packages its own font which was overriding part of a vanilla font, causing the Splash screen to appear blank.
* **Vapok.Common Dependency Bump**: Updated internalized dependency to `Vapok.Valheim.Common` 3.11.1012.

# 2.0.7 - Updated README with Telemetry Information
* **Documentation Update**: Updated the README.md with Anonymous Telemetry and Privacy section per request of mod stores.
* **Vapok.Common Dependency Bump**: Updated internalized dependency to `Vapok.Valheim.Common` 3.9.1012.

# 2.0.6 - Unified Splash Screen & Telemetry Controls
* **ModSplashManager Integration**: Registered Adventure Backpacks with the unified Vapok startup splash screen, including tagline and localization support.
* **Anonymous Telemetry Configuration**: Added local configuration bindings (`Show Splash on Startup`, `Enable Anonymous Telemetry`) to manage opt-in anonymous startup and session reporting.
* **Vapok.Common Dependency Bump**: Updated internalized dependency to `Vapok.Valheim.Common` 3.5.1012.

# 2.0.4 - Container Mod Compatibility & Item Duplication Fix
* Fixed: Item duplication and inventory reset issue when building or crafting with container mods (e.g. AzuCraftyBoxes).
  * Resolved an inventory instance desynchronization where `FirstLoad()` and `Deserialize()` instantiated separate `Inventory` objects.
  * Synchronized the player's equipped container inventory with `_backpackInventory` across loading, deserializing, and resizing.
  * Added fallback reconciliation in `InventoryChangedPatch` to ensure modifications to the equipped container inventory save directly to the backpack's data.
  * Prevented vanilla `Container.Save()` and `Container.Load()` from overwriting or corrupting the player character's network ZDO data.
* Fixed: Missing null check when resizing backpack containers during quality and dimension validation.
* Removed redundant inventory loading calls during resize operations.

# 2.0.3 - Fix API DLL Size
* Fixed: `AdventureBackpacksAPI.dll` size bloat by excluding asset bundles and mod-only source files from API build configuration.

# 2.0.2 - Transpiler Resilience & Mod Compatibility Update
* Overhauled Transpilers for `Player.HaveRequirementItems`, `Player.ConsumeResources`, and `InventoryGui.SetupRequirement`:
  * Migrated requirement counting and resource consumption logic to direct evaluation-stack interception.
  * Dynamically resolves requirement locals from IL rather than relying on strict opcode positions or hardcoded indices.
  * Fixes transpiler patching failures and crashes when running alongside mods that inject crafting/inventory calculation logic (e.g. Valheim Plus CraftFromChest, AzuCraftyBoxes, AzuAutoStore, EpicLoot).
* Made `Humanoid.UpdateEquipmentStatusEffects` transpiler resilient to opcode variations (`Stloc_0`, `Stloc_S`, `Stloc`).
* Added defensive null checks across requirement parsing and unequipped item consumption helpers.

# 2.0.1 - ZenDragon ModLib Compatibility
* Added in defensive transpiler checks to ensure compatibility with ZenDragon's MobLib

# 2.0.0 - Valheim 1.0+ Adventure Backpacks
* Updated Adventure Backpacks for 2.0.0
  * Updated All Transpilers and Harmony References for Valheim 1.0
  * Fixed: Bug on Drops were not taking into account World Scaling and Level/Star rating of creatures.
    * Enhancements:
      * Two New Config Settings
        * Adjust Drops by Level Factor
        * Adjust Drops by World Scaling Factor
  * Tested Extensively without other mods.
    * I DO NOT KNOW IF THERE ARE COMPATIBILITY ISSUES WITH OTHER MODS BUT PLEASE LET ME KNOW <3 XOXO.
  * No New Content in this version, this is to get AB working quickly with 1.0
    * I see you Ashlands. There will be more bags, but wanted to get the initial 1.0 out to get you all rolling.
  * Please inform me of any errors or issues to my GitHub or Discord and I'll respond quickly.

# 1.9.13 - Refreshed Drop Lists & Bugfixes
* Refreshed Drop Lists for All Backpacks
  * All Biome Bosses through Plains now have a drop change by default.
  * Bears, Viles, and other newly introduced mobs have been added to drop lists.
* Fixed: InventoryGrid Index Error when opening a backpack up for the first time upon game load.
  * I am not sure if this error was caused by Adventure Backpacks or another mod compatibility issue, as it seems random when the error occurs.
  * Additionally, swaping backpacks back and forth fixes the inventory grid issue.
  * I have implemented a fix that corrects the InventoryGrid regardless.
* Fixed: Container Prefix Patch incorrectly referencing ArmorStand
* Fixed: A number of areas where possible NRE's could occur.
* Fixed: Effect Registration was happening twice.
* Optimization: Optimized Effect Toggle Handling

# 1.9.12 - External References Updated and Item Duplication Guardrails
* Still getting a few random reports about item duplication, around the yard sale function.
  * I've implemented additional checks and guardrails to see if we can prevent this.
    * This could mean that Thor might strike you down after trying to put a backpack in a backpack, and then nothing happens (and the backpack doesn't move)
    * If you are getting duplication issues, please join my Discord and let me know. Log files are helpful.
* Updating to Vapok.Valheim.Common 2.11.22112
* Updating to Jotunn 2.27.1

# 1.9.11 - Valheim Version Maintenance - Compatibility Note
* Updated to Valheim Version 0.221.12
* ZenUI/ZenModLib Compatibility
  * ZenUI removes the Vanilla InventoryGui.Show() method
  * As a result, a change has been made, that if Show() method is missing, look further up.
    * If another mod removes the vanilla Player.ShowTutorial(), this fix is cooked.

# 1.9.10 - Additional Fixes
* Fixed: Issue when backpack size x or y get set to 0, causes game crash.
* Fixed: Item loss issue when upgrading non-equipped backpacks while having a backpack equipped.
* Fixed: Character Load Failures - Given Key '500' Not Present Key
* Bug Reports That Can't Be Reproduced:
  * Reports on Inventory Clearing on Teleport
    * Tested on XPortal, Advanced Portals, Vanilla Portals (normal and stone), all work for me.
    * Tested with ExtraSlots, and a number of other mods provided, all working..
  * If you come across something that is found, please join my Discord and let me know.

# 1.9.9 - Regression Issue on Backpack Equiping and Upgrades
* Last Update caused a regression issue on backup equiping and upgrading
  * This should fix it.
* Apologies on the many updates. Trying to push out quickly to prevent these stupid issues.
  * Also hopefully this slows down the updates.

# 1.9.8 - Fixing an Item Duping Issue
* Fixed: Item Duping during Backpack Resizing
* Changes
  * Updated Config Hint Text for Multipler. Lot of confusion on this.
    * Setting to 100% basically disables the weight reduction.
      * I see what you are doing out there.
      * Setting to 0% will give you the desired effect.
* API Changes 1.1.0 -> 1.2.0
  * Updated API Dll to .NET 4.8

# 1.9.7 - Item Loss Issue - Update to Dedicated Server Strictness and Wisplight Config Changes
* It has been identified that major item data loss can occur if two clients are on a dedicated server, but only one client has Adventure Backpacks installed. The client without the mod can create dataloss, including the contents of a backpack.
  * To safeguard against this, I have enabled JVL Network Compatibility to enforce that all clients must use Adventure Backpacks.
  * This will require Adventure Backpacks, along with JVL and Yaml mods to be installed on dedicated servers.
  * Additionally all clients and servers must be using the same version as of this update.
* Reorganized Configuration Settings for Wisplight, now found under "Wisplight Client Settings" under the Effect
  * This is prep work for providing similar functionality later on for other effects.
  * This might result in resetting of your client config for these settings.
* Updates to ReadMe

# 1.9.6 - TIL Wisplights are Desired
* Added a new config setting called Wisplight Biome Logic
  * This can be disabled to allow the wisplight to be used in any biome
  * You're welcome schrodingerspsycho <3
* Adjusted Readme to highlight new settings.

# 1.9.5 - More Updates and Enhancements
* Explorers Wisppack Wisplight is Now Togglable
  * Set keybind in config, default is "L" for Light
  * Additionally, Wisplight will automatically be put away when not in Mistland's Biome's.
* Updated AssetBundles to Unity 6.0.0.0
* Revamped Managers to no longer look for ServerSync
  * This has moved all configuration now to Jotunn for managers now.
  * Note: This has reduced some of the "user friendly" fields in Configuration Manager (for now)
* The Trinket slot could be a lot of fun.

# 1.9.4 - Turkish, Upgraded Bag Upgrades, Localization, and Dependency Updates
* Added Turkish Translation thanks to Fahrim!
* Tired of Thor saving your bags?
  * Now upgrade bags with inventory without having your inventory explode.
* Completely revamped Localization System
  * Localizations are now working again.
  * Yes, they were broken. I'm sorry about that.
* Various Dependencies Updated to Current Versions

# 1.9.3 - Fixing Dedicated Server Config Syncing
* A regression issue was introduced when switching to Jotunn preventing servers from dictating configs to clients.
  * This has been resolved.
* Appropriately added the BepInDependency Flags for graceful mod exit if missing dependencies.

# 1.9.2 - Removed ServerSync - Updated to Jotunn
* 1.9.2 - Forgot to actually change Project References (good news it still worked!)
* 1.9.1 - Removed ServerSync and Updated to Jotunn for Config Management
* 1.9.0 - Updated for Valheim 0.221.4

# 1.7.10 - Updates for 0.219.16
* Resolved a Shader Compatibility issue with Blacks7ar's FeatherCollector
* Added a configuration setting to enable/disable the Shader Replacer (requires game restart)

# 1.7.9 - Additional Updates and Bug Fixes
* Updated Changes based on feedback from Pull Requests
* Fixed Bug that removed default effects from Backpacks
* Changed and updated default settings for Frost and Cold Resistances on Backpacks
  * You may need to reset your Cold Resist configs for Cold Resist to show back up on Lox Hide Backpack

# 1.7.8 - Forgot to increment the in-game version to 1.7.7
* In-game version now shows 1.7.8

# 1.7.7 - Updating for Ashland and Bog Witch Updates
* Updates to Valheim 0.219.14
* Updated ItemManager and Piece Manager

# 1.7.6 - Updating for 0.217.38 Valheim
* Fixed error on load.

# 1.7.5 - More Compatibility Support
* Added in Protection Override so that backpacks can be placed on an Item Stand, similar to Armor Stands.
* Added initial ContentsWithin support to prevent backpacks from being previewed. 

# 1.7.4 - One more Drop Bug
* Fixed: Drops were being enabled on world start.

# 1.7.3 - Fixed Configuration Issue
* Fixed the ItemManager issue and now running on new version.
* Drops tested and working as expected.

# 1.7.2 - Fixing Drop Issues
* Reverting to a previous version of ItemManager until I can understand why drops are not working fully.
  * If you having continued issues with drops after updating to this update, you might have reset your Adventure Backpacks configuration file.

# 1.7.1 - Release of the Adventure Backpacks API - Effect and Backpack Creation
* API (v1.1) now supports bringing in custom effects and backpacks
  * [Documentation](https://github.com/Vapok/AdventureBackpacks/blob/main/Docs/AdventureBackpacksAPI.md)
  * [Download ABAPI.DLL from GitHub](https://github.com/Vapok/AdventureBackpacks/releases)
* Cheb's Necromany Backpack Integration converted to API
* Updated to 0.218.28 Valheim
* Upgraded to .net 4.7.2

# 1.7.0 - Release of the Adventure Backpacks API
* Initial Release of the ABAPI.
  * [Documentation](https://github.com/Vapok/AdventureBackpacks/blob/main/Docs/AdventureBackpacksAPI.md)
  * [Download ABAPI.DLL from GitHub](https://github.com/Vapok/AdventureBackpacks/releases)
* Valheim Update 0.217.27
* Upgraded to .net 4.7.2

# 1.6.29 - Multiplayer Issue
* Fixing ServerSync

# 1.6.28 - 0.217.24 Update
* Updates for Valheim 0.217.24

# 1.6.27 - Bug Fix
* Fixed: In a rare case, when a bag is upgraded, and then you die before unequipping your bag, it can potentially lose the contents of the backpack.
  * This is fixed in this version.

# 1.6.26 - Hotfix to address Critical Crashing Bug
* Turns out adding a container on Players, make them interactable which crashes the player object.
  * Disabled the interaction function on containers when the container is Player(Clone)

# 1.6.25 - Container Checking for Mod Compatibility
* Made changes will allow the Container to be recognized as "player built"
  * This is needed to prevent other mods from having to make specific updates for this mod.
  * AzuCraftyBoxes is now fully supported with Adventure Backpacks when using the Equipped Backpack
  * Craft From Containers needs 1 update in order to work (They need to not check for Piece component)
* Fixes a Compatibility issue with Valheim+ Where Transpilers were fighting for attention.

# 1.6.24 - Updates and Compatibilities
* Fixing a Player Load error on Startup when wearing a backpack.

# 1.6.23 - Updates and Compatibilities
* Fixed the Inventory Input Control that was broken.
* Added in logging and warning messages when Transpilers don't patch.
* Added in Container compatibility for mods (like AzuCraftyBoxes) that would access containers. (GitHub Issue #110)
  * This places a Container component on the Player(Clone) that will always contain the inventory of the EQUIPPED backpack
  * This would allow Craft from Containers (assuming no code changes needed on other mods) to access that inventory.
* Added Configuration to Show/Hide the Backpack Status Effect (GitHub Issue #104)
* Added Configuration to give Backpack Status Effect a Custom Name (GitHub Issue #104)

# 1.6.22 - Hildir's Bug Fixing
* Fixes Item Requirement Count Method - Missed 1 method.

# 1.6.21 - Hildir's Bug Fixing
* Fixes Item Requirement Count Method
* Updated Russian Translations

# 1.6.20 - Valheim 0.217.14 Update
* Implements updates needed for Valheim Update Hildir's Request

# 1.6.19 - Valheim 0.216.9 Update
* Implements updates needed for Valheim Update 0.216.9
* Adds in Polish Translations (big thanks to Gryfu and rysson for the collaboration and pull requests)

# 1.6.18 - Cheb's Necromancy Hotfix
* Fixes Cheb's Necromancy Asset Issue
* Put in strong error handling for when this will happen again in the future.

# 1.6.17 - MaxAxe Compatibility Hotfix
* Changes to crafting were assuming unstackable items.
  * Fixed to allow stackable items (that can be equipped) to be removed correctly.

# 1.6.16 - Various Updates
* Crafting bags will no longer allow you to consume equipped cape's.
  * To craft a bag with a cape, and the only one in inventory is equipped, it must be unequipped in order for it to be used.
* Scaled down size and repositioned the Explorer's Wisppack.
* Updated Adventure Backpacks Unity version to 2020.3.45
* Updates codebase to 0.214.300 Valheim References
* Adding CHANGELOG.md to Thunderstore package

# 1.6.15.0 - Controller Support!!!, also some bug fixes.
* Fully Implemented Controller/Gamepad Support.
  * Set bindings in configuration for opening up the backpack and other settings.
* Rebuilt the mechanism for calculating backpack weight. Now uses transpiler.
* Addition Sign and Tame Rename Interaction Fixes
* Open Backpack With Hover now fully works on extended inventory and quick slot grids.
* Open with Inventory now work with Open/Close Backpack with Hover.
