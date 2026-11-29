using System;
using System.IO;
using BepInEx;
namespace TE2_Qol
{
    internal static class InventorySnapshotBackup
    {
        // Keep the incoming item snapshot before native loading can reject any items.
        // This is a recovery payload, not a replacement for a complete encrypted .sav.
        internal static void Capture(string json)
        {
            if(string.IsNullOrEmpty(json)||json.IndexOf("\"m_ItemSerializedData\"",StringComparison.Ordinal)<0)return;
            try
            {
                string root=Path.Combine(Paths.BepInExRootPath,"TE2_Qol/save-backups");
                Directory.CreateDirectory(root);
                string path=Path.Combine(root,"items-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fffffff")+".json");
                File.WriteAllText(path,json);Plugin.Log.LogInfo("[save] Preserved incoming inventory snapshot: "+path);
            }
            catch(Exception e){Plugin.Log.LogWarning("[save] Could not preserve incoming snapshot: "+e.Message);}
        }
    }
}
