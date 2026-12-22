using System;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class WorldMountainSurfaceTests
    {
        static WorldMountainSurface Surface(int seed=2026)
            => new WorldMountainSurface(seed,new EndlessSerpentine(seed));
        static void CheckSupport(WorldMountainSurface surface,MountainRoadStation p,double offset)
        {
            var q=p.Point(offset);
            Assert.That(surface.Height(q.x,q.z),Is.EqualTo(q.y-WorldMountainSurface.UnderlayDepth).Within(.025),
                "Road support at "+p.Distance+" offset "+offset);
        }
        [Test] public void NaturalMountainIsDeterministicAndContinuousAcrossLattice()
        {
            var a=Surface();var b=Surface();var c=Surface(52);
            double x=240,z=176;
            Assert.That(a.NaturalHeight(x,z),Is.EqualTo(b.NaturalHeight(x,z)));
            Assert.That(a.NaturalHeight(x,z),Is.Not.EqualTo(c.NaturalHeight(x,z)));
            const double h=.001;
            double m=a.NaturalHeight(x,z),l=a.NaturalHeight(x-h,z),r=a.NaturalHeight(x+h,z);
            Assert.That(Math.Abs((m-l)/h-(r-m)/h),Is.LessThan(.01));
        }
        [Test] public void RoadHasSupportOnBothLanesAndShouldersAcrossPortal()
        {
            var road=new EndlessSerpentine(2026);
            var surface=new WorldMountainSurface(2026,road);
            for(double s=1120;s<=1440;s+=8)
            {
                var p=road.Sample(s);
                foreach(double off in new[]{-4.25,-3.25,-1.625,0,1.625,3.25,4.25})
                    CheckSupport(surface,p,off);
            }
        }
        [Test] public void InitialWideTurnoutUsesSameRoadSupport()
        {
            var road=new EndlessSerpentine(2026);
            var surface=new WorldMountainSurface(2026,road,r=>r.Index==0?
                new TurnoutLayout(r.LocalRoute,new[]{new TurnoutProfile(8,16,32,16,3.2,-1)}):null);
            for(double s=26;s<=54;s+=4)
            {
                var p=road.Sample(s);
                foreach(double off in new[]{-7.45,-6.45,-4.85,-3.25,0,4.25})
                    CheckSupport(surface,p,off);
            }
        }
        [Test] public void SharedTilesMatchHeightAndNormalSamplesExactly()
        {
            var surface=Surface();
            var a=new WorldTerrainTile(surface,-1,0,2);
            var b=new WorldTerrainTile(surface,0,0,2);
            var c=new WorldTerrainTile(surface,-1,1,2);
            for(int i=0;i<=a.Rows;i++)
            {
                Match(a,a.Index(a.Rows,i),b,b.Index(0,i));
                Match(a,a.Index(i,a.Rows),c,c.Index(i,0));
            }
        }
        static void Match(WorldTerrainTile a,int i,WorldTerrainTile b,int j)
        {
            Assert.That(a.Heights[i],Is.EqualTo(b.Heights[j]));
            Assert.That(a.GradientX[i],Is.EqualTo(b.GradientX[j]));
            Assert.That(a.GradientZ[i],Is.EqualTo(b.GradientZ[j]));
        }
        [Test] public void HairpinSupportsBothDirectionsInOneSurface()
        {
            var road=new EndlessSerpentine(2026);
            EndlessRegion region=null;
            for(int i=0;i<16;i++)
            {
                var r=road.GetRegion(i);
                if(r.Shape=="switchback"){region=r;break;}
            }
            Assert.That(region,Is.Not.Null);
            var surface=new WorldMountainSurface(2026,road);
            int turns=0;
            for(int i=0;i<region.LocalRoute.Count;i++)
            {
                var element=region.LocalRoute.Element(i);
                if(Math.Abs(element.TurnAngle)<3)continue;
                turns++;
                for(double s=0;s<=element.Length;s+=3)
                {
                    var p=region.Sample(region.LocalRoute.Start(i)+s);
                    CheckSupport(surface,p,-4.25);CheckSupport(surface,p,0);CheckSupport(surface,p,4.25);
                }
            }
            Assert.That(turns,Is.EqualTo(2));
        }
        [Test] public void TwoLegBlendDoesNotSnapAtItsMidpoint()
        {
            var road=new EndlessSerpentine(2026);
            EndlessRegion r=null;
            for(int i=1;i<16;i++)
            {
                var candidate=road.GetRegion(i);
                if(candidate.Shape=="switchback"){r=candidate;break;}
            }
            Assert.That(r,Is.Not.Null);
            var b=r.Sample(r.LocalRoute.Start(2)+r.LocalRoute.Element(2).Length*.5);
            var a=r.Sample(b.Z-r.StartZ);
            double x=(a.X+b.X)*.5,z=b.Z;
            var surface=new WorldMountainSurface(2026,road);
            const double h=.02;
            double m=surface.Height(x,z),l=surface.Height(x-h,z),q=surface.Height(x+h,z);
            Assert.That(Math.Abs((m-l)/h-(q-m)/h),Is.LessThan(.15));
            Assert.That(double.IsNaN(m)||double.IsInfinity(m),Is.False);
        }
        [Test] public void FarTerrainIsNaturalAndIndexesRemainBoundedAfterEviction()
        {
            var surface=Surface();
            double a=surface.Height(12,40);
            for(int i=1;i<9;i++)
                Assert.That(surface.Height(2000,i*880+100),Is.EqualTo(surface.NaturalHeight(2000,i*880+100)));
            Assert.That(surface.Height(12,40),Is.EqualTo(a));
            Assert.That(surface.PeakIndexes,Is.EqualTo(4));
            Assert.That(surface.CachedIndexes,Is.EqualTo(4));
            Assert.That(surface.BuiltIndexes,Is.GreaterThanOrEqualTo(10));
        }
    }
}
