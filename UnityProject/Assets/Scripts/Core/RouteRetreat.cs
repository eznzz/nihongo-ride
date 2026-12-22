using System;

namespace NihongoRide.Core
{
    // Station is horizontal route arc length, not world-space displacement or elapsed time.
    // One instance per ride session. Never recreate it on a vehicle respawn.
    public sealed class RouteRetreat
    {
        public const double DefaultLimitMetres = 1000, SpawnInsetMetres = 8;
        public double LimitMetres { get; }
        public double HighWater { get; private set; }
        public double LastStation { get; private set; }
        public double Boundary => Math.Max(0, HighWater - LimitMetres);
        public bool Pending { get; private set; }
        public double RespawnStation { get; private set; }

        public RouteRetreat(double start, double limit = DefaultLimitMetres)
        {
            if (!(limit >= 2 * SpawnInsetMetres && limit < double.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(limit));
            Validate(start);
            LimitMetres = limit;
            HighWater = LastStation = start;
        }

        static void Validate(double station)
        {
            if (!(station >= 0 && station < double.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(station));
        }

        // Returning true latches the request until the caller completes a validated respawn.
        public bool Observe(double station, bool pastStart=false)
        {
            Validate(station);
            if (Pending) return true;
            if ((pastStart && station==0) || station < Boundary || (station <= Boundary && station < LastStation))
            {
                RespawnStation = Math.Min(HighWater, Boundary + SpawnInsetMetres);
                Pending = true;
                return true;
            }
            HighWater = Math.Max(HighWater, station);
            LastStation = station;
            return false;
        }

        public void CompleteRespawn()
        {
            if (!Pending) throw new InvalidOperationException("No pending respawn.");
            LastStation = RespawnStation;
            Pending = false;
        }
    }

    // Track the connected route neighborhood of a known spawn, never select a global
    // nearest road. A neighboring return leg at a hairpin cannot steal progress.
    // True teleports/floating-origin resets must explicitly Reanchor with a trusted station.
    public sealed class RouteStationTracker
    {
        readonly Func<double, MountainRoadStation> sample;
        readonly double length;
        readonly Func<double,int,double> offsetLimit;
        double lastX, lastZ;
        public double Station { get; private set; }
        public const double MaximumStepMetres = 8, MaximumOffsetMetres = 5.5;

        public RouteStationTracker(Func<double, MountainRoadStation> sample, double length,
            double station, double x, double z, Func<double,int,double> offsetLimit=null)
        {
            this.offsetLimit=offsetLimit;
            this.sample = sample ?? throw new ArgumentNullException(nameof(sample));
            if (!(length > 0 && length < double.PositiveInfinity))
                throw new ArgumentOutOfRangeException(nameof(length));
            this.length = length;
            Reanchor(station, x, z);
        }
        static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);

        public void Reanchor(double station, double x, double z)
        {
            if (!(station >= 0 && station <= length) || !Finite(x) || !Finite(z))
                throw new ArgumentOutOfRangeException();
            Station = station; lastX = x; lastZ = z;
        }

        public bool TryMove(double x, double z)
        {
            double dx = x-lastX, dz = z-lastZ;
            double movement = Math.Sqrt(dx*dx+dz*dz);
            if (!(movement <= MaximumStepMetres)) return false;
            // Small search radius scaled by observed motion, with headroom for curved offset lanes.
            double window = Math.Max(2, movement*1.6+1);
            double start = Math.Max(0, Station-window), end = Math.Min(length, Station+window);
            double best = double.PositiveInfinity, bestStation = Station;
            var a = sample(start);
            for (double s = start; s < end;)
            {
                double t = Math.Min(end, s + .5);
                var b = sample(t);
                double vx=b.X-a.X, vz=b.Z-a.Z, size=vx*vx+vz*vz;
                double u=size>0 ? Math.Max(0,Math.Min(1,((x-a.X)*vx+(z-a.Z)*vz)/size)) : 0;
                double ex=x-a.X-u*vx, ez=z-a.Z-u*vz, error=ex*ex+ez*ez;
                if(error<best){best=error;bestStation=s+(t-s)*u;}
                s=t; a=b;
            }
            // Fail closed on lost tracking; caller must not advance or reset the high-water mark.
            double limit=MaximumOffsetMetres;
            if(offsetLimit!=null)
            {
                var st=sample(bestStation);
                double signed=(x-st.X)*Math.Cos(st.Heading)-(z-st.Z)*Math.Sin(st.Heading);
                limit=offsetLimit(bestStation,signed<0?-1:1);
                if(!(limit>=MaximumOffsetMetres&&limit<=11.5))return false;
            }
            if (!(best <= limit*limit)) return false;
            // At internal window edges an untracked jump must not creep forward over later ticks.
            if ((start>0 && bestStation<=start+1e-6) ||
                (end<length && bestStation>=end-1e-6)) return false;
            Station=bestStation; lastX=x; lastZ=z;
            return true;
        }
    }
}

