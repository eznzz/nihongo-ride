using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class AdaptiveCruiseTests
    {
        [Test] public void StraightKeepsRequestedSpeed() => Assert.That(AdaptiveCruise.TargetKph(55,0,1),Is.EqualTo(55).Within(.001));
        [Test] public void WetCurveSlower() => Assert.That(AdaptiveCruise.TargetKph(55,1.0/25,1),Is.LessThan(AdaptiveCruise.TargetKph(55,1.0/25,0)));
        [Test] public void PreviewAllowsApproachSpeed() => Assert.That(AdaptiveCruise.TargetKph(55,.04,1,30),Is.GreaterThan(AdaptiveCruise.TargetKph(55,.04,1)));
        [Test] public void DownhillBrakesAtTarget()
        {
            var c=AdaptiveCruise.Command(25,25,-.08,1);
            Assert.That(c.throttle,Is.Zero);
            Assert.That(c.brake,Is.GreaterThan(.3));
        }
        [Test] public void UphillAddsThrottle()
        {
            var c=AdaptiveCruise.Command(25,25,.08,0);
            Assert.That(c.throttle,Is.GreaterThan(AdaptiveCruise.Command(25,25,0,0).throttle));
            Assert.That(c.brake,Is.Zero);
        }
        [Test] public void RecoversSpeedOnDownhill()
        {
            var c=AdaptiveCruise.Command(21.27,28.23,-.028,.487);
            Assert.That(c.throttle,Is.GreaterThan(.7));
            Assert.That(c.brake,Is.Zero);
        }
        [Test] public void OverspeedCommandsBrake()
        {
            var c=AdaptiveCruise.Command(35,25,0,0);
            Assert.That(c.throttle,Is.Zero);
            Assert.That(c.brake,Is.GreaterThan(0));
        }
    }
}
