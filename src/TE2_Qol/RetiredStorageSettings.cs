using System.Collections.Generic;
using System.IO;
namespace TE2_Qol
{
    internal static class RetiredStorageSettings
    {
        internal static void Remove(string path)
        {
            if(!File.Exists(path))return;
            string section=string.Empty;bool changed=false;var keep=new List<string>();
            foreach(string source in File.ReadAllLines(path))
            {
                string line=source.Trim();
                if(line.StartsWith("[")&&line.EndsWith("]"))section=line.Substring(1,line.Length-2);
                int equals=line.IndexOf('=');string key=equals>0?line.Substring(0,equals).Trim():null;
                if(!line.StartsWith("#")&&((section=="界面"&&(key=="背包HUD展示方式"||key=="背包HUD始终显示"))
                    ||(section=="工作台"&&(key=="默认工作台tab"||key=="多tab左键优化")))){changed=true;continue;}
                keep.Add(source);
            }
            if(changed)File.WriteAllLines(path,keep.ToArray());
        }
    }
}
