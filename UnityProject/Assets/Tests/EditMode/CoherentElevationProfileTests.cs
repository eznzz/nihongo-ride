using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class CoherentElevationProfileTests
    {
        static CoherentElevationProfile Create()=>new CoherentElevationProfile(2026,i=>(0d,i*440d));
        [Test] public void InitialParkingIsFlat()
        {
            var p=Create();Assert.AreEqual(p.Sample(0),p.Sample(80));
        }
        [Test] public void BoundsHoldAcrossManyAnchors()
        {
            var p=Create();
            for(int i=0;i<64000;i+=4)
            {
                var s=p.Sample(i);
                Assert.That(Math.Abs(s.grade),Is.LessThanOrEqualTo(CoherentElevationProfile.GradeLimit));
                Assert.That(Math.Abs(s.gradeRate),Is.LessThanOrEqualTo(CoherentElevationProfile.GradeRateLimit));
            }
        }
        [Test] public void AnchorBoundariesAreC2()
        {
            var p=Create();
            for(int i=1;i<20;i++)
            {
                double x=i*640;
                var a=p.Sample(x-.001);var b=p.Sample(x);var c=p.Sample(x+.001);
                Assert.That(a.height,Is.EqualTo(b.height).Within(1e-8));
                Assert.That(c.height,Is.EqualTo(b.height).Within(1e-8));
                Assert.That(Math.Abs(a.gradeRate-c.gradeRate),Is.LessThan(1e-7));
                Assert.AreEqual(0,b.grade);Assert.AreEqual(0,b.gradeRate);
            }
        }
        [Test] public void IndependentAccessIsDeterministic()
        {
            var a=Create();var b=Create();
            var expected=a.Sample(1000000);b.Sample(10);b.Sample(9999999);
            Assert.AreEqual(expected,b.Sample(1000000));
        }
        [Test] public void InvalidStationRejected()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>Create().Sample(-1));
            Assert.Throws<ArgumentOutOfRangeException>(()=>Create().Sample(double.NaN));
        }
    }
}
