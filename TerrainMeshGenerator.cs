using OpenTK.Mathematics;
using System.Collections.Generic;

namespace ZPG
{
    public static class TerrainMeshGenerator
    {
        public static (VertexNormal[], Triangle[]) GenerateMesh(TerrainData data)
        {
            int width = data.Width;
            int height = data.Height;
            float spacing = 0.5f; // Podle zadání: rozestup vzorků 0.5 m

            VertexNormal[] vertices = new VertexNormal[width * height];

            // Počet čtverců je (šířka - 1) * (výška - 1). 
            // Každý čtverec se skládá ze 2 trojúhelníků.
            Triangle[] triangles = new Triangle[(width - 1) * (height - 1) * 2];

            // 1. Generování vrcholů (Vertices)
            for (int z = 0; z < height; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    // Souřadnice X a Z násobíme rozestupem.
                    // Y bereme rovnou z dat (už je v metrech).
                    Vector3 position = new Vector3(x * spacing, data.Heights[x, z], z * spacing);

                    // Normálu zatím nastavíme kolmo nahoru. 
                    // Pro hezčí nasvícení by se později měla počítat podle sklonu svahu.
                    Vector3 normal = new Vector3(0, 1, 0);

                    vertices[z * width + x] = new VertexNormal(position, normal);
                }
            }

            // 2. Generování indexů (Triangles)
            int triIndex = 0;
            for (int z = 0; z < height - 1; z++)
            {
                for (int x = 0; x < width - 1; x++)
                {
                    // Získání indexů 4 rohů aktuálního "čtverce"
                    int topLeft = (z * width) + x;
                    int topRight = topLeft + 1;
                    int bottomLeft = ((z + 1) * width) + x;
                    int bottomRight = bottomLeft + 1;

                    // První trojúhelník čtverce
                    triangles[triIndex++] = new Triangle { i0 = topLeft, i1 = bottomLeft, i2 = topRight };

                    // Druhý trojúhelník čtverce
                    triangles[triIndex++] = new Triangle { i0 = topRight, i1 = bottomLeft, i2 = bottomRight };
                }
            }

            // Můžeme zde znovu využít tvoji logiku z ObjLoaderu pro vyhlazení normál!
            CalculateNormals(vertices, triangles);

            return (vertices, triangles);
        }

        // Zkopírovaná a mírně upravená metoda z tvého ObjLoaderu pro výpočet správného osvětlení svahů
        private static void CalculateNormals(VertexNormal[] vertices, Triangle[] tris)
        {
            for (int i = 0; i < tris.Length; i++)
            {
                Triangle t = tris[i];
                var v1 = vertices[t.i1].Position - vertices[t.i0].Position;
                var v2 = vertices[t.i2].Position - vertices[t.i0].Position;
                var n = Vector3.Cross(v1, v2);
                n.Normalize();

                vertices[t.i0].Normal += n;
                vertices[t.i1].Normal += n;
                vertices[t.i2].Normal += n;
            }

            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i].Normal = vertices[i].Normal.Normalized();
            }
        }
    }
}