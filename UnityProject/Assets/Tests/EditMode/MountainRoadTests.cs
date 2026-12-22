using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class MountainRoadTests
    {
        [Test] public void DefaultRouteUsesWholeChunks()
        {
            var road = new MountainRoad();
            Assert.That(road.LengthMetres, Is.EqualTo(1680));
            Assert.That(road.ChunkCount, Is.EqualTo(21));
            Assert.That(road.LastRow, Is.EqualTo(840));
        }
        [Test] public void StraightStartIsLevel()
        {
            var road = new MountainRoad();
            for (int i = 0; i <= MountainRoad.RowsPerChunk; i++)
            {
                var s = road[i];
                Assert.That(s.X, Is.Zero); Assert.That(s.Y, Is.Zero);
                Assert.That(s.Z, Is.EqualTo(s.Distance));
                Assert.That(s.Curvature, Is.Zero); Assert.That(s.Crossfall, Is.Zero);
            }
        }
        [Test] public void LimitsAndForwardProgressHoldAcrossSeeds()
        {
            foreach (int seed in new[] { -12, 0, 1, 2026, int.MaxValue })
            {
                var road = new MountainRoad(seed);
                double maxK = 0;
                for (int r = 0; r <= road.LastRow; r++)
                {
                    var p = road[r];
                    maxK = Math.Max(maxK, Math.Abs(p.Curvature));
                    Assert.That(Math.Abs(p.Curvature), Is.LessThanOrEqualTo(MountainRoad.MaxCurvature));
                    Assert.That(Math.Abs(p.Grade), Is.LessThanOrEqualTo(MountainRoad.MaxGrade));
                    Assert.That(Math.Abs(p.Crossfall), Is.LessThanOrEqualTo(MountainRoad.MaxCrossfall));
                    if (r == 0) continue;
                    var q = road[r-1];
                    Assert.That(p.Z, Is.GreaterThan(q.Z));
                    double ds = Math.Sqrt(Math.Pow(p.X-q.X,2) + Math.Pow(p.Z-q.Z,2));
                    Assert.That(ds, Is.EqualTo(2).Within(.002));
                }
                Assert.That(maxK, Is.GreaterThan(.02));
            }
        }
        [Test] public void WidthAndSignedCrossfallArePhysical()
        {
            var road = new MountainRoad();
            for (int r = 0; r <= road.LastRow; r++)
            {
                var p = road[r]; var l = p.Point(-4.25); var right = p.Point(4.25);
                Assert.That(Math.Sqrt(Math.Pow(right.x-l.x,2) + Math.Pow(right.z-l.z,2)), Is.EqualTo(8.5).Within(1e-8));
                Assert.That((right.y-l.y)/8.5, Is.EqualTo(p.Crossfall).Within(1e-8));
                Assert.That(p.Crossfall * p.Curvature, Is.LessThanOrEqualTo(0));
            }
        }
        [Test] public void RouteIsDeterministicAndSeedSensitive()
        {
            var a = new MountainRoad(2026); var b = new MountainRoad(2026); var c = new MountainRoad(2027);
            bool differs = false;
            for (int r = 0; r <= a.LastRow; r++)
            {
                Assert.That(a[r].X, Is.EqualTo(b[r].X));
                Assert.That(a[r].Y, Is.EqualTo(b[r].Y));
                Assert.That(a[r].Z, Is.EqualTo(b[r].Z));
                differs |= Math.Abs(a[r].X-c[r].X) > 1e-3;
            }
            Assert.That(differs, Is.True);
        }
        [Test] public void CellsJoinWithoutHeadingCurvatureOrGradeJump()
        {
            var road = new MountainRoad();
            for (int distance = 80; distance <= road.LengthMetres; distance += MountainRoad.CellMetres)
            {
                var p = road[distance / MountainRoad.SampleMetres];
                Assert.That(p.Heading, Is.EqualTo(0).Within(1e-9));
                Assert.That(p.Curvature, Is.EqualTo(0).Within(1e-9));
                Assert.That(p.Grade, Is.EqualTo(0).Within(1e-9));
            }
        }
    }
}
