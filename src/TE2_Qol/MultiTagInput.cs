using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
using UnityEngine.UI;
namespace TE2_Qol
{
    internal static class MultiTagInput
    {
        private sealed class State{internal Player Player;internal bool Map,Controller;internal readonly TagGesture Gesture=new TagGesture();}
        private static readonly Dictionary<int,State> States=new Dictionary<int,State>();
        internal static void Shutdown(){States.Clear();MapTagControls.ClearActive();}
        internal static void Tick()
        {
            if(!Rewired.ReInput.isReady)return;
            if(!MultiTagStore.Enabled){foreach(var state in States.Values)state.Gesture.Reset();return;}
            var gamers=Gamer.GetAllGamers();
            // Match the native local-player list's highest-slot-first order.
            for(int i=gamers.Length-1;i>=0;i--)
            {
                var gamer=gamers[i];
                if(gamer==null||!gamer.IsLocal()||gamer.m_RewiredPlayer==null)continue;
                var input=gamer.m_RewiredPlayer;var player=gamer.m_PlayerObject;State state;
                if(!States.TryGetValue(input.id,out state)){state=new State();States.Add(input.id,state);}
                MapTagControls map=MapTagControls.ActiveFor(gamer);
                bool mapContext=map!=null&&map.CanInput(gamer);
                if(!Plugin.Focused||player==null||!gamer.IsLocal()||T17DialogBoxManager.HasDialogsForGamer(gamer)||!mapContext&&!CanWorld(player))
                {state.Gesture.Reset();continue;}
                bool controller=InputApi.IsController(input);
                if(state.Player!=player||state.Map!=mapContext||state.Controller!=controller){state.Gesture.Reset();state.Player=player;state.Map=mapContext;state.Controller=controller;}
                var action=state.Gesture.Step(input.GetButtonDown("Tag"),input.GetButton("Tag"),input.GetButtonUp("Tag"),Time.realtimeSinceStartup);
                if(action==TagAction.Clear){MultiTagStore.Clear(player);continue;}
                if(action!=TagAction.Toggle)continue;
                if(mapContext){map.ToggleAtCursor();continue;}
                var floors=FloorManager.GetInstance();var floor=player.CurrentFloor;int row,column;
                if(floors==null||floor==null||!floors.GetTileGridPoint(floor.m_FloorIndex,FloorManager.TileSystem_Type.TileSystem_Ground,player.transform.position,out row,out column))continue;
                switch(player.m_x4FacingDirection){case Directionx4.Up:row--;break;case Directionx4.Down:row++;break;case Directionx4.Left:column--;break;case Directionx4.Right:column++;break;}
                int rows,columns;floors.GetTileSystemBounds(floor,FloorManager.TileSystem_Type.TileSystem_Ground,out rows,out columns);
                if(row>0&&column>0&&row<rows&&column<columns)MultiTagStore.Toggle(player,row,column,floor.m_FloorIndex,true);
            }
        }
        private static bool CanWorld(Player player)
        {
            var gamer=player.m_Gamer;
            if(gamer==null||!GameplayInputContext.AllowsWorld(player)||!KeyboardApi.IsContext(gamer.m_RewiredPlayer,KeyboardPage.Game)||!player.CheckInputEnabled(Player.PlayerInputs.TagTile)
                ||player.IsBrowsingMainMap||player.IsBrowsingHudMenu||player.IsBrowsingPauseMenu||player.GetIsImmobilised()||player.IsInteracting()
                ||InGameMenuFlow.Instance==null||InGameMenuFlow.Instance.AnyMenusOpen(player.m_PlayerCameraManagerBindingID))return false;
            var events=T17EventSystemsManager.Instance!=null?T17EventSystemsManager.Instance.GetEventSystemForGamer(gamer):null;
            var selected=events!=null?events.currentSelectedGameObject:null;var field=selected!=null?selected.GetComponent<InputField>():null;
            return field==null||!field.isFocused;
        }
    }
}
