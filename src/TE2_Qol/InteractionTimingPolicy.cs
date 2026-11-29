using System;

namespace TE2_Qol
{
    internal static class InteractionTimingPolicy
    {
        internal const int PotatoMinimum=10,PotatoMaximum=60,PotatoStep=10;
        internal const float DeskStep=0.1f;
        internal const float MovementStep=0.25f;

        internal static int PotatoSeconds(int configured)
        {
            int clamped=Math.Max(PotatoMinimum,Math.Min(PotatoMaximum,configured));
            return (int)Math.Round(clamped/(double)PotatoStep,MidpointRounding.AwayFromZero)*PotatoStep;
        }

        internal static float NormalizeDeskRate(float configured)
        {
            if(float.IsNaN(configured))return 1f;
            return Math.Max(0f,Math.Min(1f,configured));
        }

        internal static float DeskSeconds(float nativeSeconds,bool hasOwner,float configured)
        {
            // Every DeskInteraction uses the same native timer, including unowned and medical desks.
            return nativeSeconds*NormalizeDeskRate(configured);
        }

        internal static float NormalizeMovementRate(float configured)
        {
            if(float.IsNaN(configured))return 1f;
            return Math.Max(1f,Math.Min(3f,configured));
        }

        internal static float MovementSpeed(float nativeSpeed,float configured)
        {
            return nativeSpeed*NormalizeMovementRate(configured);
        }
    }
}
