using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class CruiseBrakeTests
    {
        [Test] public void ReleasedIsZero() => Assert.That(CruiseBrake.Torque(0,true,1,0),Is.Zero);
        [Test] public void WetReducesMovingTorque() => Assert.That(CruiseBrake.Torque(1,true,1,35),Is.EqualTo(422.5).Within(.001));
        [Test] public void ProgressivePedal() => Assert.That(CruiseBrake.Torque(.5,false,0,35),Is.EqualTo(85).Within(.001));
        [Test] public void LowSpeedHold() => Assert.That(CruiseBrake.Torque(1,true,1,0),Is.EqualTo(1100).Within(.001));
    }
}
