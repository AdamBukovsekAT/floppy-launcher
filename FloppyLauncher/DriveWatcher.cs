using System;
using System.Management;
using System.Threading;

namespace FloppyLauncher
{
    internal class DriveWatcher : IDisposable
    {
        public event EventHandler<DriveInsertedEventArgs> DriveInserted;

        private const string WmiQuery =
            "SELECT * FROM __InstanceCreationEvent WITHIN 2 " +
            "WHERE TargetInstance ISA 'Win32_LogicalDisk' " +
            "AND TargetInstance.DriveType = 2";

        private ManagementEventWatcher _watcher;
        private bool _disposed;

        public void Start()
        {
            try
            {
                _watcher = new ManagementEventWatcher(new WqlEventQuery(WmiQuery));
                _watcher.EventArrived += OnEventArrived;
                _watcher.Start();
            }
            catch (Exception ex) {
                System.Diagnostics.Debug.WriteLine($"DriveWatcher Error [WMI Start Failed]: {ex.Message}");
            }
        }

        private void OnEventArrived(object sender, EventArrivedEventArgs e)
        {
            try
            {
                var disk = (ManagementBaseObject)e.NewEvent["TargetInstance"];
                string driveLetter = disk["DeviceID"]?.ToString(); // Should be either A or B, could be customised thru custom UI but that is sth for another time

                if (string.IsNullOrEmpty(driveLetter)) return;

                var args = new DriveInsertedEventArgs(driveLetter);
                ThreadPool.QueueUserWorkItem(_ => DriveInserted?.Invoke(this, args));
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DriveWatcher Error [Event Error]: {ex.Message}");
            }
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _watcher?.Stop();
            _watcher?.Dispose();
        }
    }

    public class DriveInsertedEventArgs : EventArgs
    {
        public string DriveLetter { get; }

        public DriveInsertedEventArgs(string driveLetter)
        {
            DriveLetter = driveLetter;
        }
    }
}
