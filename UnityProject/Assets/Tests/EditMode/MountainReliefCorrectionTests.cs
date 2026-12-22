using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class MountainReliefCorrectionTests
    {
        [Test] public void CenterAndBoundary()
        {
            Assert.AreEqual(110,MountainReliefCorrection.Apply(150,-40,0));
            Assert.AreEqual(150,MountainReliefCorrection.Apply(150,-40,256));
            Assert.AreEqual(150,MountainReliefCorrection.Apply(150,-40,300));
        }
        [Test] public void SmoothBoundary()
        {
            double e=.01;
            Assert.Less(MountainReliefCorrection.Weight(256-e)/e/e,1e-6);
            Assert.Less((1-MountainReliefCorrection.Weight(e))/e,.00001);
        }
        [Test] public void GradientBound()
        {
            double bound=MountainReliefCorrection.PeakGradient(75);
            for(double d=.1;d<256;d+=.1)
            {
                double g=75*(MountainReliefCorrection.Weight(d-.01)-MountainReliefCorrection.Weight(d+.01))/.02;
                Assert.LessOrEqual(g,bound+1e-8);
            }
        }
        [Test] public void InvalidRadius()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(()=>MountainReliefCorrection.Weight(0,0));
        }
    }
}
