using System;
namespace TE2_ModMenu
{
    internal static class ActionLabels
    {
        internal static string Qualify(string owner,string name)
        {
            if(string.IsNullOrEmpty(owner))return name;
            if(owner.StartsWith("TE2_",StringComparison.OrdinalIgnoreCase))owner=owner.Substring(4);
            return name.StartsWith(owner+"-",StringComparison.Ordinal)?name:owner+"-"+name;
        }
    }
}
