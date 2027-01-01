using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;

namespace NCoreEngine.Update
{
    public static class UpdateConfig
    {
        public const string CurrentVersion = "0.2.0";

        // <<< ССЫЛКА НА ПОСЛЕДНИЙ РЕЛИЗ (GitHub API или твой будущий сайт N-Core production) >>>
        public static string LatestReleaseUrl = "https://github.com/Ars3nBar/N-Core-Engine/releases";

        // Имя файла движка внутри релиза
        public const string AssetFileName = "N-Core-Engine.exe";
    }

    public class ReleaseDetails
    {
        public bool HasUpdate { get; set; }
        public string Version { get; set; } = UpdateConfig.CurrentVersion;
        public string Changelog { get; set; } = "Описание изменений пока отсутствует.";
        public string DownloadUrl { get; set; } = "";
        public string Status { get; set; } = "Проверка обновлений...";
    }

    public static class EngineUpdater
    {
        public static async Task<ReleaseDetails> CheckForUpdatesAsync()
        {
            var res = new ReleaseDetails();
            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NCoreEngine-Updater/2.0");
                http.Timeout = TimeSpan.FromSeconds(7);

                string json = await http.GetStringAsync(UpdateConfig.LatestReleaseUrl);
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                string? tag = null;
                if (root.TryGetProperty("tag_name", out var tEl)) tag = tEl.GetString();
                else if (root.TryGetProperty("version", out var vEl)) tag = vEl.GetString();

                if (string.IsNullOrWhiteSpace(tag))
                {
                    res.Status = "Релизы на сервере пока не найдены.";
                    return res;
                }

                res.Version = tag.TrimStart('v', 'V', ' ');

                if (root.TryGetProperty("body", out var bodyEl) && !string.IsNullOrWhiteSpace(bodyEl.GetString()))
                    res.Changelog = bodyEl.GetString()!;

                if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
                {
                    foreach (var asset in assets.EnumerateArray())
                    {
                        string name = asset.GetProperty("name").GetString() ?? "";
                        if (name.Equals(UpdateConfig.AssetFileName, StringComparison.OrdinalIgnoreCase))
                        {
                            res.DownloadUrl = asset.GetProperty("browser_download_url").GetString() ?? "";
                            break;
                        }
                    }
                }
                else if (root.TryGetProperty("download_url", out var dEl))
                {
                    res.DownloadUrl = dEl.GetString() ?? "";
                }

                res.HasUpdate = !string.Equals(res.Version, UpdateConfig.CurrentVersion, StringComparison.OrdinalIgnoreCase);
                res.Status = res.HasUpdate
                    ? $"Доступно обновление N-Core Engine v{res.Version}!"
                    : $"Установлена актуальная версия v{UpdateConfig.CurrentVersion}.";

                return res;
            }
            catch
            {
                res.Status = "Сервер обновлений недоступен (проверьте интернет или видимость репозитория).";
                return res;
            }
        }

        public static async Task<string> InstallUpdateAsync(string downloadUrl)
        {
            if (string.IsNullOrWhiteSpace(downloadUrl))
                return "Прямая ссылка на N-Core-Engine.exe не найдена в релизе.";

            try
            {
                string currentExe = Environment.ProcessPath ?? Path.Combine(AppContext.BaseDirectory, "N-Core-Engine.exe");
                string tempExe = currentExe + ".new";
                string batPath = Path.Combine(Path.GetTempPath(), "ncore_engine_upd.bat");

                using var http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NCoreEngine-Updater/2.0");
                byte[] bytes = await http.GetByteArrayAsync(downloadUrl);
                await File.WriteAllBytesAsync(tempExe, bytes);

                string bat =
                    "@echo off\r\n" +
                    "timeout /t 2 /nobreak > nul\r\n" +
                    $"move /y \"{tempExe}\" \"{currentExe}\" > nul\r\n" +
                    $"start \"\" \"{currentExe}\"\r\n" +
                    "del \"%~f0\"\r\n";

                await File.WriteAllTextAsync(batPath, bat);
                Process.Start(new ProcessStartInfo { FileName = batPath, CreateNoWindow = true, UseShellExecute = false });
                Environment.Exit(0);
                return "Перезапуск...";
            }
            catch (Exception ex)
            {
                return $"Ошибка при установке обновления: {ex.Message}";
            }
        }
    }
}
