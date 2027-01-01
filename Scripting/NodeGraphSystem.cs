using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Text.Json;
using NCoreEngine.Core;
using NCoreEngine.Scene;
using Raylib_cs;

namespace NCoreEngine.Scripting
{
    public class VisualNode
    {
        public int Id { get; set; }
        public string Kind { get; set; } = "Action"; // Event, Condition, Action
        public string Title { get; set; } = "Блок";
        public string Command { get; set; } = "RotateY";
        public float Param1 { get; set; } = 90f;
        public float X { get; set; } = 40f;
        public float Y { get; set; } = 40f;
        public int NextId { get; set; } = -1;
    }

    public static class NodeGraphSystem
    {
        public static List<VisualNode> LoadGraph(string fullPath)
        {
            if (!File.Exists(fullPath)) return new List<VisualNode>();
            try
            {
                return JsonSerializer.Deserialize<List<VisualNode>>(File.ReadAllText(fullPath)) ?? new();
            }
            catch
            {
                return new List<VisualNode>();
            }
        }

        public static void SaveGraph(string fullPath, List<VisualNode> nodes)
        {
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(fullPath, JsonSerializer.Serialize(nodes, opts));
        }

        // Отрисовка графа блоков со стрелочками-связями прямо в окне редактора
        public static void DrawNodeCanvas(Rectangle area, List<VisualNode> nodes, ref int selectedNodeId)
        {
            Raylib.DrawRectangleRounded(area, 0.06f, 6, EngineTheme.IsDark ? new Color(11, 13, 18, 255) : new Color(235, 240, 248, 255));
            Raylib.DrawRectangleRoundedLines(area, 0.06f, 6, 1.5f, EngineTheme.Border);

            // Сначала рисуем стрелочки-связи между блоками
            foreach (var node in nodes)
            {
                if (node.NextId < 0) continue;
                var target = nodes.Find(n => n.Id == node.NextId);
                if (target == null) continue;

                Vector2 start = new(area.X + node.X + 165, area.Y + node.Y + 24);
                Vector2 end = new(area.X + target.X, area.Y + target.Y + 24);
                Vector2 mid = new((start.X + end.X) * 0.5f, (start.Y + end.Y) * 0.5f);

                Raylib.DrawLineEx(start, new Vector2(mid.X, start.Y), 2.2f, EngineTheme.Amber);
                Raylib.DrawLineEx(new Vector2(mid.X, start.Y), new Vector2(mid.X, end.Y), 2.2f, EngineTheme.Amber);
                Raylib.DrawLineEx(new Vector2(mid.X, end.Y), end, 2.2f, EngineTheme.Amber);

                // Наконечник стрелки на входе целевого блока
                Raylib.DrawTriangle(
                    new Vector2(end.X, end.Y),
                    new Vector2(end.X - 8, end.Y - 5),
                    new Vector2(end.X - 8, end.Y + 5),
                    EngineTheme.AmberLight
                );
            }

            // Теперь рисуем сами карточки блоков
            foreach (var node in nodes)
            {
                var box = new Rectangle(area.X + node.X, area.Y + node.Y, 165, 48);
                bool sel = node.Id == selectedNodeId;
                Color headerCol = node.Kind == "Event" ? EngineTheme.Success : (node.Kind == "Condition" ? EngineTheme.AmberLight : EngineTheme.Amber);

                Raylib.DrawRectangleRounded(box, 0.2f, 6, EngineTheme.BgCard);
                Raylib.DrawRectangleRoundedLines(box, 0.2f, 6, sel ? 2f : 1f, sel ? EngineTheme.Amber : EngineTheme.Border);
                Raylib.DrawCircle((int)box.X + 10, (int)box.Y + 12, 4f, headerCol);
                EngineTheme.DrawText(node.Title, (int)box.X + 18, (int)box.Y + 6, 11, EngineTheme.TextMain);
                EngineTheme.DrawText(node.Command, (int)box.X + 10, (int)box.Y + 26, 10, EngineTheme.TextMuted);

                // Контакты входа и выхода (пины)
                Raylib.DrawCircle((int)box.X, (int)box.Y + 24, 4.5f, EngineTheme.TextMuted);
                Raylib.DrawCircle((int)(box.X + box.Width), (int)box.Y + 24, 4.5f, EngineTheme.Amber);

                if (InputManager.IsClicked(box))
                {
                    selectedNodeId = node.Id;
                }
            }
        }

        public static void ExecuteGraph(GameObject obj, List<VisualNode> nodes, float dt, bool isStart, bool isInteractE)
        {
            foreach (var ev in nodes)
            {
                if (ev.Kind != "Event") continue;

                bool triggered = ev.Command switch
                {
                    "OnStart" => isStart,
                    "OnInteractE" => isInteractE,
                    "OnUpdate" => true,
                    _ => false
                };

                if (!triggered) continue;

                int next = ev.NextId;
                int guard = 0;
                while (next >= 0 && guard++ < 25)
                {
                    var act = nodes.Find(n => n.Id == next);
                    if (act == null) break;
                    RunCommand(obj, act.Command, act.Param1, dt);
                    next = act.NextId;
                }
            }
        }

        public static void RunCommand(GameObject obj, string cmd, float p1, float dt)
        {
            switch (cmd)
            {
                case "ToggleDoor":
                    obj.IsOpenState = !obj.IsOpenState;
                    obj.TargetAngleY = obj.IsOpenState ? obj.Rotation.Y + p1 : obj.Rotation.Y - p1;
                    break;
                case "RotateY":
                    obj.Rotation.Y = (obj.Rotation.Y + p1 * dt) % 360f;
                    break;
                case "MoveUp":
                    obj.Position.Y += p1 * dt;
                    break;
                case "SetAmber":
                    obj.ColorR = 255; obj.ColorG = 148; obj.ColorB = 36;
                    break;
                case "ToggleFlashlight":
                    PlayerRuntimeController.FlashlightOn = !PlayerRuntimeController.FlashlightOn;
                    break;
                case "HideObject":
                    obj.IsActive = false;
                    break;
            }
        }
    }
}
