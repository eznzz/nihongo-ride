using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class ElevationDetailBlendTests
    {
        [Test] public void BlendsAllDerivatives()
        {
            var p=new ElevationDetailBlend(s=>(100d,.02,0d),s=>(120d,.06,.0004),.5);
            var v=p.Sample(0);
            Assert.That(v.height,Is.EqualTo(110));
            Assert.That(v.grade,Is.EqualTo(.04).Within(1e-12));
            Assert.That(v.gradeRate,Is.EqualTo(.0002).Within(1e-12));
        }
        [Test] public void PreservesFlatStart()
        {
            Func<double,double> t=s=>110+90*Math.Sin(s/1000);
            var a=new BalancedRouteElevation(t);var b=new SmoothedRouteElevation(t,1024,4096);
            var p=new ElevationDetailBlend(a.Sample,b.Sample,.75);
            Assert.AreEqual(p.Sample(0),p.Sample(80));
        }
        [Test] public void RejectsInvalidWeight()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>new ElevationDetailBlend(s=>(0,0,0),s=>(0,0,0),1.1));
        }
    }
}
