using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public class VerticalGradeTransitionTests
    {
        [Test] public void EndpointsJoinWithContinuousHeightGradeAndGradeRate()
        {
            var a=new VerticalGradeTransition(150,100,.05,-.03);
            var b=new VerticalGradeTransition(200,a.EndHeight,-.03,0);
            Assert.AreEqual(a.Sample(a.Length),b.Sample(0));
            Assert.That(a.EndHeight,Is.EqualTo(101.5).Within(1e-10));
        }
        [Test] public void GradeAndRateStayWithinAnalyticBounds()
        {
            var a=new VerticalGradeTransition(200,100,-.08,.08);
            for(int i=0;i<=200;i++)
            {
                var s=a.Sample(i);
                Assert.That(Math.Abs(s.grade),Is.LessThanOrEqualTo(.08+1e-12));
                Assert.That(Math.Abs(s.gradeRate),Is.LessThanOrEqualTo(a.PeakGradeRate+1e-12));
            }
            Assert.That(a.Sample(100).gradeRate,Is.EqualTo(a.PeakGradeRate).Within(1e-12));
        }
        [Test] public void HeightDerivativeMatchesGrade()
        {
            var a=new VerticalGradeTransition(180,120,.02,.06);
            for(int i=1;i<180;i++)
                Assert.That((a.Sample(i+.001).height-a.Sample(i-.001).height)/.002,
                    Is.EqualTo(a.Sample(i).grade).Within(1e-8));
        }
        [Test] public void FlatAndConstantGradeAreExact()
        {
            Assert.That(new VerticalGradeTransition(100,50,0,0).Sample(50).height,Is.EqualTo(50));
            Assert.That(new VerticalGradeTransition(100,50,.04,.04).EndHeight,Is.EqualTo(54).Within(1e-12));
        }
        [Test] public void RejectsInvalidInputs()
        {
            Assert.Throws<ArgumentOutOfRangeException>(()=>new VerticalGradeTransition(0,0,0,0));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new VerticalGradeTransition(100,0,.09,0));
            Assert.Throws<ArgumentOutOfRangeException>(()=>new VerticalGradeTransition(100,0,0,0).Sample(-1));
        }
    }
}
