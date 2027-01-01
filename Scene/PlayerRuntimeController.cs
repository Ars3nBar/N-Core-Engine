using System;
using System.Collections.Generic;
using System.Numerics;
using NCoreEngine.Core;
using NCoreEngine.Physics;
using Raylib_cs;

namespace NCoreEngine.Scene
{
    public static class PlayerRuntimeController
    {
        public static float Yaw { get; set; } = -1.57f;
        public static float Pitch { get; set; } = 0f;
        public static bool FlashlightOn { get; set; } = false;
        public static GameObject? LookedAtObject { get; private set; }

        public static void ResetFromPlayer(GameObject player)
        {
            Yaw = MathF.PI * (player.Rotation.Y - 90f) / 180f;
            Pitch = 0f;
            FlashlightOn = false;
            LookedAtObject = null;
        }

        public static void UpdatePlayer(GameObject player, List<GameObject> sceneObjects, ref Camera3D activeCam, float dt)
        {
            if (Raylib.IsMouseButtonDown(MouseButton.Right))
            {
                Vector2 d = InputManager.MouseDelta;
                Yaw += d.X * 0.0042f;
                Pitch = Math.Clamp(Pitch - d.Y * 0.0042f, -1.45f, 1.45f);
            }

            Vector3 flatForward = Vector3.Normalize(new Vector3(MathF.Cos(Yaw), 0f, MathF.Sin(Yaw)));
            Vector3 right = Vector3.Normalize(Vector3.Cross(flatForward, Vector3.UnitY));
            Vector2 axis = InputManager.GetMovementAxis();

            float speed = InputManager.IsKeyDown(KeyboardKey.LeftShift) ? player.MoveSpeed * 1.65f : player.MoveSpeed;
            Vector3 moveDir = flatForward * axis.Y + right * axis.X;
            if (moveDir.LengthSquared() > 0.001f)
            {
                moveDir = Vector3.Normalize(moveDir);
                player.Position += moveDir * speed * dt;
            }

            if (InputManager.IsKeyPressed(KeyboardKey.Space) && player.IsGrounded)
            {
                player.Velocity.Y = player.JumpForce;
                player.IsGrounded = false;
            }

            if (player.HasFlashlight && InputManager.IsKeyPressed(KeyboardKey.F))
            {
                FlashlightOn = !FlashlightOn;
                ConsoleLogger.Log(FlashlightOn ? "Фонарик игрока включён" : "Фонарик игрока выключен");
            }

            Vector3 eyePos = player.Position + new Vector3(0f, 0.65f, 0f);
            Vector3 lookDir = Vector3.Normalize(new Vector3(
                MathF.Cos(Pitch) * MathF.Cos(Yaw),
                MathF.Sin(Pitch),
                MathF.Cos(Pitch) * MathF.Sin(Yaw)
            ));

            activeCam.Position = eyePos;
            activeCam.Target = eyePos + lookDir;
            activeCam.FovY = player.Fov;

            // Луч взгляда игрока (проверка интерактивных объектов)
            var hit = PhysicsEngine.Raycast(eyePos, lookDir, 4.2f, sceneObjects, player);
            LookedAtObject = hit.Hit ? hit.Target : null;

            if (LookedAtObject != null && InputManager.IsKeyPressed(KeyboardKey.E))
            {
                if (LookedAtObject.Role == EntityRole.InteractiveDoor)
                {
                    LookedAtObject.IsOpenState = !LookedAtObject.IsOpenState;
                    LookedAtObject.TargetAngleY = LookedAtObject.IsOpenState ? LookedAtObject.Rotation.Y + 90f : LookedAtObject.Rotation.Y - 90f;
                    ConsoleLogger.Log($"Взаимодействие с дверью: {LookedAtObject.Name}");
                }
            }
        }
    }
}
