using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace TE2_Qol
{
    // Records belong to actual local Player objects, never to a reusable slot number.
    // Only desks whose contents were successfully shown enter this cache.
    internal static class DeskSearchMarks
    {
        private static readonly Dictionary<Player,HashSet<DeskVisual>> Seen=new Dictionary<Player,HashSet<DeskVisual>>();
        private static readonly Dictionary<DeskInteraction,DeskVisual> Desks=new Dictionary<DeskInteraction,DeskVisual>();
        private static readonly List<RendererState> Applied=new List<RendererState>();
        private static int _color,_mainTex;
        private static bool _running;

        internal static void Initialize()
        {
            if(_running)return;
            _color=Shader.PropertyToID("_Color");
            _mainTex=Shader.PropertyToID("_MainTex");
            Camera.onPreRender+=BeforeCamera;
            Camera.onPostRender+=AfterCamera;
            Plugin.DeskMarkStrength.SettingChanged+=SettingChanged;
            _running=true;
        }

        internal static void Shutdown()
        {
            if(_running)
            {
                Camera.onPreRender-=BeforeCamera;
                Camera.onPostRender-=AfterCamera;
                Plugin.DeskMarkStrength.SettingChanged-=SettingChanged;
            }
            _running=false;Clear();
        }

        private static void SettingChanged(object sender,EventArgs args)
        {Restore();if(Plugin.DeskMarkStrength.Value<=0)Clear();}
        private static bool Local(Player player)
        {return player!=null&&player.m_Gamer!=null&&player.m_Gamer.IsLocal();}

        internal static void Opened(DeskMenu menu,bool shown)
        {
            if(!shown||Plugin.DeskMarkStrength.Value<=0||menu==null)return;
            var player=menu.CurrentGamePlayer;
            var container=menu.GetDrawerContainer();
            if(!Local(player)||container==null||!container.IsDesk())return;
            var desk=container.GetDeskInteraction();
            if(desk==null||desk.GetOwner()==player||desk==player.GetMyDesk())return;
            HashSet<DeskVisual> seen;
            if(!Seen.TryGetValue(player,out seen))Seen.Add(player,seen=new HashSet<DeskVisual>());
            DeskVisual visual;
            if(!Desks.TryGetValue(desk,out visual))Desks.Add(desk,visual=new DeskVisual(desk));
            if(seen.Add(visual))
            {
                // Read the small source sheets during the interaction, before
                // rendering any camera. Subsequent frames only reuse textures.
                var data=PlayerDataManager.GetInstance();
                var info=data!=null?data.GetPlayerSpecificStuff(player.m_PlayerNumber):null;
                if(info!=null)
                {
                    var palette=DeskMarkTextures.For(player,info.colour,Plugin.DeskMarkStrength.Value);
                    foreach(var state in visual.Renderers)palette.Get(state.Source);
                }
            }
        }

        internal static void Forget(DeskInteraction desk)
        {
            DeskVisual visual;if(!Desks.TryGetValue(desk,out visual))return;
            Restore();Desks.Remove(desk);
            foreach(var seen in Seen.Values)seen.Remove(visual);
        }

        internal static void Forget(Player player){Restore();Seen.Remove(player);DeskMarkTextures.Forget(player);}
        internal static void Clear(){Restore();Seen.Clear();Desks.Clear();DeskMarkTextures.Clear();}

        private static void BeforeCamera(Camera camera)
        {
            // Also restore for UI/map/unbound cameras, so a previous view cannot leak.
            Restore();
            int strength=Plugin.DeskMarkStrength.Value;
            if(strength<=0||Seen.Count==0)return;
            var manager=CameraManager.GetInstance();if(manager==null)return;
            var player=manager.GetCameraTargetCharacter(camera) as Player;
            HashSet<DeskVisual> seen;
            if(!Local(player)||player.m_Gamer.m_eCharacterSelectionStage!=Gamer.CharacterSelectionStage.EnabledInGame
                ||!Seen.TryGetValue(player,out seen))return;
            var data=PlayerDataManager.GetInstance();if(data==null)return;
            var info=data.GetPlayerSpecificStuff(player.m_PlayerNumber);if(info==null)return;
            var palette=DeskMarkTextures.For(player,info.colour,strength);
            int cameraLayers=camera.cullingMask;
            var ownDesk=player.GetMyDesk();
            foreach(var desk in seen)
            {
                // A desk may have become the player's own after they searched it.
                if(desk.Interaction==null||desk.Interaction==ownDesk||desk.Interaction.GetOwner()==player)continue;
                foreach(var state in desk.Renderers)
                    if(state.Renderer!=null&&state.Renderer.enabled&&state.Object.activeInHierarchy
                        &&(cameraLayers&(1<<state.Object.layer))!=0)
                    {
                        var texture=palette.Get(state.Source);
                        if(texture==null)continue;
                        // GetPropertyBlock copies all native lighting/animation properties.
                        // Both blocks and renderer lists are allocated once, on first search.
                        state.Renderer.GetPropertyBlock(state.Original);
                        state.Renderer.GetPropertyBlock(state.Tinted);
                        state.Tinted.SetTexture(_mainTex,texture);
                        Applied.Add(state);
                        state.Renderer.SetPropertyBlock(state.Tinted);
                    }
            }
        }

        private static void AfterCamera(Camera camera){Restore();}
        private static void Restore()
        {
            for(int i=0;i<Applied.Count;i++)
            {
                var state=Applied[i];
                if(state.Renderer!=null)state.Renderer.SetPropertyBlock(state.Original);
            }
            Applied.Clear();
        }

        private sealed class DeskVisual
        {
            internal readonly DeskInteraction Interaction;
            internal readonly List<RendererState> Renderers=new List<RendererState>();
            internal DeskVisual(DeskInteraction desk)
            {
                Interaction=desk;
                // Match native DeskWrapper's mesh scope; never color the floor or colliders.
                foreach(var renderer in desk.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var material=renderer.sharedMaterial;
                    if(material==null||!material.HasProperty(_color)||!material.HasProperty(_mainTex))continue;
                    if(renderer.name.IndexOf("shadow",StringComparison.OrdinalIgnoreCase)>=0
                        ||(material.shader!=null&&material.shader.name.IndexOf("shadow",StringComparison.OrdinalIgnoreCase)>=0))continue;
                    Renderers.Add(new RendererState(renderer,material.mainTexture as Texture2D));
                }
            }
        }

        private sealed class RendererState
        {
            internal readonly MeshRenderer Renderer;
            internal readonly GameObject Object;
            internal readonly Texture2D Source;
            internal readonly MaterialPropertyBlock Original=new MaterialPropertyBlock(),Tinted=new MaterialPropertyBlock();
            internal RendererState(MeshRenderer renderer,Texture2D source){Renderer=renderer;Object=renderer.gameObject;Source=source;}
        }
    }

    internal static class DeskSearchMarkPatches
    {
        [HarmonyPostfix,HarmonyPatch(typeof(DeskMenu),"Show")]
        internal static void Shown(DeskMenu __instance,bool __result){DeskSearchMarks.Opened(__instance,__result);}

        // These native messages reach both host and guests. Same-day resyncs are not refreshes.
        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"RPC_SetRefreshedItemContainerDay")]
        internal static void Refresh(int RefreshedItemContainerDay,int ___m_RefreshedItemContainerDay)
        {if(RefreshedItemContainerDay!=___m_RefreshedItemContainerDay)DeskSearchMarks.Clear();}

        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"RPC_MasterSendingSync")]
        internal static void Sync(int RefreshedItemContainerDay,int ___m_RefreshedItemContainerDay)
        {Refresh(RefreshedItemContainerDay,___m_RefreshedItemContainerDay);}

        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"StartInit")]
        internal static void Loading(){DeskSearchMarks.Clear();}

        [HarmonyPrefix,HarmonyPatch(typeof(RoutineManager),"OnDestroy")]
        internal static void Leaving(){DeskSearchMarks.Clear();}

        [HarmonyPrefix,HarmonyPatch(typeof(DeskInteraction),"OnDestroy")]
        internal static void DeskDestroyed(DeskInteraction __instance){DeskSearchMarks.Forget(__instance);}

        [HarmonyPrefix,HarmonyPatch(typeof(Player),"OnDestroy")]
        internal static void PlayerDestroyed(Player __instance){DeskSearchMarks.Forget(__instance);}
    }
}
