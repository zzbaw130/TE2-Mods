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
        Sharpening=1048576, Fishing=2097152
    }
    internal sealed class ItemKnowledgeIndex
    {
        internal sealed class Entry
        {
            internal ItemSource Sources;
            internal readonly List<int> Products=new List<int>();
            internal readonly List<int[]> Recipes=new List<int[]>();
        }
        private readonly Dictionary<int,Entry> _entries=new Dictionary<int,Entry>();
        internal Entry Get(int id)
        {
            Entry entry;if(!_entries.TryGetValue(id,out entry))_entries[id]=entry=new Entry();
            return entry;
        }
        internal void AddSource(int id,ItemSource source){if(id>=0)Get(id).Sources|=source;}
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
        internal static string Describe(ItemSource flags)
        {
            var labels=new List<string>();
            Add(labels,flags,ItemSource.Craft,"制作");
            Add(labels,flags,ItemSource.Processing,"交互加工");Add(labels,flags,ItemSource.Conversion,"物品转换");
            Add(labels,flags,ItemSource.Cooking,"烹饪");Add(labels,flags,ItemSource.Planting,"种植");
            Add(labels,flags,ItemSource.Sharpening,"打磨");Add(labels,flags,ItemSource.Fishing,"钓鱼");
            const ItemSource desks=ItemSource.Desk|ItemSource.InmateDesk|ItemSource.GuardDesk;
            if((flags&desks)==desks)labels.Add("所有工作台");
            else
            {
                Add(labels,flags,ItemSource.Desk,"公共工作台");
                Add(labels,flags,ItemSource.InmateDesk,"囚犯工作台");
                Add(labels,flags,ItemSource.GuardDesk,"警卫工作台");
            }
            Add(labels,flags,ItemSource.Vendor,"商人");
            Add(labels,flags,ItemSource.Inmate,"囚犯口袋");Add(labels,flags,ItemSource.Guard,"警卫口袋");
            Add(labels,flags,ItemSource.Job,"工作岗位");Add(labels,flags,ItemSource.Level,"地图拾取");
            Add(labels,flags,ItemSource.LevelObject,"场景容器");Add(labels,flags,ItemSource.Toilet,"马桶");
            Add(labels,flags,ItemSource.Cutlery,"餐具处");Add(labels,flags,ItemSource.Bed,"床铺");
            Add(labels,flags,ItemSource.Dog,"警犬携带");Add(labels,flags,ItemSource.Bag,"储物袋");
            Add(labels,flags,ItemSource.Solitary,"禁闭室钥匙处");
            return labels.Count==0?"暂无已知来源":string.Join("、",labels.ToArray());
        }
        private static void Add(List<string> labels,ItemSource flags,ItemSource value,string label)
        {if((flags&value)!=0)labels.Add(label);}
    }
}
