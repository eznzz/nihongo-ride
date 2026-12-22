using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    public static class MountainRoadMesh
    {
        public const int Columns = 5;
        public static double Offset(int column)
        {
            const double lane = MountainRoad.LaneWidth, edge = lane + MountainRoad.ShoulderWidth;
            switch (column) { case 0: return -edge; case 1: return -lane; case 2: return 0;
                case 3: return lane; case 4: return edge; default: throw new System.ArgumentOutOfRangeException(nameof(column)); }
        }
        public static double SectionOffset(int column, double distance, bool turnout)
        {
            double offset=Offset(column);
            return turnout && column<2 ? offset-MountainTurnout.ExtraWidth(distance) : offset;
        }
        public static Vector3 Point(MountainRoad road, int row, double offset)
        {
            var p = road[row].Point(offset);
            return new Vector3((float)p.x, (float)p.y, (float)p.z);
        }

        // Mesh and collider share one surface; UVs repeat in physical metres.
        // Generate seam frames from global neighbours, not chunk-local recalculation.
        public static Mesh Build(MountainRoad road, int chunk, bool turnout=false)
        {
            if (chunk < 0 || chunk >= road.ChunkCount) throw new System.ArgumentOutOfRangeException(nameof(chunk));
            const int rows = MountainRoad.RowsPerChunk;
            int start = chunk * rows;
            int count = (rows + 1) * Columns;
            var vertices = new Vector3[count]; var normals = new Vector3[count];
            var uv = new Vector2[count]; var tangents = new Vector4[count];
            var asphalt = new int[rows * 2 * 6]; var shoulder = new int[rows * 2 * 6];
            int a = 0, s = 0;
            for (int r = 0; r <= rows; r++)
            {
                int global = start + r;
                var station = road[global];
                var across = new Vector3((float)System.Math.Cos(station.Heading),
                    (float)station.Crossfall, -(float)System.Math.Sin(station.Heading)).normalized;
                for (int c = 0; c < Columns; c++)
                {
                    double o = SectionOffset(c,station.Distance,turnout);
                    int i = r * Columns + c;
                    // Common finite-route origin gives bit-identical shared vertices.
                    vertices[i] = Point(road, global, o);
                    int next=Mathf.Min(road.LastRow, global+1), previous=Mathf.Max(0,global-1);
                    var forward = Point(road,next,SectionOffset(c,road[next].Distance,turnout))
                                - Point(road,previous,SectionOffset(c,road[previous].Distance,turnout));
                    normals[i] = Vector3.Cross(forward, across).normalized;
                    tangents[i] = new Vector4(across.x, across.y, across.z, -1);
                    uv[i] = new Vector2((float)o, (float)station.Distance);
                    if (r == rows || c == Columns - 1) continue;
                    bool isAsphalt = c == 1 || c == 2;
                    if (isAsphalt) Quad(asphalt, ref a, i);
                    else Quad(shoulder, ref s, i);
                }
            }
            var mesh = new Mesh { name = "Road chunk " + chunk };
            mesh.vertices = vertices; mesh.normals = normals; mesh.tangents = tangents; mesh.uv = uv;
            mesh.subMeshCount = 2;
            mesh.SetTriangles(asphalt, 0, false); mesh.SetTriangles(shoulder, 1, false);
            mesh.RecalculateBounds();
            return mesh;
        }
        static void Quad(int[] indices, ref int cursor, int i)
        {
            indices[cursor++] = i; indices[cursor++] = i + Columns; indices[cursor++] = i + 1;
            indices[cursor++] = i + 1; indices[cursor++] = i + Columns; indices[cursor++] = i + Columns + 1;
        }
    }
}
