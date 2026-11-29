using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace TE2_Qol
{
    internal sealed class ItemKnowledgeDetails
    {
        internal ItemData[] Products;
        internal string[] Names;
        internal string Sources;
        internal ItemData[][] Recipes;
        internal string[][] IngredientNames;
    }
    // 只索引原生生成配置，不读取当前背包/工作台物品，不在悬停时扫描场景。
    internal static class ItemKnowledgeCatalog
    {
        private static readonly FieldInfo Containers=AccessTools.Field(typeof(ItemContainerManager),"m_AllItemContainers");
        private static readonly FieldInfo Interactions=AccessTools.Field(typeof(InteractiveObjectManager),"m_InteractiveObjects");
        private static ItemContainerManager _containers;
        private static CraftManager _craft;
        private static VendorManager _vendors;
        private static InteractiveObjectManager _interactions;
        private static ItemManager _items;
        private static ItemKnowledgeIndex _index;
        private static bool _dirty=true,_listening;
        private static readonly Dictionary<int,ItemData> Data=new Dictionary<int,ItemData>();
        private static readonly Dictionary<int,ItemKnowledgeDetails> Details=new Dictionary<int,ItemKnowledgeDetails>();
        private static readonly Dictionary<int,List<ItemData>> OutfitItems=new Dictionary<int,List<ItemData>>();
        internal static void Invalidate(){_dirty=true;}
        internal static void ClearText(){Details.Clear();}
        internal static string[] OutfitUses(int id)
        {
            Ensure();List<ItemData> items;if(!OutfitItems.TryGetValue(id,out items))return new string[0];
            var names=new List<string>();foreach(var item in items)if(item!=null){string name=Name(item);if(!names.Contains(name))names.Add(name);}
            return new[]{names.Count>0?"可配合"+string.Join("、",names.ToArray())+"使用（当前地图）":"可用于伪装逃脱（当前地图）"};
        }
        internal static ItemKnowledgeDetails Get(int id)
        {
            Ensure();ItemKnowledgeDetails result;if(Details.TryGetValue(id,out result))return result;
            var entry=_index.Get(id);var products=new List<ItemData>();var names=new List<string>();
            foreach(int product in entry.Products)
            {
                ItemData item;if(!Data.TryGetValue(product,out item)||item==null)continue;
                products.Add(item);names.Add(Name(item));
            }
            var recipes=new List<ItemData[]>();var ingredientNames=new List<string[]>();
            foreach(var recipe in entry.Recipes)
            {
                var ingredients=new List<ItemData>();var labels=new List<string>();bool complete=true;
                foreach(int ingredient in recipe)
                {
                    ItemData item;if(!Data.TryGetValue(ingredient,out item)||item==null){complete=false;break;}
                    ingredients.Add(item);labels.Add(Name(item));
                }
                if(complete){recipes.Add(ingredients.ToArray());ingredientNames.Add(labels.ToArray());}
            }
            var otherSources=entry.Sources&~ItemSource.Craft;
            result=new ItemKnowledgeDetails{Products=products.ToArray(),Names=names.ToArray(),
                Recipes=recipes.ToArray(),IngredientNames=ingredientNames.ToArray(),
                Sources=otherSources==ItemSource.None&&recipes.Count>0?"无其他已知来源":ItemKnowledgeIndex.Describe(otherSources)};
            Details[id]=result;return result;
        }
        internal static string Name(ItemData item)
        {
            string name;Localization.Get(item.m_ItemLocalizationTag,out name,Localization.GameSupportedLanguages.Unset);
            return string.IsNullOrEmpty(name)||name==item.m_ItemLocalizationTag?item.name:name;
        }
        private static void Ensure()
        {
            var containers=ItemContainerManager.GetInstance();var craft=CraftManager.GetInstance();var vendors=VendorManager.GetInstance();
            var interactions=InteractiveObjectManager.GetInstance();var items=ItemManager.GetInstance();
            if(!_dirty&&_index!=null&&containers==_containers&&craft==_craft&&vendors==_vendors
                &&interactions==_interactions&&items==_items)return;
            _containers=containers;_craft=craft;_vendors=vendors;
            _interactions=interactions;_items=items;
            _index=new ItemKnowledgeIndex();Data.Clear();Details.Clear();OutfitItems.Clear();
            if(!_listening){Localization.OnLanguageChanged+=(Localization.LocalizationEvent)ClearText;_listening=true;}
            var recipes=craft!=null?craft.GetCurrentRecipes():null;
            if(recipes!=null)foreach(var recipe in recipes)
            {
                if(recipe==null||recipe.m_Product==null)continue;Remember(recipe.m_Product);
                var ingredients=new List<int>();
                if(recipe.m_Ingredients!=null)foreach(var item in recipe.m_Ingredients)
                    if(item!=null){Remember(item);ingredients.Add(item.m_ItemDataID);}
                _index.AddRecipe(recipe.m_Product.m_ItemDataID,ingredients);
            }
            var registry=containers!=null?Containers.GetValue(containers) as Dictionary<ItemContainer.ItemContainerType,List<ItemContainer>>:null;
            if(registry!=null)foreach(var pair in registry)foreach(var container in pair.Value)
            {
                if(container==null)continue;
                // 玩家自己的口袋不是其他囚犯的战利品生成点。
                if(container.GetCharacterOwner() is Player&&(pair.Key==ItemContainer.ItemContainerType.Inmate||pair.Key==ItemContainer.ItemContainerType.Guard))continue;
                ItemSource source=Source(pair.Key);
                AddItems(container.m_StartingItems,source);AddItems(container.m_TrackedItems,source);
                AddProcessingSources(container);
                if(container.m_NumberFromGroups<=0||container.m_RandomGroups==null||container.m_RandomPercentages==null)continue;
                int cumulative=0;
                for(int i=0;i<container.m_RandomGroups.Count&&i<container.m_RandomPercentages.Length;i++)
                {
                    int chance=container.m_RandomPercentages[i];
                    bool reachable=chance>0&&cumulative<100&&cumulative+chance>0;cumulative+=chance;
                    var group=container.m_RandomGroups[i];if(reachable&&group!=null)AddItems(group.m_Items,source);
                }
            }
            if(vendors!=null&&vendors.m_MaxItems>0&&vendors.m_PossibleItemSets!=null)
            {
                int cumulative=0;
                foreach(var weighted in vendors.m_PossibleItemSets)
                {
                    if(weighted==null)continue;
                    bool reachable=weighted.chance>0&&cumulative<100;cumulative+=weighted.chance;
                    if(reachable&&weighted.itemGroup!=null)AddItems(weighted.itemGroup.m_Items,ItemSource.Vendor);
                }
            }
            // 钓鱼交互没有加工器容器，直接读取原生交互注册表中的固定奖励类型。
            var interactiveObjects=interactions!=null?Interactions.GetValue(interactions) as List<InteractiveObject>:null;
            if(interactiveObjects!=null)foreach(var interactive in interactiveObjects)
            {
                var fishing=interactive as FishingInteraction;
                if(fishing!=null)AddItem(fishing.m_FishRewardItem,ItemSource.Fishing);
                // 原生伪装逃脱同时校验服装ID与每阶段物品，直接读取当前地图配置。
                var transfer=interactive as MultiStageTransferInteraction;
                var escape=transfer!=null?transfer.m_InteractableItem as CivilianClothesEscapeInteraction:null;
                if(escape!=null&&escape.m_RequiredOutfit!=null)
                {
                    int id=escape.m_RequiredOutfit.m_ItemDataID;List<ItemData> required;
                    if(!OutfitItems.TryGetValue(id,out required))OutfitItems[id]=required=new List<ItemData>();
                    if(escape.m_Stages!=null)foreach(var stage in escape.m_Stages)
                        if(stage!=null&&stage.m_ItemRequired!=null&&!required.Contains(stage.m_ItemRequired))required.Add(stage.m_ItemRequired);
                }
            }
            // 打磨是物品功能定义中的转换，读取原型定义而不是背包里的实例。
            var allowed=items!=null?items.GetAllowedList():null;
            if(allowed!=null)foreach(var item in allowed)
            {
                if(item==null||item.m_ItemFunctionalities==null)continue;
                foreach(var data in item.m_ItemFunctionalities)
                {
                    var sharpening=data!=null?data.m_Functionality as SharpeningFunctionality:null;
                    if(sharpening!=null)AddItem(sharpening.m_SharpenedItemData,ItemSource.Sharpening);
                }
            }
            _dirty=false;
        }
        private static void AddProcessingSources(ItemContainer container)
        {
            // 两类处理器都原生依赖 ItemContainer，沿已注册容器读取即可，不进行场景扫描。
            foreach(var processor in container.GetComponents<ItemProcessorBase>())
            {
                if(processor==null)continue;
                AddItems(processor.GetOutputItemTypes(),processor is CookingItemProcessor?ItemSource.Cooking:ItemSource.Processing);
            }
            foreach(var converter in container.GetComponents<MultistageItemConverter>())
            {
                if(converter==null)continue;
                AddItems(converter.GetPossibleOutputItemTypes(),converter is PlantPatch?ItemSource.Planting:ItemSource.Conversion);
            }
        }
        private static void Remember(ItemData item){if(item!=null)Data[item.m_ItemDataID]=item;}
        private static void AddItem(ItemData item,ItemSource source)
        {if(item!=null){Remember(item);_index.AddSource(item.m_ItemDataID,source);}}
        private static void AddItems(IEnumerable<ItemData> items,ItemSource source)
        {if(items!=null)foreach(var item in items)AddItem(item,source);}
        private static ItemSource Source(ItemContainer.ItemContainerType type)
        {
            switch(type)
            {
                case ItemContainer.ItemContainerType.Desk:return ItemSource.Desk;
                case ItemContainer.ItemContainerType.DeskInmate:return ItemSource.InmateDesk;
                case ItemContainer.ItemContainerType.DeskGuard:return ItemSource.GuardDesk;
                case ItemContainer.ItemContainerType.Inmate:return ItemSource.Inmate;
                case ItemContainer.ItemContainerType.Guard:return ItemSource.Guard;
                case ItemContainer.ItemContainerType.Vendor:return ItemSource.Vendor;
                case ItemContainer.ItemContainerType.Job:return ItemSource.Job;
                case ItemContainer.ItemContainerType.Level:return ItemSource.Level;
                case ItemContainer.ItemContainerType.LevelObject:return ItemSource.LevelObject;
                case ItemContainer.ItemContainerType.Toilet:return ItemSource.Toilet;
                case ItemContainer.ItemContainerType.Cutlrey:return ItemSource.Cutlery;
                case ItemContainer.ItemContainerType.Bed:return ItemSource.Bed;
                case ItemContainer.ItemContainerType.Dog:return ItemSource.Dog;
                case ItemContainer.ItemContainerType.SwagBag:return ItemSource.Bag;
                case ItemContainer.ItemContainerType.SolitaryKeys:return ItemSource.Solitary;
                default:return ItemSource.None;
            }
        }
    }
}
