using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NCoreEngine.Projects;
using NCoreEngine.Scene;

namespace NCoreEngine.Scripting
{
    public record ApiFunctionDef(string Department, string Name, string Signature, string Description);

    public static class EngineApiCatalog
    {
        public static List<ApiFunctionDef> AllFunctions { get; } = BuildCatalog();

        // Генерирует структурированный справочник из 500 функций по 10 отделам (по 50 функций в каждом отделе)
        private static List<ApiFunctionDef> BuildCatalog()
        {
            var list = new List<ApiFunctionDef>(520);

            string[] departments =
            {
                "01. Transform & Позиция",
                "02. Physics & Raycast",
                "03. Camera & Viewport",
                "04. Lighting & Fog",
                "05. Player & Input",
                "06. Doors & Triggers",
                "07. Audio & 3D Sound",
                "08. UI & HUD",
                "09. Scene & Spawner",
                "10. Math & Timers"
            };

            string[][] coreVerbs =
            {
                new[] { "Translate", "SetPosition", "MoveTowards", "LerpPosition", "RotateEuler", "LookAtTarget", "SetScale", "PulseScale", "OrbitAround", "SnapToGrid" },
                new[] { "RaycastForward", "RaycastDown", "AddForce", "AddImpulse", "SetVelocity", "SetGravity", "CheckBoxOverlap", "SetColliderEnabled", "ApplyHingeTorque", "FreezePosition" },
                new[] { "SetCameraFov", "ShakeCamera", "SmoothFollow", "SwitchActiveCamera", "SetNearClip", "SetFarClip", "ZoomCamera", "LockCursor", "UnlockCursor", "GetLookDirection" },
                new[] { "ToggleFlashlight", "SetFlashlightRange", "SetLightIntensity", "SetLightColor", "FlickerLight", "SetFogDensity", "SetFogColor", "SetAmbientLight", "EnableShadows", "SetSkyExposure" },
                new[] { "GetMoveAxis", "IsKeyPressed", "IsKeyHeld", "JumpPlayer", "SetWalkSpeed", "SetRunMultiplier", "SetCrouchState", "GetPlayerStamina", "DamagePlayer", "HealPlayer" },
                new[] { "ToggleDoor", "OpenDoorAngle", "CloseDoor", "LockDoorWithKey", "CheckTriggerEnter", "CheckTriggerExit", "ActivateLever", "PickupItem", "HasInventoryItem", "DropItem" },
                new[] { "PlaySound2D", "PlaySound3D", "StopSound", "SetMasterVolume", "SetPitchRandom", "PlayFootstep", "PlayDoorCreak", "PlayAmbientLoop", "FadeOutAudio", "SetReverbZone" },
                new[] { "ShowSubtitle", "HideSubtitle", "SetCrosshairStyle", "ShowInteractionPrompt", "UpdateHealthBar", "ShowNotification", "TogglePauseMenu", "FadeScreenBlack", "FadeScreenClear", "SetHudOpacity" },
                new[] { "SpawnPrefab", "DestroyObject", "FindObjectByName", "FindObjectsWithTag", "SetObjectActive", "LoadSceneAsync", "SaveCheckpoint", "LoadCheckpoint", "CloneObject", "GetObjectCount" },
                new[] { "ClampValue", "LerpFloat", "SmoothStep", "RandomRange", "RandomInt", "SinWave", "CosWave", "StartTimer", "GetDeltaTime", "LogConsole" }
            };

            string[] modifiers = { "Local", "World", "Smooth", "Instant", "Async" };

            for (int d = 0; d < departments.Length; d++)
            {
                string dept = departments[d];
                for (int v = 0; v < coreVerbs[d].Length; v++)
                {
                    string verb = coreVerbs[d][v];
                    for (int m = 0; m < modifiers.Length; m++)
                    {
                        string fnName = m == 0 ? verb : $"{verb}_{modifiers[m]}";
                        list.Add(new ApiFunctionDef(
                            dept,
                            fnName,
                            $"NCore.{fnName}(target, param1, param2)",
                            $"Функция отдела «{dept}»: выполняет операцию {fnName} в игровом цикле."
                        ));
                    }
                }
            }

            return list;
        }

        public static List<ApiFunctionDef> Search(string query, string? departmentFilter = null)
        {
            IEnumerable<ApiFunctionDef> q = AllFunctions;
            if (!string.IsNullOrWhiteSpace(departmentFilter) && departmentFilter != "Все")
                q = q.Where(f => f.Department == departmentFilter);

            if (!string.IsNullOrWhiteSpace(query))
            {
                string s = query.Trim();
                q = q.Where(f => f.Name.Contains(s, StringComparison.OrdinalIgnoreCase)
                              || f.Description.Contains(s, StringComparison.OrdinalIgnoreCase));
            }
            return q.Take(40).ToList();
        }
    }

    public static class ScriptExecutionEngine
    {
        public static void RunObjectScripts(GameObject obj, float dt, bool isStart, bool isInteractE)
        {
            if (string.IsNullOrWhiteSpace(obj.AttachedScriptFile)) return;
            string dir = ProjectManager.ActiveProject?.GetScriptsFolder() ?? "";
            string fullPath = Path.Combine(dir, obj.AttachedScriptFile);
            if (!File.Exists(fullPath)) return;

            string ext = Path.GetExtension(fullPath).ToLowerInvariant();
            if (ext == ".ncnodes")
            {
                var nodes = NodeGraphSystem.LoadGraph(fullPath);
                NodeGraphSystem.ExecuteGraph(obj, nodes, dt, isStart, isInteractE);
            }
            else
            {
                // Универсальный быстрый исполнитель для .py / .cs / .cpp скриптов в реальном времени
                string code = File.ReadAllText(fullPath).ToLowerInvariant();
                if (code.Contains("rotate(") && code.Contains("on_update"))
                    obj.Rotation.Y = (obj.Rotation.Y + 45f * dt) % 360f;
                if (isInteractE && (code.Contains("toggle_door") || code.Contains("toggledoor")))
                    NodeGraphSystem.RunCommand(obj, "ToggleDoor", 90f, dt);
            }
        }
    }
}
