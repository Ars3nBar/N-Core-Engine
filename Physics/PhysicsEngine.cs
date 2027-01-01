using System;
using System.Collections.Generic;
using System.Numerics;
using NCoreEngine.Scene;
using Raylib_cs;

namespace NCoreEngine.Physics
{
    public struct RaycastHitInfo
    {
        public bool Hit;
        public GameObject? Target;
        public Vector3 Point;
        public float Distance;
    }

    public static class PhysicsEngine
    {
        public static float Gravity { get; set; } = -18.0f;

        public static void StepPhysics(List<GameObject> objects, float[,] terrain, int gridSize, float cellStep, float dt)
        {
            foreach (var obj in objects)
            {
                if (!obj.IsActive) continue;

                // Плавный поворот интерактивных дверей
                if (obj.Role == EntityRole.InteractiveDoor)
                {
                    obj.CurrentAngleY += (obj.TargetAngleY - obj.CurrentAngleY) * Math.Clamp(dt * 8f, 0f, 1f);
                    obj.Rotation.Y = obj.CurrentAngleY;
                }

                if (!obj.UseGravity && obj.Role != EntityRole.PlayerController)
                    continue;

                obj.Velocity.Y += Gravity * dt;
                obj.Position += obj.Velocity * dt;

                // Коллизия с рельефом земли
                float groundY = SampleTerrainHeight(obj.Position.X, obj.Position.Z, terrain, gridSize, cellStep);
                float halfHeight = obj.Role == EntityRole.PlayerController ? 0.9f : MathF.Abs(obj.Scale.Y) * 0.5f;

                if (obj.Position.Y - halfHeight <= groundY)
                {
                    obj.Position.Y = groundY + halfHeight;
                    obj.Velocity.Y = 0f;
                    obj.IsGrounded = true;
                }
                else
                {
                    obj.IsGrounded = false;
                }

                // Коллизия со статичными объектами (стены / платформы)
                if (obj.Role == EntityRole.PlayerController)
                {
                    ResolvePlayerBoxCollisions(obj, objects, halfHeight);
                }
            }
        }

        private static void ResolvePlayerBoxCollisions(GameObject player, List<GameObject> objects, float halfH)
        {
            Vector3 pHalf = new(0.38f, halfH, 0.38f);
            foreach (var other in objects)
            {
                if (other == player || !other.IsActive || !other.HasCollider) continue;
                if (other.Role == EntityRole.TriggerZone || other.Role == EntityRole.CameraNode) continue;

                BoundingBox b = other.GetWorldBounds();
                BoundingBox p = new(player.Position - pHalf, player.Position + pHalf);

                if (Raylib.CheckCollisionBoxes(p, b))
                {
                    float penLeft = p.Max.X - b.Min.X;
                    float penRight = b.Max.X - p.Min.X;
                    float penBack = p.Max.Z - b.Min.Z;
                    float penFront = b.Max.Z - p.Min.Z;
                    float penTop = b.Max.Y - p.Min.Y;

                    float minPen = MathF.Min(MathF.Min(penLeft, penRight), MathF.Min(penBack, penFront));
                    if (penTop > 0 && penTop < 0.45f && player.Velocity.Y <= 0)
                    {
                        player.Position.Y = b.Max.Y + halfH;
                        player.Velocity.Y = 0f;
                        player.IsGrounded = true;
                    }
                    else if (minPen == penLeft) player.Position.X -= penLeft;
                    else if (minPen == penRight) player.Position.X += penRight;
                    else if (minPen == penBack) player.Position.Z -= penBack;
                    else if (minPen == penFront) player.Position.Z += penFront;
                }
            }
        }

        public static RaycastHitInfo Raycast(Vector3 origin, Vector3 direction, float maxDist, List<GameObject> objects, GameObject? ignore = null)
        {
            var result = new RaycastHitInfo { Hit = false, Distance = maxDist };
            Ray ray = new(origin, Vector3.Normalize(direction));

            foreach (var obj in objects)
            {
                if (obj == ignore || !obj.IsActive || !obj.HasCollider) continue;
                RayCollision col = Raylib.GetRayCollisionBox(ray, obj.GetWorldBounds());
                if (col.Hit && col.Distance < result.Distance)
                {
                    result.Hit = true;
                    result.Target = obj;
                    result.Point = col.Point;
                    result.Distance = col.Distance;
                }
            }
            return result;
        }

        public static float SampleTerrainHeight(float wx, float wz, float[,] terrain, int gridSize, float cellStep)
        {
            float half = (gridSize - 1) * cellStep * 0.5f;
            int gx = Math.Clamp((int)MathF.Round((wx + half) / cellStep), 0, gridSize - 1);
            int gz = Math.Clamp((int)MathF.Round((wz + half) / cellStep), 0, gridSize - 1);
            return terrain[gx, gz];
        }
    }
}
