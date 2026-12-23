using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class TerrainLodEdgeTests
    {
        [TestCase(2,4,2,0,2,.5)]
        [TestCase(2,16,6,0,8,.375)]
        [TestCase(4,16,60,12,16,.75)]
        [TestCase(2,16,64,32,32,0)]
        public void Brackets(int fine,int coarse,int x,int lo,int hi,double fraction)
        {
            var b=TerrainLodEdge.Bracket(x,fine,coarse);
            Assert.AreEqual(lo,b.lower);Assert.AreEqual(hi,b.upper);Assert.AreEqual(fraction,b.fraction);
        }
        [Test] public void InvalidRatio()
        {Assert.Throws<System.ArgumentOutOfRangeException>(()=>TerrainLodEdge.Bracket(2,2,3));}
    }
}
