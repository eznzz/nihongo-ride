using NUnit.Framework;
using NihongoRide.Core;
public class DawnCycleTests
{
    [Test] public void DefaultCycleBoundaries()
    {
        var c = new DawnCycle();
        Assert.AreEqual(3600d,c.Duration);
        Assert.AreEqual(0f,c.Sample(0).Progress);
        Assert.AreEqual(.5f,c.Sample(600).Progress);
        Assert.AreEqual(1f,c.Sample(1200).Progress);
        Assert.AreEqual(1f,c.Sample(1800).Progress);
        Assert.AreEqual(.5f,c.Sample(2400).Progress);
        Assert.AreEqual(0f,c.Sample(3000).Progress);
        Assert.AreEqual(0f,c.Sample(3600).Progress);
    }
    [Test] public void NonCyclicHoldsAtDawn()
    {
        Assert.AreEqual(1f,new DawnCycle(cyclic:false).Sample(10000).Progress);
    }
    [Test] public void CustomDurations()
    {
        var c = new DawnCycle(10,0,20,0);
        Assert.AreEqual(.5f,c.Sample(20).Progress);
        Assert.AreEqual(0f,c.Sample(30).Progress);
    }
}
