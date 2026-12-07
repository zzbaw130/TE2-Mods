public class T17ItemTooltip:UnityEngine.Component{}
public class CraftingTooltip:UnityEngine.Component
{public class Bar{public float value;}public Bar m_HoldToCraftBar;}
namespace HarmonyLib
{
 public class Traverse
 {
  object target;string field;
  public static Traverse Create(object value)=>new(){target=value};
  public Traverse Field(string name){field=name;return this;}
  public void SetValue(object value){target.GetType().GetField(field,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic)?.SetValue(target,value);}
  public T GetValue<T>()=>(T)target.GetType().GetField(field,System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic).GetValue(target);
 }
}
