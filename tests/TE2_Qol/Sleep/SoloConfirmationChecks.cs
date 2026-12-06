using TE2_Qol;
using UnityEngine;

static partial class Program
{
    static void SoloFrame()
    {Time.frameCount++;SleepAccelerationRuntime.Tick();SoloSleepConfirmation.Tick();}
    static void SoloConfirmation()
    {
        var clock=Reset(players:1);var player=Player.Players[0];
        player.m_Gamer.m_RewiredPlayer.Held.Add("PrimaryInteraction");SoloFrame();
        Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward&&T17DialogBoxManager.Requests==0,"solo accidental bed press cannot accelerate or confirm through the held entry key");
        player.m_Gamer.m_RewiredPlayer.Held.Clear();player.m_Gamer.m_RewiredPlayer.Up.Add("PrimaryInteraction");SoloFrame();
        Check(T17DialogBoxManager.Requests==0,"bed entry release frame also waits before showing confirmation");
        player.m_Gamer.m_RewiredPlayer.Up.Clear();T17DialogBoxManager.Other=true;SoloFrame();
        Check(T17DialogBoxManager.Requests==0,"another native modal has priority");
        T17DialogBoxManager.Other=false;SoloFrame();
        Check(T17DialogBoxManager.Box.IsActive&&T17DialogBoxManager.Single&&T17DialogBoxManager.Target==player,"native confirmation is bound to the solo player");
        float before=clock.Seconds;clock.Step(.1f);
        Check(clock.Seconds==before+3&&clock.NativeFactor()==1&&!SleepAccelerationRuntime.Active,"waiting for a decision remains ordinary resting time");
        float stopTime=1;bool stopped=true;
        Check(!SleepAccelerationPatches.StopInteraction(player,ref stopTime,ref stopped)&&stopTime==0&&!stopped,"modal prevents native stop-interaction from consuming UI keys");
        var box=T17DialogBoxManager.Box;player.m_Gamer.m_RewiredPlayer.Held.Add("PrimaryInteraction");box.Confirm();
        Check(SleepAccelerationRuntime.Active&&clock.m_bFastForward&&!box.IsActive&&player.Swallows>0,"native Hide-before-Confirm callback starts acceleration only after explicit approval");
        stopTime=1;Check(!SleepAccelerationPatches.StopInteraction(player,ref stopTime,ref stopped),"confirm press cannot also eject the player from bed");
        Time.frameCount++;player.m_Gamer.m_RewiredPlayer.Held.Clear();player.m_Gamer.m_RewiredPlayer.Up.Add("PrimaryInteraction");
        Check(SoloSleepConfirmation.BlocksStopInteraction(player),"confirm release remains consumed");
        Time.frameCount++;player.m_Gamer.m_RewiredPlayer.Up.Clear();
        Check(!SoloSleepConfirmation.BlocksStopInteraction(player),"ordinary get-up input is restored after neutral");
        clock.Set(86400+7*3600);SoloFrame();Check(!SleepAccelerationRuntime.Active&&!box.IsActive,"solo approval does not override the morning prohibition");
        clock.Set(86400+8*3600);SoloFrame();
        Check(SleepAccelerationRuntime.Active&&T17DialogBoxManager.Requests==1,"approved bed visit resumes after morning without repeated questions");
        player.Sleeping=false;SleepAccelerationPatches.BedChanged(clock);player.Sleeping=true;SoloFrame();
        Check(!SleepAccelerationRuntime.Active&&T17DialogBoxManager.Requests==2&&box.IsActive,"getting up revokes consent; a new daytime bed visit asks again");
        box.Decline();Check(!SleepAccelerationRuntime.Active&&!clock.m_bFastForward&&player.Sleeping,"decline preserves ordinary resting instead of getting up or accelerating");
        for(int i=0;i<4;i++)SoloFrame();
        Check(T17DialogBoxManager.Requests==2&&!box.IsActive,"decline is remembered for this bed visit without repeated modal spam");
        clock.Set(clock.Seconds+60);SoloFrame();Check(!SleepAccelerationRuntime.Active,"routine/time progression cannot reverse a declined answer");
        clock.Set(86400+23*3600);SoloFrame();Check(clock.NativeFactor()==100&&T17DialogBoxManager.Requests==2,"declining daytime acceleration never disables native LightsOut sleep");

        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;box.Cancel();
        Check(!SleepAccelerationRuntime.Active&&Player.Players[0].Sleeping,"cancel/back has the same safe ordinary-rest outcome");
        SoloFrame();Check(T17DialogBoxManager.Requests==1,"cancel/back also prevents repeated questions until leaving bed");
        clock=Reset(23*3600,1);SoloFrame();
        Check(!T17DialogBoxManager.Box.IsActive&&T17DialogBoxManager.Requests==0&&clock.NativeFactor()==100,"solo native night sleep never opens this modal");
        clock.Set(86400+8*3600);SoloFrame();Check(T17DialogBoxManager.Box.IsActive&&!SleepAccelerationRuntime.Active,"remaining in bed after an unconfirmed night asks before daytime acceleration");

        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;var late=box.OnConfirm;
        Player.Players[0].Sleeping=false;SleepAccelerationPatches.BedChanged(clock);late(box);
        Check(!box.IsActive&&!SleepAccelerationRuntime.Active&&!clock.m_bFastForward,"leaving bed closes confirmation and rejects a late cached answer");
        Player.Players[0].Sleeping=true;SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        MultiplayerSession.Settings=Settings(false);SleepAccelerationRuntime.Tick();late(box);
        Check(!box.IsActive&&!SleepAccelerationRuntime.Active,"setting off invalidates a pending answer");
        MultiplayerSession.Settings=Settings(true);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        clock.Set(23*3600);SleepAccelerationRuntime.Tick();late(box);
        Check(!box.IsActive&&!SleepAccelerationRuntime.Active&&clock.NativeFactor()==100,"transition into LightsOut cancels pending daytime UI and uses native sleep");
        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        clock.Set(86400+7*3600);SleepAccelerationRuntime.Tick();late(box);
        Check(!box.IsActive&&!SleepAccelerationRuntime.Active,"entering morning invalidates a pending solo answer");

        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        Player.Players.Add(new Player());SleepAccelerationRuntime.Tick();late(box);
        Check(!box.IsActive&&SleepAccelerationRuntime.Active&&clock.m_bFastForward,"a second local player closes solo UI and retains multiplayer automatic acceleration");
        clock=Reset(players:2);Player.Players[1].Sleeping=false;SoloFrame();
        Check(!SleepAccelerationRuntime.Active&&T17DialogBoxManager.Requests==0,"one accidental sleeper in multiplayer does not ask or accelerate");
        Player.Players[1].Sleeping=true;SoloFrame();
        Check(SleepAccelerationRuntime.Active&&T17DialogBoxManager.Requests==0,"all multiplayer sleepers still accelerate directly without confirmation");
        clock=Reset(players:1);QolPeers.Online=true;PhotonNetwork.room=new();SoloFrame();
        Check(T17DialogBoxManager.Box.IsActive&&!SleepAccelerationRuntime.Active,"a solo local player alone in an online room has the same accidental-touch protection");

        clock=Reset(players:1);T17DialogBoxManager.AutoShow=false;SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        Check(T17DialogBoxManager.Queue.Count==1&&!box.IsActive&&!SleepAccelerationRuntime.Active,"native queued show cannot pre-authorize acceleration");
        Player.Players[0].Sleeping=false;SleepAccelerationRuntime.Tick();T17DialogBoxManager.Flush();late(box);
        Check(T17DialogBoxManager.Queue.Count==0&&!box.IsActive&&!SleepAccelerationRuntime.Active,"queued confirmation is removed when its bed visit ends");
        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;
        box.OnConfirm=delegate{};SoloSleepConfirmation.Tick();late(box);
        Check(box.IsActive&&!SleepAccelerationRuntime.Active,"pooled dialog reuse is neither hidden nor allowed to approve the old request");
        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;box.Hide();SoloSleepConfirmation.Tick();Time.frameCount++;
        Check(!SoloSleepConfirmation.BlocksStopInteraction(Player.Players[0])&&!SleepAccelerationRuntime.Active,"native external Hide before the first observed active frame cannot leave a permanent input block");
        clock=Reset(players:1);T17DialogBoxManager.ThrowInitialize=true;SoloFrame();
        Check(T17DialogBoxManager.Releases>0&&!SleepAccelerationRuntime.Active,"failed dialog initialization releases its pool reservation and never accelerates");
        int requests=T17DialogBoxManager.Requests;SoloFrame();Check(T17DialogBoxManager.Requests==requests,"UI failure is safe and does not retry every frame");
        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;SleepAccelerationPatches.Destroyed(clock);late(box);
        Check(!box.IsActive&&!clock.m_bFastForward&&!SleepAccelerationRuntime.Active,"scene teardown closes UI and invalidates callbacks");
        clock=Reset(players:1);SoloFrame();box=T17DialogBoxManager.Box;late=box.OnConfirm;SleepAccelerationRuntime.Shutdown();late(box);
        Check(!box.IsActive&&!clock.m_bFastForward&&!SleepAccelerationRuntime.Active,"mod stop also releases confirmation and cannot accept a late answer");
    }
}
