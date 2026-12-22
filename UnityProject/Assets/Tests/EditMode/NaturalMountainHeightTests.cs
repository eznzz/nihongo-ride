using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class NaturalMountainHeightTests
    {
        [Test] public void MatchesSurfaceAtLogicalCoordinates()
        {
            var source=new NaturalMountainHeight(2026);
            var surface=new WorldMountainSurface(2026,new EndlessSerpentine(2026));
            foreach(double x in new[]{-118d,0d,120d,100000d})
            foreach(double z in new[]{0d,1148d,1216d,900000d})
                Assert.AreEqual(surface.NaturalHeight(x,z),source.Height(x,z));
            Assert.AreEqual(0,surface.CachedIndexes);
        }
        [Test] public void KnownDiagnosticHeightIsPreserved()
        {
            Assert.That(new NaturalMountainHeight(2026).Height(-118,1148),Is.EqualTo(154.012).Within(.00051));
        }
        [Test] public void IndependentInstancesAreDeterministic()
        {
            var a=new NaturalMountainHeight(42);var b=new NaturalMountainHeight(42);
            Assert.AreEqual(a.Height(-32,880),b.Height(-32,880));
            Assert.Throws<ArgumentOutOfRangeException>(()=>a.Height(double.NaN,0));
        }
    }
}
