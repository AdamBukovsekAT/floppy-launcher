using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FloppyLauncher
{
    internal class TrayApplication : IDisposable
    {
        private readonly NotifyIcon _trayIcon;
        private readonly DriveWatcher _driveWatcher;
        private readonly LaunchHandler _launchHandler;
        private bool _disposed;

        public TrayApplication()
        {
            _launchHandler = new LaunchHandler();
            _driveWatcher = new DriveWatcher();
            _driveWatcher.DriveInserted += OnDriveInserted;

            _trayIcon = new NotifyIcon
            {
                Icon = GetTrayIcon(),
                Text = "Floppy Launcher",
                Visible = true,
                ContextMenuStrip = BuildContextMenu()
            };

            _driveWatcher.Start();
            
        }

        public void OnDriveInserted(object sender, DriveInsertedEventArgs e)
        {
            string launchFile = System.IO.Path.Combine(e.DriveLetter + @"\", "launch.txt");

            if (!System.IO.File.Exists(launchFile))
            {
                ShowBalloon(
                    "No launch.txt found",
                    $"Disk in {e.DriveLetter} has no launch.txt",
                    ToolTipIcon.Warning
                    );
                return;
            }

            string content = System.IO.File.ReadAllText(launchFile).Trim();

            if (string.IsNullOrWhiteSpace(content))
            {
                ShowBalloon("Empty launch.txt", "The Launch.txt file is empty.", ToolTipIcon.Warning);
                return;
            }

            var result = _launchHandler.Launch(content);

            if (result.Success)
            {
                ShowBalloon("Launching", result.Message, ToolTipIcon.Info);
            } else
            {
                ShowBalloon("Launch Failed", result.Message, ToolTipIcon.Error);
            }
        }

        private ContextMenuStrip BuildContextMenu()
        {
            var menu = new ContextMenuStrip();

            var titleItem = new ToolStripMenuItem("Floppy Launcher") { Enabled = false };
            menu.Items.Add(titleItem);
            menu.Items.Add(new ToolStripSeparator());

            var testItem = new ToolStripMenuItem("Test Launch");
            testItem.Click += OnTestLaunch;
            menu.Items.Add(testItem);

            menu.Items.Add(new ToolStripSeparator());

            var exitItem = new ToolStripMenuItem("Exit");
            exitItem.Click += (s, e) =>
            {
                _trayIcon.Visible = false;
                Application.Exit();
            };
            menu.Items.Add(exitItem);

            return menu;
        }

        private void OnTestLaunch(object sender, EventArgs e)
        {
            using (var dlg = new OpenFileDialog
            {
                Title = "Select a launch.txt file to test",
                Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*"
            })
            {
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string content = System.IO.File.ReadAllText(dlg.FileName).Trim();
                    var result = _launchHandler.Launch(content);
                    MessageBox.Show(result.Message,
                        result.Success ? "Launched" : "Launch failed",
                        MessageBoxButtons.OK,
                        result.Success ? MessageBoxIcon.Information : MessageBoxIcon.Error);
                }
            }
        }

        private void ShowBalloon(string title, string message, ToolTipIcon icon)
        {
            _trayIcon.BalloonTipTitle = title;
            _trayIcon.BalloonTipText = message;
            _trayIcon.BalloonTipIcon = icon;
            _trayIcon.ShowBalloonTip(4000);
        }

        private static System.Drawing.Icon GetTrayIcon()
        {
            var bmp = new Bitmap(16, 16);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);

                g.FillRectangle(Brushes.DimGray, 1, 1, 14, 14);
                g.FillRectangle(Brushes.White, 2, 2, 10, 6);
                g.FillRectangle(Brushes.Silver, 4, 10, 8, 4);
                g.FillRectangle(Brushes.DarkGray, 6, 10, 4, 4);
            }

            IntPtr hIcon = bmp.GetHicon();
            return System.Drawing.Icon.FromHandle(hIcon);
            
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _driveWatcher?.Dispose();
            _trayIcon?.Dispose();
        }
    }
}
