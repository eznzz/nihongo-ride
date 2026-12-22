using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class TerrainTransitionTests
    {
        [Test] public void WidthAdapts()
        {
            Assert.That(TerrainTransition.Width(0),Is.EqualTo(3));
            Assert.That(TerrainTransition.Width(4),Is.GreaterThan(TerrainTransition.Width(2)));
            Assert.That(TerrainTransition.Width(-4),Is.EqualTo(TerrainTransition.Width(4)));
            Assert.That(TerrainTransition.Width(100),Is.EqualTo(40));
        }
        [TestCase(3)]
        [TestCase(20)]
        [TestCase(40)]
        public void CoveragePreservesApron(double width)
        {
            Assert.That(TerrainTransition.Coverage(0,3,width),Is.EqualTo(1));
            Assert.That(TerrainTransition.Coverage(3,3,width),Is.EqualTo(1));
            Assert.That(TerrainTransition.Coverage(3+width/2,3,width),Is.EqualTo(.5).Within(1e-10));
            Assert.That(TerrainTransition.Coverage(3+width,3,width),Is.EqualTo(0));
        }
    }
}
