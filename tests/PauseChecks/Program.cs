using System;
using TE2_Qol;
using UnityEngine;
class Program
{
 static int count;
 static void Check(bool ok,string message){if(!ok)throw new Exception(message);count++;}
 static void Reset(bool online=false,bool guest=false,int host=1)
 {
  GamePause.Shutdown();PhotonNetwork.room=online?new Room():null;PhotonNetwork.offlineMode=!online;PhotonNetwork.isMasterClient=!guest;PhotonNetwork.masterClient=new PhotonPlayer{ID=host};
  GlobalStart.Instance=new GlobalStart();PauseMenu.Current=null;Time.timeScale=1;CutsceneManagerBase.Playing=false;T17DialogBoxManager.Open=false;GamePause.Focus(true);
  Plugin.PauseShortcut.Value.Down=false;Plugin.PauseShortcut.Value.MainKey=KeyCode.F9;Plugin.PauseShortcut.Value.Modifiers=new KeyCode[0];Input.ModifierHeld=false;
  Player.All.Clear();Player.All.Add(new Player());InGameMenuFlow.Instance=new InGameMenuFlow();GamePause.Tick();
 }
 static void Key(){GamePause.Tick();KeyboardActions.TogglePause();}
 static void Main()
 {
  var host=new PauseState();host.Reset(7,false);var guest=new PauseState();guest.Reset(7,true);
  Check(!guest.Set(true),"guest cannot author state");Check(guest.Accept(host.Encode())&&!guest.Paused,"initial state");
  host.Set(true);string paused=host.Encode();Check(guest.Accept(paused)&&guest.Paused,"host pause accepted");
  host.Set(false);Check(guest.Accept(host.Encode())&&!guest.Paused,"resume accepted");Check(!guest.Accept(paused)&&!guest.Paused,"stale pause ignored");
  foreach(var value in new[]{null,"","7|bad|1|1","9|"+Guid.NewGuid().ToString("N")+"|2|1","7|"+Guid.Empty+"|2|1","7|"+Guid.NewGuid()+"|-1|1","7|"+Guid.NewGuid()+"|2|yes"})
   Check(!guest.Accept(value),"malformed or wrong authority rejected");
  guest.Reset(8,false);Check(!guest.Paused&&!guest.Guest,"new master resets transient pause");
  Reset();Key();
  Check(GamePause.Active&&Time.timeScale==0&&PauseMenu.Current==null,"pause freezes without opening a menu");
  for(int i=0;i<60;i++)GamePause.Tick();
  Check(InGameMenuFlow.Instance.Opens==0,"paused ticks never force a menu open");
  Check(GamePause.MapDeltaTime()==Time.unscaledDeltaTime&&UpdateManager.deltaTime==.01f,"map input uses realtime without changing simulation time");
  InGameMenuFlow.Instance.OpenPauseMenu(Player.All[0]);var menu=PauseMenu.Current;menu.ResumeGame();
  Check(GamePause.Active&&Time.timeScale==0&&!menu.gameObject.activeInHierarchy,"continue or escape closes local menu but retains global pause");
  for(int i=0;i<5;i++)GamePause.Tick();
  Check(InGameMenuFlow.Instance.Opens==1&&!menu.gameObject.activeInHierarchy,"closed menu stays closed while paused");
  Key();Check(!GamePause.Active&&Time.timeScale==1,"second shortcut alone releases pause");
  Check(GamePause.MapDeltaTime()==UpdateManager.deltaTime,"unpaused map restores native delta");
  Reset();InGameMenuFlow.Instance.OpenPauseMenu(Player.All[0]);menu=PauseMenu.Current;menu.Settings=true;Key();
  Check(GamePause.Active&&menu.gameObject.activeInHierarchy,"shortcut can pause from settings without replacing menu");
  Key();Check(!GamePause.Active&&Time.timeScale==0&&menu.gameObject.activeInHierarchy,"shortcut release preserves native singleplayer settings pause");
  menu.Settings=false;menu.ResumeGame();Check(Time.timeScale==1,"native menu resumes normally after custom pause cleared");
  Reset();GamePause.Focus(false);Key();Check(!GamePause.Active,"focus loss cannot toggle");GamePause.Focus(true);CutsceneManagerBase.Playing=true;Key();Check(!GamePause.Active,"cutscene ignored");
  Reset();T17DialogBoxManager.Open=true;Key();Check(!GamePause.Active,"modal confirmation not bypassed");T17DialogBoxManager.Open=false;
  Reset(true);var room=PhotonNetwork.room;Key();
  Check(GamePause.Active&&Time.timeScale==0&&PauseMenu.Current==null,"online host pauses without menu");
  var replica=new PauseState();replica.Reset(1,true);Check(replica.Accept(room.CustomProperties[PauseState.Property] as string)&&replica.Paused,"host publishes global pause");
  int writes=room.Writes;for(int i=0;i<60;i++)GamePause.Tick();Check(room.Writes==writes,"no per-frame network writes");
  Reset(true,true);host.Reset(1,false);host.Set(true);PhotonNetwork.room.CustomProperties[PauseState.Property]=host.Encode();GamePause.Tick();
  Check(GamePause.Active&&Time.timeScale==0&&PauseMenu.Current==null,"guest freezes without forced menu");
  InGameMenuFlow.Instance.OpenPauseMenu(Player.All[0]);menu=PauseMenu.Current;menu.ResumeGame();
  Check(GamePause.Active&&Time.timeScale==0&&!menu.gameObject.activeInHierarchy&&menu.m_ResumeButton.interactable,"guest can close menu while host pause remains");
  Key();Check(GamePause.Active&&Time.timeScale==0,"guest shortcut cannot resume all");
  InGameMenuFlow.Instance.OpenPauseMenu(Player.All[0]);menu=PauseMenu.Current;menu.Settings=true;
  host.Set(false);PhotonNetwork.room.CustomProperties[PauseState.Property]=host.Encode();GamePause.Tick();
  Check(!GamePause.Active&&Time.timeScale==1&&menu.gameObject.activeInHierarchy&&menu.Settings,"host resume preserves guest settings");
  Reset(true,true);GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.LOADING;host.Reset(1,false);host.Set(true);PhotonNetwork.room.CustomProperties[PauseState.Property]=host.Encode();GamePause.Tick();
  Check(!GamePause.Active&&Time.timeScale==1,"late join finishes loading while host paused");GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;GamePause.Tick();
  Check(GamePause.Active&&Time.timeScale==0&&PauseMenu.Current==null,"late join freezes once ready without menu");
  PhotonNetwork.isMasterClient=true;PhotonNetwork.masterClient=new PhotonPlayer{ID=2};GamePause.Tick();
  Check(!GamePause.Active&&Time.timeScale==1,"master migration cannot strand paused room");
  Reset(true);Key();GamePause.Leaving();Check(!GamePause.Active&&Time.timeScale==1,"exit releases timescale immediately");GamePause.Tick();Check(!GamePause.Active,"exit cannot reacquire pause before mode changes");
  GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.FRONTEND;GamePause.Tick();GlobalStart.Instance.Mode=GlobalStart.GLOBALSTART_MODE.IN_LEVEL;GamePause.Tick();Check(!GamePause.Active,"new level does not inherit pause");
  Reset(true,true);host.Reset(1,false);host.Set(true);PhotonNetwork.room.CustomProperties[PauseState.Property]=host.Encode();GamePause.Tick();
  PhotonNetwork.room=null;PhotonNetwork.offlineMode=true;GamePause.Tick();Check(!GamePause.Active&&Time.timeScale==1,"disconnect restores local time");
  Reset();Time.timeScale=.5f;Key();Key();Check(Time.timeScale==.5f,"prior positive timescale preserved");
  Console.WriteLine("PASS "+count+" independent pause and network lifecycle checks");
 }
}
