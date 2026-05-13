using System;
using System.Collections.Generic;
using System.Text;

namespace ZPG
{
    public class TerrainData
    {
        public int Width { get; private set; }
        public int Height { get; private set; }

        // Dvourozměrné pole pro výšky (rovnou v metrech)
        public float[,] Heights { get; private set; }

        // Dvourozměrné pole pro typy objektů (0 = nic, 1 = strom, 2 = kámen)
        public byte[,] Objects { get; private set; }

        public TerrainData(int width, int height)
        {
            Width = width;
            Height = height;
            Heights = new float[width, height];
            Objects = new byte[width, height];
        }

        public float GetHeightAt(float worldX, float worldZ, float spacing = 0.5f)
        {
            float gridX = worldX / spacing;
            float gridZ = worldZ / spacing;

            int x = (int)Math.Floor(gridX);
            int z = (int)Math.Floor(gridZ);

            if (x < 0 || x >= Width - 1 || z < 0 || z >= Height - 1) return 0f;

            float fracX = gridX - x;
            float fracZ = gridZ - z;

            float h00 = Heights[x, z];
            float h10 = Heights[x + 1, z];
            float h01 = Heights[x, z + 1];
            float h11 = Heights[x + 1, z + 1];

            float heightTop = h00 * (1 - fracX) + h10 * fracX;
            float heightBottom = h01 * (1 - fracX) + h11 * fracX;

            return heightTop * (1 - fracZ) + heightBottom * fracZ;
        }
    }


}
