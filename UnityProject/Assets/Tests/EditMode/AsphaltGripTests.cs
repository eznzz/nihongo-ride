using System;
using NihongoRide.Core;
using NUnit.Framework;

namespace NihongoRide.Tests
{
    public sealed class AsphaltGripTests
    {
        [Test] public void DryPreservesCalibratedCurves()
        {
            var f = AsphaltGrip.Factors(0);
            Assert.That(f.longitudinal, Is.EqualTo(1));
            Assert.That(f.lateral, Is.EqualTo(1));
        }
        [Test] public void DampAndWetEndpoints()
        {
            var damp = AsphaltGrip.Factors(.5);
            var wet = AsphaltGrip.Factors(1);
            Assert.That(damp.longitudinal, Is.EqualTo(.825).Within(1e-10));
            Assert.That(damp.lateral, Is.EqualTo(.85).Within(1e-10));
            Assert.That(wet.longitudinal, Is.EqualTo(.65).Within(1e-10));
            Assert.That(wet.lateral, Is.EqualTo(.70).Within(1e-10));
        }
        [Test] public void MonotonicAcrossContinuousWetness()
        {
            var previous = AsphaltGrip.Factors(0);
            for (int i = 1; i <= 100; i++)
            {
                var current = AsphaltGrip.Factors(i/100.0);
                Assert.That(current.longitudinal, Is.LessThan(previous.longitudinal));
                Assert.That(current.lateral, Is.LessThan(previous.lateral));
                previous = current;
            }
        }
        [Test] public void ClampAndRejectNonFinite()
        {
            Assert.That(AsphaltGrip.Factors(-1), Is.EqualTo(AsphaltGrip.Factors(0)));
            Assert.That(AsphaltGrip.Factors(2), Is.EqualTo(AsphaltGrip.Factors(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => AsphaltGrip.Factors(double.NaN));
            Assert.Throws<ArgumentOutOfRangeException>(() => AsphaltGrip.Factors(double.PositiveInfinity));
        }
    }
}
