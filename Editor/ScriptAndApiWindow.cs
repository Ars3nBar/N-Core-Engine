using System.Collections.Generic;
using NCoreEngine.Core;
using NCoreEngine.Scene;
using NCoreEngine.Scripting;
using Raylib_cs;

namespace NCoreEngine.Editor
{
    public static class ScriptAndApiWindow
    {
        public static bool ShowCreateScriptModal { get; set; } = false;
        public static bool ShowApiLibraryModal { get; set; } = false;

        private static string scriptBaseName = "PlayerLogic";
        private static ScriptLanguage chosenLang = ScriptLanguage.VisualBlocks;
        private static bool typingScriptName = false;

        private static string apiSearchQuery = "";
        private static string selectedDepartment = "Все";

        public static void DrawCreateModal(int sw, int sh, GameObject? targetObj)
        {
            if (!ShowCreateScriptModal) return;

            Raylib.DrawRectangle(0, 0, sw, sh, new Color(0, 0, 0, 165));
            var box = new Rectangle(sw / 2 - 250, sh / 2 - 195, 500, 390);
            float boxRight = box.X + box.Width;
            float boxBottom = box.Y + box.Height;
            Raylib.DrawRectangleRounded(box, 0.06f, 8, EngineTheme.BgPanel);
            Raylib.DrawRectangleRoundedLines(box, 0.06f, 8, 2f, EngineTheme.Amber);

            EngineTheme.DrawText("СОЗДАТЬ ФАЙЛ ЛОГИКИ — ВЫБОР ЯЗЫКА", (int)box.X + 22, (int)box.Y + 20, 15, EngineTheme.Amber);
            EngineTheme.DrawText("Имя файла:", (int)box.X + 22, (int)box.Y + 56, 12, EngineTheme.TextMuted);

            var nameRect = new Rectangle(box.X + 22, box.Y + 78, box.Width - 44, 34);
            Raylib.DrawRectangleRounded(nameRect, 0.2f, 6, EngineTheme.BgWindow);
            Raylib.DrawRectangleRoundedLines(nameRect, 0.2f, 6, 1.5f, typingScriptName ? EngineTheme.Amber : EngineTheme.Border);
            if (InputManager.IsClicked(nameRect)) typingScriptName = true;

            if (typingScriptName)
            {
                int k = Raylib.GetCharPressed();
                while (k > 0)
                {
                    if (k >= 32 && k <= 126 && scriptBaseName.Length < 26) scriptBaseName += (char)k;
                    k = Raylib.GetCharPressed();
                }
                if (InputManager.IsKeyPressed(KeyboardKey.Backspace) && scriptBaseName.Length > 0)
                    scriptBaseName = scriptBaseName[..^1];
            }
            EngineTheme.DrawText(scriptBaseName + ScriptFileFactory.GetExtension(chosenLang), (int)nameRect.X + 12, (int)nameRect.Y + 9, 13, EngineTheme.TextMain);

            EngineTheme.DrawText("Выберите язык программирования или визуальные блоки:", (int)box.X + 22, (int)box.Y + 128, 12, EngineTheme.TextMuted);

            ScriptLanguage[] langs =
            {
                ScriptLanguage.VisualBlocks,
                ScriptLanguage.Python,
                ScriptLanguage.CSharp,
                ScriptLanguage.CppNScript
            };

            for (int i = 0; i < langs.Length; i++)
            {
                var r = new Rectangle(box.X + 22, box.Y + 152 + i * 38, box.Width - 44, 32);
                if (EngineTheme.DrawButton(r, ScriptFileFactory.GetDisplayName(langs[i]), chosenLang == langs[i]))
                {
                    chosenLang = langs[i];
                }
            }

            if (EngineTheme.DrawButton(new Rectangle(box.X + 22, boxBottom - 54, 220, 36), "Создать и привязать", true))
            {
                string created = ScriptFileFactory.CreateScriptFile(scriptBaseName, chosenLang);
                if (targetObj != null) targetObj.AttachedScriptFile = created;
                ConsoleLogger.Log($"Создан файл логики: {created}");
                ShowCreateScriptModal = false;
            }
            if (EngineTheme.DrawButton(new Rectangle(boxRight - 142, boxBottom - 54, 120, 36), "Отмена"))
            {
                ShowCreateScriptModal = false;
            }
        }

        public static void DrawApiLibraryModal(int sw, int sh)
        {
            if (!ShowApiLibraryModal) return;

            Raylib.DrawRectangle(0, 0, sw, sh, new Color(0, 0, 0, 175));
            var box = new Rectangle(sw / 2 - 380, sh / 2 - 240, 760, 480);
            float boxRight = box.X + box.Width;
            float boxBottom = box.Y + box.Height;
            Raylib.DrawRectangleRounded(box, 0.05f, 8, EngineTheme.BgPanel);
            Raylib.DrawRectangleRoundedLines(box, 0.05f, 8, 2f, EngineTheme.Amber);

            EngineTheme.DrawText($"БИБЛИОТЕКА ФУНКЦИЙ N-CORE API ({EngineApiCatalog.AllFunctions.Count} ФУНКЦИЙ ПО 10 ОТДЕЛАМ)",
                (int)box.X + 20, (int)box.Y + 18, 14, EngineTheme.Amber);

            var searchRect = new Rectangle(box.X + 20, box.Y + 48, box.Width - 160, 32);
            Raylib.DrawRectangleRounded(searchRect, 0.2f, 6, EngineTheme.BgWindow);
            Raylib.DrawRectangleRoundedLines(searchRect, 0.2f, 6, 1.2f, EngineTheme.Amber);

            int k = Raylib.GetCharPressed();
            while (k > 0)
            {
                if (k >= 32 && k <= 126 && apiSearchQuery.Length < 30) apiSearchQuery += (char)k;
                k = Raylib.GetCharPressed();
            }
            if (InputManager.IsKeyPressed(KeyboardKey.Backspace) && apiSearchQuery.Length > 0)
                apiSearchQuery = apiSearchQuery[..^1];

            string sDisplay = string.IsNullOrEmpty(apiSearchQuery) ? "Начните печатать название функции (например: Raycast, Door, Fog)..." : apiSearchQuery;
            EngineTheme.DrawText(sDisplay, (int)searchRect.X + 12, (int)searchRect.Y + 8, 12,
                string.IsNullOrEmpty(apiSearchQuery) ? EngineTheme.TextMuted : EngineTheme.TextMain);

            if (EngineTheme.DrawButton(new Rectangle(boxRight - 130, box.Y + 48, 110, 32), "Сброс"))
            {
                apiSearchQuery = "";
                selectedDepartment = "Все";
            }

            List<ApiFunctionDef> results = EngineApiCatalog.Search(apiSearchQuery, selectedDepartment);
            for (int i = 0; i < results.Count && i < 10; i++)
            {
                int ry = (int)box.Y + 92 + i * 32;
                var row = new Rectangle(box.X + 20, ry, box.Width - 40, 28);
                Raylib.DrawRectangleRounded(row, 0.16f, 6, EngineTheme.BgCard);
                EngineTheme.DrawText($"[{results[i].Department}]  {results[i].Signature}", (int)row.X + 10, ry + 7, 11, EngineTheme.TextMain);
            }

            if (EngineTheme.DrawButton(new Rectangle(boxRight - 140, boxBottom - 48, 120, 34), "Закрыть", true))
            {
                ShowApiLibraryModal = false;
            }
        }
    }
}
