using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using NCoreEngine.Core;
using NCoreEngine.Projects;
using Raylib_cs;

namespace NCoreEngine.Scene
{
    public class SceneGraph
    {
        public string SceneName { get; set; } = "MainScene";
        public List<GameObject> Objects { get; set; } = new();

        public const int GridSize = 28;
        public const float CellStep = 1.5f;
        public float[,] TerrainHeights { get; set; } = new float[GridSize, GridSize];

        public void CreateEmptyDefaultScene()
        {
            Objects.Clear();
            Array.Clear(TerrainHeights, 0, TerrainHeights.Length);

            // Стартовый пол и куб-ориентир (камеру или игрока разработчик добавляет сам!)
            Objects.Add(new GameObject
            {
                Name = "NCore_Cube",
                Role = EntityRole.StaticMesh,
                Shape = MeshShape.Cube,
                Position = new Vector3(0f, 1.0f, 0f),
                Scale = new Vector3(1.5f, 1.5f, 1.5f),
                ColorR = 255, ColorG = 148, ColorB = 36
            });

            Objects.Add(new GameObject
            {
                Name = "Laboratory_Door",
                Role = EntityRole.InteractiveDoor,
                Shape = MeshShape.Cube,
                Position = new Vector3(-3.5f, 1.5f, -2.0f),
                Scale = new Vector3(0.25f, 3.0f, 1.6f),
                ColorR = 85, ColorG = 95, ColorB = 112
            });
        }

        // Честная проверка: есть ли на сцене Камера или Персонаж игрока
        public bool CanStartPlayMode(out GameObject? entryPoint, out string errorReason)
        {
            entryPoint = Objects.FirstOrDefault(o => o.IsActive && o.Role == EntityRole.PlayerController)
                      ?? Objects.FirstOrDefault(o => o.IsActive && o.Role == EntityRole.CameraNode);

            if (entryPoint == null)
            {
                errorReason = "Ошибка запуска: на сцене отсутствует объект «Персонаж (PlayerController)» или «Камера (Camera)»!";
                return false;
            }

            errorReason = "";
            return true;
        }

        public void SculptTerrain(Vector3 worldHit, float radius, float deltaStrength)
        {
            float half = (GridSize - 1) * CellStep * 0.5f;
            for (int z = 0; z < GridSize; z++)
            {
                for (int x = 0; x < GridSize; x++)
                {
                    float wx = x * CellStep - half;
                    float wz = z * CellStep - half;
                    float d = MathF.Sqrt((wx - worldHit.X) * (wx - worldHit.X) + (wz - worldHit.Z) * (wz - worldHit.Z));
                    if (d < radius)
                    {
                        float falloff = 1f - (d / radius);
                        TerrainHeights[x, z] = Math.Clamp(TerrainHeights[x, z] + deltaStrength * falloff, -5f, 15f);
                    }
                }
            }
        }

        public void SaveToFile(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var opts = new JsonSerializerOptions { WriteIndented = true, IncludeFields = true };
            File.WriteAllText(path, JsonSerializer.Serialize(Objects, opts));
            ConsoleLogger.Log($"Сцена сохранена: {Path.GetFileName(path)}");
        }

        public void LoadFromFile(string path)
        {
            if (!File.Exists(path)) return;
            var opts = new JsonSerializerOptions { IncludeFields = true };
            var list = JsonSerializer.Deserialize<List<GameObject>>(File.ReadAllText(path), opts);
            if (list == null) return;

            string tbDir = ProjectManager.ActiveProject?.GetToolboxFolder() ?? "";
            foreach (var obj in list)
            {
                if (obj.Shape == MeshShape.CustomModel && !string.IsNullOrEmpty(obj.ModelFileName))
                {
                    string mPath = Path.Combine(tbDir, obj.ModelFileName);
                    if (File.Exists(mPath)) obj.LoadedModel = Raylib.LoadModel(mPath);
                }
            }
            Objects = list;
        }
    }
}
ы
