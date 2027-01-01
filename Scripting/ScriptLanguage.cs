using System.IO;
using NCoreEngine.Projects;

namespace NCoreEngine.Scripting
{
    public enum ScriptLanguage
    {
        VisualBlocks, // Визуальные блоки со стрелочками-проводами (.ncnodes)
        Python,       // Python скрипт (.py)
        CSharp,       // C# скрипт (.cs)
        CppNScript    // C++ / NScript (.cpp)
    }

    public static class ScriptFileFactory
    {
        public static string GetExtension(ScriptLanguage lang) => lang switch
        {
            ScriptLanguage.VisualBlocks => ".ncnodes",
            ScriptLanguage.Python => ".py",
            ScriptLanguage.CSharp => ".cs",
            ScriptLanguage.CppNScript => ".cpp",
            _ => ".ncnodes"
        };

        public static string GetDisplayName(ScriptLanguage lang) => lang switch
        {
            ScriptLanguage.VisualBlocks => "Визуальные блоки (Node Graph)",
            ScriptLanguage.Python => "Python (.py)",
            ScriptLanguage.CSharp => "C# (.cs)",
            ScriptLanguage.CppNScript => "C++ / NScript (.cpp)",
            _ => "Визуальные блоки"
        };

        public static string CreateScriptFile(string baseName, ScriptLanguage lang)
        {
            string dir = ProjectManager.ActiveProject?.GetScriptsFolder()
                         ?? Path.Combine(System.AppContext.BaseDirectory, "Scripts");
            Directory.CreateDirectory(dir);

            string safe = string.IsNullOrWhiteSpace(baseName) ? "NewLogic" : baseName.Trim();
            foreach (char c in Path.GetInvalidFileNameChars()) safe = safe.Replace(c, '_');

            string fileName = safe + GetExtension(lang);
            string fullPath = Path.Combine(dir, fileName);

            string template = lang switch
            {
                ScriptLanguage.Python =>
                    "# N-Core Engine Python Script\n" +
                    "import ncore\n\n" +
                    "def on_start(self):\n" +
                    "    ncore.log('Python скрипт запущен!')\n\n" +
                    "def on_update(self, dt):\n" +
                    "    ncore.rotate(self, 0, 45 * dt, 0)\n\n" +
                    "def on_interact(self):\n" +
                    "    ncore.toggle_door(self)\n",

                ScriptLanguage.CSharp =>
                    "// N-Core Engine C# Behaviour\n" +
                    "using NCoreEngine.API;\n\n" +
                    "public class CustomBehaviour : NCoreScript {\n" +
                    "    public override void OnStart() {\n" +
                    "        Log(\"C# скрипт инициализирован\");\n" +
                    "    }\n" +
                    "    public override void OnUpdate(float dt) {\n" +
                    "        Rotate(0f, 45f * dt, 0f);\n" +
                    "    }\n" +
                    "    public override void OnInteractE() {\n" +
                    "        ToggleDoor();\n" +
                    "    }\n" +
                    "}\n",

                ScriptLanguage.CppNScript =>
                    "// N-Core Engine C++ / NScript\n" +
                    "#include <ncore_api.hpp>\n\n" +
                    "void OnStart(Entity* self) {\n" +
                    "    NCore::Log(\"C++ модуль загружен\");\n" +
                    "}\n\n" +
                    "void OnUpdate(Entity* self, float dt) {\n" +
                    "    NCore::Rotate(self, 0.0f, 45.0f * dt, 0.0f);\n" +
                    "}\n",

                _ =>
                    "[\n" +
                    "  { \"id\": 1, \"kind\": \"Event\", \"title\": \"При нажатии E\", \"command\": \"OnInteractE\", \"x\": 30, \"y\": 40, \"nextId\": 2 },\n" +
                    "  { \"id\": 2, \"kind\": \"Action\", \"title\": \"Открыть/Закрыть дверь\", \"command\": \"ToggleDoor\", \"x\": 260, \"y\": 40, \"nextId\": -1 }\n" +
                    "]"
            };

            File.WriteAllText(fullPath, template);
            return fileName;
        }
    }
}
