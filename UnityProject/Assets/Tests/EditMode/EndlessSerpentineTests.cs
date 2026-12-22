using System;
using System.Collections.Generic;
using NUnit.Framework;
using NihongoRide.Core;

namespace NihongoRide.Tests
{
    public sealed class EndlessSerpentineTests
    {
        static void Same(MountainRoadStation a,MountainRoadStation b)
        {
            Assert.That(a.Distance,Is.EqualTo(b.Distance));Assert.That(a.X,Is.EqualTo(b.X));
            Assert.That(a.Y,Is.EqualTo(b.Y));Assert.That(a.Z,Is.EqualTo(b.Z));
            Assert.That(a.Heading,Is.EqualTo(b.Heading));Assert.That(a.Grade,Is.EqualTo(b.Grade));
            Assert.That(a.Curvature,Is.EqualTo(b.Curvature));Assert.That(a.Crossfall,Is.EqualTo(b.Crossfall));
        }
        [Test] public void PortalsJoinExactlyEvenWhenGeneratedOutOfOrder()
        {
            var a=EndlessRegionGenerator.Generate(2026,1);
            var b=EndlessRegionGenerator.Generate(2026,0);
            Same(b.Sample(EndlessRegion.StationLength),a.Sample(0));
            var p=b.Sample(EndlessRegion.StationLength-.01);
            var q=a.Sample(.01);
            Assert.That(q.Z-p.Z,Is.EqualTo(.02).Within(1e-6));
            Assert.That(q.X-p.X,Is.EqualTo(0).Within(1e-6));
            Assert.That(q.Y-p.Y,Is.EqualTo(0).Within(1e-6));
        }
        [Test] public void BothShapeFamiliesAndMirrorsOccur()
        {
            var shapes=new HashSet<string>();
            bool left=false,right=false,backwards=false;
            for(int i=0;i<16;i++)
            {
                var region=EndlessRegionGenerator.Generate(2026,i);shapes.Add(region.Shape);
                for(double s=0;s<EndlessRegion.StationLength;s+=4)
                {
                    var p=region.Sample(s);
                    left|=p.Curvature<-.001;right|=p.Curvature>.001;backwards|=Math.Cos(p.Heading)<-.95;
                }
                Assert.That(EndlessRegionGenerator.FitsBand(region.LocalRoute,region.EndX-region.StartX),Is.True);
            }
            Assert.That(shapes,Does.Contain("winding"));Assert.That(shapes,Does.Contain("switchback"));
            Assert.That(left&&right&&backwards,Is.True);
        }
        [Test] public void GradeAndCrossfallRemainBoundedWithFlatMenu()
        {
            var r=EndlessRegionGenerator.Generate(2026,0);
            for(double s=0;s<=EndlessRegion.StationLength;s+=1)
            {
                var p=r.Sample(s);
                Assert.That(Math.Abs(p.Grade),Is.LessThanOrEqualTo(.0750001));
                Assert.That(Math.Abs(p.Crossfall),Is.LessThanOrEqualTo(.04));
                Assert.That(Math.Abs(p.Curvature),Is.LessThanOrEqualTo(.0500001));
                if(s<=80){Assert.That(p.Y,Is.EqualTo(r.Sample(0).Y));Assert.That(p.Grade,Is.Zero);}
            }
        }
        [Test] public void CacheRegeneratesBitIdenticallyAfterEviction()
        {
            var road=new EndlessSerpentine(2026,4);
            var a=road.Sample(451.25);
            var chunk=road.GetRegion(0).Chunk(5);
            for(int i=1;i<=8;i++)road.GetRegion(i);
            Same(a,road.Sample(451.25));
            var regenerated=road.GetRegion(0).Chunk(5);
            Assert.That(regenerated.Id,Is.EqualTo(chunk.Id));
            Assert.That(regenerated.MinX,Is.EqualTo(chunk.MinX));
            Assert.That(regenerated.MaxZ,Is.EqualTo(chunk.MaxZ));
            Assert.That(road.Peak,Is.EqualTo(4));Assert.That(road.Count,Is.EqualTo(4));
            Assert.That(road.Generated,Is.EqualTo(10));Assert.That(road.Evicted,Is.EqualTo(6));
        }
        [Test] public void VeryDistantRegionDoesNotRequireHistoryAndHasLongChunkIdentity()
        {
            var road=new EndlessSerpentine(52);
            const long i=900000000;
            var a=road.GetRegion(i);var b=road.GetRegion(i+1);
            Same(a.Sample(EndlessRegion.StationLength),b.Sample(0));
            Assert.That(road.Generated,Is.EqualTo(2));
            Assert.That(a.Chunk(0).Id,Is.GreaterThan(int.MaxValue));
            var p=road.Sample(i*(double)EndlessRegion.StationLength+50);
            Assert.That(p.Distance,Is.EqualTo(a.StartStation+50));
            Assert.That(p.Z,Is.EqualTo(a.StartZ+50).Within(.001));
        }
        [Test] public void TrackingAndRetreatRemainConnectedAcrossPortal()
        {
            var road=new EndlessSerpentine(2026);
            const double start=EndlessRegion.StationLength-40;
            var p=road.Sample(start).Point(-1.625);
            var tracker=new RouteStationTracker(road.Sample,100000,start,p.x,p.z);
            for(double s=start+2;s<=start+80;s+=2)
            {
                p=road.Sample(s).Point(-1.625);
                Assert.That(tracker.TryMove(p.x,p.z),Is.True);
                Assert.That(tracker.Station,Is.EqualTo(s).Within(.01));
            }
            for(double s=start+78;s>=start;s-=2)
            {
                p=road.Sample(s).Point(-1.625);
                Assert.That(tracker.TryMove(p.x,p.z),Is.True);
                Assert.That(tracker.Station,Is.EqualTo(s).Within(.01));
            }
            var retreat=new RouteRetreat(start);
            Assert.That(retreat.Observe(start+1100),Is.False);
            Assert.That(retreat.Observe(start+100),Is.True);
            retreat.CompleteRespawn();
            Assert.That(retreat.HighWater,Is.EqualTo(start+1100));
            Assert.That(retreat.LastStation,Is.EqualTo(start+108));
        }
        [Test] public void PhysicalWindowLoadsBothPortalSidesAndFailsClosedOnOverflow()
        {
            var road=new EndlessSerpentine(2026);
            var window=new EndlessChunkWindow(road);
            var active=new HashSet<long>();var next=new HashSet<long>();
            var p=road.Sample(EndlessRegion.StationLength);
            Assert.That(window.TrySelect(active,next,p.X,p.Z,p.X,p.Z),Is.True);
            Assert.That(next,Does.Contain(15L));Assert.That(next,Does.Contain(16L));
            Assert.That(window.CandidateCount,Is.LessThanOrEqualTo(32));
            active.UnionWith(next);
            var count=active.Count;window.Capacity=1;
            Assert.That(window.TrySelect(active,next,p.X,p.Z,p.X,p.Z),Is.False);
            Assert.That(active.Count,Is.EqualTo(count));Assert.That(next,Is.Empty);
        }
    }

    public sealed class EndlessRoadEnduranceTests
    {
        [TestCase(10)]
        [TestCase(100)]
        [TestCase(1000)]
        public void GenerateAndEvictThenRevisitOneKilometre(int kilometres)
        {
            double length=kilometres*1000d;
            long last=(long)Math.Floor(length/EndlessRegion.StationLength);
            var road=new EndlessSerpentine(2026,4);
            var window=new EndlessChunkWindow(road);
            var active=new HashSet<long>();var next=new HashSet<long>();
            int peakChunks=0,peakCandidates=0,fallbacks=0,switchbacks=0;
            MountainRoadStation previous=default;
            for(long i=0;i<=last;i++)
            {
                var region=road.GetRegion(i);
                if(i>0)
                {
                    var current=region.Sample(0);
                    if(previous.X!=current.X||previous.Y!=current.Y||previous.Z!=current.Z)
                        Assert.Fail("Portal mismatch at region "+i);
                }
                previous=region.Sample(EndlessRegion.StationLength);
                if(region.Shape=="fallback-winding")fallbacks++;
                if(region.Shape=="switchback")switchbacks++;
                var p=region.Sample(640);
                if(!window.TrySelect(active,next,p.X,p.Z,p.X,p.Z))Assert.Fail("Window capacity exceeded at region "+i);
                peakChunks=Math.Max(peakChunks,next.Count);peakCandidates=Math.Max(peakCandidates,window.CandidateCount);
                var swap=active;active=next;next=swap;
            }
            var endpoint=road.Sample(length);
            var limit=new RouteRetreat(length);
            for(int i=0;i<=100;i++)
            {
                double s=i<=50?length-i*20:length-1000+(i-50)*20;
                var p=road.Sample(s);
                if(!window.TrySelect(active,next,p.X,p.Z,p.X,p.Z))Assert.Fail("Return window capacity exceeded at "+s);
                peakChunks=Math.Max(peakChunks,next.Count);peakCandidates=Math.Max(peakCandidates,window.CandidateCount);
                var swap=active;active=next;next=swap;
                bool crossing=limit.Observe(s);
                if(crossing!=(i==50))Assert.Fail("Incorrect retreat boundary at "+s);
                if(crossing)limit.CompleteRespawn();
            }
            var restored=road.Sample(length);
            Assert.That(restored.X,Is.EqualTo(endpoint.X));Assert.That(restored.Y,Is.EqualTo(endpoint.Y));
            Assert.That(restored.Z,Is.EqualTo(endpoint.Z));Assert.That(limit.HighWater,Is.EqualTo(length));
            Assert.That(road.Peak,Is.LessThanOrEqualTo(4));Assert.That(peakChunks,Is.LessThanOrEqualTo(32));
            Assert.That(peakCandidates,Is.LessThanOrEqualTo(48));Assert.That(road.Evicted,Is.GreaterThan(0));
            TestContext.WriteLine($"ENDLESS ROAD {kilometres} KM PASSED: validated regions {last+1}; switchbacks {switchbacks}; fallbacks {fallbacks}; generated {road.Generated}; evicted {road.Evicted}; peak cached {road.Peak}; peak chunk IDs {peakChunks}; peak candidates {peakCandidates}");
        }
    }
}
