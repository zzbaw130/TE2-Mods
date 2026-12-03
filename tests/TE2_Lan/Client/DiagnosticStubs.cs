namespace TE2_Lan.Diagnostics
{
 // Rendering and Harmony engine are isolated; the production controller/history run unchanged.
 internal static class DiagnosticDialogs
 {
  internal static int Restores;
  internal static void RestoreAll(){Restores++;}
  internal static void Attach(T17DialogBox dialog,Failure failure){}
 }
 internal class OperationPatch{} internal class StatusPatch{} internal class LifecyclePatches{}
 internal class TimeoutPatch{} internal class JoinPatches{} internal class DialogPatches{}
}
internal sealed class LegacyNetworkFixture:BepInEx.BaseUnityPlugin
{
 internal bool Cleaned;
 private void OnDestroy(){Cleaned=true;}
}
