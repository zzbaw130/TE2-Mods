using System.Collections.Generic;
namespace TE2_Qol
{
    internal static class NpcPagePolicy
    {
        internal static int DefaultIndex(bool ordinary,int nativeDefault,int pocket){return ordinary&&pocket>=0?pocket:nativeDefault;}
        internal static List<T> Related<T>(IList<T> profile,IList<T> shop,bool vendor)
        {
            var pages=new List<T>();
            if(profile!=null)foreach(var page in profile)if(!pages.Contains(page))pages.Add(page);
            if(vendor&&shop!=null)foreach(var page in shop)if(!pages.Contains(page))pages.Add(page);
            return pages;
        }
        // Keep native pages and ordering; the read-only pocket is always appended.
        internal static List<T> Compose<T>(IList<T> original,IList<T> related,T pocket)
        {
            var pages=new List<T>();
            if(original!=null)foreach(var page in original)if(!pages.Contains(page)&&!EqualityComparer<T>.Default.Equals(page,pocket))pages.Add(page);
            if(related!=null)foreach(var page in related)if(!pages.Contains(page)&&!EqualityComparer<T>.Default.Equals(page,pocket))pages.Add(page);
            pages.Add(pocket);return pages;
        }
    }
}
