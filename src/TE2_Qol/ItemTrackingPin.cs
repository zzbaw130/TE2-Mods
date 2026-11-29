using UnityEngine;
namespace TE2_Qol
{
    internal sealed class ItemTrackingPin
    {
        private GameObject _target;
        private PinManager _manager;
        private int _pin=-1;
        private string _description;
        private float _floorZ=float.NaN;
        internal void FollowFloor()
        {
            if(_target==null||_manager==null||_pin<=0||!_manager.m_PinDictionary.ContainsKey(_pin))return;
            float z=_target.transform.position.z;if(z==_floorZ)return;
            var floors=FloorManager.GetInstance();if(floors==null)return;
            _manager.m_PinDictionary[_pin].m_Floor=floors.FindFloorAtZ(z);_floorZ=z;
        }
        internal void Update(Player player,GameObject target,string description)
        {
            if(_target!=target){Dispose();_target=target;}
            if(target==null||player==null)return;
            var manager=PinManager.GetInstance();var objectives=ObjectiveManager.GetInstance();var floors=FloorManager.GetInstance();
            if(manager==null||objectives==null||floors==null)return;
            if(_manager!=manager){Dispose();_manager=manager;_target=target;}
            if(_pin>0&&!manager.m_PinDictionary.ContainsKey(_pin))_pin=-1;
            if(_pin<=0)
            {
                var animation=objectives.m_QuestTargetAnimation;
                if(animation!=null&&(animation.m_Sprites==null||animation.m_Sprites.Length==0))animation=null;
                Sprite fallback=player.m_MapItemTracker!=null?player.m_MapItemTracker.m_DefaultTrackingSprite:null;
                _pin=manager.CreatePin(true,true,target,fallback,true,floors.FindFloorAtZ(target.transform.position.z),
                    new[]{player},PinManager.Pin.PinFilterType.Objectives,true,true,false,description,false,false,
                    default(Vector3),animation,default(Vector3),false,-1,0f,0f);
                _description=description;
                _floorZ=target.transform.position.z;
            }
            else
            {
                if(_description!=description){manager.UpdatePinTooltipTag(_pin,description,false);_description=description;}
                FollowFloor();
            }
        }
        internal void Dispose()
        {
            if(_pin>0&&_manager!=null&&_manager.m_PinDictionary.ContainsKey(_pin))_manager.RemovePin(_pin);
            _pin=-1;_manager=null;_target=null;_description=null;_floorZ=float.NaN;
        }
    }
}
