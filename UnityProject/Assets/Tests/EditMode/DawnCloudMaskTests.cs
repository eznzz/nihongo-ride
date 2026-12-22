using NUnit.Framework;
using NihongoRide.Core;
public class DawnCloudMaskTests
{
    [Test] public void ReturnIsFullyMasked()
    {
        var c = new DawnCycle();
        Assert.AreEqual(0f,DawnCloudMask.Sample(c,1500));
        Assert.AreEqual(.5f,DawnCloudMask.Sample(c,1650));
        Assert.AreEqual(1f,DawnCloudMask.Sample(c,1800));
        Assert.AreEqual(1f,DawnCloudMask.Sample(c,2400));
        Assert.AreEqual(1f,DawnCloudMask.Sample(c,3600));
        Assert.AreEqual(0f,DawnCloudMask.Sample(c,3900));
    }
    [Test] public void ZeroHoldMasksBeforeReturn()
    {
        var c = new DawnCycle(100,0,100,0);
        Assert.AreEqual(.5f,DawnCloudMask.Sample(c,87.5));
        Assert.AreEqual(1f,DawnCloudMask.Sample(c,100));
    }
    [Test] public void NonCyclicDoesNotMask()
    {
        Assert.AreEqual(0f,DawnCloudMask.Sample(new DawnCycle(cyclic:false),2400));
    }
}
