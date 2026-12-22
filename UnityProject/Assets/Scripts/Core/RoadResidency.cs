using System;
using System.Collections.Generic;

namespace NihongoRide.Core
{
    // Conservative planar bounds, independent of station order and vehicle heading.
    public readonly struct RoadChunkBounds
    {
        public readonly int Id;
        public readonly double MinX, MinZ, MaxX, MaxZ;
        public RoadChunkBounds(int id, double minX, double minZ, double maxX, double maxZ)
        {
            if (!(minX<=maxX && minZ<=maxZ &&
                Math.Abs(minX)<double.PositiveInfinity && Math.Abs(minZ)<double.PositiveInfinity &&
                Math.Abs(maxX)<double.PositiveInfinity && Math.Abs(maxZ)<double.PositiveInfinity))
                throw new ArgumentOutOfRangeException();
            Id=id; MinX=minX; MinZ=minZ; MaxX=maxX; MaxZ=maxZ;
        }
        public double DistanceSquared(double x,double z)
        {
            double dx=Math.Max(0,Math.Max(MinX-x,x-MaxX));
            double dz=Math.Max(0,Math.Max(MinZ-z,z-MaxZ));
            return dx*dx+dz*dz;
        }
    }

    // Candidate discovery is a separate concern: production must supply a bounded spatial
    // index/window. This selector never retains old descriptors or geometry itself.
    public sealed class RoadResidency
    {
        public const double DefaultLoad = 180, DefaultUnload = 260;
        public double LoadRadius { get; }
        public double UnloadRadius { get; }
        public int Capacity { get; }
        public RoadResidency(double load=DefaultLoad,double unload=DefaultUnload,int capacity=32)
        {
            if (!(load>0 && unload>load && unload<double.PositiveInfinity && capacity>0))
                throw new ArgumentOutOfRangeException();
            LoadRadius=load; UnloadRadius=unload; Capacity=capacity;
        }

        // Select by vehicle OR camera, with hysteresis for already resident chunks.
        // On overflow return false, leaving active unchanged; do not silently drop visible road.
        // Caller owns the buffers, must pass distinct active/next collections and union of
        // spatial candidates plus previously active descriptors.
        public bool TrySelect(IEnumerable<RoadChunkBounds> candidates, HashSet<int> active,
            HashSet<int> next, double x,double z,double cameraX,double cameraZ)
        {
            if (active==null || next==null || candidates==null || ReferenceEquals(active,next))
                throw new ArgumentException("Distinct residency buffers required.");
            if (!(Math.Abs(x)<double.PositiveInfinity && Math.Abs(z)<double.PositiveInfinity &&
                Math.Abs(cameraX)<double.PositiveInfinity && Math.Abs(cameraZ)<double.PositiveInfinity))
                throw new ArgumentOutOfRangeException();
            next.Clear();
            foreach(var chunk in candidates)
            {
                double radius=active.Contains(chunk.Id)?UnloadRadius:LoadRadius;
                double squared=Math.Min(chunk.DistanceSquared(x,z),chunk.DistanceSquared(cameraX,cameraZ));
                if(squared<=radius*radius)
                {
                    next.Add(chunk.Id);
                    if(next.Count>Capacity){next.Clear();return false;}
                }
            }
            return true;
        }
    }
}
