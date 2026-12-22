using System;
using NUnit.Framework;
using NihongoRide.Core;

public class VehicleChassisTuningTests
{
    private static VehicleChassisTuning Spec => VehicleChassisTuning.AE86(2.4094);

    [Test]
    public void FourSprungMassesSumToVehicleMass() =>
        Assert.That(2*(Spec.Front.MassPerWheel+Spec.Rear.MassPerWheel), Is.EqualTo(950).Within(1e-8));

    [Test]
    public void StaticLoadsMatchWeightAndAxleFraction()
    {
        Assert.That(2*(Spec.Front.StaticLoad+Spec.Rear.StaticLoad), Is.EqualTo(950*9.81).Within(1e-6));
        Assert.That(2*Spec.Front.StaticLoad/(950*9.81), Is.EqualTo(.53).Within(1e-8));
    }

    [Test]
    public void CenterOfMassForwardOffsetMatchesStaticBalance() =>
        Assert.That(Spec.CenterOfMassZ, Is.EqualTo(.072282).Within(1e-8));

    [Test]
    public void SpringsMatchRideFrequency()
    {
        var frontHz=Math.Sqrt(Spec.Front.SpringRate/Spec.Front.MassPerWheel)/(2*Math.PI);
        var rearHz=Math.Sqrt(Spec.Rear.SpringRate/Spec.Rear.MassPerWheel)/(2*Math.PI);
        Assert.That(frontHz, Is.EqualTo(1.70).Within(1e-8));
        Assert.That(rearHz, Is.EqualTo(1.65).Within(1e-8));
    }

    [Test]
    public void DampersMatchDampingRatio()
    {
        var f=Spec.Front;
        Assert.That(f.DamperRate/(2*Math.Sqrt(f.SpringRate*f.MassPerWheel)), Is.EqualTo(.75).Within(1e-8));
    }

    [Test]
    public void EstimatedSagLeavesCompressionTravel()
    {
        var compression=Spec.Travel*(1-Spec.SpringTarget);
        Assert.Less(Spec.Front.EstimatedSag, compression);
        Assert.Less(Spec.Rear.EstimatedSag, compression);
    }

    [Test]
    public void RejectsInvalidTuning() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => VehicleChassisTuning.AE86(0));

    [Test]
    public void RejectsInsufficientSuspensionTravel() =>
        Assert.Throws<ArgumentException>(() => new VehicleChassisTuning(950,.53,.49,2.4,.03,.3,1.7,1.65,.75));
}
