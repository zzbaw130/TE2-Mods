using System.Collections.Generic;
namespace TE2_Qol
{
    internal static class NpcPagePolicy
    {
        internal static int DefaultIndex(bool ordinary,int nativeDefault,int pocket){return ordinary&&pocket>=0?pocket:nativeDefault;}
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
