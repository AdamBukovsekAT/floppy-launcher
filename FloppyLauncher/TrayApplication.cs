using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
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

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct NOTIFYICONIDENTIFIER
        {
            public uint cbSize;
            public IntPtr hWnd;
            public uint uID;
            public Guid guidItem;
        }

        [DllImport("shell32.dll", SetLastError = true)]
        private static extern int Shell_NotifyIconGetRect(
            ref NOTIFYICONIDENTIFIER identifier, out RECT iconLocation);

        [DllImport("user32.dll")]
        private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr child, string className, string windowName);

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
                    ShowBalloon(
                        result.Success ? "Launching..." : "Launch failed",
                        result.Message,
                        result.Success ? ToolTipIcon.Info : ToolTipIcon.Error
                        );
                }
            }
        }

        private void ShowBalloon(string title, string message, ToolTipIcon icon)
        {
            bool isError = icon == ToolTipIcon.Error;

            var bubble = new BubbleTooltip(title, message, isError);

            Rectangle iconBounds = GetTrayIconBounds();
            bubble.ShowAbove(iconBounds);
        }

        private Rectangle GetTrayIconBounds()
        {
            try
            {
                // Get the private window field from NotifyIcon via reflection
                var winField = typeof(NotifyIcon)
                    .GetField("window", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var idField = typeof(NotifyIcon)
                    .GetField("id", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (winField == null || idField == null)
                    return FallbackBounds();

                var window = winField.GetValue(_trayIcon) as NativeWindow;
                var id = (int)idField.GetValue(_trayIcon);

                if (window == null)
                    return FallbackBounds();

                var nid = new NOTIFYICONIDENTIFIER
                {
                    cbSize = (uint)Marshal.SizeOf(typeof(NOTIFYICONIDENTIFIER)),
                    hWnd = window.Handle,
                    uID = (uint)id
                };

                RECT r;
                if (Shell_NotifyIconGetRect(ref nid, out r) == 0)
                    return new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
            }
            catch { }

            return FallbackBounds();
        }

        private Rectangle FallbackBounds()
        {
            IntPtr taskbar = FindWindowEx(IntPtr.Zero, IntPtr.Zero, "Shell_TrayWnd", null);
            if (taskbar != IntPtr.Zero)
            {
                RECT r;
                if (GetWindowRect(taskbar, out r))
                {
                    Rectangle taskbarRect = new Rectangle(r.Left, r.Top, r.Right - r.Left, r.Bottom - r.Top);
                    Rectangle screen = Screen.FromRectangle(taskbarRect).WorkingArea;
                    return new Rectangle(screen.Right - 160, screen.Bottom - 24, 16, 16);
                }
            }

            Rectangle fallback = Screen.PrimaryScreen.WorkingArea;
            return new Rectangle(fallback.Right - 160, fallback.Bottom - 24, 16, 16);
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
