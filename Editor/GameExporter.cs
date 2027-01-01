using System;
using System.IO;
using NCoreEngine.Core;
using NCoreEngine.Projects;
using NCoreEngine.Scene;

namespace NCoreEngine.Editor
{
    public static class GameExporter
    {
        public static string ExportStandaloneBuild(SceneGraph scene)
        {
            var proj = ProjectManager.ActiveProject;
            if (proj == null) return "Нет активного проекта для сборки.";

            string buildDir = Path.Combine(proj.ProjectFolder, "Build_Windows_x64");
            Directory.CreateDirectory(buildDir);
            Directory.CreateDirectory(Path.Combine(buildDir, "Data"));

            string sceneOut = Path.Combine(buildDir, "Data", "game_world.ncscene");
            scene.SaveToFile(sceneOut);

            string currentExe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "N-Core-Engine.exe");
            string gameExe = Path.Combine(buildDir, $"{proj.Name}.exe");
            if (File.Exists(currentExe))
            {
                File.Copy(currentExe, gameExe, true);
            }

            // Флаг автономного запуска игры без интерфейса редактора
            File.WriteAllText(Path.Combine(buildDir, "Data", "standalone.flag"), proj.Name);
            ConsoleLogger.Log($"Игра успешно собрана в папку: {buildDir}");
            return $"Игра собрана: {gameExe}";
        }
    }
}

