using System;
using NUnit.Framework;
using NihongoRide.Core;
namespace NihongoRide.Tests
{
    public sealed class RoadClearanceTests
    {
        [Test] public void StraightIsClear()
        {
            Assert.That(RoadClearance.IsClear(new SerpentineRoute(new[]{SerpentineElement.Straight(200)})),Is.True);
        }
        [Test] public void HairpinIsClear()
        {
            var r=new SerpentineRoute(new[]{SerpentineElement.Straight(100),SerpentineElement.Turn(25,Math.PI,12),SerpentineElement.Straight(100)});
            Assert.That(RoadClearance.IsClear(r,10.25,2),Is.True);
        }
        [Test] public void ClosedLoopRejectedAtAnyHeight()
        {
            var elements=new[]{SerpentineElement.Straight(80),SerpentineElement.Turn(30,Math.PI,12),SerpentineElement.Straight(80),SerpentineElement.Turn(30,Math.PI,12),SerpentineElement.Straight(80)};
            Assert.That(RoadClearance.IsClear(new SerpentineRoute(elements)),Is.False);
            Assert.That(RoadClearance.IsClear(new SerpentineRoute(elements,new SerpentineElevation(42))),Is.False);
        }
        [Test] public void RetryIsDeterministic()
        {
            Assert.That(RoadClearance.TryGenerate(42,1,16,out var a),Is.True);
            Assert.That(RoadClearance.TryGenerate(42,1,16,out var b),Is.True);
            Assert.That(a.Length,Is.EqualTo(b.Length));
            Assert.That(RoadClearance.IsClear(a,10.25,2),Is.True);
        }
        [Test] public void InvalidWidthRejected()
        {
            var r=SerpentineRoute.Reference(42);
            Assert.Throws<ArgumentOutOfRangeException>(()=>RoadClearance.IsClear(r,0));
        }
    }
}
