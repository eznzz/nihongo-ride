using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class RoadsideBlendKernelTests
    {
        [Test] public void FiniteAndPositiveAtOrigin()=>Assert.Greater(RoadsideBlendKernel.Weight(0,64),0);
        [Test] public void CoupledWeightPreservesIdealLineMass()
        {
            double oldMass=0,newMass=0;
            for(int i=-10000;i<=10000;i++)
            {
                double x=i*.1,d=x*x;
                oldMass+=8/((d+4)*(d+4));
                newMass+=RoadsideBlendKernel.CoupledWeight(d,100000);
            }
            Assert.AreEqual(oldMass,newMass,oldMass*.001);
        }
        [Test] public void Monotonic()
        {
            for(int d=0;d<64;d++)Assert.Greater(RoadsideBlendKernel.Weight(d*d,64),RoadsideBlendKernel.Weight((d+1)*(d+1),64));
        }
        [Test] public void CompactSmoothBoundary()
        {
            Assert.AreEqual(0,RoadsideBlendKernel.Weight(4096,64));
            Assert.AreEqual(0,RoadsideBlendKernel.Weight(4225,64));
            Assert.Less(RoadsideBlendKernel.Weight(63.99*63.99,64),1e-12);
        }
    }
}
