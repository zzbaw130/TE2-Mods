using System.IO;
namespace TE2_Qol
{
    internal static class InputSettingMigration
    {
        internal static bool? Read(string directory,string key)
        {
            string path=Path.Combine(directory,"te2_KeyboardTweak.cfg");if(!File.Exists(path))return null;bool section=false;
            foreach(string source in File.ReadAllLines(path))
            {string line=source.Trim();if(line.StartsWith("[")){section=line=="[操作]";continue;}if(!section||line.StartsWith("#"))continue;int equals=line.IndexOf('=');if(equals<0||line.Substring(0,equals).Trim()!=key)continue;bool result;if(bool.TryParse(line.Substring(equals+1).Trim(),out result))return result;}
            return null;
        }
    }
}
