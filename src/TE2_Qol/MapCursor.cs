using TE2_ModMenu;
using UnityEngine;

namespace TE2_Qol
{
    internal static class MapCursor
    {
        internal static Vector2 Position(MainMap map,Gamer gamer,Camera camera)
        {
            if(InputApi.IsController(gamer.m_RewiredPlayer)){
                var rect=map.m_ActiveRawImage.rectTransform;
                return RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
            }
            return gamer.m_RewiredPlayer.controllers.Mouse.screenPosition;
        }
        internal static bool Available(Gamer gamer)
        {return gamer!=null&&gamer.m_RewiredPlayer!=null&&(InputApi.IsController(gamer.m_RewiredPlayer)||gamer.m_RewiredPlayer.controllers.hasMouse&&gamer.m_RewiredPlayer.controllers.Mouse!=null);}
    }
}
