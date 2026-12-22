using UnityEngine;

namespace LuckyTrio
{
    [CreateAssetMenu(menuName = "Lucky Trio/Reel timing")]
    public sealed class ReelTiming : ScriptableObject
    {
        [Min(0f)] public float windUp = 0.17f;
        [Min(0f)] public float acceleration = 0.33f;
        [Min(0f)] public float cruise = 0.65f;
        [Min(0.01f)] public float braking = 0.72f;
        [Min(0.01f)] public float settle = 0.21f;
        [Min(0f)] public float stagger = 0.70f;
        [Range(0f, 0.2f)] public float pullback = 0.065f;
        [Range(0f, 0.2f)] public float overshoot = 0.047f;

        [Min(0)] public float symbolsPerSecond;

        // The extra distance covered by later reels keeps all three at the same
        // cruising speed. Aligning the stop can add up to three more symbols.
        public int MinimumSteps(int reel)
        {
            if (symbolsPerSecond <= 0) return 8 + reel * 4;
            float effectiveTime = cruise + reel * stagger + .5f * (acceleration + braking);
            return Mathf.RoundToInt(symbolsPerSecond * effectiveTime);
        }

        public float Impact(int reel) => windUp + acceleration + cruise + stagger * reel + braking;
        public float Duration(int reel) => Impact(reel) + settle;

        // Integrate reversible easing analytically. Even after a dropped frame the
        // result depends only on elapsed time, never on accumulated pixel increments.
        public float Position(float time, int reel, int steps, out float speed)
        {
            speed = 0;
            if (time < 0) return 0;
            if (time < windUp) return -pullback * Mathf.SmoothStep(0, 1, time / windUp);
            float after = time - Impact(reel);
            if (after >= settle) return steps;
            if (after >= 0)
            {
                float t = after / settle;
                return steps + overshoot * Mathf.Cos(t * Mathf.PI * 1.6f) * (1 - t) * (1 - t);
            }

            float flat = cruise + stagger * reel;
            float peak = (steps + overshoot + pullback) / (flat + 0.5f * (acceleration + braking));
            float elapsed = time - windUp;
            if (elapsed < acceleration)
            {
                float t = elapsed / acceleration;
                speed = peak * Mathf.SmoothStep(0, 1, t);
                return -pullback + peak * acceleration * IntegratedRamp(t);
            }
            if (elapsed < acceleration + flat)
            {
                speed = peak;
                return -pullback + peak * (elapsed - acceleration * 0.5f);
            }
            float remaining = -after / braking;
            speed = peak * Mathf.SmoothStep(0, 1, remaining);
            return steps + overshoot - peak * braking * IntegratedRamp(remaining);
        }

        // Integral of smoothstep(t) = 3t² - 2t³.
        private static float IntegratedRamp(float t) => t * t * t * (1f - 0.5f * t);
    }
}
