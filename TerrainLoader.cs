using System;
using System.Collections.Generic;
using System.Text;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace ZPG
{
    public static class TerrainLoader
    {
        public static TerrainData LoadFromPng(string filePath)
        {
            // ImageSharp automaticky načte PNG jako mřížku RGBA pixelů
            using Image<Rgba32> image = Image.Load<Rgba32>(filePath);

            TerrainData data = new TerrainData(image.Width, image.Height);

            // Projdeme všechny pixely obrázku
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < image.Width; x++)
                {
                    // Získání konkrétního pixelu
                    Rgba32 pixel = image[x, y];

                    // Červený kanál (R) -> Výška
                    // pixel.R je hodnota 0-255. Zde ji převedeme na reálné metry.
                    data.Heights[x, y] = pixel.R * 0.05f;

                    // Zelený kanál (G) -> Objekty
                    data.Objects[x, y] = pixel.G;

                    // Modrý a Alfa kanál zatím ignorujeme (podle zadání jsou volitelné)
                }
            }

            return data;
        }
    }
}

