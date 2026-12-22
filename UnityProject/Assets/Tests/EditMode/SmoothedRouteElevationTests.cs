using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class SmoothedRouteElevationTests
    {
        static SmoothedRouteElevation Create()=>new SmoothedRouteElevation(s=>110+90*Math.Sin(s/1800));
        [Test] public void ConstantTargetStaysConstant()
        {
            var p=new SmoothedRouteElevation(s=>140);
            var a=p.Sample(12345);
            Assert.That(a.height,Is.EqualTo(140).Within(1e-10));
            Assert.That(a.grade,Is.EqualTo(0).Within(1e-10));
        }
        [Test] public void FlatStartAndSmoothJoin()
        {
            var p=Create();Assert.AreEqual(p.Sample(0),p.Sample(80));
            Assert.That(Math.Abs(p.Sample(80.01).grade),Is.LessThan(1e-8));
            var a=p.Sample(2128-.001);var b=p.Sample(2128+.001);
            Assert.That(Math.Abs(a.grade-b.grade),Is.LessThan(1e-6));
            Assert.That(Math.Abs(a.gradeRate-b.gradeRate),Is.LessThan(1e-6));
        }
        [Test] public void AnalyticDerivativesMatchFiniteDifferences()
        {
            var p=Create();
            foreach(double s in new[]{500d,1280d,2128d,2560d,10000d})
            {
                var a=p.Sample(s-.01);var b=p.Sample(s+.01);var c=p.Sample(s);
                Assert.That((b.height-a.height)/.02,Is.EqualTo(c.grade).Within(1e-7));
                Assert.That((b.grade-a.grade)/.02,Is.EqualTo(c.gradeRate).Within(1e-8));
            }
        }
        [Test] public void RegionBoundaryDoesNotForceFlatGrade()
        {
            var p=Create();Assert.That(Math.Abs(p.Sample(3840).grade),Is.GreaterThan(1e-4));
        }
        [Test] public void DeterministicRandomAccess()
        {
            var p=Create();var q=Create();q.Sample(99999);
            Assert.AreEqual(p.Sample(123456),q.Sample(123456));
        }
    }
}
