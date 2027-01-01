using System.Numerics;
using Raylib_cs;

namespace NCoreEngine.Core
{
    public static class InputManager
    {
        public static Vector2 MousePos => Raylib.GetMousePosition();
        public static Vector2 MouseDelta => Raylib.GetMouseDelta();
        public static float WheelMove => Raylib.GetMouseWheelMove();

        public static bool IsMouseOver(Rectangle rect) =>
            Raylib.CheckCollisionPointRec(MousePos, rect);

        public static bool IsClicked(Rectangle rect) =>
            IsMouseOver(rect) && Raylib.IsMouseButtonPressed(MouseButton.Left);

        public static bool IsKeyDown(KeyboardKey key) => Raylib.IsKeyDown(key);
        public static bool IsKeyPressed(KeyboardKey key) => Raylib.IsKeyPressed(key);

        public static Vector2 GetMovementAxis()
        {
            float x = 0f, y = 0f;
            if (Raylib.IsKeyDown(KeyboardKey.W) || Raylib.IsKeyDown(KeyboardKey.Up)) y += 1f;
            if (Raylib.IsKeyDown(KeyboardKey.S) || Raylib.IsKeyDown(KeyboardKey.Down)) y -= 1f;
            if (Raylib.IsKeyDown(KeyboardKey.D) || Raylib.IsKeyDown(KeyboardKey.Right)) x += 1f;
            if (Raylib.IsKeyDown(KeyboardKey.A) || Raylib.IsKeyDown(KeyboardKey.Left)) x -= 1f;
            return new Vector2(x, y);
        }
    }
}
