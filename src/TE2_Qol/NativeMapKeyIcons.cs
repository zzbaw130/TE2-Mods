using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
namespace TE2_Qol
{
    internal static class NativeMapKeyIcons
    {
        private static readonly Dictionary<string,Sprite> Icons=new Dictionary<string,Sprite>();
        private static ItemManager _manager;
        private static string Colour(string colour){return colour=="Cyan"?"Blue":colour;}
        internal static Sprite For(Item item,Sprite fallback)
        {
            if(item==null||item.m_ItemData==null)return null;
            var key=item.HasFunctionality(BaseItemFunctionality.Functionality.Key) as KeyFunctionality;
            var card=item.HasFunctionality(BaseItemFunctionality.Functionality.Keycard) as KeycardFunctionality;
            if(key==null&&card==null)return null;
            var manager=ItemManager.GetInstance();
            if(_manager!=manager||Icons.Count==0)
            {
                _manager=manager;Icons.Clear();
                foreach(var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                    if(sprite.name.StartsWith("Hud_MinimapKey_")||sprite.name.StartsWith("Hud_MinimapCard"))Icons[sprite.name]=sprite;
            }
            string colour=Colour(key!=null?key.m_KeyColour.ToString():card.m_KeycardColour.ToString());
            string prefix=key!=null?"Hud_MinimapKey":"Hud_MinimapCard";Sprite icon;
            if(Icons.TryGetValue(prefix+"_"+colour,out icon)||Icons.TryGetValue(prefix+colour,out icon))return icon;
            // Never substitute the 64px inventory artwork for a map symbol.
            var native=item.m_ItemData.m_ItemUIMapImage;
            return native!=null&&native.name.StartsWith("Hud_Minimap")?native:fallback;
        }
    }
    internal static class NativeMapKeyPatches
    {
        [HarmonyPrefix,HarmonyPatch(typeof(MapItemTracker),"SetPinIcon")]
        private static bool Icon(MapItemTracker __instance,int pinID,Item item)
        {
            var icon=NativeMapKeyIcons.For(item,__instance.m_DefaultTrackingSprite);
            if(icon==null||PinManager.GetInstance()==null)return true;
            var offset=item.m_ItemData.m_UIMapWorldPositionOffset;
            PinManager.GetInstance().UpdatePinIconSprite(pinID,icon,offset.x,offset.y);return false;
        }
    }
}
