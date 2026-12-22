using NUnit.Framework;
using UnityEngine;

namespace LuckyTrio.Tests
{
    public sealed class ReelTimingTests
    {
        [Test]
        public void GoldCabinetLaunchesAtSpeedAndStaggersItsStops()
        {
            var timing = UnityEditor.AssetDatabase.LoadAssetAtPath<ReelTiming>("Assets/Animations/Theatre.asset");
            for (int reel = 0; reel < 3; reel++)
            {
                int steps = timing.MinimumSteps(reel);
                Assert.AreEqual(0f, timing.Position(0f, reel, steps, out float speed), .001f);
                Assert.Greater(speed, 21f);
                Assert.AreEqual(3.30f + 1.60f * reel, timing.Impact(reel), .001f);
                Assert.AreEqual(steps, timing.Position(7f, reel, steps, out _));
            }
        }

        [Test]
        public void CurvesAreContinuousAndEndExactlyEvenAfterFrameSkips()
        {
            var timing = ScriptableObject.CreateInstance<ReelTiming>();
            try
            {
                for (int reel = 0; reel < 3; reel++)
                for (int steps = 12; steps <= 29; steps++)
                {
                    float previous = 0;
                    for (int ms = 0; ms < 4000; ms++)
                    {
                        float p = timing.Position(ms * .001f, reel, steps, out float speed);
                        Assert.Less(Mathf.Abs(p - previous), 0.04f);
                        Assert.GreaterOrEqual(speed, 0);
                        previous = p;
                    }
                    Assert.AreEqual(steps, timing.Position(5, reel, steps, out float endSpeed));
                    Assert.AreEqual(0, endSpeed);
                }
                Assert.Less(timing.Duration(0), timing.Duration(1));
                Assert.Less(timing.Duration(1), timing.Duration(2));
            }
            finally { Object.DestroyImmediate(timing); }
        }
    }
}
