using System.Globalization;
using BepInEx.Configuration;
using TE2_ModMenu;

namespace ExampleMod
{
 // Alternative to JSON migrations when a value needs conversion. Do not apply
 // this plan to the example's JSON-managed cfg as well: choose one owner/plan.
 public static class MigrationExample
 {
  public static void BeforeBind(ConfigFile file)
  {
   ConfigMigrations.Apply(file,new ConfigMigrationPlan(1).Step(1,context=>
   {
    // Destination wins if both old and new values exist. A malformed value throws
    // before file replacement, preserving the original cfg and version marker.
    context.Transform("Old","RatePercent","Gameplay","Rate",raw=>
    {
     double rate=double.Parse(raw,CultureInfo.InvariantCulture)/100;
     double steps=(rate-1)/0.25;
     if(double.IsNaN(rate)||double.IsInfinity(rate)||rate<1||rate>3||System.Math.Abs(steps-System.Math.Round(steps))>0.0001)
      throw new System.FormatException("Rate must be between 1 and 3 in steps of 0.25.");
     return rate.ToString(CultureInfo.InvariantCulture);
    });
    context.Remove("Old","RetiredOption");
   }));
  }
 }
}
