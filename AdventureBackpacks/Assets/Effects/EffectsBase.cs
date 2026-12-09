using System;
using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Items;
using AdventureBackpacks.Components;
using AdventureBackpacks.Configuration;
using AdventureBackpacks.Extensions;
using BepInEx.Configuration;
using Vapok.Common.Managers.Configuration;

namespace AdventureBackpacks.Assets.Effects;

public abstract class EffectsBase
{
    public string EffectName => _effectName;
    public ConfigEntry<bool> EnabledEffect;
    public Dictionary<BackpackBiomes, ConfigEntry<int>> BiomeQualityLevels;

    private string _configSection;
    private string _effectName;
    private string _description;
    private StatusEffect _statusEffect;
    private bool _isSetItemStatusEffect;
    private bool _effectSwitch = true;

    public EffectsBase(string effectName, string effectDesc, bool IsItemSetStatusEffect = false)
    {
        _effectName = effectName;
        _description = string.IsNullOrEmpty(effectDesc) ? "Enables the effect." : effectDesc;
        _configSection = $"Effect: {effectName}";
        _isSetItemStatusEffect = IsItemSetStatusEffect;

        AdventureBackpacks.Waiter.StatusChanged += (_,_)=>LoadStatusEffect();
    }

    public abstract void LoadStatusEffect();

    public virtual StatusEffect GetStatusEffect()
    {
        return _statusEffect;
    }

    public virtual void SetStatusEffect(StatusEffect statusEffect)
    {
        _statusEffect = statusEffect;
    }

    public virtual void SetStatusEffect(string effectName)
    {
        if (string.IsNullOrEmpty(effectName) || ObjectDB.instance == null)
            return;

        _statusEffect = _statusEffect == null ? ObjectDB.instance.GetStatusEffect(effectName.GetStableHashCode()) : _statusEffect;
    }

    public virtual bool HasActiveStatusEffect(Humanoid human, out StatusEffect statusEffect)
    {
        statusEffect = _statusEffect;
        return (statusEffect != null && IsEffectActive(human)) && !_isSetItemStatusEffect;
    }
    public virtual bool HasActiveStatusEffect(ItemDrop.ItemData item, out StatusEffect statusEffect)
    {
        statusEffect = _statusEffect;
        return statusEffect != null && IsEffectActive(item);
    }
    
    public virtual bool IsEffectActive(Humanoid human)
    {
        if (human == null || !(human is Player player) || player == null || player.m_nview == null || player.IsDead())
            return false;

        BackpackComponent equippedBackpack = player.GetEquippedBackpack();
            
        if (equippedBackpack == null || EnabledEffect == null || !EnabledEffect.Value)
            return false;
            
        ItemDrop.ItemData itemData = equippedBackpack.Item;
        if (itemData == null || itemData.m_shared == null || !itemData.TryGetBackpackItem(out BackpackItem backpack) || backpack == null || backpack.BackpackBiome == null)
            return false;

            BackpackBiomes backpackBiome = backpack.BackpackBiome.Value;

            int configQualityForBiome = 0;
            if (BiomeQualityLevels != null)
            {
                foreach (BackpackBiomes enumKeyBit in BiomeQualityLevels.Keys)
                {
                    if ((backpackBiome & enumKeyBit) != 0 && BiomeQualityLevels.TryGetValue(enumKeyBit, out BepInEx.Configuration.ConfigEntry<int> qualityEntry) && qualityEntry != null)
                    {
                        configQualityForBiome = qualityEntry.Value > configQualityForBiome ? qualityEntry.Value : configQualityForBiome;
                    }
                }
            }
            
            if (configQualityForBiome == 0)
                return false;
                
            return itemData.m_quality >= configQualityForBiome;  
    }

    public virtual void ToggleEffect()
    {
        
    }

    public virtual void OnUpdateEnvStatusEffects(Player player)
    {
    }


    // When true, AdventureBackpacks.Assets.Factories.EffectsFactory.ToggleEffects includes this instance each frame.
    // Override and return true only if ToggleEffect does meaningful per-frame work (input, biome edges, etc.).

    public virtual bool RequiresPerFrameToggle => false;
    
    public virtual void ToggleEffectSwitch()
    {
        _effectSwitch = !_effectSwitch;
    }
    
    public virtual void SetEffectSwitch(bool switchValue)
    {
        _effectSwitch = switchValue;
    }
    
    public virtual bool CurrectSwitchSetting()
    {
        return _effectSwitch;
    }

    
    public virtual bool IsEffectActive(ItemDrop.ItemData itemData)
    {
        if (EnabledEffect == null || !EnabledEffect.Value)
            return false;

        if (itemData == null || itemData.m_shared == null || !itemData.TryGetBackpackItem(out BackpackItem backpack) || backpack == null || backpack.BackpackBiome == null)
            return false;

        BackpackBiomes backpackBiome = backpack.BackpackBiome.Value;

        int configQualityForBiome = 0;
        if (BiomeQualityLevels != null)
        {
            foreach (BackpackBiomes enumKeyBit in BiomeQualityLevels.Keys)
            {
                if ((backpackBiome & enumKeyBit) != 0 && BiomeQualityLevels.TryGetValue(enumKeyBit, out BepInEx.Configuration.ConfigEntry<int> qualityEntry) && qualityEntry != null)
                {
                    configQualityForBiome = qualityEntry.Value > configQualityForBiome ? qualityEntry.Value : configQualityForBiome;
                }
            }
        }

        if (configQualityForBiome == 0)
            return false;

        return itemData.m_quality >= configQualityForBiome;
    }
    
    public virtual void RegisterEffectConfiguration()
    {
        BiomeQualityLevels = new();
        
        ConfigSyncBase.SyncedConfig(_configSection, "Effect Enabled", true,
            new ConfigDescription(_description,
                null,
                new ConfigurationManagerAttributes { Order = 1 }),ref EnabledEffect);
        
        //Waiting For Startup
        ConfigRegistry.Waiter.StatusChanged += (_,_) => AdditionalConfiguration(_configSection);
    }

    public virtual void AdditionalConfiguration(string configSection)
    {
        FillBiomeSettings();
        return;
    }
    private void FillBiomeSettings()
    {
        foreach (BackpackBiomes backpackBiome in Enum.GetValues(typeof(BackpackBiomes)))
        {
            RegisterEffectBiomeQuality(backpackBiome,0);
        }
    }
    public void RegisterEffectBiomeQuality(BackpackBiomes biome, int defaultQuality = 0)
    {
        if (biome == BackpackBiomes.None)
            return;
        
        foreach (BackpackBiomes enumKeyBit in Enum.GetValues(typeof(BackpackBiomes)))
        {
            if ((biome & enumKeyBit) != 0)
            {
                ConfigEntry<int> configEntry = null;

                ConfigSyncBase.SyncedConfig(_configSection, $"Effective Quality Level: {enumKeyBit.ToString()}",
                    defaultQuality,
                    new ConfigDescription(
                        "Quality Level needed to apply effect to backpack. Zero disables effect for Biome.",
                        new AcceptableValueRange<int>(0, 5),
                        new ConfigurationManagerAttributes { Order = 2 }), ref configEntry);
                
                var qualityLevel = configEntry;

                if (!BiomeQualityLevels.ContainsKey(enumKeyBit) && qualityLevel != null)
                {
                    BiomeQualityLevels.Add(enumKeyBit, qualityLevel);
                    qualityLevel.SettingChanged += Backpacks.UpdateItemDataConfigValues;
                }
            }
        }
    }
}