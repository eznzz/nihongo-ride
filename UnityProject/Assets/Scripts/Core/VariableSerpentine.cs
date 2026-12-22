using System;
using System.Collections.Generic;
namespace NihongoRide.Core
{
    // Candidate sequence only: spatial clearance is a later acceptance gate.
    public static class VariableSerpentine
    {
        public static SerpentineRoute Generate(int seed,int turns=12)
        {
            if(turns<1||turns>64)throw new ArgumentOutOfRangeException(nameof(turns));
            var r=new Random(seed);
            var elements=new List<SerpentineElement>{SerpentineElement.Straight(80)};
            for(int i=0;i<turns;i++)
            {
                bool hairpin=r.NextDouble()<.2;
                double angle=(hairpin?120+60*r.NextDouble():10+110*r.NextDouble())*Math.PI/180;
                double a=hairpin?15+25*r.NextDouble():40+210*r.NextDouble();
                double b=hairpin?15+25*r.NextDouble():40+210*r.NextDouble();
                double entry=8+32*r.NextDouble(),exit=8+32*r.NextDouble();
                double scale=Math.Min(1,.7*angle/(.5*(entry/a+exit/b)));
                elements.Add(SerpentineElement.VariableTurn(a,b,angle*(r.Next(2)==0?1:-1),entry*scale,exit*scale));
                if(i==turns-1||r.NextDouble()<.8)
                    elements.Add(SerpentineElement.Straight(20+230*r.NextDouble()));
            }
            return new SerpentineRoute(elements,new SerpentineElevation(seed));
        }
    }
}
