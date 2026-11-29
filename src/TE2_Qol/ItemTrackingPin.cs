using UnityEngine;
namespace TE2_Qol
{
    internal sealed class ItemTrackingPin
    {
        private DeskInteraction _desk;
        private PinManager _manager;
        private int _pin=-1;
        private string _description;
        internal void Update(Player player,DeskInteraction desk,string description)
        {
            if(_desk!=desk){Dispose();_desk=desk;}
            if(desk==null||player==null)return;
            var manager=PinManager.GetInstance();var objectives=ObjectiveManager.GetInstance();var floors=FloorManager.GetInstance();
            if(manager==null||objectives==null||floors==null)return;
            if(_manager!=manager){Dispose();_manager=manager;_desk=desk;}
            if(_pin>0&&!manager.m_PinDictionary.ContainsKey(_pin))_pin=-1;
            if(_pin<=0)
            {
                var animation=objectives.m_QuestTargetAnimation;
                if(animation!=null&&(animation.m_Sprites==null||animation.m_Sprites.Length==0))animation=null;
                Sprite fallback=player.m_MapItemTracker!=null?player.m_MapItemTracker.m_DefaultTrackingSprite:null;
                _pin=manager.CreatePin(true,true,desk.gameObject,fallback,true,floors.FindFloorAtZ(desk.transform.position.z),
                    new[]{player},PinManager.Pin.PinFilterType.Objectives,true,true,false,description,false,false,
                    default(Vector3),animation,default(Vector3),false,-1,0f,0f);
                _description=description;
            }
            else
            {
                if(_description!=description){manager.UpdatePinTooltipTag(_pin,description,false);_description=description;}
                manager.m_PinDictionary[_pin].m_Floor=floors.FindFloorAtZ(desk.transform.position.z);
            }
        }
        internal void Dispose()
        {
            if(_pin>0&&_manager!=null&&_manager.m_PinDictionary.ContainsKey(_pin))_manager.RemovePin(_pin);
            _pin=-1;_manager=null;_desk=null;_description=null;
        }
    }
}
