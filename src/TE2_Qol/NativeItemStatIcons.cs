using UnityEngine;

namespace TE2_Qol
{
    internal sealed class NativeItemStatIcons
    {
        internal Sprite Health,Energy,Durability,Damage;
        private static NativeItemStatIcons _cached;
        private static ItemManager _manager;
        internal static NativeItemStatIcons Read()
        {
            var manager=ItemManager.GetInstance();
            if(_cached!=null&&_manager==manager)return _cached;
            var icons=new NativeItemStatIcons();_manager=manager;
            // 只在物品管理器变化时查找已加载的原生精灵，不在Update或每个格子上扫描。
            foreach(var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
            {
                switch(sprite.name)
                {
                    case "Hud_CharacterMenu_Icon_Health":icons.Health=sprite;break;
                    case "Hud_CharacterMenu_Icon_Stamina":icons.Energy=sprite;break;
                    case "Hud_MenuIcon_Crafting":icons.Durability=sprite;break;
                    case "CRFT_SturdyPickaxe_001":icons.Damage=sprite;break;
                }
            }
            _cached=icons;return icons;
        }
    }
}
