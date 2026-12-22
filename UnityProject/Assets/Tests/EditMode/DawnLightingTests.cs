using NUnit.Framework;
using NihongoRide.Core;
public class DawnLightingTests
{
    [Test] public void ElevationIsBounded()
    {
        Assert.AreEqual(-8f, new DawnLighting(-1).SolarElevationDegrees);
        Assert.AreEqual(5f, new DawnLighting(2).SolarElevationDegrees);
    }
    [Test] public void DirectSunRequiresAboveHorizonAndClearSky()
    {
        Assert.AreEqual(0f, new DawnLighting(0).DirectSunFactor(1));
        Assert.AreEqual(0f, new DawnLighting(1).DirectSunFactor(0));
        Assert.AreEqual(1f, new DawnLighting(1).DirectSunFactor(1));
        Assert.Greater(new DawnLighting(1).AmbientFactor, new DawnLighting(0).AmbientFactor);
    }
    [Test] public void SeedIsRepeatable()
    {
        Assert.AreEqual(DawnLighting.FromSeed(42).Progress, DawnLighting.FromSeed(42).Progress);
    }
}
