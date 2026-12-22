using System;
using UnityEngine;
using NihongoRide.Core;

namespace NihongoRide.Runtime
{
    public static class MountainTerrainMesh
    {
        public const int ColumnsPerRow = MountainTerrain.Columns * 2;

        public static Vector3 Point(MountainRoad road, int row, int side, double setback, int seed, bool turnout=false)
        {
            var p = MountainTerrain.Point(road[row], side, setback, seed, turnout);
            return new Vector3((float)p.x, (float)p.y, (float)p.z);
        }

        public static Mesh Build(MountainRoad road, int chunk, int seed, bool turnout=false)
        {
            if (chunk < 0 || chunk >= road.ChunkCount) throw new ArgumentOutOfRangeException(nameof(chunk));
            const int rows = MountainRoad.RowsPerChunk, columns = MountainTerrain.Columns;
            var vertices = new Vector3[(rows + 1) * ColumnsPerRow];
            var normals = new Vector3[vertices.Length];
            var tangents = new Vector4[vertices.Length];
            var uv = new Vector2[vertices.Length];
            var indices = new int[rows * 2 * (columns - 1) * 6];
            int cursor = 0;
            for (int r = 0; r <= rows; r++)
            {
                int global = chunk * rows + r;
                var st = road[global];
                for (int strip = 0; strip < 2; strip++)
                {
                    int side = strip == 0 ? -1 : 1;
                    for (int c = 0; c < columns; c++)
                    {
                        double d = MountainTerrain.Setback(side == -1 ? columns - 1 - c : c);
                        int i = r * ColumnsPerRow + strip * columns + c;
                        vertices[i] = Point(road,global,side,d,seed,turnout);
                        var across = new Vector3((float)Math.Cos(st.Heading),
                            (float)MountainTerrain.CrossSlope(st,side,d,seed,turnout), -(float)Math.Sin(st.Heading)).normalized;
                        var forward = Point(road,Mathf.Min(road.LastRow,global+1),side,d,seed,turnout)
                                    - Point(road,Mathf.Max(0,global-1),side,d,seed,turnout);
                        normals[i] = Vector3.Cross(forward,across).normalized;
                        tangents[i] = new Vector4(across.x,across.y,across.z,-1);
                        uv[i] = new Vector2((float)MountainTerrain.SurfaceOffset(st,side,d,turnout), (float)st.Distance);
                        if (r == rows || c == columns - 1) continue;
                        indices[cursor++] = i; indices[cursor++] = i+ColumnsPerRow; indices[cursor++] = i+1;
                        indices[cursor++] = i+1; indices[cursor++] = i+ColumnsPerRow; indices[cursor++] = i+ColumnsPerRow+1;
                    }
                }
            }
            var mesh = new Mesh { name = "Terrain chunk " + chunk };
            mesh.vertices=vertices; mesh.normals=normals; mesh.tangents=tangents; mesh.uv=uv;
            mesh.subMeshCount=1; mesh.SetTriangles(indices,0,false); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
