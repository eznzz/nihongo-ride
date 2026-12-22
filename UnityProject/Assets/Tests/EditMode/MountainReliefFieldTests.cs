using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class MountainReliefFieldTests
    {
        [Test] public void OverlapDoesNotAccumulate()
        {
            var f=new MountainReliefField(new[]{new MountainReliefControl(0,0,60),new MountainReliefControl(10,0,60)});
            Assert.That(f.Correction(5,0),Is.InRange(0d,60d));
            Assert.AreEqual(0,f.Correction(1000,0));
        }
        [Test] public void OpposingControlsBlend()
        {
            var f=new MountainReliefField(new[]{new MountainReliefControl(-20,0,-60),new MountainReliefControl(20,0,60)});
            Assert.AreEqual(0,f.Correction(0,0),1e-12);
        }
        [Test] public void OrderIndependent()
        {
            var a=new MountainReliefControl(-10,0,40);var b=new MountainReliefControl(10,0,-20);
            var f=new MountainReliefField(new[]{a,b});var g=new MountainReliefField(new[]{b,a});
            for(int x=-300;x<=300;x++)Assert.AreEqual(f.Correction(x,0),g.Correction(x,0));
        }
        [Test] public void SmoothSupportEdge()
        {
            var f=new MountainReliefField(new[]{new MountainReliefControl(0,0,75)});
            Assert.Less(System.Math.Abs(f.Correction(255.99,0))/.0001,.0001);
            Assert.AreEqual(0,f.Correction(256,0));
        }
        [Test] public void SpatialCellBoundary()
        {
            var f=new MountainReliefField(new[]{new MountainReliefControl(250,0,60),new MountainReliefControl(270,0,40)});
            Assert.Less(System.Math.Abs(f.Correction(255.999,0)-f.Correction(256.001,0)),.001);
        }
    }
}
