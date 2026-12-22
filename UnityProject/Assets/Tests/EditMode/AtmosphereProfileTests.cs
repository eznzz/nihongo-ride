using NUnit.Framework;
using NihongoRide.Core;
public class AtmosphereProfileTests
{
    [Test] public void ControlsAreIndependent()
    {
        var a = new AtmosphereProfile(0, 0, 0);
        var b = new AtmosphereProfile(1, 0, 0);
        Assert.Greater(b.FogDensity, a.FogDensity);
        Assert.AreEqual(a.AsphaltSmoothness, b.AsphaltSmoothness);
        Assert.AreEqual(a.Sunlight, b.Sunlight);
        Assert.That(a.Transmittance(a.DistanceAtOnePercent), Is.EqualTo(0.01).Within(1e-8));
    }
    [Test] public void SeedIsRepeatable()
    {
        var a = AtmosphereProfile.FromSeed(42);
        var b = AtmosphereProfile.FromSeed(42);
        Assert.AreEqual(a.Fog, b.Fog);
        Assert.AreEqual(a.Wetness, b.Wetness);
        Assert.AreEqual(a.Sunlight, b.Sunlight);
    }
    [Test] public void WetnessChangesMaterialNotFog()
    {
        var a = new AtmosphereProfile(.5f, 0, .5f);
        var b = new AtmosphereProfile(.5f, 1, .5f);
        Assert.AreEqual(a.FogDensity, b.FogDensity);
        Assert.Greater(b.AsphaltSmoothness, a.AsphaltSmoothness);
        Assert.Less(b.AsphaltAlbedoMultiplier, a.AsphaltAlbedoMultiplier);
    }
}
