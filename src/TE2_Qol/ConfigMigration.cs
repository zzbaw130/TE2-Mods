using System.IO;

namespace TE2_Qol
{
    internal static class ConfigMigration
    {
        internal const string FileName="te2qol.cfg";
        internal static string Prepare(string directory,string legacyPath)
        {
            Directory.CreateDirectory(directory);
            string target=Path.Combine(directory,FileName);
            // Never replace an existing new-format file with an older personal configuration.
            if(!File.Exists(target)&&!string.IsNullOrEmpty(legacyPath)&&File.Exists(legacyPath))
                File.Copy(legacyPath,target,false);
            return target;
        }
    }
}
