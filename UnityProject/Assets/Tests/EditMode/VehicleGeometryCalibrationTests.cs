using System;
using NUnit.Framework;
using NihongoRide.Core;

public class VehicleGeometryCalibrationTests
{
    private static WheelGeometrySample Sample(double x, double z, double y = 0.1036)
        => new WheelGeometrySample(x, y, z, 0.3165, 0.2130);

    private static readonly WheelGeometrySample FL = Sample(-0.6884, 1.2615);
    private static readonly WheelGeometrySample FR = Sample( 0.6876, 1.2615);
    private static readonly WheelGeometrySample RL = Sample(-0.6884, -1.1479);
    private static readonly WheelGeometrySample RR = Sample( 0.6876, -1.1479);

    [Test]
    public void MeasuresAuditedAE86InUnityAxes()
    {
        var g = VehicleGeometryCalibration.Measure(FL, FR, RL, RR);
        Assert.That(g.Wheelbase, Is.EqualTo(2.4094).Within(1e-6));
        Assert.That(g.FrontTrack, Is.EqualTo(1.3760).Within(1e-6));
        Assert.That(g.RearTrack, Is.EqualTo(1.3760).Within(1e-6));
        Assert.That(g.OriginX, Is.EqualTo(-0.0004).Within(1e-6));
        Assert.That(g.OriginY, Is.EqualTo(-0.2129).Within(1e-6));
        Assert.That(g.OriginZ, Is.EqualTo(0.0568).Within(1e-6));
    }

    [Test]
    public void OriginNormalizesWheelCentresAndContactPlane()
    {
        var g = VehicleGeometryCalibration.Measure(FL, FR, RL, RR);
        Assert.That(FL.X - g.OriginX, Is.EqualTo(-0.688).Within(1e-6));
        Assert.That(FR.X - g.OriginX, Is.EqualTo(0.688).Within(1e-6));
        Assert.That(FL.Z - g.OriginZ, Is.EqualTo(1.2047).Within(1e-6));
        Assert.That(RL.Z - g.OriginZ, Is.EqualTo(-1.2047).Within(1e-6));
        Assert.That(FL.Y - g.OriginY - FL.Radius, Is.EqualTo(0).Within(1e-6));
    }

    [Test]
    public void RejectsSwappedLeftRight()
        => Assert.Throws<ArgumentException>(() => VehicleGeometryCalibration.Measure(FR, FL, RR, RL));

    [Test]
    public void RejectsSwappedAxles()
        => Assert.Throws<ArgumentException>(() => VehicleGeometryCalibration.Measure(RL, RR, FL, FR));

    [Test]
    public void RejectsUnevenContactPlane()
        => Assert.Throws<ArgumentException>(() => VehicleGeometryCalibration.Measure(FL, FR, RL,
            Sample(RR.X, RR.Z, .18)));

    [Test]
    public void RejectsInvalidRadius()
        => Assert.Throws<ArgumentException>(() => VehicleGeometryCalibration.Measure(
            new WheelGeometrySample(FL.X, FL.Y, FL.Z, 0, FL.Width), FR, RL, RR));

    [Test]
    public void RejectsNonFiniteInput()
        => Assert.Throws<ArgumentException>(() => VehicleGeometryCalibration.Measure(
            Sample(double.NaN, 1.2615), FR, RL, RR));
}
