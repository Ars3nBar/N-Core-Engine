using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using NCoreEngine.Core;
using NCoreEngine.Editor;
using NCoreEngine.Physics;
using NCoreEngine.Projects;
using NCoreEngine.Scene;
using NCoreEngine.Scripting;
using NCoreEngine.Update;
using Raylib_cs;

namespace NCoreEngine
{
    internal static class Program
    {
        private enum AppScreen { Splash, Hub, Workspace }
        private static AppScreen currentScreen = AppScreen.Splash;

        private static bool isPlayMode = false;
        private static bool isStandaloneGame = false;
        private static bool isFirstPlayFrame = false;
        private static bool terrainBrushActive = false;
        private static int selectedIndex = 0;
        private static int rightTab = 0;
        private static int selectedNodeId = -1;

        private static ReleaseDetails? releaseDetails = null;
        private static bool showUpdateModal = false;
        private static bool isUpdatingNow = false;

        private static Camera3D editorCam = new()
        {
            Position = new Vector3(7f, 5.5f, 9f),
            Target = new Vector3(0f, 1f, 0f),
            Up = Vector3.UnitY,
            FovY = 60f,
            Projection = CameraProjection.Perspective
        };

        private static float edYaw = -2.25f;
        private static float edPitch = -0.35f;

        private static readonly SceneGraph scene = new();
        private static List<string> toolboxFiles = new();

        static void Main()
        {
            Raylib.SetConfigFlags(ConfigFlags.ResizableWindow | ConfigFlags.Msaa4xHint);
            Raylib.InitWindow(1420, 860, "N-Core Engine v0.2 | N-Core production");
            Raylib.SetTargetFPS(60);

            EngineTheme.LoadFonts();
            ConsoleLogger.Log("Ядро N-Core Engine v0.2 инициализировано.");

            string standaloneFlag = Path.Combine(AppContext.BaseDirectory, "Data", "standalone.flag");
            string standaloneScene = Path.Combine(AppContext.BaseDirectory, "Data", "game_world.ncscene");
            if (File.Exists(standaloneFlag) && File.Exists(standaloneScene))
            {
                isStandaloneGame = true;
                currentScreen = AppScreen.Workspace;
                scene.LoadFromFile(standaloneScene);
                StartPlayMode();
            }

            _ = System.Threading.Tasks.Task.Run(async () =>
            {
                releaseDetails = await EngineUpdater.CheckForUpdatesAsync();
                if (releaseDetails.HasUpdate)
                    ConsoleLogger.Warn($"Доступно обновление v{releaseDetails.Version}!");
            });

            while (!Raylib.WindowShouldClose())
            {
                TimeAndStats.Tick();
                int sw = Raylib.GetScreenWidth();
                int sh = Raylib.GetScreenHeight();

                if (currentScreen == AppScreen.Workspace)
                {
                    UpdateWorkspace(sw, sh, TimeAndStats.DeltaTime);
                }

                Raylib.BeginDrawing();
                if (currentScreen == AppScreen.Splash)
                {
                    SplashAndHub.DrawSplash(sw, sh);
                    if (SplashAndHub.IsSplashFinished) currentScreen = AppScreen.Hub;
                }
                else if (currentScreen == AppScreen.Hub)
                {
                    if (SplashAndHub.DrawProjectHub(sw, sh))
                    {
                        LoadActiveProjectWorkspace();
                        currentScreen = AppScreen.Workspace;
                    }
                }
                else
                {
                    DrawWorkspace(sw, sh);
                }
                Raylib.EndDrawing();
            }

            EngineTheme.UnloadFonts();
            Raylib.CloseWindow();
        }

        private static void LoadActiveProjectWorkspace()
        {
            var proj = ProjectManager.ActiveProject;
            if (proj == null) return;

            string scenePath = proj.GetMainScenePath();
            if (File.Exists(scenePath))
                scene.LoadFromFile(scenePath);
            else
            {
                scene.CreateEmptyDefaultScene();
                scene.SaveToFile(scenePath);
            }

            RefreshToolbox();
            ConsoleLogger.Log($"Открыт проект: {proj.Name}.ncproj");
        }

        private static void RefreshToolbox()
        {
            toolboxFiles.Clear();
            string dir = ProjectManager.ActiveProject?.GetToolboxFolder() ?? "";
            if (!Directory.Exists(dir)) return;
            foreach (string f in Directory.GetFiles(dir))
            {
                string ext = Path.GetExtension(f).ToLowerInvariant();
                if (ext == ".obj" || ext == ".glb" || ext == ".gltf")
                    toolboxFiles.Add(Path.GetFileName(f));
            }
        }
        private static void UpdateWorkspace(int sw, int sh, float dt)
        {
            if (isPlayMode)
            {
                if (!isStandaloneGame && InputManager.IsKeyPressed(KeyboardKey.Escape))
                {
                    StopPlayMode();
                    return;
                }

                PhysicsEngine.StepPhysics(scene.Objects, scene.TerrainHeights, SceneGraph.GridSize, SceneGraph.CellStep, dt);

                if (scene.CanStartPlayMode(out var entry, out _) && entry != null)
                {
                    if (entry.Role == EntityRole.PlayerController)
                    {
                        PlayerRuntimeController.UpdatePlayer(entry, scene.Objects, ref editorCam, dt);
                    }
                    else
                    {
                        editorCam.Position = entry.Position;
                        editorCam.Target = entry.Position + new Vector3(
                            MathF.Cos(entry.Rotation.Y * MathF.PI / 180f), 0f,
                            MathF.Sin(entry.Rotation.Y * MathF.PI / 180f));
                        editorCam.FovY = entry.Fov;
                    }
                }

                bool pressedE = InputManager.IsKeyPressed(KeyboardKey.E);
                foreach (var obj in scene.Objects)
                {
                    bool nearE = pressedE && (PlayerRuntimeController.LookedAtObject == obj ||
                                 Vector3.Distance(editorCam.Position, obj.Position) < 4.2f);
                    ScriptExecutionEngine.RunObjectScripts(obj, dt, isFirstPlayFrame, nearE);
                }
                isFirstPlayFrame = false;
                return;
            }

            var vpRect = new Rectangle(260, 52, sw - 580, sh - 162);
            bool inVp = InputManager.IsMouseOver(vpRect) && !showUpdateModal &&
                        !ScriptAndApiWindow.ShowCreateScriptModal && !ScriptAndApiWindow.ShowApiLibraryModal;

            if (inVp)
            {
                float wheel = InputManager.WheelMove;
                if (MathF.Abs(wheel) > 0.01f) editorCam.Position += GetEditorForward() * wheel * 1.4f;

                if (Raylib.IsMouseButtonDown(MouseButton.Right))
                {
                    Vector2 d = InputManager.MouseDelta;
                    edYaw += d.X * 0.0045f;
                    edPitch = Math.Clamp(edPitch - d.Y * 0.0045f, -1.45f, 1.45f);

                    Vector3 fwd = GetEditorForward();
                    Vector3 right = Vector3.Normalize(Vector3.Cross(fwd, Vector3.UnitY));
                    float spd = InputManager.IsKeyDown(KeyboardKey.LeftShift) ? 15f : 7.5f;

                    if (InputManager.IsKeyDown(KeyboardKey.W)) editorCam.Position += fwd * spd * dt;
                    if (InputManager.IsKeyDown(KeyboardKey.S)) editorCam.Position -= fwd * spd * dt;
                    if (InputManager.IsKeyDown(KeyboardKey.D)) editorCam.Position += right * spd * dt;
                    if (InputManager.IsKeyDown(KeyboardKey.A)) editorCam.Position -= right * spd * dt;
                    if (InputManager.IsKeyDown(KeyboardKey.E)) editorCam.Position += Vector3.UnitY * spd * dt;
                    if (InputManager.IsKeyDown(KeyboardKey.Q)) editorCam.Position -= Vector3.UnitY * spd * dt;
                }
            }

            editorCam.Target = editorCam.Position + GetEditorForward();

            if (inVp && Raylib.IsMouseButtonDown(MouseButton.Left) && TransformGizmo3D.ActiveAxis < 0)
            {
                Ray ray = Raylib.GetMouseRay(InputManager.MousePos, editorCam);
                if (terrainBrushActive)
                {
                    if (MathF.Abs(ray.Direction.Y) > 0.001f)
                    {
                        float t = -ray.Position.Y / ray.Direction.Y;
                        if (t > 0 && t < 120f)
                        {
                            float dir = InputManager.IsKeyDown(KeyboardKey.LeftControl) ? -1f : 1f;
                            scene.SculptTerrain(ray.Position + ray.Direction * t, 3.4f, 3.6f * dt * dir);
                        }
                    }
                }
                else if (Raylib.IsMouseButtonPressed(MouseButton.Left))
                {
                    float best = float.MaxValue;
                    int hitIdx = -1;
                    for (int i = 0; i < scene.Objects.Count; i++)
                    {
                        var col = Raylib.GetRayCollisionBox(ray, scene.Objects[i].GetWorldBounds());
                        if (col.Hit && col.Distance < best) { best = col.Distance; hitIdx = i; }
                    }
                    if (hitIdx >= 0) selectedIndex = hitIdx;
                }
            }
        }

        private static Vector3 GetEditorForward() => Vector3.Normalize(new Vector3(
            MathF.Cos(edPitch) * MathF.Cos(edYaw),
            MathF.Sin(edPitch),
            MathF.Cos(edPitch) * MathF.Sin(edYaw)));

        private static void StartPlayMode()
        {
            if (!scene.CanStartPlayMode(out var entry, out string err) || entry == null)
            {
                ConsoleLogger.Error(err);
                return;
            }

            isPlayMode = true;
            isFirstPlayFrame = true;
            foreach (var o in scene.Objects) o.SavePlayBackup();
            if (entry.Role == EntityRole.PlayerController) PlayerRuntimeController.ResetFromPlayer(entry);
            ConsoleLogger.Log($"Запуск игры через точку входа: {entry.Name} ({entry.Role})");
        }

        private static void StopPlayMode()
        {
            isPlayMode = false;
            PlayerRuntimeController.FlashlightOn = false;
            foreach (var o in scene.Objects) o.RestorePlayBackup();
            ConsoleLogger.Log("Игра остановлена. Сцена возвращена в исходное состояние.");
        }
        private static void DrawWorkspace(int sw, int sh)
        {
            Raylib.ClearBackground(EngineTheme.IsDark ? new Color(11, 13, 18, 255) : new Color(202, 212, 225, 255));

            Raylib.BeginMode3D(editorCam);
            DrawTerrainWire();

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                var o = scene.Objects[i];
                if (!o.IsActive) continue;
                Color col = o.GetColor();

                if (o.Shape == MeshShape.CustomModel && o.LoadedModel.HasValue)
                    Raylib.DrawModelEx(o.LoadedModel.Value, o.Position, Vector3.UnitY, o.Rotation.Y, o.Scale, col);
                else if (o.Shape == MeshShape.Cylinder)
                    Raylib.DrawCylinder(o.Position, o.Scale.X * 0.5f, o.Scale.X * 0.5f, o.Scale.Y, 20, col);
                else if (o.Shape == MeshShape.Sphere)
                    Raylib.DrawSphere(o.Position, o.Scale.X * 0.5f, col);
                else if (o.Shape == MeshShape.Cone)
                    Raylib.DrawCylinder(o.Position, o.Scale.X * 0.5f, 0f, o.Scale.Y, 20, col);
                else
                    Raylib.DrawCubeV(o.Position, o.Scale, col);

                if (!isPlayMode && i == selectedIndex)
                    Raylib.DrawCubeWiresV(o.Position, o.Scale * 1.04f, EngineTheme.Amber);
            }

            if (!isPlayMode && selectedIndex >= 0 && selectedIndex < scene.Objects.Count)
            {
                bool freeMouse = !showUpdateModal && !ScriptAndApiWindow.ShowCreateScriptModal && !ScriptAndApiWindow.ShowApiLibraryModal;
                TransformGizmo3D.DrawAndHandleGizmo(scene.Objects[selectedIndex], editorCam, freeMouse);
            }

            if (isPlayMode && PlayerRuntimeController.FlashlightOn)
            {
                Vector3 fwd = Vector3.Normalize(editorCam.Target - editorCam.Position);
                Raylib.DrawLine3D(editorCam.Position + new Vector3(0, -0.2f, 0), editorCam.Position + fwd * 12f, new Color(255, 230, 150, 90));
            }
            Raylib.EndMode3D();

            if (isStandaloneGame)
            {
                DrawGameHud(sw, sh);
                return;
            }

            if (isPlayMode) DrawGameHud(sw, sh);

            // Левая панель
            Raylib.DrawRectangle(0, 52, 260, sh - 162, EngineTheme.BgPanel);
            Raylib.DrawLine(260, 52, 260, sh - 110, EngineTheme.Border);
            EngineTheme.DrawText("ОБЪЕКТЫ СЦЕНЫ", 14, 62, 12, EngineTheme.Amber);

            for (int i = 0; i < scene.Objects.Count; i++)
            {
                int ry = 86 + i * 28;
                if (ry > sh / 2 - 40) break;
                var row = new Rectangle(10, ry, 240, 24);
                bool sel = i == selectedIndex;
                Raylib.DrawRectangleRounded(row, 0.2f, 6, sel ? new Color(255, 148, 36, 40) : EngineTheme.BgCard);
                if (sel) Raylib.DrawRectangleRoundedLines(row, 0.2f, 6, 1f, EngineTheme.Amber);
                EngineTheme.DrawText($"• {scene.Objects[i].Name}", 18, ry + 5, 11, sel ? EngineTheme.Amber : EngineTheme.TextMain);
                if (!isPlayMode && InputManager.IsClicked(row)) selectedIndex = i;
            }

            int tbY = sh / 2 - 20;
            Raylib.DrawLine(10, tbY, 250, tbY, EngineTheme.Border);
            EngineTheme.DrawText("TOOLBOX (МОДЕЛИ BLENDER)", 14, tbY + 10, 11, EngineTheme.Amber);
            if (EngineTheme.DrawButton(new Rectangle(12, tbY + 30, 236, 26), "Обновить папку Toolbox")) RefreshToolbox();

            for (int i = 0; i < toolboxFiles.Count; i++)
            {
                int fy = tbY + 64 + i * 28;
                if (fy > sh - 140) break;
                if (EngineTheme.DrawButton(new Rectangle(12, fy, 236, 24), $"+ {toolboxFiles[i]}") && !isPlayMode)
                {
                    string mPath = Path.Combine(ProjectManager.ActiveProject!.GetToolboxFolder(), toolboxFiles[i]);
                    scene.Objects.Add(new GameObject
                    {
                        Name = Path.GetFileNameWithoutExtension(toolboxFiles[i]),
                        Shape = MeshShape.CustomModel,
                        ModelFileName = toolboxFiles[i],
                        LoadedModel = Raylib.LoadModel(mPath)
                    });
                    selectedIndex = scene.Objects.Count - 1;
                }
            }

            // Правая панель
            int rx = sw - 320;
            Raylib.DrawRectangle(rx, 52, 320, sh - 162, EngineTheme.BgPanel);
            Raylib.DrawLine(rx, 52, rx, sh - 110, EngineTheme.Border);

            if (EngineTheme.DrawButton(new Rectangle(rx + 12, 60, 144, 28), "Инспектор", rightTab == 0)) rightTab = 0;
            if (EngineTheme.DrawButton(new Rectangle(rx + 164, 60, 144, 28), "Блоки / Скрипт", rightTab == 1)) rightTab = 1;

            if (selectedIndex >= 0 && selectedIndex < scene.Objects.Count)
            {
                var obj = scene.Objects[selectedIndex];
                if (rightTab == 0) DrawInspector(obj, rx);
                else DrawLogicPanel(obj, rx);
            }
            // Нижняя консоль
            int logY = sh - 110;
            Raylib.DrawRectangle(0, logY, sw, 82, EngineTheme.BgHeader);
            Raylib.DrawLine(0, logY, sw, logY, EngineTheme.Border);
            EngineTheme.DrawText("КОНСОЛЬ СОБЫТИЙ И ОШИБОК:", 14, logY + 6, 11, EngineTheme.Amber);

            int startIdx = Math.Max(0, ConsoleLogger.Entries.Count - 3);
            for (int i = startIdx; i < ConsoleLogger.Entries.Count; i++)
            {
                var entry = ConsoleLogger.Entries[i];
                int ly = logY + 24 + (i - startIdx) * 18;
                EngineTheme.DrawText($"[{entry.Time}] {entry.Message}", 16, ly, 11, ConsoleLogger.GetLevelColor(entry.Level));
            }

            // Верхний тулбар
            Raylib.DrawRectangle(0, 0, sw, 52, EngineTheme.BgHeader);
            Raylib.DrawLine(0, 52, sw, 52, EngineTheme.Border);
            EngineTheme.DrawText("N-CORE ENGINE", 16, 15, 16, EngineTheme.Amber);

            if (!isPlayMode)
            {
                if (EngineTheme.DrawButton(new Rectangle(175, 11, 68, 30), "+ Куб"))
                    AddObject("Cube", EntityRole.StaticMesh, MeshShape.Cube, new Vector3(0, 1, 0), Vector3.One);
                if (EngineTheme.DrawButton(new Rectangle(249, 11, 76, 30), "+ Сфера"))
                    AddObject("Sphere", EntityRole.StaticMesh, MeshShape.Sphere, new Vector3(1, 1, 0), Vector3.One);
                if (EngineTheme.DrawButton(new Rectangle(331, 11, 74, 30), "+ Дверь"))
                    AddObject("Door", EntityRole.InteractiveDoor, MeshShape.Cube, new Vector3(-2, 1.5f, 0), new Vector3(0.25f, 3f, 1.5f));
                if (EngineTheme.DrawButton(new Rectangle(411, 11, 96, 30), "+ Персонаж", true))
                    AddObject("Player", EntityRole.PlayerController, MeshShape.Cylinder, new Vector3(0, 1.2f, 5), new Vector3(0.7f, 1.8f, 0.7f));
                if (EngineTheme.DrawButton(new Rectangle(513, 11, 84, 30), "+ Камера"))
                    AddObject("Camera", EntityRole.CameraNode, MeshShape.Cone, new Vector3(0, 2.5f, 6), new Vector3(0.6f, 0.8f, 0.6f));
                if (EngineTheme.DrawButton(new Rectangle(603, 11, 94, 30), terrainBrushActive ? "Горы: ВКЛ" : "Горы: ВЫКЛ", terrainBrushActive))
                    terrainBrushActive = !terrainBrushActive;
            }

            if (EngineTheme.DrawButton(new Rectangle(sw / 2 - 48, 11, 96, 30), isPlayMode ? "■ СТОП" : "▶ ИГРАТЬ", true))
            {
                if (isPlayMode) StopPlayMode(); else StartPlayMode();
            }

            if (EngineTheme.DrawButton(new Rectangle(sw - 465, 11, 115, 30), "500 функций API"))
                ScriptAndApiWindow.ShowApiLibraryModal = true;
            if (EngineTheme.DrawButton(new Rectangle(sw - 344, 11, 108, 30), "Собрать игру"))
                GameExporter.ExportStandaloneBuild(scene);
            if (EngineTheme.DrawButton(new Rectangle(sw - 230, 11, 108, 30), EngineTheme.IsDark ? "Светлая тема" : "Графит"))
                EngineTheme.IsDark = !EngineTheme.IsDark;
            if (EngineTheme.DrawButton(new Rectangle(sw - 116, 11, 104, 30), "Обновления", releaseDetails?.HasUpdate ?? false))
                showUpdateModal = !showUpdateModal;

            Raylib.DrawRectangle(0, sh - 28, sw, 28, EngineTheme.BgHeader);
            EngineTheme.DrawText($"FPS: {TimeAndStats.CurrentFps} | Проект: {ProjectManager.ActiveProject?.Name}.ncproj", 14, sh - 20, 11, EngineTheme.TextMuted);
            EngineTheme.DrawText("© 2026–2027 N-Core production", sw - 220, sh - 20, 11, EngineTheme.TextMuted);

            ScriptAndApiWindow.DrawCreateModal(sw, sh, selectedIndex >= 0 && selectedIndex < scene.Objects.Count ? scene.Objects[selectedIndex] : null);
            ScriptAndApiWindow.DrawApiLibraryModal(sw, sh);
            if (showUpdateModal) DrawUpdatePopup(sw, sh);
        }

        private static void AddObject(string baseName, EntityRole role, MeshShape shape, Vector3 pos, Vector3 scale)
        {
            scene.Objects.Add(new GameObject
            {
                Name = $"{baseName}_{scene.Objects.Count + 1}",
                Role = role,
                Shape = shape,
                Position = pos,
                Scale = scale,
                ColorR = role == EntityRole.PlayerController ? (byte)62 : (byte)200,
                ColorG = role == EntityRole.PlayerController ? (byte)205 : (byte)208,
                ColorB = role == EntityRole.PlayerController ? (byte)132 : (byte)220
            });
            selectedIndex = scene.Objects.Count - 1;
            ConsoleLogger.Log($"Добавлен объект: {scene.Objects[selectedIndex].Name} ({role})");
        }
        private static void DrawGameHud(int sw, int sh)
        {
            int cx = sw / 2, cy = sh / 2;
            Raylib.DrawCircle(cx, cy, 3f, EngineTheme.Amber);
            if (PlayerRuntimeController.LookedAtObject != null)
            {
                string prompt = $"[E] Взаимодействовать: {PlayerRuntimeController.LookedAtObject.Name}";
                int w = EngineTheme.MeasureText(prompt, 13);
                EngineTheme.DrawText(prompt, cx - w / 2, cy + 22, 13, EngineTheme.AmberLight);
            }
        }

        private static void DrawInspector(GameObject obj, int rx)
        {
            EngineTheme.DrawText($"Объект: {obj.Name}", rx + 14, 98, 14, EngineTheme.TextMain);
            EngineTheme.DrawText($"Роль: {obj.Role}", rx + 14, 120, 11, EngineTheme.Amber);
            EngineTheme.DrawText($"X: {obj.Position.X:F1}  Y: {obj.Position.Y:F1}  Z: {obj.Position.Z:F1}", rx + 14, 142, 11, EngineTheme.TextMuted);

            if (EngineTheme.DrawButton(new Rectangle(rx + 14, 166, 92, 26), "Масштаб -")) obj.Scale *= 0.85f;
            if (EngineTheme.DrawButton(new Rectangle(rx + 114, 166, 92, 26), "Масштаб +")) obj.Scale *= 1.15f;
            if (EngineTheme.DrawButton(new Rectangle(rx + 214, 166, 92, 26), obj.UseGravity ? "Грав: ВКЛ" : "Грав: ВЫКЛ", obj.UseGravity))
                obj.UseGravity = !obj.UseGravity;

            EngineTheme.DrawText("ПОКРАСКА (BLENDER PALETTE):", rx + 14, 206, 11, EngineTheme.Amber);
            (string n, byte r, byte g, byte b)[] cols =
            {
                ("Янтарь", 255, 148, 36), ("Графит", 50, 56, 68),
                ("Сталь", 180, 190, 205), ("Красный", 225, 68, 74)
            };
            for (int i = 0; i < cols.Length; i++)
            {
                var r = new Rectangle(rx + 14 + (i % 2) * 148, 226 + (i / 2) * 32, 142, 26);
                if (EngineTheme.DrawButton(r, cols[i].n)) { obj.ColorR = cols[i].r; obj.ColorG = cols[i].g; obj.ColorB = cols[i].b; }
            }

            if (EngineTheme.DrawButton(new Rectangle(rx + 14, 304, 292, 28), "Сохранить сцену (.ncscene)"))
            {
                if (ProjectManager.ActiveProject != null) scene.SaveToFile(ProjectManager.ActiveProject.GetMainScenePath());
            }
            if (EngineTheme.DrawButton(new Rectangle(rx + 14, 340, 292, 28), "Удалить объект", false, EngineTheme.Danger))
            {
                scene.Objects.RemoveAt(selectedIndex);
                selectedIndex = Math.Max(0, selectedIndex - 1);
            }
        }

        private static void DrawLogicPanel(GameObject obj, int rx)
        {
            EngineTheme.DrawText("ЛОГИКА И СКРИПТЫ ОБЪЕКТА:", rx + 14, 98, 11, EngineTheme.Amber);
            string attached = string.IsNullOrEmpty(obj.AttachedScriptFile) ? "Файл не привязан" : obj.AttachedScriptFile;
            EngineTheme.DrawText($"Активный файл: {attached}", rx + 14, 118, 12, EngineTheme.TextMain);

            if (EngineTheme.DrawButton(new Rectangle(rx + 14, 144, 292, 30), "+ Создать скрипт (Выбор языка / Блоки)", true))
            {
                ScriptAndApiWindow.ShowCreateScriptModal = true;
            }

            if (!string.IsNullOrEmpty(obj.AttachedScriptFile) && obj.AttachedScriptFile.EndsWith(".ncnodes"))
            {
                string full = Path.Combine(ProjectManager.ActiveProject!.GetScriptsFolder(), obj.AttachedScriptFile);
                var nodes = NodeGraphSystem.LoadGraph(full);
                var canvasRect = new Rectangle(rx + 14, 186, 292, 210);
                NodeGraphSystem.DrawNodeCanvas(canvasRect, nodes, ref selectedNodeId);
            }
        }

        private static void DrawTerrainWire()
        {
            float half = (SceneGraph.GridSize - 1) * SceneGraph.CellStep * 0.5f;
            Color wire = EngineTheme.IsDark ? new Color(46, 53, 66, 255) : new Color(152, 162, 178, 255);
            for (int z = 0; z < SceneGraph.GridSize - 1; z++)
            {
                for (int x = 0; x < SceneGraph.GridSize - 1; x++)
                {
                    Vector3 p1 = new(x * SceneGraph.CellStep - half, scene.TerrainHeights[x, z], z * SceneGraph.CellStep - half);
                    Vector3 p2 = new((x + 1) * SceneGraph.CellStep - half, scene.TerrainHeights[x + 1, z], z * SceneGraph.CellStep - half);
                    Vector3 p3 = new(x * SceneGraph.CellStep - half, scene.TerrainHeights[x, z + 1], (z + 1) * SceneGraph.CellStep - half);
                    Raylib.DrawLine3D(p1, p2, wire);
                    Raylib.DrawLine3D(p1, p3, wire);
                }
            }
        }

        private static void DrawUpdatePopup(int sw, int sh)
        {
            Raylib.DrawRectangle(0, 0, sw, sh, new Color(0, 0, 0, 170));
            var box = new Rectangle(sw / 2 - 260, sh / 2 - 190, 520, 380);
            float boxRight = box.X + box.Width;
            float boxBottom = box.Y + box.Height;
            Raylib.DrawRectangleRounded(box, 0.06f, 8, EngineTheme.BgPanel);
            Raylib.DrawRectangleRoundedLines(box, 0.06f, 8, 2f, EngineTheme.Amber);

            EngineTheme.DrawText("ОБНОВЛЕНИЯ N-CORE ENGINE (LATEST RELEASE)", (int)box.X + 20, (int)box.Y + 18, 14, EngineTheme.Amber);
            EngineTheme.DrawText(releaseDetails?.Status ?? "Проверка...", (int)box.X + 20, (int)box.Y + 46, 12, EngineTheme.TextMain);

            var logBox = new Rectangle(box.X + 20, box.Y + 76, box.Width - 40, 230);
            Raylib.DrawRectangleRounded(logBox, 0.06f, 6, EngineTheme.BgCard);
            EngineTheme.DrawText(releaseDetails?.Changelog ?? "", (int)logBox.X + 12, (int)logBox.Y + 12, 11, EngineTheme.TextMain);

            if (releaseDetails != null && releaseDetails.HasUpdate && !isUpdatingNow)
            {
                if (EngineTheme.DrawButton(new Rectangle(box.X + 20, boxBottom - 54, 230, 36), "Скачать и установить", true))
                {
                    isUpdatingNow = true;
                    _ = EngineUpdater.InstallUpdateAsync(releaseDetails.DownloadUrl);
                }
            }
            if (EngineTheme.DrawButton(new Rectangle(boxRight - 140, boxBottom - 54, 120, 36), "Закрыть"))
                showUpdateModal = false;
        }
    }
}
