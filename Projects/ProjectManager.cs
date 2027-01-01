using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using Raylib_cs;

namespace NCoreEngine.Projects
{
    public class NCoreProject
    {
        public string Name { get; set; } = "NewGame";
        public string Author { get; set; } = "N-Core production";
        public string EngineVersion { get; set; } = "0.2.0";
        public string ProjectFolder { get; set; } = "";
        public string AvatarFileName { get; set; } = "";
        public string MainSceneFile { get; set; } = "main.ncscene";
        public DateTime LastOpened { get; set; } = DateTime.Now;

        [JsonIgnore] public Texture2D? AvatarTexture { get; set; }

        public string GetProjectFilePath() => Path.Combine(ProjectFolder, $"{Name}.ncproj");
        public string GetMainScenePath() => Path.Combine(ProjectFolder, "Scenes", MainSceneFile);
        public string GetScriptsFolder() => Path.Combine(ProjectFolder, "Scripts");
        public string GetToolboxFolder() => Path.Combine(ProjectFolder, "Toolbox");
    }

    public static class ProjectManager
    {
        public static string RootProjectsDir => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
            "N-Core Engine Projects");

        private static string RecentIndexFile => Path.Combine(RootProjectsDir, "recent_projects.json");

        public static NCoreProject? ActiveProject { get; private set; }

        public static List<NCoreProject> LoadRecentProjects()
        {
            Directory.CreateDirectory(RootProjectsDir);
            if (!File.Exists(RecentIndexFile)) return new List<NCoreProject>();

            try
            {
                var list = JsonSerializer.Deserialize<List<NCoreProject>>(File.ReadAllText(RecentIndexFile)) ?? new();
                list.RemoveAll(p => !File.Exists(p.GetProjectFilePath()));
                foreach (var p in list) LoadAvatarTexture(p);
                return list;
            }
            catch
            {
                return new List<NCoreProject>();
            }
        }

        public static NCoreProject CreateProject(string name, string? sourceAvatarPath = null)
        {
            string safeName = string.IsNullOrWhiteSpace(name) ? "NCore_Game" : name.Trim();
            foreach (char c in Path.GetInvalidFileNameChars())
                safeName = safeName.Replace(c, '_');

            string folder = Path.Combine(RootProjectsDir, safeName);
            Directory.CreateDirectory(folder);
            Directory.CreateDirectory(Path.Combine(folder, "Scenes"));
            Directory.CreateDirectory(Path.Combine(folder, "Scripts"));
            Directory.CreateDirectory(Path.Combine(folder, "Toolbox"));

            var proj = new NCoreProject
            {
                Name = safeName,
                ProjectFolder = folder,
                LastOpened = DateTime.Now
            };

            if (!string.IsNullOrWhiteSpace(sourceAvatarPath) && File.Exists(sourceAvatarPath))
            {
                string ext = Path.GetExtension(sourceAvatarPath);
                string destAvatar = Path.Combine(folder, "avatar" + ext);
                File.Copy(sourceAvatarPath, destAvatar, true);
                proj.AvatarFileName = "avatar" + ext;
            }

            SaveProject(proj);
            OpenProject(proj);
            return proj;
        }

        public static void OpenProject(NCoreProject proj)
        {
            proj.LastOpened = DateTime.Now;
            LoadAvatarTexture(proj);
            ActiveProject = proj;

            var recent = LoadRecentProjects();
            recent.RemoveAll(p => p.ProjectFolder.Equals(proj.ProjectFolder, StringComparison.OrdinalIgnoreCase));
            recent.Insert(0, proj);
            if (recent.Count > 10) recent.RemoveRange(10, recent.Count - 10);

            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(RecentIndexFile, JsonSerializer.Serialize(recent, opts));
        }

        public static void SaveProject(NCoreProject proj)
        {
            Directory.CreateDirectory(proj.ProjectFolder);
            var opts = new JsonSerializerOptions { WriteIndented = true };
            File.WriteAllText(proj.GetProjectFilePath(), JsonSerializer.Serialize(proj, opts));
        }

        private static void LoadAvatarTexture(NCoreProject proj)
        {
            if (proj.AvatarTexture.HasValue || string.IsNullOrWhiteSpace(proj.AvatarFileName)) return;
            string full = Path.Combine(proj.ProjectFolder, proj.AvatarFileName);
            if (File.Exists(full))
            {
                proj.AvatarTexture = Raylib.LoadTexture(full);
            }
        }
    }
}
