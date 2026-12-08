using System.Collections.Generic;
using TE2_ModMenu;
using UnityEngine;
namespace TE2_Qol
{
    // Opt-in developer diagnostics. Normal input must not scan all buttons or
    // build diagnostic strings; no new player config or binding is needed.
    internal static class HudUseTrace
    {
        private static readonly Dictionary<int,int> Frames=new Dictionary<int,int>();
        internal static bool Enabled;
        internal static void Reset(){Frames.Clear();}
        internal static void Write(Player player,string message){if(Enabled)Plugin.Log.LogInfo("[HUD use diag] f="+Time.frameCount+" "+message);}
        internal static string Target(GameObject target)
        {if(!Enabled)return string.Empty;if(target==null)return "none";string path=target.name;for(var node=target.transform.parent;node!=null;node=node.parent)path=node.name+"/"+path;return path;}
        internal static void Poll(Player player)
        {
            if(player==null||player.m_Gamer==null||!player.m_Gamer.IsLocal()||player.m_Gamer.m_RewiredPlayer==null||!Plugin.Focused)return;
            var input=player.m_Gamer.m_RewiredPlayer;
            int frame;if(Frames.TryGetValue(input.id,out frame)&&frame==Time.frameCount)return;Frames[input.id]=Time.frameCount;
            // Preserve the original pre-business action sampling point, even
            // with diagnostics off. Sampling participates in gesture protection.
            var use=InputApi.Read(input,Plugin.Id,"UseBackpackConsumable");
            if(!Enabled)return;
            var key=KeyboardApi.GetBinding(Plugin.Id,"UseBackpackConsumable");
            List<string> pressed=null;
            foreach(var pad in input.controllers.Joysticks)
                foreach(var element in pad.ButtonElementIdentifiers){
                    bool down=pad.GetButtonDownById(element.id),up=pad.GetButtonUpById(element.id);
                    if(!down&&!up)continue;
                    if(pressed==null)pressed=new List<string>();
                    pressed.Add(pad.name+":"+element.name+"#"+element.id+" "+(down?"down":"up")+" held="+pad.GetButtonById(element.id));
                }
            if(!key.Down&&!key.Up&&pressed==null&&!use.Down&&!use.Up)return;
            var target=InputApi.GetUiTarget(input);var slot=target!=null?target.GetComponentInParent<InventoryItem>():null;var item=slot!=null?slot.GetLinkedItem():null;
            Write(player,"input player="+input.id+" device="+(InputApi.IsController(input)?"controller":"keyboard/mouse")+" key="+key+" keyDown="+key.Down+" keyUp="+key.Up
                +" rawPad="+(pressed!=null?string.Join(",",pressed.ToArray()):string.Empty)+" padBinding="+PromptApi.GetBindingLabel(input,Plugin.Id,"UseBackpackConsumable")
                +" unified="+use.Down+"/"+use.Held+"/"+use.Up+" state="+T17EventSystem.GetStateForRewiredPlayer(input)
                +" hudScope="+InputApi.IsArea(input,InputArea.InventoryHud)+" game="+InputApi.IsContext(input,InputPage.Game)+" tooltipBlock="+InputApi.IsArea(player,InputArea.ItemTooltip)
                +" target="+Target(target)+" item="+(item!=null?item.ItemDataID.ToString():"none"));
        }
    }
}
