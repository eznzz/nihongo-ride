using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class BalancedRouteElevationTests
    {
        [Test] public void ConstantAndParking()
        {
            var p=new BalancedRouteElevation(s=>140);
            Assert.AreEqual(p.Sample(0),p.Sample(80));
            Assert.That(p.Sample(9000).height,Is.EqualTo(140).Within(1e-9));
        }
        [Test] public void BetweenBothScales()
        {
            Func<double,double> target=s=>110+90*Math.Sin(s/1800);
            var p=new BalancedRouteElevation(target);
            var a=new SmoothedRouteElevation(target,2048,4096);
            var b=new SmoothedRouteElevation(target,4096,4096);
            for(int s=0;s<20000;s+=137)
            {
                double x=a.Sample(s).height,y=b.Sample(s).height;
                Assert.That(p.Sample(s).height,Is.EqualTo(y+.45*(x-y)).Within(1e-10));
            }
        }
        [Test] public void DerivativesAndRegionJoins()
        {
            var p=new BalancedRouteElevation(s=>110+90*Math.Sin(s/1800));
            foreach(double s in new[]{80d,640d,1280d,2560d,3840d,4176d,10000d})
            {
                var a=p.Sample(s-.01);var b=p.Sample(s+.01);var c=p.Sample(s);
                Assert.That((b.height-a.height)/.02,Is.EqualTo(c.grade).Within(1e-7));
                Assert.That((b.grade-a.grade)/.02,Is.EqualTo(c.gradeRate).Within(1e-8));
            }
        }
        [Test] public void RepresentativeTargetsRespectLimits()
        {
            foreach(Func<double,double> target in new Func<double,double>[]{
                s=>110+98*Math.Sin(s/1000),
                s=>s<5000?12:208,
                s=>s<5000?208:12})
            {
                var p=new BalancedRouteElevation(target);
                for(int s=0;s<16000;s+=16)
                {
                    var v=p.Sample(s);
                    Assert.That(Math.Abs(v.grade),Is.LessThanOrEqualTo(.08), "station "+s);
                    Assert.That(Math.Abs(v.gradeRate),Is.LessThanOrEqualTo(.001), "station "+s);
                }
            }
        }
    }
}
