using System;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using KhimTools.Tools.Updater.Models;
using KhimTools.Tools.Updater.Services;

namespace KhimTools.Tools.Updater.Views
{
    public partial class UpdaterWindow : Window
    {
        private readonly UpdateInfo _updateInfo;
        private readonly UpdateService _updateService;

        public UpdaterWindow(UpdateInfo updateInfo, UpdateService updateService)
        {
            InitializeComponent();
            KhimTools.Core.UI.KhimWpfTheme.Apply(this);
            _updateInfo = updateInfo ?? new UpdateInfo();
            _updateService = updateService ?? new UpdateService();

            DataContext = this;
            LoadInfo();
        }

        private void LoadInfo()
        {
            TxtCurrentVersion.Text = _updateInfo.CurrentVersion;
            TxtLatestVersion.Text = _updateInfo.DiscoverySucceeded ? _updateInfo.LatestVersion : "Unavailable";
            TxtReleaseDate.Text = _updateInfo.DiscoverySucceeded ? " " + _updateInfo.ReleaseDate : "—";
            ListChangelog.ItemsSource = _updateInfo.DiscoverySucceeded ? _updateInfo.Changelog :
                new System.Collections.Generic.List<string> { "Chưa xác minh bản phát hành / Release not verified. " + _updateInfo.DiscoveryError };
            BtnAction.Content = "Xem ghi chú phát hành";
            BtnAction.IsEnabled = _updateInfo.DiscoverySucceeded;
        }

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private async void BtnAction_Click(object sender, RoutedEventArgs e)
        {
            BtnAction.IsEnabled = false;
            try
            {
                // Host process can open a canonical notes page only. No asset execution.
                var release = await _updateService.VerifyReleaseAsync(_updateInfo);
                if (!UpdateService.IsOfficialReleaseUrl(release.NotesUrl)) return;
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = release.NotesUrl, UseShellExecute = true
                });
            }
            catch (System.Exception)
            {
                MessageBox.Show("Chưa xác minh được bản phát hành. Không mở liên kết.", "K-TOOLS");
            }
            finally { BtnAction.IsEnabled = true; }
        }
    }
}
