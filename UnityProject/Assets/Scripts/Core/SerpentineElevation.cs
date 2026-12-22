using System;
namespace NihongoRide.Core
{
    // Bounded analytic height profile. Flat menu approach, smooth seeded hills.
    public sealed class SerpentineElevation
    {
        readonly double amplitude, period;
        public SerpentineElevation(int seed)
        {
            var random=new Random(unchecked(seed^0x42A137));
            period=400+400*random.NextDouble();
            amplitude=(.045+.035*random.NextDouble())*period/(2*Math.PI);
        }
        public (double height,double grade) Sample(double s)
        {
            if(!(s>=0)||double.IsInfinity(s))throw new ArgumentOutOfRangeException(nameof(s));
            if(s<=80)return(0,0);
            double phase=2*Math.PI*((s-80)%period)/period;
            return(amplitude*(1-Math.Cos(phase)),amplitude*2*Math.PI/period*Math.Sin(phase));
        }
    }
}
