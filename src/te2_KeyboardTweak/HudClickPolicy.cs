namespace TE2_KeyboardTweak
{
    internal static class HudClickPolicy
    {
        internal const float UseThreshold=.2f;
        internal static bool IsClick(float elapsed){return elapsed>=0f&&elapsed<UseThreshold;}
    }
}
