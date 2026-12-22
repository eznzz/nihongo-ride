using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class NaturalMountainSlopeTests
    {
        [TestCase(2026)]
        [TestCase(52)]
        [TestCase(-17)]
        public void NaturalGradientIsBounded(int seed)
        {
            var surface=new WorldMountainSurface(seed,new EndlessSerpentine(seed));
            const double h=.05;
            for(int z=-500;z<=500;z+=13)
            for(int x=-500;x<=500;x+=17)
            {
                double dx=(surface.NaturalHeight(x+h,z)-surface.NaturalHeight(x-h,z))/(2*h);
                double dz=(surface.NaturalHeight(x,z+h)-surface.NaturalHeight(x,z-h))/(2*h);
                Assert.That(Math.Sqrt(dx*dx+dz*dz),Is.LessThanOrEqualTo(1.000001));
            }
        }
        [Test] public void NaturalReliefRetainsVariation()
        {
            var s=new WorldMountainSurface(2026,new EndlessSerpentine(2026));
            double min=double.PositiveInfinity,max=double.NegativeInfinity;
            for(int x=-2000;x<=2000;x+=100)
            for(int z=-2000;z<=2000;z+=100)
            {double y=s.NaturalHeight(x,z);min=Math.Min(min,y);max=Math.Max(max,y);}
            Assert.That(max-min,Is.GreaterThan(30));
        }
    }
}
