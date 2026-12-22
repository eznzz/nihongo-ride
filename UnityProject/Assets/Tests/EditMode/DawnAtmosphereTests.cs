using NUnit.Framework;
using NihongoRide.Core;
public class DawnAtmosphereTests
{
    [Test] public void FogAttenuatesWithDistance()
    {
        Assert.AreEqual(1d, DawnAtmosphere.Transmittance(0));
        Assert.That(DawnAtmosphere.Transmittance(100), Is.EqualTo(0.301).Within(0.001));
        Assert.That(DawnAtmosphere.Transmittance(300), Is.LessThan(0.03));
    }
}
