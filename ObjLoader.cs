using OpenTK.Mathematics;
using System;
using System.Collections.Generic;
using System.IO;
using static System.Globalization.CultureInfo;

namespace ZPG
{
    public static class ObjLoader
    {
        public static (VertexNormal[], Triangle[]) Load(string filename)
        {
            var lines = File.ReadAllLines(filename);
            List<VertexNormal> vertices = new List<VertexNormal>();
            List<Triangle> triangles = new List<Triangle>();

            foreach (var line in lines)
            {
                if (line.StartsWith("v "))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    Vector3 position = Vector3.Zero;
                    if (parts.Length >= 4)
                    {
                        if (float.TryParse(parts[1], InvariantCulture, out float x) &&
                            float.TryParse(parts[2], InvariantCulture, out float y) &&
                            float.TryParse(parts[3], InvariantCulture, out float z))
                        {
                            position = new Vector3(x, y, z);
                        }

                        // Přidáme vrchol s nulovou normálou (dopočítá se později)
                        vertices.Add(new VertexNormal(position, Vector3.Zero));
                    }
                }
                // Ignorujeme vt (textury) a vn (normály z formátu), protože je zatím nepotřebujeme
                else if (line.StartsWith("f "))
                {
                    var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                    // Potřebujeme alespoň 3 vrcholy (plus písmeno "f" na začátku, takže délka 4)
                    if (parts.Length >= 4)
                    {
                        int i0 = ParseIndex(parts[1].Split('/')[0], vertices.Count);
                        int i1 = ParseIndex(parts[2].Split('/')[0], vertices.Count);
                        int i2 = ParseIndex(parts[3].Split('/')[0], vertices.Count);

                        // Vytvoření prvního trojúhelníku
                        triangles.Add(new Triangle() { i0 = i0, i1 = i1, i2 = i2 });

                        // Pokud má řádek 5 částí, jedná se o čtyřúhelník (Quad)!
                        // Musíme vytvořit ještě druhý trojúhelník z bodů i0, i2 a i3.
                        if (parts.Length >= 5)
                        {
                            int i3 = ParseIndex(parts[4].Split('/')[0], vertices.Count);
                            triangles.Add(new Triangle() { i0 = i0, i1 = i2, i2 = i3 });
                        }
                    }
                }
            }

            VertexNormal[] v = vertices.ToArray();
            Triangle[] t = triangles.ToArray();

            SimpleNormals(v, t);

            return (v, t);
        }

        // Pomocná metoda pro výpočet správného indexu pole
        private static int ParseIndex(string token, int currentVertexCount)
        {
            if (int.TryParse(token, out int index))
            {
                if (index < 0)
                {
                    // Relativní index: -1 je poslední prvek, -2 předposlední atd.
                    return currentVertexCount + index;
                }
                else if (index > 0)
                {
                    // Absolutní index: OBJ formát začíná od 1, C# pole začíná od 0
                    return index - 1;
                }
            }
            return 0; // Záchrana při chybě parsování
        }

        static void SimpleNormals(VertexNormal[] vertices, Triangle[] tris)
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

        public static void NormalizeScaleAndCenter(VertexNormal[] vertices, float targetHeight)
        {
            if (vertices.Length == 0) return;

            // 1. Nalezení hranic modelu (Bounding Box)
            Vector3 min = new Vector3(float.MaxValue);
            Vector3 max = new Vector3(float.MinValue);

            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i].Position;
                if (p.X < min.X) min.X = p.X;
                if (p.Y < min.Y) min.Y = p.Y;
                if (p.Z < min.Z) min.Z = p.Z;
                if (p.X > max.X) max.X = p.X;
                if (p.Y > max.Y) max.Y = p.Y;
                if (p.Z > max.Z) max.Z = p.Z;
            }

            // 2. Výpočet posunu: Chceme, aby X a Z byly vycentrované a nejnižší bod Y byl na nule
            Vector3 centerBottom = new Vector3((min.X + max.X) / 2f, min.Y, (min.Z + max.Z) / 2f);

            // 3. Výpočet měřítka: Jak moc musíme model zvětšit/zmenšit
            float currentHeight = max.Y - min.Y;

            // Ochrana proti dělení nulou u plochých objektů
            float scale = currentHeight > 0.0001f ? targetHeight / currentHeight : 1.0f;

            // 4. Aplikace úprav na všechny vrcholy
            for (int i = 0; i < vertices.Length; i++)
            {
                // Posuneme model na střed a rovnou ho přenásobíme měřítkem
                vertices[i].Position = (vertices[i].Position - centerBottom) * scale;
            }
        }
    }
}