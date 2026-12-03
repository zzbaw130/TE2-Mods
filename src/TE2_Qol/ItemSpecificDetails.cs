using System;
using System.Globalization;
using System.Collections.Generic;

namespace TE2_Qol
{
    // 只读取物品原生配置，不执行CanUse/StartUsing，也不修改功能实例的Owner。
    internal static class ItemSpecificDetails
    {
        internal sealed class Data
        {
            internal Weapon Weapon;
            internal Tool[] Tools;
            internal bool Consumable;
            internal float Health,Energy;
            internal string Outfit;
        }
        internal sealed class Weapon
        {internal string Damage;internal float Recovery,Range;}
        internal sealed class Tool
        {internal bool Supported;internal int Durability,Energy,Damage;}
        internal static string Number(float value){return value.ToString("0.##",CultureInfo.InvariantCulture);}
        internal static string Signed(float value){return value>0?"+"+Number(value):Number(value);}
        private static T Function<T>(ItemData item) where T:BaseItemFunctionality
        {
            if(item.m_ItemFunctionalities!=null)foreach(var entry in item.m_ItemFunctionalities)
                if(entry!=null&&entry.m_Functionality is T)return entry.m_Functionality as T;
            return null;
        }
        private static string BaseDamage(float[] values)
        {return values==null||values.Length==0?QolText.N("Text.OnlineState.Unknown"):Number(values[0]);}
        private static Tool Supported(int durability,int stamina,int damage)
        {return new Tool{Supported=true,Durability=durability,Energy=stamina,Damage=damage<0?100:damage};}

        internal static Data Read(ItemData item,IEnumerable<string> outfitUses=null)
        {
            var data=new Data();if(item==null)return data;
            var combat=item.m_CombatData;
            if(item.IsWeapon()&&combat!=null)
            {
                var config=combat.m_CombatConfig;
                data.Weapon=new Weapon{Damage=(config!=null?BaseDamage(config.NormalAttackDamage):QolText.N("Text.OnlineState.Unknown"))+"/"+
                    (config!=null?BaseDamage(config.HeavyAttackDamage):QolText.N("Text.OnlineState.Unknown")),Recovery=combat.m_fRecoveryTime,Range=combat.m_fAttackRange};
            }
            if(item.IsTool())
            {
                var dig=Function<DigFunctionality>(item);var chip=Function<ChipFunctionality>(item);
                var cut=Function<CutFunctionality>(item);var vent=Function<UnscrewFunctionality>(item);
                data.Tools=new[]{dig!=null?Supported(dig.m_ItemDecayPerUse,dig.m_StaminaUsedPerUse,dig.m_DamageDealtPerUse):new Tool(),
                    chip!=null?Supported(chip.m_ItemDecayPerUse,chip.m_StaminaUsedPerUse,chip.m_DamageDealtPerUse):new Tool(),
                    cut!=null?Supported(cut.m_ItemDecayPerUse,cut.m_StaminaUsedPerUse,cut.m_DamageDealtPerUse):new Tool(),
                    vent!=null?Supported(vent.m_ItemDecayPerUse,vent.m_StaminaUsedPerUse,vent.m_DamageDealtPerUse):new Tool()};
            }
            if(item.IsConsumable())
            {
                data.Consumable=true;var consumable=Function<StatChangerFunctionality>(item);
                if(consumable!=null&&consumable.m_StatsToApply!=null)foreach(var change in consumable.m_StatsToApply)
                {
                    if(change==null)continue;
                    if(change.m_TargetAttribute==StatChangerFunctionality.CharacterAttributes.CurrentHealth)data.Health+=change.m_StatChangeModifier;
                    else if(change.m_TargetAttribute==StatChangerFunctionality.CharacterAttributes.CurrentEnergy)data.Energy+=change.m_StatChangeModifier;
                }
            }
            if(item.IsOutfit())data.Outfit=OutfitEffects(item.m_OutfitData,outfitUses);
            return data;
        }
        private static string OutfitEffects(Item_Outfit outfit,IEnumerable<string> uses)
        {
            var effects=new List<string>();
            if(outfit!=null)
            {
                if(outfit.m_ArmourConfig!=null&&outfit.m_ArmourConfig.DamageReduction!=0f)
                    effects.Add(QolText.N("Text.Stats.OutfitDefense")+QolText.Colon+Number(outfit.m_ArmourConfig.DamageReduction*100f)+"%");
                var type=outfit.m_Type;
                if(type==Item_Outfit.OutFitType.Guard||type==Item_Outfit.OutFitType.Medic||type==Item_Outfit.OutFitType.Civilian)
                    effects.Add(QolText.F("Outfit.GuardEffect",QolText.N("Text.Map.Key.Guards")));
                if(type==Item_Outfit.OutFitType.Medic)effects.Add(QolText.F("Outfit.MedicEffect",QolText.N("Text.Map.Infirmary")));
            }
            if(uses!=null)foreach(string effect in uses)if(!string.IsNullOrEmpty(effect)&&!effects.Contains(effect))effects.Add(effect);
            return effects.Count>0?QolText.List(effects.ToArray()):QolText.N("Text.EquipmentStat.OutfitType.None");
        }
        internal static string CraftHeading(bool component,int products)
        {return (component?QolText.Parts(QolText.N("Text.ItemTooltip.Component"),QolText.N("Text.UI.Craft")):QolText.N("Text.UI.Craft"))+QolText.Colon+(products>0?string.Empty:QolText.N("Text.EquipmentStat.OutfitType.None"));}
    }
}
