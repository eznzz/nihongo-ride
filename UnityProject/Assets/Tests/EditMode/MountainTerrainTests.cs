using System;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class MountainTerrainTests
    {
        [Test] public void ShoulderMatchesPositionAndSlope()
        {
            var road=new MountainRoad();
            for(int r=0;r<=road.LastRow;r++)
            foreach(int side in new[]{-1,1})
            {
                var st=road[r];
                Assert.That(MountainTerrain.Point(st,side,0,2026),Is.EqualTo(st.Point(side*MountainTerrain.Edge)));
                Assert.That(MountainTerrain.CrossSlope(st,side,0,2026),Is.EqualTo(st.Crossfall));
            }
        }
        [Test] public void InlandRisesAndSeawardSideFalls()
        {
            var road=new MountainRoad();
            double d=MountainTerrain.OuterOffset-MountainTerrain.Edge;
            for(int r=0;r<=road.LastRow;r++)
            {
                var st=road[r];
                Assert.That(MountainTerrain.Point(st,1,d,2026).y-st.Point(MountainTerrain.OuterOffset).y,Is.GreaterThan(2));
                Assert.That(MountainTerrain.Point(st,-1,d,2026).y-st.Point(-MountainTerrain.OuterOffset).y,Is.LessThan(-1));
            }
        }
        [Test] public void StripWidthKeepsOffsetJacobianPositive()
        {
            foreach(int seed in new[]{-12,0,1,2026,2027,int.MaxValue})
            {
                var road=new MountainRoad(seed);
                for(int r=0;r<=road.LastRow;r++)
                    Assert.That(1-MountainTerrain.OuterOffset*Math.Abs(road[r].Curvature),Is.GreaterThanOrEqualTo(.4-1e-9));
            }
        }
        [Test] public void BothStripsHavePositiveProjectedTriangleAreaAndForwardProgress()
        {
            foreach(int seed in new[]{-12,0,1,2026,2027,int.MaxValue})
            {
                var road=new MountainRoad(seed);
                for(int r=0;r<road.LastRow;r++)
                foreach(int side in new[]{-1,1})
                for(int c=0;c<MountainTerrain.Columns-1;c++)
                {
                    double o=MountainTerrain.Offset(side,c), next=MountainTerrain.Offset(side,c+1);
                    var a=road[r].Point(o); var b=road[r+1].Point(o);
                    var d=road[r].Point(next); var e=road[r+1].Point(next);
                    Assert.That(b.z,Is.GreaterThan(a.z)); Assert.That(e.z,Is.GreaterThan(d.z));
                    Assert.That(Area(a,b,d),Is.GreaterThan(0));
                    Assert.That(Area(d,b,e),Is.GreaterThan(0));
                }
            }
        }
        static double Area((double x,double y,double z) a,(double x,double y,double z) b,(double x,double y,double z) c)
            => (b.z-a.z)*(c.x-a.x)-(b.x-a.x)*(c.z-a.z);
        [Test] public void TerrainIsSeededAndRejectsOutsideStrip()
        {
            var road=new MountainRoad(); var p=road[90];
            Assert.That(MountainTerrain.Point(p,1,12,2026),Is.EqualTo(MountainTerrain.Point(p,1,12,2026)));
            Assert.That(MountainTerrain.Point(p,1,12,2026).y,Is.Not.EqualTo(MountainTerrain.Point(p,1,12,0).y));
            Assert.Throws<ArgumentOutOfRangeException>(()=>MountainTerrain.Point(p,0,0,0));
            Assert.Throws<ArgumentOutOfRangeException>(()=>MountainTerrain.Point(p,1,20,0));
        }
    }
}
