using System;

namespace NihongoRide.Core
{
    // Distance is horizontal arc length, x is right and z is forward.
    // The same station and offset must be used by road, terrain and props.
    public readonly struct MountainRoadStation
    {
        public readonly double Distance, X, Y, Z, Heading, Curvature, Grade, Crossfall;
        public MountainRoadStation(double distance, double x, double y, double z,
            double heading, double curvature, double grade, double crossfall)
        {
            Distance = distance; X = x; Y = y; Z = z; Heading = heading;
            Curvature = curvature; Grade = grade; Crossfall = crossfall;
        }
        public (double x, double y, double z) Point(double offset)
            => (X + offset * Math.Cos(Heading), Y + offset * Crossfall,
                Z - offset * Math.Sin(Heading));
    }

    // Finite F03 reference route. Integer station indices are shared across chunks.
    // No Unity references or inherited route coordinates.
    public sealed class MountainRoad
    {
        public const int SeedDefault = 2026;
        public const int SampleMetres = 2, ChunkMetres = 80, RowsPerChunk = ChunkMetres / SampleMetres;
        public const int InitialStraightMetres = 80, CellMetres = 320, DefaultCells = 5;
        public const double LaneWidth = 3.25, ShoulderWidth = 1.0;
        public const double MaxCurvature = .025, MaxGrade = .08, MaxCrossfall = .04;
        readonly MountainRoadStation[] stations;
        public int ChunkCount { get; }
        public int LastRow => stations.Length - 1;
        public int LengthMetres => ChunkCount * ChunkMetres;
        public MountainRoadStation this[int row] => stations[row];

        public MountainRoad(int seed = SeedDefault, int cells = DefaultCells)
        {
            if (cells < 1 || cells > 32) throw new ArgumentOutOfRangeException(nameof(cells));
            ChunkCount = (InitialStraightMetres + cells * CellMetres) / ChunkMetres;
            stations = new MountainRoadStation[ChunkCount * RowsPerChunk + 1];
            double x = 0, y = 0, z = 0;
            for (int i = 0; i <= LastRow; i++)
            {
                double s = i * SampleMetres;
                var shape = Shape(seed, s);
                stations[i] = new MountainRoadStation(s, x, y, z, shape.heading,
                    shape.curvature, shape.grade, -MaxCrossfall * shape.curvature / MaxCurvature);
                if (i == LastRow) break;
                // Four midpoint steps per mesh interval. Integrate in double precision.
                for (int j = 0; j < 4; j++)
                {
                    const double step = SampleMetres / 4.0;
                    var m = Shape(seed, s + (j + .5) * step);
                    x += Math.Sin(m.heading) * step;
                    y += m.grade * step;
                    z += Math.Cos(m.heading) * step;
                }
            }
        }

        static uint Hash(int seed, int cell)
        {
            unchecked
            {
                uint h = (uint)seed ^ ((uint)cell + 1u) * 0x9E3779B9u;
                h ^= h >> 16; h *= 0x7FEB352Du; h ^= h >> 15;
                h *= 0x846CA68Bu; h ^= h >> 16; return h;
            }
        }

        static (double heading, double curvature, double grade) Shape(int seed, double s)
        {
            if (s <= InitialStraightMetres) return (0, 0, 0);
            double distance = s - InitialStraightMetres;
            int cell = (int)Math.Floor(distance / CellMetres);
            double t = (distance - cell * CellMetres) / CellMetres;
            uint h = Hash(seed, cell);
            double sign = (h & 1u) == 0 ? 1 : -1;
            double amplitude = 1.0 + .08 * ((h >> 8) & 255u) / 255.0;
            double phase = 2 * Math.PI * t;
            double sin = Math.Sin(phase), cos = Math.Cos(phase);
            double heading = sign * amplitude * sin * sin * sin;
            double curvature = sign * amplitude * 3 * sin * sin * cos * (2 * Math.PI / CellMetres);
            double climb = Math.Sin(Math.PI * t);
            double grade = (cell % 2 == 0 ? 1 : -1) * MaxGrade * climb * climb;
            return (heading, curvature, grade);
        }
    }
}
