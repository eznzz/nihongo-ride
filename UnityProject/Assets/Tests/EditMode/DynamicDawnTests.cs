using NUnit.Framework;
using NihongoRide.Core;
public class DynamicDawnTests
{
    [Test] public void DawnStopsAtUpperBound()
    {
        Assert.AreEqual(5f, DynamicDawn.Advance(new DawnLighting(.9f), .5f).SolarElevationDegrees);
    }
    [Test] public void WeatherInterpolatesContinuously()
    {
        var a = new AtmosphereProfile(0,1,0);
        var b = new AtmosphereProfile(1,0,1);
        var mid = DynamicDawn.Interpolate(a,b,.5f);
        Assert.AreEqual(.5f, mid.Fog);
        Assert.AreEqual(.5f, mid.Wetness);
        Assert.AreEqual(.5f, mid.Sunlight);
        Assert.AreEqual(a.Fog, DynamicDawn.Interpolate(a,b,0).Fog);
        Assert.AreEqual(b.Fog, DynamicDawn.Interpolate(a,b,1).Fog);
    }
}
