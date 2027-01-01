using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace NCoreEngineInstaller
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();
            Application.Run(new SetupForm());
        }
    }

    public class SetupForm : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();
        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, int wParam, int lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HT_CAPTION = 0x2;

        private int step = 0;
        private bool licenseAccepted = true;
        private bool createDesktopShortcut = true;
        private bool launchAfterFinish = true;

        private float targetInstallPct = 0f;
        private float smoothInstallPct = 0f;
        private string installStatus = "Подготовка к установке N-Core Engine...";
        private string installedExePath = "";

        private readonly System.Windows.Forms.Timer timer;
        private readonly TextBox txtPath;

        private Rectangle rectHeader, rectClose, rectBack, rectNext, rectBrowse, rectCheckLic, rectCheckDesk, rectCheckLaunch;

        private static readonly Color BgDark = Color.FromArgb(14, 16, 21);
        private static readonly Color Surface = Color.FromArgb(22, 26, 34);
        private static readonly Color BorderCol = Color.FromArgb(46, 53, 66);
        private static readonly Color Amber = Color.FromArgb(255, 148, 36);
        private static readonly Color AmberLight = Color.FromArgb(255, 192, 92);
        private static readonly Color TextMain = Color.FromArgb(242, 245, 250);
        private static readonly Color TextMuted = Color.FromArgb(145, 155, 172);

        private const string LatestReleaseApi = "https://github.com/Ars3nBar/N-Core-Engine/releases";

        public SetupForm()
        {
            Text = "Установка N-Core Engine — N-Core production";
            Size = new Size(720, 470);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.None;
            DoubleBuffered = true;
            BackColor = BgDark;
            ForeColor = TextMain;

            try
            {
                string selfExe = Environment.ProcessPath ?? "";
                if (File.Exists(selfExe)) Icon = Icon.ExtractAssociatedIcon(selfExe);
            }
            catch { }

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "N-Core production", "N-Core Engine");

            txtPath = new TextBox
            {
                Location = new Point(44, 212),
                Width = 490,
                Height = 26,
                BackColor = Color.FromArgb(16, 19, 25),
                ForeColor = TextMain,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10f),
                Text = defaultDir,
                Visible = false
            };
            Controls.Add(txtPath);

            rectHeader = new Rectangle(0, 0, Width, 54);
            rectClose = new Rectangle(Width - 42, 12, 30, 30);
            rectBack = new Rectangle(Width - 286, Height - 58, 118, 36);
            rectNext = new Rectangle(Width - 156, Height - 58, 128, 36);
            rectBrowse = new Rectangle(Width - 166, 205, 134, 34);
            rectCheckLic = new Rectangle(36, 336, 480, 26);
            rectCheckDesk = new Rectangle(36, 268, 440, 26);
            rectCheckLaunch = new Rectangle(36, 240, 440, 26);

            timer = new System.Windows.Forms.Timer { Interval = 16 };
            timer.Tick += (s, e) =>
            {
                smoothInstallPct += (targetInstallPct - smoothInstallPct) * 0.14f;
                Invalidate();
            };
            timer.Start();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (var bg = new LinearGradientBrush(ClientRectangle, BgDark, Color.FromArgb(20, 24, 32), 45f))
                g.FillRectangle(bg, ClientRectangle);
            using (var border = new Pen(Color.FromArgb(110, Amber), 1.5f))
                g.DrawRectangle(border, 0, 0, Width - 1, Height - 1);

            using (var hb = new SolidBrush(Color.FromArgb(18, 21, 28)))
                g.FillRectangle(hb, rectHeader);
            using (var lp = new Pen(BorderCol, 1f))
                g.DrawLine(lp, 0, rectHeader.Bottom, Width, rectHeader.Bottom);

            DrawBox(g, new Rectangle(18, 12, 30, 30), 7, Surface, Amber, 1.5f);
            using (var nf = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (var ab = new SolidBrush(Amber))
                g.DrawString("N", nf, ab, 26, 17);

            using (var tf = new Font("Segoe UI", 10.5f, FontStyle.Bold))
            using (var sf = new Font("Segoe UI", 8.5f))
            using (var tb = new SolidBrush(TextMain))
            using (var mb = new SolidBrush(TextMuted))
            {
                g.DrawString("УСТАНОВКА N-CORE ENGINE", tf, tb, 58, 10);
                g.DrawString("N-Core production  •  Официальный мастер установки", sf, mb, 58, 29);
            }

            DrawBox(g, rectClose, 6, Surface, BorderCol, 1f);
            using (var cf = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (var mb = new SolidBrush(TextMuted))
                g.DrawString("✕", cf, mb, rectClose.X + 9, rectClose.Y + 6);

            string[] stepNames = { "1. Лицензия", "2. Папка", "3. Установка", "4. Готово" };
            for (int i = 0; i < 4; i++)
            {
                int sx = 36 + i * 165;
                Color col = i <= step ? Amber : TextMuted;
                using var f = new Font("Segoe UI", 8.5f, i == step ? FontStyle.Bold : FontStyle.Regular);
                using var b = new SolidBrush(col);
                g.DrawString(stepNames[i], f, b, sx, 70);
                using var p = new Pen(i <= step ? Amber : BorderCol, 2.5f);
                g.DrawLine(p, sx, 90, sx + 148, 90);
            }

            DrawStepContent(g);

            using (var lp = new Pen(BorderCol, 1f))
                g.DrawLine(lp, 0, Height - 72, Width, Height - 72);

            if (step == 1)
                DrawBtn(g, rectBack, "← Назад", Surface, TextMain, BorderCol);

            if (step == 0)
                DrawBtn(g, rectNext, "Далее →", licenseAccepted ? Amber : Surface, licenseAccepted ? Color.Black : TextMuted, licenseAccepted ? Amber : BorderCol);
            else if (step == 1)
                DrawBtn(g, rectNext, "Установить", Amber, Color.Black, Amber);
            else if (step == 3)
                DrawBtn(g, rectNext, "Завершить", Amber, Color.Black, Amber);
        }

        private void DrawStepContent(Graphics g)
        {
            using var hFont = new Font("Segoe UI", 14f, FontStyle.Bold);
            using var bFont = new Font("Segoe UI", 9.5f);
            using var tb = new SolidBrush(TextMain);
            using var mb = new SolidBrush(TextMuted);
            using var ab = new SolidBrush(Amber);

            if (step == 0)
            {
                g.DrawString("Добро пожаловать в мастер установки N-Core Engine", hFont, tb, 36, 112);
                g.DrawString("Модульный 3D-движок с Project Hub, 3D-стрелками Gizmo, блоками, Python, C# и C++.", bFont, mb, 36, 144);

                var licBox = new Rectangle(36, 178, Width - 72, 146);
                DrawBox(g, licBox, 8, Surface, BorderCol, 1f);
                string licText =
                    "ЛИЦЕНЗИОННОЕ СОГЛАШЕНИЕ N-CORE PRODUCTION:\n" +
                    "1. Программное обеспечение N-Core Engine разработано студией N-Core production (Ars3nBar).\n" +
                    "2. Движок поддерживает автоматическую загрузку свежих релизов с логом изменений.\n" +
                    "3. Копирование, декомпиляция и распространение под сторонними брендами запрещены.\n" +
                    "© 2026–2027 N-Core production. Все права защищены.";
                g.DrawString(licText, bFont, mb, new RectangleF(licBox.X + 14, licBox.Y + 12, licBox.Width - 28, licBox.Height - 20));

                DrawCheckbox(g, rectCheckLic, licenseAccepted, "Я принимаю условия лицензионного соглашения N-Core production");
            }
            else if (step == 1)
            {
                g.DrawString("Выберите папку для установки N-Core Engine", hFont, tb, 36, 112);
                g.DrawString("Установщик распакует ядро движка и проверит наличие более свежего релиза:", bFont, mb, 36, 144);

                DrawBox(g, new Rectangle(36, 205, 508, 34), 7, Color.FromArgb(16, 19, 25), BorderCol, 1.2f);
                DrawBtn(g, rectBrowse, "Обзор...", Surface, Amber, Amber);
                DrawCheckbox(g, rectCheckDesk, createDesktopShortcut, "Создать ярлык N-Core Engine на Рабочем столе");
            }
            else if (step == 2)
            {
                g.DrawString("Установка N-Core Engine...", hFont, tb, 36, 118);
                g.DrawString(installStatus, bFont, ab, 36, 152);

                var pTrack = new Rectangle(36, 200, Width - 72, 16);
                DrawBox(g, pTrack, 8, Surface, BorderCol, 1f);
                if (smoothInstallPct > 0.5f)
                {
                    int fw = Math.Max(14, (int)((pTrack.Width - 2) * (smoothInstallPct / 100f)));
                    var fill = new Rectangle(pTrack.X + 1, pTrack.Y + 1, fw, pTrack.Height - 2);
                    using var grad = new LinearGradientBrush(fill, Amber, AmberLight, 0f);
                    g.FillRectangle(grad, fill);
                }

                g.DrawString($"Прогресс: {(int)Math.Round(smoothInstallPct)}%", bFont, mb, 36, 228);
            }
            else if (step == 3)
            {
                g.DrawString("Установка успешно завершена!", hFont, ab, 36, 118);
                g.DrawString("Движок N-Core Engine готов к созданию проектов (.ncproj) и 3D-игр.", bFont, tb, 36, 154);
                g.DrawString($"Путь установки: {txtPath.Text}", bFont, mb, 36, 184);

                DrawCheckbox(g, rectCheckLaunch, launchAfterFinish, "Запустить N-Core Engine сразу после закрытия установщика");
            }
        }

        private void DrawCheckbox(Graphics g, Rectangle r, bool checkedState, string label)
        {
            var box = new Rectangle(r.X, r.Y + 3, 18, 18);
            DrawBox(g, box, 4, checkedState ? Amber : Surface, checkedState ? Amber : BorderCol, 1.5f);
            if (checkedState)
            {
                using var f = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                using var b = new SolidBrush(Color.Black);
                g.DrawString("✓", f, b, box.X + 2, box.Y);
            }
            using var lf = new Font("Segoe UI", 9.5f);
            using var tb = new SolidBrush(TextMain);
            g.DrawString(label, lf, tb, r.X + 26, r.Y + 2);
        }

        private static void DrawBtn(Graphics g, Rectangle r, string text, Color fill, Color fg, Color border)
        {
            DrawBox(g, r, 8, fill, border, 1.5f);
            using var f = new Font("Segoe UI", 9.5f, FontStyle.Bold);
            using var b = new SolidBrush(fg);
            var sz = g.MeasureString(text, f);
            g.DrawString(text, f, b, r.X + (r.Width - sz.Width) / 2f, r.Y + (r.Height - sz.Height) / 2f);
        }

        private static void DrawBox(Graphics g, Rectangle r, int rad, Color fill, Color border, float bw)
        {
            using var path = new GraphicsPath();
            int d = rad * 2;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            using var br = new SolidBrush(fill);
            g.FillPath(br, path);
            using var pn = new Pen(border, bw);
            g.DrawPath(pn, path);
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;

            if (rectClose.Contains(e.Location) && step != 2) { Close(); return; }
            if (rectHeader.Contains(e.Location))
            {
                ReleaseCapture();
                SendMessage(Handle, WM_NCLBUTTONDOWN, HT_CAPTION, 0);
                return;
            }

            if (step == 0)
            {
                if (rectCheckLic.Contains(e.Location)) licenseAccepted = !licenseAccepted;
                else if (rectNext.Contains(e.Location) && licenseAccepted)
                {
                    step = 1;
                    txtPath.Visible = true;
                }
            }
            else if (step == 1)
            {
                if (rectBack.Contains(e.Location)) { step = 0; txtPath.Visible = false; }
                else if (rectCheckDesk.Contains(e.Location)) createDesktopShortcut = !createDesktopShortcut;
                else if (rectBrowse.Contains(e.Location))
                {
                    using var dlg = new FolderBrowserDialog();
                    if (dlg.ShowDialog() == DialogResult.OK)
                        txtPath.Text = Path.Combine(dlg.SelectedPath, "N-Core Engine");
                }
                else if (rectNext.Contains(e.Location))
                {
                    step = 2;
                    txtPath.Visible = false;
                    _ = RunInstallationAsync();
                }
            }
            else if (step == 3)
            {
                if (rectCheckLaunch.Contains(e.Location)) launchAfterFinish = !launchAfterFinish;
                else if (rectNext.Contains(e.Location))
                {
                    if (launchAfterFinish && File.Exists(installedExePath))
                    {
                        Process.Start(new ProcessStartInfo { FileName = installedExePath, UseShellExecute = true });
                    }
                    Close();
                }
            }
        }

        private async Task RunInstallationAsync()
        {
            string targetDir = txtPath.Text.Trim();
            Directory.CreateDirectory(targetDir);
            installedExePath = Path.Combine(targetDir, "N-Core-Engine.exe");

            targetInstallPct = 35f;
            installStatus = "Распаковка ядра N-Core Engine (N-Core production)...";
            await Task.Delay(300);

            using (var resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("N-Core-Engine.exe"))
            {
                if (resStream != null)
                {
                    using var fs = new FileStream(installedExePath, FileMode.Create, FileAccess.Write);
                    await resStream.CopyToAsync(fs);
                }
            }

            targetInstallPct = 70f;
            installStatus = "Проверка наличия более свежего релиза...";
            await Task.Delay(250);

            try
            {
                using var http = new HttpClient();
                http.DefaultRequestHeaders.UserAgent.ParseAdd("NCoreEngine-Installer/2.0");
                http.Timeout = TimeSpan.FromSeconds(5);
                string json = await http.GetStringAsync(LatestReleaseApi);
                using var doc = JsonDocument.Parse(json);

                if (doc.RootElement.TryGetProperty("assets", out var assets))
                {
                    foreach (var a in assets.EnumerateArray())
                    {
                        if ((a.GetProperty("name").GetString() ?? "").Equals("N-Core-Engine.exe", StringComparison.OrdinalIgnoreCase))
                        {
                            string url = a.GetProperty("browser_download_url").GetString() ?? "";
                            if (!string.IsNullOrEmpty(url))
                            {
                                byte[] bytes = await http.GetByteArrayAsync(url);
                                await File.WriteAllBytesAsync(installedExePath, bytes);
                            }
                            break;
                        }
                    }
                }
            }
            catch { }

            targetInstallPct = 92f;
            installStatus = "Создание ярлыка и завершение настройки...";
            await Task.Delay(250);

            if (createDesktopShortcut && File.Exists(installedExePath))
            {
                CreateShortcut(installedExePath);
            }

            targetInstallPct = 100f;
            installStatus = "Установка завершена!";
            await Task.Delay(300);
            step = 3;
        }

        private static void CreateShortcut(string exePath)
        {
            try
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string urlShortcut = Path.Combine(desktop, "N-Core Engine.url");
                File.WriteAllText(urlShortcut, $"[InternetShortcut]\r\nURL=file:///{exePath.Replace('\\', '/')}\r\nIconIndex=0\r\nIconFile={exePath}\r\n");
            }
            catch { }
        }
    }
}
