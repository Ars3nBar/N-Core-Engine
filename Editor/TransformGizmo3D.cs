using System;
using System.Numerics;
using NCoreEngine.Core;
using NCoreEngine.Scene;
using Raylib_cs;

namespace NCoreEngine.Editor
{
    public static class TransformGizmo3D
    {
        // -1 = нет, 0 = ось X (красная), 1 = ось Y (зелёная), 2 = ось Z (синяя)
        public static int ActiveAxis { get; private set; } = -1;

        public static void DrawAndHandleGizmo(GameObject target, Camera3D cam, bool canInteract)
        {
            Vector3 p = target.Position;
            float len = 2.0f;

            Vector3 endX = p + new Vector3(len, 0f, 0f);
            Vector3 endY = p + new Vector3(0f, len, 0f);
            Vector3 endZ = p + new Vector3(0f, 0f, len);

            Color colX = ActiveAxis == 0 ? Color.Yellow : new Color(235, 68, 74, 255);
            Color colY = ActiveAxis == 1 ? Color.Yellow : new Color(68, 215, 118, 255);
            Color colZ = ActiveAxis == 2 ? Color.Yellow : new Color(72, 148, 248, 255);

            // Рисуем 3D-стрелки (линия + наконечник-конус/куб)
            Raylib.DrawLine3D(p, endX, colX);
            Raylib.DrawCube(endX, 0.22f, 0.22f, 0.22f, colX);

            Raylib.DrawLine3D(p, endY, colY);
            Raylib.DrawCube(endY, 0.22f, 0.22f, 0.22f, colY);

            Raylib.DrawLine3D(p, endZ, colZ);
            Raylib.DrawCube(endZ, 0.22f, 0.22f, 0.22f, colZ);

            if (!canInteract)
            {
                ActiveAxis = -1;
                return;
            }

            if (Raylib.IsMouseButtonPressed(MouseButton.Left))
            {
                Ray ray = Raylib.GetMouseRay(InputManager.MousePos, cam);
                if (HitHandle(ray, endX)) ActiveAxis = 0;
                else if (HitHandle(ray, endY)) ActiveAxis = 1;
                else if (HitHandle(ray, endZ)) ActiveAxis = 2;
            }

            if (Raylib.IsMouseButtonReleased(MouseButton.Left))
            {
                ActiveAxis = -1;
            }

            if (ActiveAxis >= 0 && Raylib.IsMouseButtonDown(MouseButton.Left))
            {
                Vector2 delta = InputManager.MouseDelta;
                float moveAmount = (delta.X - delta.Y) * 0.035f;
                if (ActiveAxis == 0) target.Position.X += moveAmount;
                else if (ActiveAxis == 1) target.Position.Y -= delta.Y * 0.035f;
                else if (ActiveAxis == 2) target.Position.Z += moveAmount;
            }
        }

        private static bool HitHandle(Ray ray, Vector3 handleCenter)
        {
            var box = new BoundingBox(handleCenter - new Vector3(0.28f), handleCenter + new Vector3(0.28f));
            return Raylib.GetRayCollisionBox(ray, box).Hit;
        }
    }
}

