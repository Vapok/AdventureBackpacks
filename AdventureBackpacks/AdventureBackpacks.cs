using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using AdventureBackpacks.Assets;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Compats;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using AdventureBackpacks.Features;
using AdventureBackpacks.Patches;
using APIManager;
using BepInEx;
using BepInEx.Bootstrap;
using HarmonyLib;
using JetBrains.Annotations;
using Jotunn.Managers;
using Jotunn.Utils;
using Vapok.Common.Abstractions;
using Vapok.Common.Managers;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Managers.LocalizationManager;
using Vapok.Common.Managers.Splash;
using Vapok.Common.Tools;
using BoneReorder = Vapok.Common.Tools.BoneReorder;
using PrefabManager = ItemManager.PrefabManager;

namespace AdventureBackpacks
{
    [BepInPlugin(_pluginId, _displayName, _version)]
    [BepInIncompatibility("JotunnBackpacks")]
    [BepInDependency(Jotunn.Main.ModGuid)]
    [BepInDependency("com.ValheimModding.YamlDotNetDetector")]
    [BepInDependency("com.chebgonaz.ChebsNecromancy", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.maxsch.valheim.contentswithin", BepInDependency.DependencyFlags.SoftDependency)]
    [NetworkCompatibility(CompatibilityLevel.EveryoneMustHaveMod, VersionStrictness.Patch)]
    public class AdventureBackpacks : VapokModBase, IPluginInfo
    {
        //Module Constants
        private const string _pluginId = "vapok.mods.adventurebackpacks";
        private const string _displayName = "Adventure Backpacks";
        private const string _version = "2.4.12";

        //Interface Properties
        public string PluginId => _pluginId;
        public string DisplayName => _displayName;
        public string Version => _version;
        public BaseUnityPlugin Instance => _instance;

        //Class Properties
        public static ILogIt Log => _log;
        public static bool ValheimAwake;
        public static bool PerformYardSale = false;
        public static bool QuickDropping = false;
        private static bool _bypassMoveProtection = false;
        private static int _bypassMoveProtectionDepth = 0;
        public static bool BypassMoveProtection
        {
            get => _bypassMoveProtection || _bypassMoveProtectionDepth > 0;
            set => _bypassMoveProtection = value;
        }

        public static void PushBypassMoveProtection()
        {
            System.Threading.Interlocked.Increment(ref _bypassMoveProtectionDepth);
        }

        public static void PopBypassMoveProtection()
        {
            if (_bypassMoveProtectionDepth > 0)
            {
                System.Threading.Interlocked.Decrement(ref _bypassMoveProtectionDepth);
            }
        }
        public static Waiting Waiter;
        public static ConfigSyncBase ActiveConfig => _config;

        //Class Privates
        private static AdventureBackpacks _instance;
        private static ConfigSyncBase _config;
        private static ILogIt _log;
        private Harmony _harmony;


        [UsedImplicitly]
        private void Awake()
        {
            _instance = this;

            Patcher.Patch(new[] { "AdventureBackpacks.API" });

            Waiter = new Waiting();

            var localization = LocalizationManager.Instance.GetLocalization();

            LogManager.Init(PluginId, out _log);

            Initializer.LoadManagers(localization, true, true, true, true, false, false, true);

            _config = new ConfigRegistry(_instance);

            PrefabManager.Initalized = true;

            _harmony = new Harmony(Info.Metadata.GUID);
            _harmony.PatchAll(Assembly.GetExecutingAssembly());

            if (Chainloader.PluginInfos.ContainsKey("com.chebgonaz.ChebsNecromancy"))
            {
                ChebsNecromancy.SetupNecromancyBackpackUsingApi();
            }

            if (Chainloader.PluginInfos.ContainsKey("com.maxsch.valheim.contentswithin"))
            {
                ContentsWithin.Awake(_harmony, "com.maxsch.valheim.contentswithin");
            }

            ModSplashManager.Register(new ModSplashDossier(_instance)
            {
                Tagline = "A feature-rich backpack progression system with custom models, effects, and inventory mechanics.",
                ShowOnStartup = ConfigRegistry.ShowSplashOnStartup,
            });
        }


        private void Start()
        {
            Localizer.Waiter.StatusChanged += InitializeBackpacks;

            if (PlayerExtensions.IsDedicatedOrHeadless())
            {
                InitializeBackpacks(null, EventArgs.Empty);
            }

            //Initialized Features
            QuickTransfer.FeatureInitialized = true;
            CraftFromBackpack.FeatureInitialized = true;
            StoreToBackpack.FeatureInitialized = true;
            ContainerTabs.FeatureInitialized = true;
        }

        private void Update()
        {
            if (PlayerExtensions.IsDedicatedOrHeadless())
                return;

            if (Player.m_localPlayer == null || ZNetScene.instance == null)
                return;

            if (PerformYardSale)
            {
                var backpack = Player.m_localPlayer.GetEquippedBackpack();
                if (backpack != null)
                    Backpacks.PerformYardSale(Player.m_localPlayer, backpack.Item);
            }

            if (ConfigRegistry.HotKeyDrop != null && ConfigRegistry.HotKeyDrop.Value.MainKey != KeyCode.None &&
                ConfigRegistry.OutwardMode != null && ConfigRegistry.OutwardMode.Value &&
                (ZInput.GetButton("Forward") || ZInput.GetButton("Backward") || ZInput.GetButton("Left") || ZInput.GetButton("Right")) &&
                ZInput.GetKeyDown(ConfigRegistry.HotKeyDrop.Value.MainKey))
            {
                Player.m_localPlayer.QuickDropBackpack();
            }

            EffectsFactory.Instance?.ToggleEffects();

            InventoryPatches.ProcessItemsAddedQueue();
        }

        private void LateUpdate()
        {
            if (PlayerExtensions.IsDedicatedOrHeadless())
                return;

            InventoryPatches.FlushPendingBackpackChanges();
        }

        public void InitializeBackpacks(object send, EventArgs args)
        {
            if (ValheimAwake)
                return;

            //Register Effects
            var effectsFactory = new EffectsFactory(_log, _config);
            effectsFactory.RegisterEffects();

            //Register Assets
            var backpackFactory = new BackpackFactory(_log, _config);
            backpackFactory.CreateAssets();

            //Setup Backpack Types
            Backpacks.LoadBackpackTypes(BackpackFactory.BackpackTypes());

            if (!PlayerExtensions.IsDedicatedOrHeadless() && !BoneReorderAlreadyApplied())
            {
                try
                {
                    BoneReorder.ApplyOnEquipmentChanged(Info.Metadata.GUID);
                }
                catch (Exception ex)
                {
                    Log?.Warning($"Could not apply bone reordering: {ex.Message}");
                }
            }

            ConfigRegistry.Waiter.ConfigurationComplete(true);

            ValheimAwake = true;
        }

        private static bool BoneReorderAlreadyApplied()
        {
            try
            {
                MethodInfo shoulderVisuals = AccessTools.Method(typeof(VisEquipment), nameof(VisEquipment.SetShoulderEquipped));

                if (shoulderVisuals == null)
                    return false;

                HarmonyLib.Patches patchInfo = Harmony.GetPatchInfo(shoulderVisuals);

                if (patchInfo?.Postfixes == null)
                    return false;

                foreach (Patch postfix in patchInfo.Postfixes)
                {
                    if (postfix.PatchMethod?.DeclaringType?.Name != nameof(BoneReorder))
                        continue;

                    Log?.Info($"Bone reordering already installed by '{postfix.owner}'. Skipping ours.");
                    return true;
                }

                return false;
            }
            catch (Exception ex)
            {
                Log?.Warning($"Could not inspect shoulder visual patches, applying bone reordering anyway: {ex.Message}");
                return false;
            }
        }

        private void OnDestroy()
        {
            _instance = null;
        }

        public class Waiting
        {
            public void ValheimIsAwake(bool awakeFlag)
            {
                if (awakeFlag)
                    StatusChanged?.Invoke(this, EventArgs.Empty);
            }

            public event EventHandler StatusChanged;
        }
    }
}
