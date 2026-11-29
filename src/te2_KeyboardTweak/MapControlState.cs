using System;
namespace TE2_KeyboardTweak
{
 internal static class MapZoomMath
 {
 internal static float Apply(float current,float minimum,float maximum,float wheel,float step)
 {return Math.Max(minimum,Math.Min(maximum,current+wheel*step));}
 }
}
