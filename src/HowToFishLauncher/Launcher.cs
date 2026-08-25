using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("How to Fish Mod Launcher")]
[assembly: AssemblyDescription("One-click installer and launcher for How to Fish Settings Mod")]
[assembly: AssemblyCompany("Community Mod")]
[assembly: AssemblyProduct("How to Fish Mod Launcher")]
[assembly: AssemblyVersion("2.2.3.0")]
[assembly: AssemblyFileVersion("2.2.3.0")]

namespace HowToFishModLauncher
{
    internal sealed class LauncherForm : Form
    {
        private readonly TextBox gamePathBox = new TextBox();
        private readonly Label statusLabel = new Label();
        private readonly Button installButton = new Button();
        private readonly Button installLaunchButton = new Button();
        private readonly Button launchButton = new Button();
        private readonly Button browseButton = new Button();
        private readonly Button autoSearchButton = new Button();
        private readonly Button folderButton = new Button();
        private readonly Button logButton = new Button();
        private readonly List<Button> operationButtons = new List<Button>();

        internal LauncherForm()
        {
            Text = "How to Fish Mod 一键启动器 2.2.3";
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(680, 390);
            MinimumSize = new Size(696, 429);
            Font = new Font("Microsoft YaHei UI", 9F);
            BackColor = Color.FromArgb(28, 30, 34);
            ForeColor = Color.WhiteSmoke;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;

            Label title = MakeLabel("How to Fish Settings Mod", 24, 22, 620, 34, 18F, FontStyle.Bold);
            Label subtitle = MakeLabel("一个 EXE 完成安装、备份冲突 Mod 和启动游戏。进入游戏后按 F10 操作。", 26, 62, 620, 25, 9F, FontStyle.Regular);

            Label pathLabel = MakeLabel("游戏目录（包含 How to Fish.exe 的内层目录）", 26, 106, 500, 22, 9F, FontStyle.Regular);
            gamePathBox.SetBounds(26, 132, 442, 28);
            gamePathBox.BackColor = Color.FromArgb(45, 48, 54);
            gamePathBox.ForeColor = Color.WhiteSmoke;
            gamePathBox.BorderStyle = BorderStyle.FixedSingle;

            ConfigureButton(autoSearchButton, "自动搜索", 478, 131, 84, 30, AutoSearchForGame);
            ConfigureButton(browseButton, "手动选择", 572, 131, 82, 30, BrowseForGame);

            Label pathHelp = MakeLabel("找不到时：Steam 库 → 右键游戏 → 管理 → 浏览本地文件，然后选择含 How to Fish.exe 的文件夹。",
                26, 164, 628, 20, 8.2F, FontStyle.Regular);
            pathHelp.ForeColor = Color.Silver;
            ConfigureButton(installLaunchButton, "安装 / 更新并启动", 26, 188, 198, 46, InstallAndLaunch);
            ConfigureButton(installButton, "只安装 / 更新", 238, 188, 132, 46, InstallOnly);
            ConfigureButton(launchButton, "只启动游戏", 384, 188, 126, 46, LaunchOnly);
            ConfigureButton(folderButton, "打开游戏目录", 524, 188, 130, 46, OpenGameFolder);
            ConfigureButton(logButton, "打开日志", 524, 246, 130, 36, OpenLog);

            operationButtons.Add(installLaunchButton);
            operationButtons.Add(installButton);
            operationButtons.Add(launchButton);

            Label note = MakeLabel(
                "安装时会自动备份存档，并把 BepInEx\\plugins\\xmod 移到 DisabledMods；不会删除原文件。\r\n" +
                "本启动器内置 BepInEx 6 Mono 和 HowToFishSettingsMod.dll，朋友拿到这一个 EXE 也能使用。",
                26, 250, 480, 54, 8.7F, FontStyle.Regular);
            note.ForeColor = Color.Gainsboro;

            statusLabel.SetBounds(26, 321, 628, 48);
            statusLabel.Text = "正在查找游戏目录……";
            statusLabel.ForeColor = Color.FromArgb(128, 210, 255);

            Controls.Add(title);
            Controls.Add(subtitle);
            Controls.Add(pathLabel);
            Controls.Add(gamePathBox);
            Controls.Add(autoSearchButton);
            Controls.Add(browseButton);
            Controls.Add(pathHelp);
            Controls.Add(installLaunchButton);
            Controls.Add(installButton);
            Controls.Add(launchButton);
            Controls.Add(folderButton);
            Controls.Add(logButton);
            Controls.Add(note);
            Controls.Add(statusLabel);

            Shown += delegate
            {
                SearchForGame(false);
            };
        }

        private Label MakeLabel(string text, int x, int y, int width, int height, float size, FontStyle style)
        {
            Label label = new Label();
            label.Text = text;
            label.SetBounds(x, y, width, height);
            label.Font = new Font("Microsoft YaHei UI", size, style);
            label.ForeColor = ForeColor;
            return label;
        }

        private void ConfigureButton(Button button, string text, int x, int y, int width, int height, EventHandler handler)
        {
            button.Text = text;
            button.SetBounds(x, y, width, height);
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = Color.FromArgb(90, 53, 180);
            button.ForeColor = Color.White;
            button.FlatAppearance.BorderColor = Color.FromArgb(144, 92, 255);
            button.Click += handler;
        }

        private void BrowseForGame(object sender, EventArgs eventArgs)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "选择包含 How to Fish.exe 的内层游戏目录";
                dialog.SelectedPath = Directory.Exists(gamePathBox.Text) ? gamePathBox.Text : string.Empty;
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                string normalized = NormalizeGameDirectory(dialog.SelectedPath);
                gamePathBox.Text = normalized ?? dialog.SelectedPath;
                SetStatus(normalized == null ? "所选目录中没有找到 How to Fish.exe。" : "游戏目录已选择。", normalized == null);
            }
        }

        private void AutoSearchForGame(object sender, EventArgs eventArgs)
        {
            SearchForGame(true);
        }

        private void SearchForGame(bool showHelpWhenMissing)
        {
            SetStatus("正在扫描 Steam 及全部库目录……", false);
            string detected = DetectGameDirectory();
            if (!string.IsNullOrEmpty(detected))
            {
                gamePathBox.Text = detected;
                SetStatus("已找到游戏：" + detected, false);
                return;
            }

            SetStatus("自动搜索没有找到游戏，请点击“手动选择”。", true);
            if (!showHelpWhenMissing) return;
            MessageBox.Show(this,
                "自动搜索未找到游戏。\r\n\r\n" +
                "请打开 Steam：\r\n" +
                "1. 进入“库”，右键 How to Fish。\r\n" +
                "2. 选择“管理”→“浏览本地文件”。\r\n" +
                "3. 回到本启动器点击“手动选择”。\r\n" +
                "4. 选择直接包含 How to Fish.exe 的文件夹。\r\n\r\n" +
                "如果 Steam 打开的是外层目录，也可以直接选择它；启动器会继续检查里面的 How to Fish 子目录。",
                "怎样找到游戏目录", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void InstallAndLaunch(object sender, EventArgs eventArgs)
        {
            RunOperation(delegate
            {
                string gameDirectory = RequireGameDirectory();
                InstallPayload(gameDirectory);
                LaunchGame(gameDirectory);
                SetStatus("安装完成，正在通过 Steam 启动。进入游戏后按 F10。", false);
            });
        }

        private void InstallOnly(object sender, EventArgs eventArgs)
        {
            RunOperation(delegate
            {
                string gameDirectory = RequireGameDirectory();
                InstallPayload(gameDirectory);
                SetStatus("安装完成。以后可以直接点“只启动游戏”。", false);
            });
        }

        private void LaunchOnly(object sender, EventArgs eventArgs)
        {
            RunOperation(delegate
            {
                string gameDirectory = RequireGameDirectory();
                LaunchGame(gameDirectory);
                SetStatus("正在启动游戏。进入存档后按 F10。", false);
            });
        }

        private void OpenGameFolder(object sender, EventArgs eventArgs)
        {
            try { OpenDirectory(RequireGameDirectory()); }
            catch (Exception exception) { ShowFailure(exception); }
        }

        private void OpenLog(object sender, EventArgs eventArgs)
        {
            try
            {
                string gameDirectory = RequireGameDirectory();
                string log = Path.Combine(gameDirectory, "BepInEx", "LogOutput.log");
                if (!File.Exists(log))
                {
                    string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                    string appData = Directory.GetParent(local).FullName;
                    log = Path.Combine(appData, "LocalLow", "Dazed Games", "How to Fish", "Player.log");
                }
                if (!File.Exists(log)) throw new FileNotFoundException("启动一次游戏后才会生成日志。", log);
                Process.Start(new ProcessStartInfo(log) { UseShellExecute = true });
            }
            catch (Exception exception) { ShowFailure(exception); }
        }

        private void RunOperation(Action operation)
        {
            SetBusy(true);
            try { operation(); }
            catch (Exception exception) { ShowFailure(exception); }
            finally { SetBusy(false); }
        }

        private void InstallPayload(string gameDirectory)
        {
            if (Process.GetProcessesByName("How to Fish").Length > 0)
                throw new InvalidOperationException("请先关闭 How to Fish，再安装或更新 Mod。");

            SetStatus("正在备份存档……", false);
            Application.DoEvents();
            BackupSaves(gameDirectory);

            SetStatus("正在备份冲突的 xmod……", false);
            Application.DoEvents();
            DisableConflictingMod(gameDirectory);

            SetStatus("正在安装 BepInEx 和 Mod……", false);
            Application.DoEvents();
            ExtractEmbeddedPayload(gameDirectory);

            string marker = Path.Combine(gameDirectory, "BepInEx", "plugins", "HowToFishSettingsMod", "installed-by-launcher.txt");
            File.WriteAllText(marker, "How to Fish Settings Mod 2.2.3\r\nInstalled: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"), Encoding.UTF8);
        }

        private static void BackupSaves(string gameDirectory)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Directory.GetParent(local).FullName;
            string saves = Path.Combine(appData, "LocalLow", "Dazed Games", "How to Fish", "Saves");
            if (!Directory.Exists(saves)) return;
            string backup = Path.Combine(gameDirectory, "HowToFishModBackups", "Saves_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            CopyDirectory(saves, backup);
        }

        private static void DisableConflictingMod(string gameDirectory)
        {
            string source = Path.Combine(gameDirectory, "BepInEx", "plugins", "xmod");
            if (!Directory.Exists(source)) return;
            string disabledRoot = Path.Combine(gameDirectory, "DisabledMods");
            Directory.CreateDirectory(disabledRoot);
            string destination = Path.Combine(disabledRoot, "xmod_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
            Directory.Move(source, destination);
        }

        private static void ExtractEmbeddedPayload(string gameDirectory)
        {
            string root = Path.GetFullPath(gameDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            using (Stream payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("HowToFishPayload"))
            {
                if (payload == null) throw new InvalidOperationException("启动器内置安装包缺失。");
                using (ZipArchive archive = new ZipArchive(payload, ZipArchiveMode.Read))
                {
                    foreach (ZipArchiveEntry entry in archive.Entries)
                    {
                        string destination = Path.GetFullPath(Path.Combine(root, entry.FullName.Replace('/', Path.DirectorySeparatorChar)));
                        if (!destination.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                            throw new InvalidDataException("安装包包含无效路径：" + entry.FullName);
                        if (string.IsNullOrEmpty(entry.Name))
                        {
                            Directory.CreateDirectory(destination);
                            continue;
                        }
                        string parent = Path.GetDirectoryName(destination);
                        if (!Directory.Exists(parent)) Directory.CreateDirectory(parent);
                        using (Stream input = entry.Open())
                        using (FileStream output = new FileStream(destination, FileMode.Create, FileAccess.Write, FileShare.None))
                            input.CopyTo(output);
                    }
                }
            }
        }

        private static void LaunchGame(string gameDirectory)
        {
            string appId = FindSteamAppId(gameDirectory);
            if (!string.IsNullOrEmpty(appId))
            {
                Process.Start(new ProcessStartInfo("steam://rungameid/" + appId) { UseShellExecute = true });
                return;
            }
            Process.Start(new ProcessStartInfo(Path.Combine(gameDirectory, "How to Fish.exe"))
            {
                WorkingDirectory = gameDirectory,
                UseShellExecute = true
            });
        }

        private static string FindSteamAppId(string gameDirectory)
        {
            DirectoryInfo current = new DirectoryInfo(gameDirectory);
            while (current != null && !current.Name.Equals("steamapps", StringComparison.OrdinalIgnoreCase)) current = current.Parent;
            if (current == null) return "4001890";
            foreach (string manifest in Directory.GetFiles(current.FullName, "appmanifest_*.acf"))
            {
                string text = File.ReadAllText(manifest);
                if (text.IndexOf("How to Fish", StringComparison.OrdinalIgnoreCase) < 0) continue;
                Match match = Regex.Match(text, "\\\"appid\\\"\\s+\\\"(\\d+)\\\"");
                if (match.Success) return match.Groups[1].Value;
            }
            return "4001890";
        }

        private string RequireGameDirectory()
        {
            string normalized = NormalizeGameDirectory(gamePathBox.Text.Trim());
            if (normalized == null) throw new DirectoryNotFoundException("请选择包含 How to Fish.exe 的游戏内层目录。");
            gamePathBox.Text = normalized;
            return normalized;
        }

        private static string NormalizeGameDirectory(string candidate)
        {
            if (string.IsNullOrWhiteSpace(candidate)) return null;
            try
            {
                candidate = Path.GetFullPath(candidate.Trim().Trim('"'));
                if (File.Exists(Path.Combine(candidate, "How to Fish.exe"))) return candidate;
                string inner = Path.Combine(candidate, "How to Fish");
                if (File.Exists(Path.Combine(inner, "How to Fish.exe"))) return inner;
            }
            catch { }
            return null;
        }

        private static string DetectGameDirectory()
        {
            List<string> candidates = new List<string>();
            candidates.Add(AppDomain.CurrentDomain.BaseDirectory);
            AddSteamCandidates(candidates, ReadSteamPath(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath"));
            AddSteamCandidates(candidates, ReadSteamPath(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath"));
            string programFilesX86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            AddSteamCandidates(candidates, Path.Combine(programFilesX86, "Steam"));

            foreach (string candidate in candidates)
            {
                string normalized = NormalizeGameDirectory(candidate);
                if (normalized != null) return normalized;
            }
            return null;
        }

        private static string ReadSteamPath(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKey))
                    return key == null ? null : key.GetValue(valueName) as string;
            }
            catch { return null; }
        }

        private static void AddSteamCandidates(List<string> candidates, string steamPath)
        {
            if (string.IsNullOrWhiteSpace(steamPath) || !Directory.Exists(steamPath)) return;
            AddLibraryCandidate(candidates, steamPath);
            string libraryFile = Path.Combine(steamPath, "steamapps", "libraryfolders.vdf");
            if (!File.Exists(libraryFile)) return;
            foreach (Match match in Regex.Matches(File.ReadAllText(libraryFile), "\\\"path\\\"\\s+\\\"([^\\\"]+)\\\""))
            {
                string library = match.Groups[1].Value.Replace("\\\\", "\\");
                AddLibraryCandidate(candidates, library);
            }
        }

        private static void AddLibraryCandidate(List<string> candidates, string libraryRoot)
        {
            candidates.Add(Path.Combine(libraryRoot, "steamapps", "common", "How to Fish", "How to Fish"));
            candidates.Add(Path.Combine(libraryRoot, "steamapps", "common", "How to Fish"));
        }

        private static void CopyDirectory(string source, string destination)
        {
            Directory.CreateDirectory(destination);
            foreach (string file in Directory.GetFiles(source))
                File.Copy(file, Path.Combine(destination, Path.GetFileName(file)), true);
            foreach (string directory in Directory.GetDirectories(source))
                CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
        }

        private static void OpenDirectory(string path)
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "\"" + path + "\"") { UseShellExecute = true });
        }

        private void SetBusy(bool busy)
        {
            foreach (Button button in operationButtons) button.Enabled = !busy;
            UseWaitCursor = busy;
            Application.DoEvents();
        }

        private void SetStatus(string text, bool error)
        {
            statusLabel.Text = text;
            statusLabel.ForeColor = error ? Color.FromArgb(255, 130, 130) : Color.FromArgb(128, 210, 255);
            Application.DoEvents();
        }

        private void ShowFailure(Exception exception)
        {
            SetStatus("操作失败：" + exception.Message, true);
            MessageBox.Show(this,
                exception.Message + "\r\n\r\n如果游戏装在受保护目录，请右键启动器并选择“以管理员身份运行”。",
                "操作失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new LauncherForm());
        }
    }
}
