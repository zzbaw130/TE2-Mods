using System;
using System.Globalization;
using System.IO;
namespace TE2_BetterKBM
{
    internal static class ZoomMigration
    {
        internal static float? Capture(string directory)
        {
            string raw;float value;
            if(Read(Path.Combine(directory,"TE2_BetterKBM.cfg"),"地图","滚轮缩放步长",out raw))return null;
            string qol=Path.Combine(directory,"te2qol.cfg"),core=Path.Combine(directory,"TE2_ModMenu.cfg");int version;
            bool migrated=Read(qol,"兼容","操作体验配置迁移版本",out raw)&&int.TryParse(raw,out version)&&version>=1;
            foreach(string file in migrated?new[]{qol,core,Path.Combine(directory,"te2_KeyboardTweak.cfg")}:new[]{core,qol,Path.Combine(directory,"te2_KeyboardTweak.cfg")})
                if(Read(file,"地图","滚轮缩放步长",out raw)&&float.TryParse(raw,NumberStyles.Float,CultureInfo.InvariantCulture,out value)&&!float.IsNaN(value)&&!float.IsInfinity(value))return Math.Max(.1f,Math.Min(2f,value));
            return null;
        }
        private static bool Read(string path,string section,string key,out string value)
        {
            value=null;if(!File.Exists(path))return false;bool inside=false;
            foreach(string source in File.ReadAllLines(path))
            {string line=source.Trim();if(line.StartsWith("[")){inside=line=="["+section+"]";continue;}if(!inside||line.StartsWith("#"))continue;int eq=line.IndexOf('=');if(eq>0&&line.Substring(0,eq).Trim()==key){value=line.Substring(eq+1).Trim();return true;}}
            return false;
        }
    }
}
