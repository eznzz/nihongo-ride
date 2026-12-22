using NUnit.Framework;
using NihongoRide.Core;
public class RideSessionTests
{
    [Test] public void StartRequiresReadyWorldAndCompletesOnce()
    {
        var s = new RideSession();
        Assert.IsFalse(s.StartRide());
        Assert.IsTrue(s.WorldReady());
        Assert.IsFalse(s.CanDrive);
        Assert.IsTrue(s.StartRide());
        Assert.IsFalse(s.StartRide());
        Assert.IsFalse(s.CanDrive);
        Assert.IsTrue(s.FinishStart());
        Assert.IsTrue(s.CanDrive);
        Assert.IsFalse(s.FinishStart());
    }
    [Test] public void CannotSkipStarting()
    {
        var s = new RideSession();
        s.WorldReady();
        Assert.IsFalse(s.FinishStart());
        Assert.AreEqual(RidePhase.Parked, s.Phase);
    }
}
