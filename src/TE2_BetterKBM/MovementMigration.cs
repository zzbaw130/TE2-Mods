using System;
using System.IO;
namespace TE2_BetterKBM
{
    internal static class MovementMigration
    {
        internal static bool? Capture(string directory)
        {
            string raw;bool value;
            if(Read(Path.Combine(directory,"TE2_BetterKBM.cfg"),"操作","随身界面允许移动",out raw))return null;
            string qol=Path.Combine(directory,"te2qol.cfg"),core=Path.Combine(directory,"TE2_ModMenu.cfg"),old=Path.Combine(directory,"te2_KeyboardTweak.cfg");int version;
            bool migrated=Read(qol,"兼容","操作体验配置迁移版本",out raw)&&int.TryParse(raw,out version)&&version>=1;
            foreach(string file in migrated?new[]{qol,core,old}:new[]{core,old,qol})
                if(Read(file,"操作","随身界面允许移动",out raw)&&bool.TryParse(raw,out value))return value;
            return null;
        }
        private static bool Read(string path,string section,string key,out string value)
        {
            value=null;if(!File.Exists(path))return false;bool inside=false;
            foreach(string source in File.ReadAllLines(path))
            {
                string line=source.Trim();if(line.StartsWith("[")){inside=line=="["+section+"]";continue;}
                if(!inside||line.StartsWith("#")||line.StartsWith(";"))continue;int equals=line.IndexOf('=');
                if(equals>0&&line.Substring(0,equals).Trim()==key){value=line.Substring(equals+1).Trim();return true;}
            }
            return false;
        }
    }
}
