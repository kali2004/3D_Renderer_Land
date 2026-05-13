using System;
using System.Collections.Generic;
using System.Text;
using OpenTK.Mathematics;
namespace ZPG
{
    public class Light
    {
        public Vector4 Position;
        public Vector3 Color;
        public float Intensity;

        public static Light CreatePoint(Vector3 position, Vector3 color, float intensity)
        {
            return new Light() { Position = new Vector4(position, 1), Color = color, Intensity = intensity };
        }
    }
}
