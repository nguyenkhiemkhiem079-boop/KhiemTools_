using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using KhiemToolsApp.Deployment;

namespace KhiemToolsApp
{
    public partial class AppUpdaterWindow : Window
    {
        private const string RepoOwner = "nguyenkhiemkhiem079-boop";
        private const string RepoName = "KhiemTools_";
        private const string RegistryKeyName = "KhiemToolsUpdater";

        // Thư mục cài đặt Revit Addin Bundle chuẩn của Autodesk (%ProgramData%)
        private readonly string _programDataBundlePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            @"Autodesk\ApplicationPlugins\KhimTools.bundle");

        // Thư mục cài đặt Revit Addin Bundle cho User (%AppData%)
        private readonly string _appDataBundlePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Autodesk\ApplicationPlugins\KhimTools.bundle");

        public AppUpdaterWindow()
        {
            InitializeComponent();
            InitializeUpdaterVersion();
            CheckCurrentLocalVersion();
            LoadRegistrySettings();
        }

        private void InitializeUpdaterVersion()
        {
            try
            {
                var ver = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version;
                if (ver != null)
                {
                    TxtUpdaterVersion.Text = $"K-TOOLS Updater v{ver.Major}.{ver.Minor}.{ver.Build}";
                }
            }
            catch { }
        }

        private static void LogInfo(string message)
        {
            try
            {
                string logDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KhimTools");
                Directory.CreateDirectory(logDir);
                string logPath = Path.Combine(logDir, "update_log.txt");
                string logLine = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}{Environment.NewLine}";
                File.AppendAllText(logPath, logLine);
            }
            catch { }
        }

        private string GetEffectiveBundlePath()
        {
            return _programDataBundlePath;
        }

        private void CheckCurrentLocalVersion()
        {
            try
            {
                string bundlePath = GetEffectiveBundlePath();
                if (!Directory.Exists(bundlePath))
                {
                    TxtLocalVersion.Text = "Chưa cài";
                    return;
                }

                // 1. Kiểm tra file update_info.json trong bundle (nếu có)
                string localInfoPath = Path.Combine(bundlePath, "update_info.json");
                if (File.Exists(localInfoPath))
                {
                    string infoJson = File.ReadAllText(localInfoPath);
                    Match mTag = Regex.Match(infoJson, "\"latest_version\"\\s*:\\s*\"([^\"]+)\"");
                    if (mTag.Success && !string.IsNullOrWhiteSpace(mTag.Groups[1].Value))
                    {
                        TxtLocalVersion.Text = mTag.Groups[1].Value;
                        return;
                    }
                }

                // 2. Kiểm tra file installed_version.txt trong bundle
                string versionTxtPath = Path.Combine(bundlePath, "installed_version.txt");
                if (File.Exists(versionTxtPath))
                {
                    string v = File.ReadAllText(versionTxtPath).Trim();
                    if (!string.IsNullOrEmpty(v))
                    {
                        TxtLocalVersion.Text = v;
                        return;
                    }
                }

                // 3. Kiểm tra PackageContents.xml trong bundle
                string packageXmlPath = Path.Combine(bundlePath, "PackageContents.xml");
                if (File.Exists(packageXmlPath))
                {
                    string xml = File.ReadAllText(packageXmlPath);
                    Match m = Regex.Match(xml, "AppVersion\\s*=\\s*\"([^\"]+)\"");
                    if (m.Success)
                    {
                        string ver = m.Groups[1].Value.Trim();
                        if (ver != "1.0.0" && ver != "1.0.0.0")
                        {
                            TxtLocalVersion.Text = ver.StartsWith("v") ? ver : "v" + ver;
                            return;
                        }
                    }
                }

                // 4. Kiểm tra DLL FileVersion & AssemblyVersion
                string[] possibleDlls = new string[]
                {
                    Path.Combine(bundlePath, "Contents", "Legacy", "KhimTools.dll"),
                    Path.Combine(bundlePath, "Contents", "Modern", "KhimTools.dll"),
                    Path.Combine(bundlePath, "Legacy", "KhimTools.dll"),
                    Path.Combine(bundlePath, "Modern", "KhimTools.dll")
                };

                foreach (var dll in possibleDlls)
                {
                    if (File.Exists(dll))
                    {
                        try
                        {
                            var fvi = FileVersionInfo.GetVersionInfo(dll);
                            if (!string.IsNullOrEmpty(fvi.FileVersion) && fvi.FileVersion != "1.0.0.0" && fvi.FileVersion != "0.0.0.0")
                            {
                                TxtLocalVersion.Text = "v" + fvi.FileVersion;
                                return;
                            }

                            // Fallback: Read assembly version via reflection if FileVersion is stripped/invalid
                            var asm = System.Reflection.Assembly.LoadFrom(dll);
                            var asmVer = asm.GetName().Version;
                            if (asmVer != null && asmVer.ToString() != "0.0.0.0" && asmVer.ToString() != "1.0.0.0")
                            {
                                TxtLocalVersion.Text = "v" + asmVer.ToString(3);
                                return;
                            }
                        }
                        catch { }
                    }
                }

                TxtLocalVersion.Text = "Đã cài";
            }
            catch
            {
                TxtLocalVersion.Text = Directory.Exists(GetEffectiveBundlePath()) ? "Đã cài" : "Chưa cài";
            }
        }

        private void LoadRegistrySettings()
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
                if (key != null)
                {
                    ChkAutoStart.IsChecked = (key.GetValue(RegistryKeyName) != null);
                }
            }
            catch { }
        }

        private bool EnsureRevitClosed()
        {
            var revitProcesses = Process.GetProcessesByName("Revit");
            if (revitProcesses.Length == 0) return true;

            var msgResult = MessageBox.Show(
                $"Phát hiện Autodesk Revit đang mở ({revitProcesses.Length} tiến trình).\n\n" +
                "Để cập nhật DLL mới trực tiếp vào Revit, bạn cần đóng Revit trước.\n\n" +
                "• Bấm 'Yes' để tự động đóng Revit (hãy chắc chắn bạn đã lưu bản vẽ).\n" +
                "• Bấm 'No' để tự đóng Revit bằng tay rồi thử lại.",
                "Đóng Revit trước khi cập nhật",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);

            if (msgResult == MessageBoxResult.Yes)
            {
                foreach (var p in revitProcesses)
                {
                    try
                    {
                        p.CloseMainWindow();
                        if (!p.WaitForExit(3000))
                        {
                            p.Kill();
                        }
                    }
                    catch { }
                }

                // Chờ thêm 1 giây để OS nhả file lock
                System.Threading.Thread.Sleep(1000);
                return true;
            }

            return false;
        }

        private async void BtnCheckUpdate_Click(object sender, RoutedEventArgs e)
        {
            BtnCheckUpdate.IsEnabled = false;
            TxtGithubVersion.Text = "Đang kiểm tra...";
            LogInfo("=== Bắt đầu kiểm tra cập nhật ===");

            try
            {
                var service = new KhimTools.Tools.Updater.Services.UpdateService();
                var release = await service.VerifyReleaseAsync(await service.CheckForUpdatesAsync());
                TxtGithubVersion.Text = release.Tag;
                if (MessageBox.Show("Tìm thấy " + release.Tag + ". Tải và kiểm tra chữ ký MSI trước khi cài đặt?",
                    "K-TOOLS", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes) return;
                if (!EnsureRevitClosed()) return;
                SafeDeploymentEngine.RequireSignedUpdater();
                TxtGithubVersion.Text = "Đang xác minh MSI...";
                await PerformInstallOrUpdateAsync(release);
                CheckCurrentLocalVersion();
                TxtGithubVersion.Text = release.Tag;
                MessageBox.Show("Windows Installer đã hoàn tất. Hãy kiểm tra K-TOOLS trong Revit.",
                    "K-TOOLS", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogInfo("Update refused or failed: " + ex.Message);
                TxtGithubVersion.Text = "Chưa cập nhật";
                MessageBox.Show("Không thể cập nhật K-TOOLS. " + ex.Message, "K-TOOLS",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            finally { BtnCheckUpdate.IsEnabled = true; }
        }

        private async Task PerformInstallOrUpdateAsync(KhimTools.Tools.Updater.Services.UpdateService.Release release)
        {
            var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "KTools-" + Guid.NewGuid().ToString("N")));
            var file = Path.Combine(temp.FullName, "K-TOOLS.msi");
            try
            {
                using (var client = new HttpClient { Timeout = TimeSpan.FromMinutes(3) })
                {
                    client.DefaultRequestHeaders.UserAgent.ParseAdd("KhimToolsUpdater/2");
                    using (var response = await client.GetAsync(release.MsiUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        response.EnsureSuccessStatusCode();
                        if (response.RequestMessage.RequestUri.Scheme != Uri.UriSchemeHttps)
                            throw new InvalidOperationException("MSI download requires TLS.");
                        using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                            await response.Content.CopyToAsync(stream);
                    }
                }
                if (!EnsureRevitClosed()) throw new InvalidOperationException("Revit đang mở.");
                new SafeDeploymentEngine().DeployMsi(file, release.Digest, LogInfo, release.Tag);
            }
            finally
            {
                try { File.Delete(file); temp.Delete(false); }
                catch (Exception ex) { LogInfo("MSI cleanup: " + ex.Message); }
            }
        }

        private void BtnFeedback_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = $"https://github.com/{RepoOwner}/{RepoName}/issues",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private void BtnUninstall_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc chắn muốn gỡ cài đặt K-TOOLS khỏi máy tính không?", 
                "Xác nhận gỡ bỏ", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes)
            {
                try
                {
                    if (!EnsureRevitClosed()) return;

                    // If installation is managed by MSI, perform authoritative Windows Installer uninstall
                    if (InstallationClassifier.IsMsiManaged())
                    {
                        LogInfo("Uninstall: Detected MSI-managed installation. Invoking msiexec /x...");
                        var psi = new ProcessStartInfo
                        {
                            FileName = "msiexec.exe",
                            Arguments = "/x {B73A7490-6831-4F58-9D26-C18244B27DF1} /passive /norestart",
                            UseShellExecute = true
                        };
                        using (var p = Process.Start(psi))
                        {
                            p.WaitForExit();
                        }
                        LogInfo("Uninstall: Windows Installer process completed.");
                        TxtLocalVersion.Text = "Chưa cài";
                        MessageBox.Show("Đã gỡ cài đặt K-TOOLS an toàn qua Windows Installer!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                        return;
                    }

                    if (Directory.Exists(_programDataBundlePath))
                    {
                        Directory.Delete(_programDataBundlePath, true);
                    }
                    if (Directory.Exists(_appDataBundlePath))
                    {
                        var classification = InstallationClassifier.ClassifyBundle(_appDataBundlePath, _programDataBundlePath);
                        if (classification == InstallationClassification.UserManaged)
                        {
                            LogInfo($"Uninstall: Preserved user-managed bundle at '{_appDataBundlePath}'.");
                        }
                        else
                        {
                            Directory.Delete(_appDataBundlePath, true);
                        }
                    }

                    // Dọn dẹp có phân loại và sao lưu trước cho các tệp legacy
                    string uninstallBackup = Path.Combine(Path.GetTempPath(), "KhimTools_Uninstall_Backup_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                    InstallationClassifier.PreserveAndCleanLegacyArtifacts(uninstallBackup, LogInfo);

                    TxtLocalVersion.Text = "Chưa cài";
                    MessageBox.Show("Đã gỡ cài đặt thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Lỗi gỡ cài đặt (hãy đảm bảo đã đóng Revit trước khi gỡ): " + ex.Message);
                }
            }
        }

        private void ChkAutoStart_Changed(object sender, RoutedEventArgs e)
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true);
                if (key == null) return;

                if (ChkAutoStart.IsChecked == true)
                {
                    key.SetValue(RegistryKeyName, Process.GetCurrentProcess().MainModule.FileName);
                }
                else
                {
                    key.DeleteValue(RegistryKeyName, false);
                }
            }
            catch { }
        }
    }
}
