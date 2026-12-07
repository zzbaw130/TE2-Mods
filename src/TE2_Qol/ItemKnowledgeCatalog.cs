using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        private const int WarmStepsPerFrame=24;
        private static readonly FieldInfo Containers=AccessTools.Field(typeof(ItemContainerManager),"m_AllItemContainers");
        private static readonly FieldInfo Interactions=AccessTools.Field(typeof(InteractiveObjectManager),"m_InteractiveObjects");
        private static ItemContainerManager _containers;
        private static CraftManager _craft;
        private static VendorManager _vendors;
        private static InteractiveObjectManager _interactions;
        private static ItemManager _items;
        private static ItemKnowledgeIndex _index;
        private static bool _dirty=true,_listening,_roomReady;
        private static RoomManager _rooms;
        private static string _language;
        private static readonly Dictionary<int,bool> Available=new Dictionary<int,bool>();
        private static readonly Dictionary<int,ItemData> Data=new Dictionary<int,ItemData>();
        private static readonly Dictionary<int,ItemKnowledgeDetails> Details=new Dictionary<int,ItemKnowledgeDetails>();
        private static readonly Dictionary<int,List<ItemData>> OutfitItems=new Dictionary<int,List<ItemData>>();
        private static readonly Dictionary<ItemData,ItemSpecificDetails.Data> PropertiesByItem=new Dictionary<ItemData,ItemSpecificDetails.Data>();
        private static IEnumerator<object> _build;
        private static IEnumerator<int> _warmDetails;
        private static bool _warmPending=true,_warmFailed;

        internal static void Invalidate(){_dirty=true;_warmFailed=false;}
        internal static void ClearText()
        {
            Details.Clear();PropertiesByItem.Clear();
            if(_warmDetails!=null)_warmDetails.Dispose();
            _warmDetails=null;_warmPending=true;_warmFailed=false;
        }
        internal static void Stop()
        {
            if(_listening){Localization.OnLanguageChanged-=(Localization.LocalizationEvent)ClearText;_listening=false;}
            if(_build!=null)_build.Dispose();
            _build=null;_index=null;_dirty=true;
            _containers=null;_craft=null;_vendors=null;_interactions=null;_items=null;_rooms=null;_roomReady=false;
            Available.Clear();Data.Clear();OutfitItems.Clear();ClearText();
        }
        private static string[] OutfitUses(int id)
        {
            List<ItemData> items;if(!OutfitItems.TryGetValue(id,out items))return null;
            var names=new List<string>();foreach(var item in items)if(item!=null){string name=Name(item);if(!names.Contains(name))names.Add(name);}
            return new[]{names.Count>0?QolText.F("Outfit.Combine",QolText.List(names.ToArray())):QolText.T("Outfit.Disguise")};
        }
        internal static ItemKnowledgeDetails Get(int id)
        {
            Ensure();return ReadDetails(id);
        }
        // The details view has already brought the catalog up to date before binding its properties.
        internal static ItemSpecificDetails.Data Properties(ItemData item)
        {
            ItemSpecificDetails.Data data;
            if(PropertiesByItem.TryGetValue(item,out data))return data;
            data=ItemSpecificDetails.Read(item,item.IsOutfit()?OutfitUses(item.m_ItemDataID):null);
            PropertiesByItem[item]=data;
            return data;
        }
        private static ItemKnowledgeDetails ReadDetails(int id)
        {
            ItemKnowledgeDetails result;if(Details.TryGetValue(id,out result))return result;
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
                Sources=otherSources==ItemSource.None&&recipes.Count>0?QolText.T("Sources.NoOtherKnown"):_index.Describe(id,otherSources)};
            Details[id]=result;return result;
        }
        internal static string Name(ItemData item)
        {
            string name;if(Localization.Get(item.m_ItemLocalizationTag,out name,Localization.GameSupportedLanguages.Unset)&&!string.IsNullOrEmpty(name))return name;
            if(Localization.Get(item.m_ItemLocalizationTag,out name,Localization.GameSupportedLanguages.English)&&!string.IsNullOrEmpty(name))return name;
            return item.name;
        }
        private static void Ensure()
        {
            Prepare();
            // Early interaction still gets complete, current information.
            while(_build!=null)StepBuild();
            _warmFailed=false;
        }
        internal static void Tick()
        {
            if(_warmFailed||(!_dirty&&_build==null&&_warmDetails==null&&!_warmPending))return;
            var craft=CraftManager.GetInstance();var rooms=RoomManager.GetInstance();
            if(craft==null||craft.GetCurrentRecipes()==null||rooms==null||!rooms.IsInited()
                ||ItemContainerManager.GetInstance()==null||ItemManager.GetInstance()==null)return;
            try{WarmBatch();}
            catch
            {
                // Let the game report the error once. A later change or an explicit lookup can retry.
                _dirty=true;_warmFailed=true;throw;
            }
        }
        private static void WarmBatch()
        {
            Prepare();
            long started=Stopwatch.GetTimestamp();
            for(int step=0;step<WarmStepsPerFrame;step++)
            {
                if(_build!=null)StepBuild();
                else
                {
                    if(_warmPending){_warmDetails=Data.Keys.GetEnumerator();_warmPending=false;}
                    if(_warmDetails==null)return;
                    if(!_warmDetails.MoveNext()){_warmDetails.Dispose();_warmDetails=null;return;}
                    int id=_warmDetails.Current;
                    ReadDetails(id);Properties(Data[id]);
                }
                if(Stopwatch.GetTimestamp()-started>=Stopwatch.Frequency/1000)return;
            }
        }
        private static void StepBuild()
        {
            try{if(_build.MoveNext())return;}
            catch{_dirty=true;throw;}
            _build.Dispose();_build=null;
        }
        private static void Prepare()
        {
            string language=QolText.Language;if(_language!=language){ClearText();_language=language;}
            var rooms=RoomManager.GetInstance();bool roomReady=rooms!=null&&rooms.IsInited();
            var containers=ItemContainerManager.GetInstance();var craft=CraftManager.GetInstance();var vendors=VendorManager.GetInstance();
            var interactions=InteractiveObjectManager.GetInstance();var items=ItemManager.GetInstance();
            if(!_dirty&&_index!=null&&containers==_containers&&craft==_craft&&vendors==_vendors
                &&interactions==_interactions&&items==_items&&rooms==_rooms&&roomReady==_roomReady)return;
            _containers=containers;_craft=craft;_vendors=vendors;
            _interactions=interactions;_items=items;_rooms=rooms;_roomReady=roomReady;Available.Clear();
            if(_build!=null)_build.Dispose();
            ClearText();_index=new ItemKnowledgeIndex();Data.Clear();OutfitItems.Clear();
            if(!_listening){Localization.OnLanguageChanged+=(Localization.LocalizationEvent)ClearText;_listening=true;}
            _dirty=false;_build=Build().GetEnumerator();
        }
        private static IEnumerable<object> Build()
        {
            var recipes=_craft!=null?_craft.GetCurrentRecipes():null;
            if(recipes!=null)foreach(var recipe in recipes)
            {
                if(recipe==null||recipe.m_Product==null)continue;Remember(recipe.m_Product);
                var ingredients=new List<int>();
                if(recipe.m_Ingredients!=null)foreach(var item in recipe.m_Ingredients)
                    if(item!=null){Remember(item);ingredients.Add(item.m_ItemDataID);}
                _index.AddRecipe(recipe.m_Product.m_ItemDataID,ingredients);
                yield return null;
            }
            var guaranteed=new List<int>();var blocked=new HashSet<int>();
            var limits=_containers!=null?_containers.m_SpawnItemLimits:null;
            if(limits!=null&&limits.m_ItemLimits!=null)foreach(var limit in limits.m_ItemLimits)
            {
                if(limit==null||limit.m_Item==null)continue;Remember(limit.m_Item);
                if(limit.m_Min>0)guaranteed.Add(limit.m_Item.m_ItemDataID);
                else if(limit.m_Max<=0)blocked.Add(limit.m_Item.m_ItemDataID);
            }
            var registry=_containers!=null?Containers.GetValue(_containers) as Dictionary<ItemContainer.ItemContainerType,List<ItemContainer>>:null;
            // Registrations excluded from the source index can still change the live lists during warmup.
            var registered=new List<ItemContainer>();
            if(registry!=null)foreach(var list in registry.Values)registered.AddRange(list);
            var seen=new HashSet<ItemContainer>();
            foreach(var container in registered)
            {
                if(container==null||!seen.Add(container)||!container.gameObject.activeInHierarchy)continue;
                DeskInteraction desk;if(!SourceContainer(container,out desk))continue;
                var type=container.m_ContainerType;
                bool isDesk=desk!=null;
                ItemSource source=isDesk?DeskSourceClassifier.Resolve(container,desk):Source(type);
                bool refresh=container.m_bShouldConsiderItemRefresh&&type!=ItemContainer.ItemContainerType.Level;
                if(isDesk)refresh&=desk.AllowRefresh();
                var possible=SpawnSourcePolicy.Possible(Ids(container.m_StartingItems),Ids(container.m_TrackedItems),
                    Groups(container.m_RandomGroups,container.m_RandomPercentages),container.m_MaxSize,
                    container.m_NumberFromGroups,refresh,CanSpawn,isDesk?blocked:null,isDesk?guaranteed:null);
                if(isDesk)_index.AddDesk(source,possible);
                else foreach(int id in possible)_index.AddSource(id,source);
                AddProcessingSources(container);
                yield return null;
            }
            if(_vendors!=null&&_vendors.m_MaxItems>0&&_vendors.m_PossibleItemSets!=null)
            {
                var groups=new List<LootGroupDefinition>();
                foreach(var weighted in _vendors.m_PossibleItemSets)
                    if(weighted!=null)groups.Add(new LootGroupDefinition{Weight=weighted.chance,Items=Ids(weighted.itemGroup!=null?weighted.itemGroup.m_Items:null)});
                foreach(int id in SpawnSourcePolicy.Possible(null,null,groups,_vendors.m_MaxItems,_vendors.m_MaxItems,true,CanSpawn,null,null))_index.AddSource(id,ItemSource.Vendor);
                yield return null;
            }
            // 钓鱼交互没有加工器容器，直接读取原生交互注册表中的固定奖励类型。
            var interactiveObjects=_interactions!=null?Interactions.GetValue(_interactions) as List<InteractiveObject>:null;
            if(interactiveObjects!=null)foreach(var interactive in interactiveObjects.ToArray())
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
                if(fishing!=null||escape!=null)yield return null;
            }
            // 打磨是物品功能定义中的转换，读取原型定义而不是背包里的实例。
            var allowed=_items!=null?_items.GetAllowedList():null;
            if(allowed!=null)foreach(var item in allowed)
            {
                if(item==null)continue;
                if(!Data.ContainsKey(item.m_ItemDataID))Remember(item);
                if(item.m_ItemFunctionalities!=null)foreach(var data in item.m_ItemFunctionalities)
                {
                    var sharpening=data!=null?data.m_Functionality as SharpeningFunctionality:null;
                    if(sharpening!=null)AddItem(sharpening.m_SharpenedItemData,ItemSource.Sharpening);
                }
                yield return null;
            }
        }
        internal static void ContainerChanged(ItemContainer container)
        {
            DeskInteraction desk;if(SourceContainer(container,out desk))Invalidate();
        }
        private static bool SourceContainer(ItemContainer container,out DeskInteraction desk)
        {
            desk=null;
            if(container==null||container.GetCharacterOwner() is Player)return false;
            switch(container.m_ContainerType)
            {
                case ItemContainer.ItemContainerType.Desk:
                case ItemContainer.ItemContainerType.DeskInmate:
                case ItemContainer.ItemContainerType.DeskGuard:
                    desk=container.GetComponent<DeskInteraction>();
                    return desk!=null&&!(desk.GetOwner() is Player);
                default:return true;
            }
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
        private static bool CanSpawn(int id)
        {
            bool result;if(Available.TryGetValue(id,out result))return result;
            result=_items!=null&&_items.GetItemDataWithID(id)!=null;Available[id]=result;return result;
        }
        private static int[] Ids(IEnumerable<ItemData> items)
        {var ids=new List<int>();if(items!=null)foreach(var item in items)if(item!=null){Remember(item);ids.Add(item.m_ItemDataID);}return ids.ToArray();}
        private static List<LootGroupDefinition> Groups(IList<RandomItemGroup> groups,int[] weights)
        {
            var result=new List<LootGroupDefinition>();if(groups==null||weights==null)return result;
            for(int i=0;i<groups.Count&&i<weights.Length;i++)result.Add(new LootGroupDefinition{Weight=weights[i],Items=Ids(groups[i]!=null?groups[i].m_Items:null)});
            return result;
        }
        private static void Remember(ItemData item){if(item!=null)Data[item.m_ItemDataID]=item;}
        private static void AddItem(ItemData item,ItemSource source)
        {if(item!=null&&CanSpawn(item.m_ItemDataID)){Remember(item);_index.AddSource(item.m_ItemDataID,source);}}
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
