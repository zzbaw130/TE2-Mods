using System;
using UnityEngine;

namespace TE2_Qol
{
    // Consent belongs to one player's current bed visit, not the room setting or
    // save. Multiplayer and native night sleep never need a confirmation packet.
    internal static class SoloSleepConfirmation
    {
        private static Player _player,_releasePlayer;
        private static Gamer _gamer;
        private static T17DialogBox _dialog;
        private static T17DialogBox.DialogEvent _confirm;
        private static bool _approved,_declined,_eligible,_shown;
        private static int _generation,_releaseFrame;

        internal static void Reset()
        {
            _generation++;ClosePending();_player=null;_gamer=null;
            _approved=false;_declined=false;_eligible=false;
        }
        internal static bool Allow(Player player,bool eligible)
        {
            if(!object.ReferenceEquals(player,_player)||player!=null&&!object.ReferenceEquals(player.m_Gamer,_gamer))
            {Reset();_player=player;_gamer=player!=null?player.m_Gamer:null;}
            _eligible=player!=null&&eligible;
            if(!_eligible)ClosePending();
            return player==null||_approved;
        }
        private static bool Owns(T17DialogBox box)
        {return box!=null&&_confirm!=null&&object.ReferenceEquals(box.OnConfirm,_confirm);}
        private static bool InputNeutral(Player player)
        {
            var input=player!=null&&player.m_Gamer!=null?player.m_Gamer.m_RewiredPlayer:null;
            return input==null||(!input.GetButton("PrimaryInteraction")&&!input.GetButtonUp("PrimaryInteraction")
                &&!input.GetButton("StopInteraction")&&!input.GetButtonUp("StopInteraction"));
        }
        private static void Shield(Player player)
        {
            if(player==null||player.m_Gamer==null)return;
            _releasePlayer=player;_releaseFrame=Time.frameCount;
            player.SetBlockInteraction();player.SwallowStopInteraction();
        }
        internal static bool BlocksStopInteraction(Player player)
        {
            if(player!=null&&object.ReferenceEquals(player,_player)&&Owns(_dialog))return true;
            if(player==null||!object.ReferenceEquals(player,_releasePlayer))return false;
            if(Time.frameCount<=_releaseFrame||!InputNeutral(player))return true;
            _releasePlayer=null;return false;
        }
        private static void Detach(T17DialogBox box)
        {box.OnConfirm=null;box.OnDecline=null;box.OnCancel=null;box.OnUpdate=null;}
        private static void ClosePending()
        {
            var box=_dialog;_dialog=null;_shown=false;
            if(Owns(box))
            {
                Detach(box);Shield(_player);
                if(T17DialogBoxManager.Instance!=null)
                {if(box.IsActive)box.Hide();else T17DialogBoxManager.ReleaseMe(box);}
            }
            _confirm=null;
        }
        internal static void Tick()
        {
            if(_releasePlayer==null||Time.frameCount>_releaseFrame&&InputNeutral(_releasePlayer))_releasePlayer=null;
            if(_dialog!=null)
            {
                // A pooled dialog may have been hidden/reinitialized by native UI.
                // Never hide a new owner's dialog or accept its stale callback.
                if(!Owns(_dialog)){_dialog=null;_confirm=null;_declined=true;return;}
                if(!_dialog.IsActive&&(_shown||!T17DialogBoxManager.HasDialogsForGamer(_gamer)))
                {ClosePending();_declined=true;return;}
                _shown|=_dialog.IsActive;return;
            }
            if(!_eligible||_approved||_declined||_player==null||_gamer==null
                ||T17DialogBoxManager.Instance==null||T17DialogBoxManager.HasAnyOpenDialogs()||!InputNeutral(_player))return;
            var box=T17DialogBoxManager.GetDialog(true,_player,true);if(box==null)return;
            int generation=_generation;
            _dialog=box;
            bool initialized=false;
            try
            {
                box.Initialize(true,true,false,QolText.T("Sleep.ConfirmTitle"),QolText.T("Sleep.ConfirmMessage"),
                    "Text.Dialog.Prompt.Yes","Text.Dialog.Prompt.No",string.Empty,T17DialogBox.Symbols.Warning,false,false);
                initialized=true;
                _confirm=delegate(T17DialogBox selected){Answer(selected,generation,true);};
                box.OnConfirm=_confirm;
                box.OnDecline=delegate(T17DialogBox selected){Answer(selected,generation,false);};
                box.OnCancel=delegate(T17DialogBox selected){Answer(selected,generation,false);};
                box.OnUpdate=delegate(T17DialogBox selected){if(generation==_generation&&Owns(selected))SleepAccelerationRuntime.Tick();};
                box.Show();
            }
            catch(Exception e)
            {
                if(!initialized&&T17DialogBoxManager.Instance!=null)T17DialogBoxManager.ReleaseMe(box);
                ClosePending();_declined=true;
                Plugin.Log.LogWarning("[sleep] Could not show solo sleep confirmation: "+e.Message);
            }
        }
        private static void Answer(T17DialogBox box,int generation,bool approved)
        {
            if(generation!=_generation||!object.ReferenceEquals(box,_dialog)||!Owns(box))return;
            // Native Confirm/Decline hide and release the pooled box BEFORE the
            // callback. Recheck bed, scene, settings, population and current time.
            SleepAccelerationRuntime.Tick();
            if(generation!=_generation||!object.ReferenceEquals(box,_dialog)||!Owns(box)||!_eligible)return;
            _dialog=null;_shown=false;Detach(box);_confirm=null;
            _approved=approved;_declined=!approved;Shield(_player);
            SleepAccelerationRuntime.Tick();
        }
    }
}
