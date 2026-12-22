using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class TerrainSlopePolicyTests
    {
        [Test] public void NaturalLimits()
        {
            Assert.That(TerrainSlopePolicy.LimitDegrees(0),Is.EqualTo(12));
            Assert.That(TerrainSlopePolicy.LimitDegrees(10),Is.EqualTo(25));
            Assert.That(TerrainSlopePolicy.LimitDegrees(40),Is.EqualTo(35));
            Assert.That(TerrainSlopePolicy.LimitDegrees(80),Is.EqualTo(45));
            Assert.That(TerrainSlopePolicy.LimitDegrees(80,true),Is.EqualTo(60));
        }
        [TestCase(false,180,5,8,false)]
        [TestCase(true,90,5,8,false)]
        [TestCase(true,180,16,20,false)]
        [TestCase(true,180,5,2,false)]
        [TestCase(true,180,15,3,false)]
        [TestCase(true,180,5,8,true)]
        [TestCase(true,-180,5,-8,true)]
        public void WallEligibility(bool same,double angle,double gap,double height,bool expected)
        {
            Assert.That(TerrainSlopePolicy.AllowsWall(same,angle,gap,height),Is.EqualTo(expected));
        }
    }
}
