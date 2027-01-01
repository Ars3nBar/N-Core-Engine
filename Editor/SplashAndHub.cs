using System;
using System.Collections.Generic;
using System.Numerics;
using NCoreEngine.Core;
using NCoreEngine.Projects;
using Raylib_cs;

namespace NCoreEngine.Editor
{
    public static class SplashAndHub
    {
        private static float splashTimer = 0f;
        public static bool IsSplashFinished => splashTimer >= 1.6f;

        private static List<NCoreProject> recentProjects = new();
        private static bool initializedHub = false;

        // Поля создания нового проекта
        private static string newProjectName = "MyFirstGame";
        private static string selectedAvatarPath = "";
        private static bool typingProjectName = false;

        public static void DrawSplash(int sw, int sh)
        {
            splashTimer += TimeAndStats.DeltaTime;
            float progress = Math.Clamp(splashTimer / 1.45f, 0f, 1f);

            Raylib.ClearBackground(new Color(10, 12, 16, 255));

            int cx = sw / 2;
            int cy = sh / 2 - 20;

            // Вращающееся ядро N-Core
            var box = new Rectangle(cx - 42, cy - 85, 84, 84);
            Raylib.DrawRectangleRounded(box, 0.24f, 8, new Color(22, 26, 35, 255));
            Raylib.DrawRectangleRoundedLines(box, 0.24f, 8, 2.5f, EngineTheme.Amber);
            EngineTheme.DrawText("N", cx - 12, cy - 64, 38, EngineTheme.Amber);

            string title = "N-CORE ENGINE";
            int tw = EngineTheme.MeasureText(title, 24);
            EngineTheme.DrawText(title, cx - tw / 2, cy + 16, 24, EngineTheme.TextMain);

            string sub = "N-Core production  •  Загрузка модулей ядра, физики и 3D-рендера...";
            int swText = EngineTheme.MeasureText(sub, 12);
            EngineTheme.DrawText(sub, cx - swText / 2, cy + 52, 12, EngineTheme.TextMuted);

            // Полоса загрузки
            var track = new Rectangle(cx - 180, cy + 84, 360, 8);
            Raylib.DrawRectangleRounded(track, 0.5f, 6, new Color(26, 30, 39, 255));
            var fill = new Rectangle(track.X, track.Y, track.Width * progress, track.Height);
            Raylib.DrawRectangleRounded(fill, 0.5f, 6, EngineTheme.Amber);
        }

        // Возвращает true, когда пользователь создал или открыл проект
        public static bool DrawProjectHub(int sw, int sh)
        {
            if (!initializedHub)
            {
                recentProjects = ProjectManager.LoadRecentProjects();
                initializedHub = true;
            }

            Raylib.ClearBackground(EngineTheme.BgWindow);

            // Шапка Hub
            Raylib.DrawRectangle(0, 0, sw, 64, EngineTheme.BgHeader);
            Raylib.DrawLine(0, 64, sw, 64, EngineTheme.Border);
            EngineTheme.DrawText("N-CORE ENGINE  //  МЕНЕДЖЕР ПРОЕКТОВ (.ncproj)", 24, 21, 18, EngineTheme.Amber);

            if (EngineTheme.DrawButton(new Rectangle(sw - 140, 17, 116, 30), EngineTheme.IsDark ? "Светлая тема" : "Тёмный графит"))
            {
                EngineTheme.IsDark = !EngineTheme.IsDark;
            }

            // Левая колонка: Недавние проекты
            var leftCard = new Rectangle(24, 88, sw - 460, sh - 120);
            Raylib.DrawRectangleRounded(leftCard, 0.04f, 6, EngineTheme.BgPanel);
            Raylib.DrawRectangleRoundedLines(leftCard, 0.04f, 6, 1f, EngineTheme.Border);
            EngineTheme.DrawText("НЕДАВНИЕ ПРОЕКТЫ", (int)leftCard.X + 20, (int)leftCard.Y + 18, 14, EngineTheme.TextMain);

            if (recentProjects.Count == 0)
            {
                EngineTheme.DrawText("Пока нет сохранённых проектов. Создайте свой первый проект справа →",
                    (int)leftCard.X + 20, (int)leftCard.Y + 56, 13, EngineTheme.TextMuted);
            }
            else
            {
                for (int i = 0; i < recentProjects.Count; i++)
                {
                    var p = recentProjects[i];
                    int py = (int)leftCard.Y + 54 + i * 74;
                    if (py + 64 > leftCard.Bottom) break;

                    var itemRect = new Rectangle(leftCard.X + 18, py, leftCard.Width - 36, 64);
                    Raylib.DrawRectangleRounded(itemRect, 0.16f, 6, EngineTheme.BgCard);
                    Raylib.DrawRectangleRoundedLines(itemRect, 0.16f, 6, 1f, EngineTheme.Border);

                    // Аватарка проекта (кастомная картинка или иконка N)
                    var avRect = new Rectangle(itemRect.X + 10, itemRect.Y + 8, 48, 48);
                    if (p.AvatarTexture.HasValue && p.AvatarTexture.Value.Id > 0)
                    {
                        var tex = p.AvatarTexture.Value;
                        Raylib.DrawTexturePro(tex, new Rectangle(0, 0, tex.Width, tex.Height), avRect, Vector2.Zero, 0f, Color.White);
                    }
                    else
                    {
                        Raylib.DrawRectangleRounded(avRect, 0.2f, 6, EngineTheme.BgWindow);
                        Raylib.DrawRectangleRoundedLines(avRect, 0.2f, 6, 1.5f, EngineTheme.Amber);
                        EngineTheme.DrawText("N", (int)avRect.X + 17, (int)avRect.Y + 12, 20, EngineTheme.Amber);
                    }

                    EngineTheme.DrawText($"{p.Name}.ncproj", (int)avRect.Right + 14, py + 12, 15, EngineTheme.TextMain);
                    EngineTheme.DrawText($"Путь: {p.ProjectFolder}", (int)avRect.Right + 14, py + 36, 11, EngineTheme.TextMuted);

                    if (EngineTheme.DrawButton(new Rectangle(itemRect.Right - 115, py + 16, 100, 32), "Открыть", true))
                    {
                        ProjectManager.OpenProject(p);
                        return true;
                    }
                }
            }

            // Правая колонка: Создание нового проекта
            var rightCard = new Rectangle(sw - 416, 88, 392, sh - 120);
            Raylib.DrawRectangleRounded(rightCard, 0.04f, 6, EngineTheme.BgPanel);
            Raylib.DrawRectangleRoundedLines(rightCard, 0.04f, 6, 1f, EngineTheme.Border);
            EngineTheme.DrawText("СОЗДАТЬ НОВЫЙ ПРОЕКТ", (int)rightCard.X + 20, (int)rightCard.Y + 18, 14, EngineTheme.Amber);

            EngineTheme.DrawText("Название проекта (файл .ncproj):", (int)rightCard.X + 20, (int)rightCard.Y + 58, 12, EngineTheme.TextMuted);
            var nameBox = new Rectangle(rightCard.X + 20, rightCard.Y + 80, rightCard.Width - 40, 34);
            Raylib.DrawRectangleRounded(nameBox, 0.2f, 6, EngineTheme.BgWindow);
            Raylib.DrawRectangleRoundedLines(nameBox, 0.2f, 6, 1.5f, typingProjectName ? EngineTheme.Amber : EngineTheme.Border);
            if (InputManager.IsClicked(nameBox)) typingProjectName = true;

            if (typingProjectName)
            {
                int k = Raylib.GetCharPressed();
                while (k > 0)
                {
                    if (k >= 32 && k <= 126 && newProjectName.Length < 28) newProjectName += (char)k;
                    k = Raylib.GetCharPressed();
                }
                if (InputManager.IsKeyPressed(KeyboardKey.Backspace) && newProjectName.Length > 0)
                    newProjectName = newProjectName[..^1];
            }

            string cursor = typingProjectName && ((int)(Raylib.GetTime() * 2) % 2 == 0) ? "_" : "";
            EngineTheme.DrawText(newProjectName + cursor, (int)nameBox.X + 12, (int)nameBox.Y + 9, 13, EngineTheme.TextMain);

            // Выбор аватарки проекта (ищет PNG/JPG в папке Загрузки или рядом)
            EngineTheme.DrawText("Аватарка проекта (необязательно):", (int)rightCard.X + 20, (int)rightCard.Y + 134, 12, EngineTheme.TextMuted);
            string avLabel = string.IsNullOrEmpty(selectedAvatarPath) ? "Стандартная иконка N-Core" : System.IO.Path.GetFileName(selectedAvatarPath);
            EngineTheme.DrawText(avLabel, (int)rightCard.X + 20, (int)rightCard.Y + 156, 12, EngineTheme.AmberLight);

            if (EngineTheme.DrawButton(new Rectangle(rightCard.X + 20, rightCard.Y + 182, rightCard.Width - 40, 32), "Подхватить N-Engine_Icon.png из Загрузок"))
            {
                string dlIcon = System.IO.Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                    "Downloads", "N-Engine_Icon.png");
                if (System.IO.File.Exists(dlIcon)) selectedAvatarPath = dlIcon;
            }

            if (EngineTheme.DrawButton(new Rectangle(rightCard.X + 20, rightCard.Bottom - 62, rightCard.Width - 40, 42), "Создать и открыть проект", true))
            {
                ProjectManager.CreateProject(newProjectName, selectedAvatarPath);
                return true;
            }

            return false;
        }
    }
}

