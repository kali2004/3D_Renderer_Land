using OpenTK.Mathematics;
using System;

namespace ZPG
{
    public class CameraFPS : Camera
    {
        // Úhly natočení kamery v radiánech
        private float _pitch;
        // Výchozí otočení (Yaw) o -90 stupňů znamená, že se díváme "dopředu" podél osy -Z
        private float _yaw = -MathHelper.PiOver2;

        // Rychlost pohybu v m/s (shodná s Doom 1993 bez shiftu)
        //public float Speed { get; set; } = 4.37f;
        public float Speed { get; set; } = 9.11f;   

        // Směrové vektory
        public Vector3 Front { get; private set; } = -Vector3.UnitZ;
        public Vector3 Up { get; private set; } = Vector3.UnitY;
        public Vector3 Right { get; private set; } = Vector3.UnitX;

        public float Gravity { get; set; } = 15.0f;     // How fast you fall
        public float JumpForce { get; set; } = 7.0f;    // Initial upward burst
        public float VelocityY { get; set; } = 0.0f;    // Current vertical speed
        public bool IsGrounded { get; set; } = false;   // Prevents double-jumping in mid-air

        public float Pitch
        {
            get => MathHelper.RadiansToDegrees(_pitch);
            set
            {
                // Omezení pohledu nahoru/dolů (nemůžeš si zlomit vaz)
                float angle = MathHelper.Clamp(value, -89f, 89f);
                _pitch = MathHelper.DegreesToRadians(angle);
                UpdateVectors();
            }
        }

        public float Yaw
        {
            get => MathHelper.RadiansToDegrees(_yaw);
            set
            {
                _yaw = MathHelper.DegreesToRadians(value);
                UpdateVectors();
            }
        }

        // Matice pohledu - kamera stojí na Position, dívá se do bodu (Position + Front)
        public override Matrix4 ViewMatrix => Matrix4.LookAt(Position, Position + Front, Up);

        public override Matrix4 GetProjectionMatrix(float aspectRatio)
        {
            return Matrix4.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(45f), aspectRatio, 0.1f, 1000f);
        }

        public CameraFPS()
        {
            UpdateVectors();
        }

        // Přepočítá vektory na základě pohybu myši
        private void UpdateVectors()
        {
            Front = new Vector3(
                MathF.Cos(_pitch) * MathF.Cos(_yaw),
                MathF.Sin(_pitch),
                MathF.Cos(_pitch) * MathF.Sin(_yaw)
            ).Normalized();

            // Křížový součin získá vektor směřující doprava
            Right = Vector3.Normalize(Vector3.Cross(Front, Vector3.UnitY));
            // Křížový součin získá vektor směřující přesně nahoru vůči kameře
            Up = Vector3.Normalize(Vector3.Cross(Right, Front));
        }
    }
}
