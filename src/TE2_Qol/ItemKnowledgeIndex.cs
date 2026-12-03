using System;
using System.Collections.Generic;

namespace TE2_Qol
{
    [Flags]
    internal enum ItemSource
    {
        None=0, Craft=1, Desk=2, InmateDesk=4, GuardDesk=8, Vendor=16,
        Inmate=32, Guard=64, Job=128, Level=256, LevelObject=512,
        Toilet=1024, Cutlery=2048, Bed=4096, Dog=8192, Bag=16384, Solitary=32768,
        Processing=65536, Conversion=131072, Cooking=262144, Planting=524288,
        Sharpening=1048576, Fishing=2097152,
        MedicalDesk=4194304, MaintenanceDesk=8388608, ContrabandDesk=16777216
    }
    internal sealed class ItemKnowledgeIndex
    {
        internal sealed class Entry
        {
            internal ItemSource Sources;
            internal readonly Dictionary<ItemSource,int> DeskMatches=new Dictionary<ItemSource,int>();
            internal readonly List<int> Products=new List<int>();
            internal readonly List<int[]> Recipes=new List<int[]>();
        }
        internal const ItemSource AllDeskKinds=ItemSource.MedicalDesk|ItemSource.MaintenanceDesk|ItemSource.ContrabandDesk|ItemSource.Desk|ItemSource.InmateDesk|ItemSource.GuardDesk;
        private readonly Dictionary<ItemSource,int> _deskCounts=new Dictionary<ItemSource,int>();
        private readonly Dictionary<int,Entry> _entries=new Dictionary<int,Entry>();
        internal Entry Get(int id)
        {
            Entry entry;if(!_entries.TryGetValue(id,out entry))_entries[id]=entry=new Entry();
            return entry;
        }
        internal void AddSource(int id,ItemSource source){if(id>=0)Get(id).Sources|=source;}
        internal void AddDesk(ItemSource kind,IEnumerable<int> items)
        {
            int count;_deskCounts.TryGetValue(kind,out count);_deskCounts[kind]=count+1;
            if(items==null)return;var unique=new HashSet<int>(items);
            foreach(int id in unique){if(id<0)continue;var entry=Get(id);entry.Sources|=kind;
                entry.DeskMatches.TryGetValue(kind,out count);entry.DeskMatches[kind]=count+1;}
        }
        internal bool AllDesks(int id)
        {
            var entry=Get(id);ItemSource kinds=ItemSource.None;
            foreach(var pair in _deskCounts){kinds|=pair.Key;int count;
                if(!entry.DeskMatches.TryGetValue(pair.Key,out count)||count!=pair.Value)return false;}
            return kinds==AllDeskKinds;
        }
        internal void AddRecipe(int product,IEnumerable<int> ingredients)
        {
            if(product<0)return;AddSource(product,ItemSource.Craft);
            if(ingredients==null)return;
            var recipe=new List<int>();
            foreach(int ingredient in ingredients)
            {
                if(ingredient<0)continue;
                recipe.Add(ingredient);
                if(!Get(ingredient).Products.Contains(product))Get(ingredient).Products.Add(product);
            }
            if(recipe.Count==0)return;
            // 相同材料的顺序不构成新配方；保留首次出现的原生顺序和重复材料数量。
            int[] key=recipe.ToArray();Array.Sort(key);
            foreach(var existing in Get(product).Recipes)
            {
                if(existing.Length!=key.Length)continue;
                int[] other=(int[])existing.Clone();Array.Sort(other);bool same=true;
                for(int i=0;i<key.Length;i++)if(key[i]!=other[i]){same=false;break;}
                if(same)return;
            }
            Get(product).Recipes.Add(recipe.ToArray());
        }
        internal string Describe(int id,ItemSource flags)
        {return DescribeCore(flags,AllDesks(id));}
        internal static string Describe(ItemSource flags)
        {return DescribeCore(flags,false);}
        private static string DescribeCore(ItemSource flags,bool all)
        {
            var labels=new List<string>();
            foreach(ItemSource kind in new[]{ItemSource.Craft,ItemSource.Processing,ItemSource.Conversion,ItemSource.Cooking,ItemSource.Planting,ItemSource.Sharpening,ItemSource.Fishing})
                Add(labels,flags,kind,Label(kind));
            if(all&&(flags&AllDeskKinds)==AllDeskKinds)labels.Add(QolText.F("Sources.AllDesks",QolText.N("Text.Desk.UnownedDesk")));
            else foreach(ItemSource kind in new[]{ItemSource.MedicalDesk,ItemSource.MaintenanceDesk,ItemSource.ContrabandDesk,ItemSource.Desk,ItemSource.InmateDesk,ItemSource.GuardDesk})
                if((flags&kind)!=0)labels.Add(Label(kind));
            foreach(ItemSource kind in new[]{ItemSource.Vendor,ItemSource.Inmate,ItemSource.Guard,ItemSource.Job,ItemSource.Level,ItemSource.LevelObject,ItemSource.Toilet,ItemSource.Cutlery,ItemSource.Bed,ItemSource.Dog,ItemSource.Bag,ItemSource.Solitary})
                Add(labels,flags,kind,Label(kind));
            return labels.Count==0?QolText.T("Sources.Unknown"):QolText.List(labels.ToArray());
        }
        internal static string Label(ItemSource source)
        {
            switch(source){
                case ItemSource.Craft:return QolText.N("Text.UI.Craft");
                case ItemSource.Processing:return QolText.T("Sources.Processing");
                case ItemSource.Conversion:return QolText.T("Sources.Conversion");
                case ItemSource.Cooking:return QolText.T("Sources.Cooking");
                case ItemSource.Planting:return QolText.N("Text.Interact.FarmingB");
                case ItemSource.Sharpening:return QolText.T("Sources.Sharpening");
                case ItemSource.Fishing:return QolText.N("Text.Interact.Fish");
                case ItemSource.MedicalDesk:return QolText.N("Text.Desk.MedicDesk");
                case ItemSource.MaintenanceDesk:return QolText.N("Text.Desk.MaintenanceDesk");
                case ItemSource.ContrabandDesk:return QolText.N("Text.Desk.ContrabandDesk");
                case ItemSource.Desk:return QolText.F("Sources.UnownedDesk",QolText.N("Text.Desk.UnownedDesk"));
                case ItemSource.InmateDesk:return QolText.N("Text.Editor.InmateDesk.Name");
                case ItemSource.GuardDesk:return QolText.N("Text.Desk.GuardsDesk");
                case ItemSource.Vendor:return QolText.N("Text.Menu.ShopTitle");
                case ItemSource.Inmate:return QolText.F("Sources.Join",QolText.N("Text.Map.Key.Inmates"),QolText.N("Text.Looting.Pockets"));
                case ItemSource.Guard:return QolText.F("Sources.Join",QolText.N("Text.Map.Key.Guards"),QolText.N("Text.Looting.Pockets"));
                case ItemSource.Job:return QolText.N("Text.Stats.Job");
                case ItemSource.Level:return QolText.F("Sources.Join",QolText.N("Text.RewiredAction.OpenMainMap"),QolText.N("Text.RewiredAction.Pickup"));
                case ItemSource.LevelObject:return QolText.T("Sources.SceneContainer");
                case ItemSource.Toilet:return QolText.N("Text.Menu.ToiletTitle");
                case ItemSource.Cutlery:return QolText.N("Text.Menu.CutlreyDrawerTitle");
                case ItemSource.Bed:return QolText.N("Text.Editor.Zone.ObjectFamily04");
                case ItemSource.Dog:return QolText.N("HUD.Tutorial.DogsHeader");
                case ItemSource.Bag:return QolText.N("Text.Menu.SwagBagTitle");
                case ItemSource.Solitary:return QolText.F("Sources.Join",QolText.N("Text.Map.Solitary"),QolText.N("Text.Item.Key"));
                default:return QolText.T("Sources.Unknown");
            }
        }
        private static void Add(List<string> labels,ItemSource flags,ItemSource value,string label)
        {if((flags&value)!=0)labels.Add(label);}
    }
}
