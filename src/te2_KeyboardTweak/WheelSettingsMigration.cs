using System.Globalization;
using System.IO;
namespace TE2_KeyboardTweak
{
    internal static class WheelSettingsMigration
    {
        internal static float? ReadLegacy(string ownPath,string legacyPath)
        {
            string value;if(Read(ownPath,out value)||!Read(legacyPath,out value))return null;
            float parsed;if(!float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out parsed)||float.IsNaN(parsed)||float.IsInfinity(parsed))return null;
            return System.Math.Max(.1f,System.Math.Min(2f,parsed));
        }
        private static bool Read(string path,out string value)
        {
            value=null;if(!File.Exists(path))return false;bool section=false;
            foreach(string source in File.ReadAllLines(path))
            {
                string line=source.Trim();if(line.StartsWith("[")){section=line=="[地图]";continue;}
                if(!section||line.StartsWith("#"))continue;int equals=line.IndexOf('=');
                if(equals<0||line.Substring(0,equals).Trim()!="滚轮缩放步长")continue;
                value=line.Substring(equals+1).Trim();return true;
            }
            return false;
        }
    }
}
